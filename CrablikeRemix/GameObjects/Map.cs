using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using CrablikeRemix.Factories;
using GoRogue.DiceNotation;
using GoRogue.FOV;
using GoRogue.MapGeneration;
using SadConsole;
using SadConsole.Effects;
using SadRogue.Primitives;
using SadRogue.Primitives.GridViews;
using SadRogue.Primitives.SerializedTypes;
using ShaiRandom.Generators;
using static GameSettings;
using Color = SadRogue.Primitives.Color;
using Point = SadRogue.Primitives.Point;

namespace CrablikeRemix.GameObjects
{
    public class Map
    {
        private Console _mapConsole;
        public Console MapConsole => _mapConsole;
        private List<GameObject> _mapObjects;
        public ArrayView<Tile> _mapTerrain;
        public Color WallColor;
        public Color FloorColor;
        public MapType MapType { get; set; }
        public string ID { get; set; }
        public string Name { get; set; }
        public HashSet<string> Traits { get; set; }
        public Point? Start { get; set; }
        public int ThreatLevel { get; set; }
        private int EntityLevel;
        public bool Populated;
        public bool Outside;
        public int Countdown;
        public int LastActiveTick = -1;
        public List<MapEffect> EffectQueue { get; set; } = new List<MapEffect>();
        public Entity? Guardian;

        public Map(Dungeon dungeon, MapTemplate template, bool generateMap = true)
        {
            _mapObjects = new List<GameObject>();
            _mapTerrain = new ArrayView<Tile>(GAME_WIDTH, GAME_HEIGHT);
            ThreatLevel = template.threatLevel;
            EntityLevel = template.entityLevel;
            _mapConsole = WorldController.MapConsole;
            Traits = new HashSet<string>();

            ID = template.id!;
            Name = template.name == null ? string.Empty : template.name;

            if (template != null)
            {
                if (template.traits != null)
                {
                    foreach (var trait in template.traits)
                    {
                        Traits.Add(trait);
                    }
                }
                if (!string.IsNullOrEmpty(template.wallColor))
                {
                    WallColor = Utils.StringToColor(template.wallColor);
                }
                if (!string.IsNullOrEmpty(template.floorColor))
                {
                    FloorColor = Utils.StringToColor(template.floorColor);
                }
            }
            if (generateMap)
            {
                GenerateMap(template!);
            }

            Populated = false;
            Outside = template!.outside;
            if (template.xStart != null && template.yStart != null)
            {
                Start = (template.xStart.Value, template.yStart.Value);
            }
        }

        private readonly TrapType[] _floorTrapTypes = new TrapType[] { TrapType.Net, TrapType.Ink, TrapType.Confusion, TrapType.Spike, TrapType.PoisonDart, TrapType.BrinePit,
            TrapType.SteamVent, TrapType.Slime, TrapType.Flash };

        public Tile? GetTile(Point pos, bool simplified = false, bool omniscient = false)
        {
            if (pos.X < 0 || pos.Y < 0 || pos.X > _mapTerrain.Width - 1 || pos.Y > _mapTerrain.Height - 1)
                return null;
            var trueTile = _mapTerrain[pos];
            if (trueTile == null) return null;

            var tile = new Tile(_mapTerrain[pos].Type)
            {
                Appearance = _mapTerrain[pos].Appearance,
                Position = pos,
                RememberedAppearance = _mapTerrain[pos].RememberedAppearance,
                Substance = _mapTerrain[pos].Substance,
                SubstanceAmount = _mapTerrain[pos].SubstanceAmount,
                Staircase = _mapTerrain[pos].Staircase,
                BlockNPCs = _mapTerrain[pos].BlockNPCs
            };

            if (!simplified)
            {
                foreach (var obj in _mapObjects)
                {
                    if (obj == null) continue;
                    if (obj.Position != pos) continue;
                    tile.AddObject(obj);
                }
            }

            if (tile.Door() != null && tile.Door()!.IsHidden && !omniscient)
            {
                // Treat it as a wall
                tile.Type = TerrainType.Wall;
                tile.Walkable = false;
                tile.Transparent = false;
                tile.Appearance = new ColoredGlyph(WallColor, Color.Black, Utils.GetWall());
            }
            return tile;
        }

        public Tile? GetTileByTerrain(GameSettings.TerrainType type)
        {
            return _mapTerrain.ToArray().FirstOrDefault(t => t.Type == type);
        }

        public void SetTile(Tile tile)
        {
            var pos = tile.Position;
            if (pos.X < 0 || pos.Y < 0 || pos.X > _mapTerrain.Width - 1 || pos.Y > _mapTerrain.Height - 1)
                return;
            _mapTerrain[pos] = tile;
        }

        public void MemorizeTile(Point pos, ColoredGlyph? forceAppearance = null)
        {
            if (forceAppearance != null)
            {
                _mapTerrain[pos].RememberedAppearance = forceAppearance;
            }
            else
            {
                ColoredGlyph appearance;
                var tile = GetTile(pos);
                if (tile == null) return;

                if (tile.Items().Count > 0)
                {
                    var item = tile.Items().First();
                    appearance = new ColoredGlyph(item.Appearance.Foreground, item.Appearance.Background, item.Appearance.Glyph);
                }
                else if (tile.Trap() != null)
                {
                    appearance = new ColoredGlyph(tile.Trap()!.Appearance.Foreground, tile.Trap()!.Appearance.Background, tile.Trap()!.Appearance.Glyph);
                }
                else if (tile.Door() != null && !tile.Door()!.IsHidden)
                {
                    appearance = new ColoredGlyph(tile.Door()!.Appearance.Foreground, tile.Door()!.Appearance.Background, tile.Appearance.Glyph);
                }
                else
                {
                    appearance = new ColoredGlyph(tile.Appearance.Foreground, tile.Appearance.Background, tile.Appearance.Glyph);
                }
                _mapTerrain[pos].RememberedAppearance = appearance;
            }
        }

        public void DestroyDoor(Point pos)
        {
            var door = _mapTerrain[pos].Door()!;
            _mapTerrain[pos].Objects.Remove(door);
            _mapTerrain[pos].Transparent = true;
            _mapObjects.Remove(door);
        }

        public Tile? GetUnoccupiedTile(Point? avoid = null)
        {
            List<Tile?> tiles;
            tiles = _mapTerrain.Positions().Select(pt => GetTile(pt)).Where(p => p!.Type == TerrainType.Floor && p!.IsEmpty()
             && p.Type != TerrainType.StairsUp
             && p.Type != TerrainType.StairsDown).ToList();

            if (avoid != null)
            {
                tiles = tiles.Where(t => t != null && !Utils.IsWithinDistance(t.Position, avoid.Value, 6)).ToList();
            }

            Tile tile = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(tiles)!;
            return tile;
        }

        public void PlacePlayer(Point position)
        {
            var oldPlayer = _mapObjects.FirstOrDefault(o => o.IsPlayer());
            if (oldPlayer != null)
            {
                _mapObjects.Remove(oldPlayer);
            }

            WorldController.Player.Map = this;

            if (position == Point.None)
            {
                var tile = GetUnoccupiedTile();
                if (tile == null)
                {
                    throw new Exception("Failed to find position to place player");
                }
                WorldController.Player.Position = tile.Position;
            }
            else
            {
                WorldController.Player.Position = position;
            }
            WorldController.Player.InitializeForMap(this);
            _mapObjects.Add(WorldController.Player);
        }

        public void PopulateMap(MapTemplate? template = null)
        {
            if (template == null || template.traits == null || !template.traits.Contains("nospawns"))
            {
                var monsterCount = Dice.Roll($"3+1d{Math.Min(Math.Floor(ThreatLevel / 2f) + 3, 10)}");
                if (MapType == MapType.Cavern)
                    monsterCount += Dice.Roll($"3+1d{Math.Min(Math.Floor(ThreatLevel / 2f) + 3, 10)}");
                var itemCount = Dice.Roll($"2+1d{Math.Floor(ThreatLevel / 10f) + 5}");
                var trapMax = Math.Floor(ThreatLevel / 5f) + 2;
                if (WorldController.Depth >= 4) trapMax *= 2;
                var trapCount = Dice.Roll($"1d{trapMax}-1");

                if (Traits.Contains("traps"))
                {
                    trapCount += Dice.Roll($"4d{trapMax}");
                }

                if (!Traits.Contains("nospawns"))
                {
                    for (int i = 0; i < monsterCount; i++)
                    {
                        var avoidPlayer = Dice.Roll("1d20") > 1;
                        CreateMonster(string.Empty, avoidPlayer ? WorldController.Player.Position : null);
                    }

                    if (Traits.Contains("treasure"))
                    {
                        int guards = Dice.Roll("1d3+1");
                        for (int i = 0; i < guards; i++)
                        {
                            var avoidPlayer = Dice.Roll("1d20") > 1;
                            CreateVaultBoss();
                        }
                    }

                    if(Traits.Contains("salmon"))
                    {
                        int salmon = Dice.Roll("5d6");
                        for (int i = 0; i < salmon; i++)
                        {
                            var avoidPlayer = Dice.Roll("1d20") > 1;
                            CreateMonster("red salmon", avoidPlayer ? WorldController.Player.Position : null);
                        }
                    }

                    if(Traits.Contains("guardian") && WorldController.Depth > 1)
                    {
                        var tile = GetUnoccupiedTile(WorldController.Player.Position);
                        if(tile != null)
                        {
                            var monsters = MonsterFactory.NewUnique(ThreatLevel, EntityLevel + 1, tile.Position, this);

                            foreach (var monster in monsters)
                            {
                                _mapObjects.Add(monster);
                            }

                            var guardian = monsters.FirstOrDefault();
                            if (guardian != null && !string.IsNullOrEmpty(guardian.UniqueName))
                            {
                                Guardian = guardian;
                            }
                            else
                            {
                                Traits.Remove("guardian");
                            }
                        }
                    }
                }
                if (!Traits.Contains("noitems"))
                {
                    for (int i = 0; i < itemCount; i++)
                    {
                        CreateItem();
                        while(Dice.Roll("1d1000") < EXTRA_ITEM_RATE)
                        {
                            CreateItem();
                        }
                    }
                    if(Traits.Contains("treasure"))
                    {
                        int treasures = Dice.Roll("1d4+3");
                        for (int i = 0; i < treasures; i++)
                        {
                            CreateVaultTreasure();
                        }
                    }
                }
                if (!Traits.Contains("notraps"))
                {
                    for (int i = 0; i < trapCount; i++)
                    {
                        CreateTrap();
                    }
                }
                if (Traits.Contains("riches"))
                {
                    int treasures = Dice.Roll("1d8+8");
                    for (int i = 0; i < treasures; i++)
                    {
                        var tile = GetUnoccupiedTile(WorldController.Player.Position);
                        var treasure = ItemFactory.NewItem("brilliant treasure", tile!.Position);
                        if(treasure != null)
                        {
                            AddObject(treasure);
                        }
                    }
                }
            }
            if (template != null && template.fixedSpawns != null)
            {
                var fixedSpawns = template.fixedSpawns;
                foreach (var fs in fixedSpawns)
                {
                    for (int i = 0; i < fs.count; i++)
                    {
                        // Create the monster
                        var result = CreateMonster(fs.name!, null);

                        if (result.Count > 0)
                        {
                            var monster = result[0];

                            int attempts = 1000;
                            if (fs.xPos > -1 || fs.yPos > -1)
                            {
                                while (attempts > 0)
                                {
                                    // Try to place it
                                    var x = fs.xPos;
                                    var y = fs.yPos;
                                    if (fs.xVariance > 0) x += Dice.Roll($"1d{fs.xVariance}-1");
                                    if (fs.yVariance > 0) y += Dice.Roll($"1d{fs.yVariance}-1");
                                    Point pos = new Point(x, y);

                                    var destination = GetTile(pos, false);

                                    if (destination!.IsEmpty())
                                    {
                                        monster.Position = pos;
                                        attempts = 0;
                                    }
                                    else
                                    {
                                        attempts--;
                                    }
                                }
                            }
                        }
                        else
                        {
                            throw new Exception($"Couldn't generate monster {fs.name}.");
                        }
                    }
                }
            }

            Populated = true;
        }

        private void GenerateMap(MapTemplate template)
        {
            if (template == null) return;

            if (template.wallColor != null)
            {
                WallColor = Utils.StringToColor(template.wallColor);
            }
            else
            {
                WallColor = Color.Blue;
            }

            if (template.floorColor != null)
            {
                FloorColor = Utils.StringToColor(template.floorColor);
            }
            else
            {
                FloorColor = Color.LightBlue;
            }

            Traits = template.traits!.ToHashSet();

            if (template.layout == null)
            {
                // Random trait addition
                if (template.threatLevel > 8 && template.layout == null && !Traits.Contains("norandom"))
                {
                    int traitChance = MAPTRAIT_RATE;
                    if(Traits.Contains("extraRandom"))
                    {
                        traitChance *= 3;
                    }
                    if (Dice.Roll("1d1000") < MAPTRAIT_RATE)
                    {
                        var newTrait = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(RandomMapTraits);
                        if (!Traits.Contains(newTrait))
                        {
                            Traits.Add(newTrait);
                        }
                    }
                }

                var floorType = MapType.Normal;
                if (Traits.Contains("cavernChance") && Dice.Roll("1d6") == 1 || Traits.Contains("cavernForced"))
                {
                    floorType = MapType.Cavern;
                }
                else if (Traits.Contains("maze"))
                {
                    floorType = MapType.Maze;
                }

                var generatedMap = FloorFactory.Generate(template, template.threatLevel, floorType);

                // First pass: Create terrain
                for (var i = 0; i < GAME_WIDTH; i++)
                {
                    for (var j = 0; j < GAME_HEIGHT; j++)
                    {
                        var potentialTile = generatedMap[i, j];
                        var newTile = new Tile((i, j), potentialTile.Terrain);

                        newTile.IsVault = potentialTile.IsVault;

                        if (Traits!.Contains("seaweed"))
                        {
                            var seaweedRoll = Dice.Roll("1d30");
                            if (seaweedRoll == 20 && newTile.Type == TerrainType.Floor && !potentialTile.ForceDoor)
                            {
                                if (Dice.Roll("1d2") == 1)
                                {
                                    newTile.Type = TerrainType.Seaweed;
                                    newTile.Appearance = new ColoredGlyph(Color.Olive, Color.Black, '"');
                                    newTile.Transparent = false;
                                }
                                else
                                {
                                    newTile.Type = TerrainType.Kelp;
                                    newTile.Appearance = new ColoredGlyph(Color.Goldenrod, Color.Black, '"');
                                    newTile.Transparent = false;
                                }
                            }
                        }

                        if (Traits.Contains("coral"))
                        {
                            var neighboringWalls = 0;
                            if (i == 0 || generatedMap[i - 1, j].Terrain == TerrainType.Wall)
                            {
                                neighboringWalls++;
                            }
                            if (i == GAME_WIDTH - 1 || generatedMap[i + 1, j].Terrain == TerrainType.Wall)
                            {
                                neighboringWalls++;
                            }
                            if (j == 0 || generatedMap[i, j - 1].Terrain == TerrainType.Wall)
                            {
                                neighboringWalls++;
                            }
                            if (j == GAME_HEIGHT - 1 || generatedMap[i, j + 1].Terrain == TerrainType.Wall)
                            {
                                neighboringWalls++;
                            }
                            if (!newTile.IsVault)
                            {
                                var coralRoll = Dice.Roll("1d40");
                                if (coralRoll == 1 && newTile.Type == TerrainType.Floor && !potentialTile.ForceDoor && neighboringWalls < 2)
                                {
                                    newTile.Type = TerrainType.Coral;
                                    newTile.Appearance = new ColoredGlyph(Color.DarkRed, Color.Black, '&');
                                    newTile.Transparent = false;
                                    newTile.Walkable = false;
                                }
                            }
                        }

                        if (Traits.Contains("vents"))
                        {
                            var ventRoll = Dice.Roll("1d70");
                            if (ventRoll == 1 && newTile.Type == TerrainType.Floor && !potentialTile.ForceDoor)
                            {
                                var vent = new ThermalVent((i, j));
                                vent.Map = this;
                                newTile.AddObject(vent);
                                AddObject(vent);
                            }
                        }

                        if (newTile.Type == TerrainType.Wall)
                        {
                            newTile.Appearance.Foreground = WallColor;
                            if (Traits.Contains("colorful"))
                            {
                                int r = Math.Max(0, Math.Min(newTile.Appearance.Foreground.R + Dice.Roll("1d120") - 60, 255));
                                int g = Math.Max(0, Math.Min(newTile.Appearance.Foreground.G + Dice.Roll("1d120") - 60, 255));
                                int b = Math.Max(0, Math.Min(newTile.Appearance.Foreground.B + Dice.Roll("1d120") - 60, 255));
                                newTile.Appearance.Foreground = new Color(r, g, b);
                            }
                        }
                        else if (newTile.Type == TerrainType.Floor)
                        {
                            newTile.Appearance.Foreground = FloorColor;
                        }

                        _mapTerrain[i, j] = newTile;
                    }
                }

                // Second pass: Add monsters and items to vaults, add doors
                for (var i = 0; i < GAME_WIDTH; i++)
                {
                    for (var j = 0; j < GAME_HEIGHT; j++)
                    {
                        var potentialTile = generatedMap[i, j];

                        if (potentialTile.ForceDoor && Dice.Roll("1d6") > 1)
                        {
                            var adjacentTiles = GetAdjacentTiles((i, j));
                            if (!adjacentTiles.Any(t => t.Value != null && t.Value.Door() != null))
                            {
                                // Generate a door
                                var keyTypes = Enum.GetValues(typeof(KeyType))
                                    .Cast<KeyType>()
                                    .ToList();
                                var keyType = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(keyTypes);
                                bool closed = Dice.Roll("1d20") <= 10;
                                bool locked = closed && Dice.Roll("1d20") <= 4;
                                bool hidden = Dice.Roll("1d100") <= 7 && GameConfig.GetConfig("assistHidden") == "Disabled" && WorldController.Depth > 0;
                                bool trapped = Dice.Roll("1d20") <= 5;
                                var door = new Door((i, j), this, closed, locked, hidden, keyType, trapped ? ThreatLevel : 0);
                                var doorTile = GetTile((i, j));
                                doorTile!.AddObject(door);
                                doorTile.Transparent = !door.IsClosed;
                                SetTile(doorTile);
                                AddObject(door);
                            }
                        }

                        var monsters = new List<Entity>();
                        if (potentialTile.ForceMonster == SpawnType.Normal)
                        {
                            // Spawn a monster
                            monsters = CreateMonster(string.Empty, null, (i, j));
                        }
                        else if (potentialTile.ForceMonster == SpawnType.Great)
                        {
                            // Spawn a big monster
                            monsters = CreateVaultBoss((i, j));
                        }

                        foreach (var monster in monsters)
                        {
                            // Monsters stay in place until disturbed
                            monster.State = EntityState.Vigil;
                        }

                        if (potentialTile.ForceItem == SpawnType.Normal)
                        {
                            // Spawn an item
                            CreateItem((i, j));
                        }
                        else if (potentialTile.ForceItem == SpawnType.Great)
                        {
                            // Spawn a big monster
                            CreateVaultTreasure((i, j));
                        }
                    }
                }

                if (Traits.Contains("runic"))
                {
                    // Place runic circle
                    var runicTile = GetUnoccupiedTile();
                    runicTile!.Type = TerrainType.Runic;
                    runicTile.Appearance = new ColoredGlyph(Color.Blue, Color.Black, '0');
                    SetTile(runicTile);
                }

                // Place stairs
                if (template.exits != null)
                {
                    var usedPositions = new HashSet<Point>();
                    foreach (var exit in template.exits)
                    {
                        var stairsTiles = _mapTerrain.Positions().Where(t => !GetAdjacentTiles(t).Any(tt => !(tt.Value.Type == TerrainType.Floor))
                            && !usedPositions.Any(p => Utils.IsWithinDistance(p, t, 6))
                            && !_mapTerrain[t].IsVault).ToList();
                        if (!stairsTiles.Any())
                        {
                            stairsTiles = _mapTerrain.Positions().Where(p => _mapTerrain[p].IsEmpty()).ToList();
                        }

                        if (stairsTiles.Any())
                        {
                            var position = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(stairsTiles);
                            var stairs = new Staircase(position, exit.TargetDungeon, exit.TargetFloor!, exit.Direction == "up" ? StairDirections.Up : StairDirections.Down);
                            _mapTerrain[position] = new Tile(position, exit.Direction == "up" ? TerrainType.StairsUp : TerrainType.StairsDown);
                            _mapTerrain[position].Staircase = stairs;
                            usedPositions.Add(position);

                            var tile = GetTile(position);
                            if (tile!.Vent() != null)
                            {
                                RemoveMapObject(tile.Vent()!);
                            }
                        }
                        else
                        {
                            throw new Exception($"Failed to place stairs on floor {Name}.");
                        }
                    }
                }

                if (Traits.Contains("portal"))
                {
                    // Place portals
                    var upTile = GetUnoccupiedTile();
                    upTile!.Type = TerrainType.PortalUp;
                    upTile.Appearance = new ColoredGlyph(Color.Purple, Color.Black, '<');
                    SetTile(upTile);

                    var downTile = GetUnoccupiedTile();
                    downTile!.Type = TerrainType.PortalDown;
                    downTile.Appearance = new ColoredGlyph(Color.Purple, Color.Black, '>');
                    SetTile(downTile);
                }
            }
            else
            {
                // Generate from layout json
                var layout = template.layout;
                MapType = MapType.Template;

                for (int j = 0; j < GAME_HEIGHT; j++)
                {
                    for (int i = 0; i < GAME_WIDTH; i++)
                    {
                        var t = layout[j][i];
                        int tileId = t - '0';
                        var key = template.mapKey!.FirstOrDefault(k => k.id == tileId);
                        if (key == null)
                        {
                            throw new Exception($"Unkeyed map tile \"{t}\" in map {Name}.");
                        }

                        TerrainType terrainType;
                        char? glyph = null;
                        Color? color = null;
                        bool forceDoor = false;

                        if (key.tile == "door")
                        {
                            forceDoor = true;
                        }
                        if (!string.IsNullOrEmpty(key.tile))
                        {
                            terrainType = Utils.StringToTerrain(key.tile == "door" ? "floor" : key.tile);
                            if (!string.IsNullOrEmpty(key.glyph))
                            {
                                glyph = key.glyph[0];
                            }
                            if (!string.IsNullOrEmpty(key.color))
                            {
                                color = Utils.StringToColor(key.color);
                            }
                        }
                        else
                        {
                            var terrains = key.tileRandom!.ToList();
                            var totalWeight = terrains.Sum(t => t.weight);
                            var weightedRoll = GoRogue.Random.GlobalRandom.DefaultRNG.NextFloat(totalWeight);
                            MapTileRandomTemplate? terrain = null;
                            for (int k = 0; k < terrains.Count; k++)
                            {
                                terrain = terrains[k];
                                weightedRoll -= terrain.weight;
                                if (weightedRoll < 0)
                                    break;
                            }
                            if (terrain == null)
                            {
                                throw new Exception("Couldn't determine terrain type");
                            }

                            terrainType = Utils.StringToTerrain(terrain.tile!);
                            if (!string.IsNullOrEmpty(terrain.glyph))
                            {
                                glyph = terrain.glyph[0];
                            }
                            if (!string.IsNullOrEmpty(terrain.color))
                            {
                                color = Utils.StringToColor(terrain.color);
                            }
                        }

                        var tile = new Tile(terrainType);
                        if (glyph != null)
                        {
                            tile.Appearance.Glyph = (int)glyph;
                        }
                        tile.BlockNPCs = key.blockNPC == true;

                        if (color != null)
                        {
                            tile.Appearance.Foreground = color.Value;
                        }
                        else
                        {
                            if (terrainType == TerrainType.Wall)
                            {
                                tile.Appearance.Foreground = WallColor;
                            }
                            else if (terrainType == TerrainType.Floor)
                            {
                                tile.Appearance.Foreground = FloorColor;
                            }
                        }

                        if (forceDoor)
                        {

                            var keyTypes = Enum.GetValues(typeof(KeyType))
                                .Cast<KeyType>()
                                .ToList();
                            var keyType = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(keyTypes);
                            var door = new Door((i, j), this, true, false, false, keyType);
                            tile!.AddObject(door);
                            tile.Transparent = !door.IsClosed;
                            AddObject(door);
                        }


                        if (Traits.Contains("superColorful"))
                        {
                            int r = 0;
                            int g = 0;
                            int b = 0;
                            while (r + g + b < 150)
                            {
                                r = Dice.Roll("1d256") - 1;
                                g = Dice.Roll("1d256") - 1;
                                b = Dice.Roll("1d256") - 1;
                            }
                            tile.Appearance.Foreground = new Color(r, g, b);
                        }

                        tile.Position = (i, j);
                        _mapTerrain[i, j] = tile;
                    }
                }

                // Apply traits
                if (template.traits != null)
                {
                    foreach (var trait in template.traits)
                    {
                        Traits.Add(trait);
                    }
                }

                // Place stairs
                if (template.exits != null)
                {
                    foreach (var exit in template.exits)
                    {
                        Point position;
                        if (exit.xPos != null && exit.yPos != null)
                        {
                            position = (exit.xPos.Value, exit.yPos.Value);
                        }
                        else
                        {
                            var stairsTiles = _mapTerrain.Positions().Where(t => !GetAdjacentTiles(t).Any(tt => !(tt.Value.Type == TerrainType.Floor))).ToList();

                            if (stairsTiles.Any())
                            {
                                position = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(stairsTiles);
                            }
                            else
                            {
                                throw new Exception("Couldn't place exit");
                            }
                        }
                        var stairs = new Staircase(position, exit.TargetDungeon, exit.TargetFloor!, exit.Direction == "up" ? StairDirections.Up : StairDirections.Down);
                        stairs.Description = exit.description;

                        var tile = new Tile(position, exit.Direction == "up" ? TerrainType.StairsUp : TerrainType.StairsDown);
                        var vent = _mapObjects.FirstOrDefault(o => o.GameObjectType() == typeof(ThermalVent) && o.Position == position);
                        if (vent != null)
                            RemoveMapObject(vent);
                        if (!string.IsNullOrEmpty(exit.glyph))
                        {
                            tile.Appearance.Glyph = exit.glyph[0];
                        }
                        if (!string.IsNullOrEmpty(exit.color))
                        {
                            tile.Appearance.Foreground = Utils.StringToColor(exit.color);
                        }
                        _mapTerrain[position] = tile;
                        _mapTerrain[position].Staircase = stairs;
                    }
                }
            }

        }

        public Dictionary<Direction, Tile> GetAdjacentTiles(Point position)
        {
            var test = _mapTerrain.Positions().Where(p => !_mapTerrain[p].BlockNPCs);
            List<Direction> directions = new List<Direction>()
                {
                    Direction.Up, Direction.UpRight, Direction.Right, Direction.DownRight, Direction.Down, Direction.DownLeft, Direction.Left, Direction.UpLeft
                };
            Dictionary<Direction, Tile> availableTiles = new Dictionary<Direction, Tile>();

            foreach (var direction in directions)
            {
                var tile = GetTile(position + direction);
                if (tile != null)
                {
                    availableTiles[direction] = tile;
                }
            }

            return availableTiles;
        }

        public Point? GetStairsTo(string dungeonId, string? floorId = null)
        {
            var tiles = floorId != null
                ? _mapTerrain.ToArray().Where(t => t.Staircase != null && t.Staircase.TargetFloor == floorId && t.Staircase.TargetDungeon == dungeonId)
                : _mapTerrain.ToArray().Where(t => t.Staircase != null && t.Staircase.TargetDungeon == dungeonId);
            if (tiles.Count() == 0)
            {
                return null;
            }
            var tile = tiles.FirstOrDefault();
            if (tile == null)
            {
                return null;
            }
            else
            {
                return tile.Position;
            }
        }

        public HashSet<Point> GetAllStairs(bool up)
        {
            var tiles = _mapTerrain.ToArray().Where(t => t.Staircase != null
                && t.Staircase.Direction == (up ? StairDirections.Up : StairDirections.Down));

            return tiles.Select(t => t.Position).ToHashSet();
        }

        public void RenderMap()
        {
            var dimRadius = WorldController.Player.DimLightRadius();
            var brightRadius = WorldController.Player.BrightLightRadius();

            WorldController.Player.PrepareFOV();

            for (int i = 0; i < GAME_WIDTH; i++)
            {
                for (int j = 0; j < GAME_HEIGHT; j++)
                {
                    if (WorldController.Player == null)
                    {
                        DrawTile((i, j));
                    }
                    else
                    {
                        DrawTile((i, j), WorldController.Player.LightLevel((i, j), dimRadius, brightRadius, false));
                    }
                }
            }

            ApplyEffects();
        }

        public void AddObject(GameObject obj)
        {
            if (!_mapObjects.Contains(obj))
                _mapObjects.Add(obj);
        }

        // For scavengers - find all food items on the dungeon floor
        public List<Item> GetFood()
        {

            var items = _mapObjects.Where(o => o.GameObjectType() == typeof(Item)).Select(o => (Item)o);
            return items.Where(i => i.Type == ItemType.Food).ToList();
        }

        // For greedy - find all food items on the dungeon floor
        public List<Item> GetTreasure()
        {

            var items = _mapObjects.Where(o => o.GameObjectType() == typeof(Item)).Select(o => (Item)o);
            return items.Where(i => i.Type == ItemType.Gold).ToList();
        }

        public HashSet<GameObject> GetObjectsInView(IGridView<bool> view)
        {
            var objects = _mapObjects.Where(o => view[o.Position]);

            return objects.ToHashSet();
        }

        public void CreateItem(Point? position = null)
        {
            // Get a random position
            var tile = position == null ? GetUnoccupiedTile() : GetTile(position.Value);

            if (tile != null)
            {
                // Generate the item
                var item = ItemFactory.NewItem(ThreatLevel, tile.Position, this, 0);
                if (item != null)
                {
                    _mapObjects.Add(item);
                }
            }
        }

        private void CreateVaultTreasure(Point? position = null)
        {
            // Get a random position
            var tile = position == null ? GetUnoccupiedTile() : GetTile(position.Value);

            if (tile != null)
            {
                // Generate the item
                var item = ItemFactory.NewItem(ThreatLevel, tile.Position, this, 20, string.Empty, true);

                if (item != null)
                    _mapObjects.Add(item);
            }
        }

        private void CreateTrap()
        {
            // Get a random position
            var tile = GetUnoccupiedTile();

            if (tile != null && tile.Trap() == null && tile.Door() == null)
            {
                // Generate the trap
                var trapType = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(_floorTrapTypes);
                var trap = new Trap(tile.Position, trapType, ThreatLevel - 1);

                var trapSense = WorldController.Player.PerkLevel("trapSense");
                if(trapSense > 0)
                {
                    int chance = trapSense * 4;
                    if(Dice.Roll("1d20") <= chance)
                    {
                        // Reveal the trap
                        trap.IsVisible = true;
                    }
                }

                trap.Map = this;
                _mapTerrain[tile.Position.X, tile.Position.Y].AddObject(trap);
                _mapObjects.Add(trap);
            }
        }

        public void AddObject(Point pos, GameObject obj)
        {
            _mapObjects.Add(obj);
            _mapTerrain[pos].AddObject(obj);
        }

        public void AddSubstance(Point pos, Substance substance, float amount)
        {
            _mapTerrain[pos].Substance = substance;
            _mapTerrain[pos].SubstanceAmount = amount;
        }

        public void AddStaircase(Point pos, Staircase staircase)
        {
            _mapTerrain[pos].Staircase = staircase;
        }

        public List<Entity> CreateVaultBoss(Point? position = null)
        {
            // Get a random position (not too near the player)
            var tile = position == null ? GetUnoccupiedTile() : GetTile(position.Value);

            if (tile != null)
            {
                // Generate the monster(s)
                var monsters = new List<Entity>();
                monsters = MonsterFactory.NewMonsters(ThreatLevel, EntityLevel, tile.Position, this, true);
                foreach (var monster in monsters)
                {
                    _mapObjects.Add(monster);
                }
                return monsters;
            }

            return new List<Entity>();
        }

        public List<Entity> CreateMonster(string name = "", Point? playerSpawn = null, Point? position = null)
        {
            // Get a random position (not too near the player)
            Tile? tile;
            if (position != null)
            {
                tile = GetTile(position.Value);
            }
            else
            {
                tile = GetUnoccupiedTile(playerSpawn);
            }

            if (string.IsNullOrEmpty(name) && Traits.Contains("barracuda") && Dice.Roll("1d20") <= 16)
            {
                // Spawn mostly barracudas
                if (Dice.Roll("1d20") <= 15)
                {
                    name = "barracuda";
                }
                else
                {
                    name = "barracuda spearfisher";
                }
            }
            else if (string.IsNullOrEmpty(name) && Traits.Contains("electric") && Dice.Roll("1d20") <= 12)
            {
                // Spawn mostly electric eels and rays
                if (Dice.Roll("1d20") <= 10)
                {
                    name = "electric eel";
                }
                else
                {
                    name = "electric ray";
                }
            }

            if (tile != null && (playerSpawn == null || WorldController.Player.LightLevel(tile.Position) == LightLevel.None))
            {
                // Generate the monster(s)
                var monsters = new List<Entity>();
                if (string.IsNullOrEmpty(name))
                {
                    if (ThreatLevel >= 10 && Dice.Roll("1d10000") <= UNIQUE_RATE && WorldController.Depth > 1 && !Traits.Contains("guardian"))
                    {
                        monsters = MonsterFactory.NewUnique(ThreatLevel, EntityLevel + 1, tile.Position, this);
                    }
                    else
                    {
                        monsters = MonsterFactory.NewMonsters(ThreatLevel, EntityLevel, tile.Position, this);
                    }
                }
                else
                {
                    monsters.AddRange(MonsterFactory.NewMonsters(name, EntityLevel, tile.Position, this)!);
                }
                foreach (var monster in monsters)
                {
                    _mapObjects.Add(monster);
                }
                return monsters;
            }

            return new List<Entity>();
        }

        public Entity? SummonMonster(Point pos, string name = "")
        {
            var tile = GetTile(pos);
            if (tile != null && tile.IsEmpty())
            {
                if (string.IsNullOrEmpty(name))
                {
                    // Generate a strong monster
                    var monsters = MonsterFactory.NewMonsters(ThreatLevel + 2, EntityLevel + 2, tile.Position, this);
                    if (monsters.Count > 0)
                    {
                        _mapObjects.Add(monsters[0]);
                        return monsters[0];
                    }
                }
                else
                {
                    // Generate requested monster
                    var monsters = MonsterFactory.NewMonsters(name, EntityLevel, tile.Position, this);
                    var monster = monsters.FirstOrDefault();
                    if (monster != null)
                        _mapObjects.Add(monster);
                    return monster;
                }
            }
            return null;
        }

        public Entity? SummonMonsterByFamily(Point pos, string family = "")
        {
            var tile = GetTile(pos);
            if (tile != null && tile.IsEmpty())
            {
                if (string.IsNullOrEmpty(family))
                {
                    return null;
                }
                else
                {
                    // Generate requested monster
                    var monsters = MonsterFactory.NewMonstersByFamily(family, EntityLevel, tile.Position, this);
                    var monster = monsters.FirstOrDefault();
                    if (monster != null)
                        _mapObjects.Add(monster);
                    return monster;
                }
            }
            return null;
        }

        public Entity? SummonMonsterByTrait(Point pos, string trait = "")
        {
            var tile = GetTile(pos);
            if (tile != null && tile.IsEmpty())
            {
                if (string.IsNullOrEmpty(trait))
                {
                    return null;
                }
                else
                {
                    // Generate requested monster
                    var monsters = MonsterFactory.NewMonstersByTrait(trait, EntityLevel, tile.Position, this);
                    var monster = monsters.FirstOrDefault();
                    if (monster != null)
                        _mapObjects.Add(monster);
                    return monster;
                }
            }
            return null;
        }

        public IGridView<bool> GetWalkabilityView(bool phasing, bool isPlayer)
        {
            var gridView = new LambdaTranslationGridView<Tile, bool>(_mapTerrain, t => (t.IsWalkable(isPlayer) && (t.Door() == null || !(t.Door()!.IsClosed && t.Door()!.IsLocked))) || phasing);
            return gridView;
        }

        public IGridView<bool> GetKnownWalkabilityView()
        {
            var gridView = new LambdaTranslationGridView<Tile, bool>(_mapTerrain, t => t.IsWalkable(true)
                && (t.Door() == null || !(t.Door()!.IsClosed && t.Door()!.IsLocked))
                && t.RememberedAppearance != null);
            return gridView;
        }

        public IGridView<bool> GetVisibilityView(bool phasing = false)
        {
            var gridView = new LambdaTranslationGridView<Tile, bool>(_mapTerrain, t => (t.Transparent || phasing)
                && !(t.Substance == Substance.Ink && t.SubstanceAmount > 0.5)
                && (t.Door() == null || t.Door()!.IsClosed == false));
            return gridView;
        }

        public List<GameObject> GetAllObjects()
        {
            return _mapObjects;
        }

        public List<Door> GetAllDoors()
        {
            return _mapTerrain.Positions().Where(p => _mapTerrain[p].Door() != null).Select(p => _mapTerrain[p].Door()!).ToList();
        }

        public void RemoveMapObject(GameObject mapObject)
        {
            if (_mapObjects.Contains(mapObject))
            {
                _mapObjects.Remove(mapObject);
                DrawTile(mapObject.Position);
            }
        }

        public void DrawTile(Point position, LightLevel light = LightLevel.Bright)
        {
            var tile = GetTile(position);

            if (tile != null)
            {
                if (tile.Occupant() != null)
                {
                    if (tile.Occupant()!.DrawGameObject(this, light)) return;
                }

                if (tile.Items() != null && tile.Items().Count > 0)
                {
                    tile.Items().First().DrawGameObject(this, light);
                }
                else if (tile.Trap() != null && tile.Trap()!.IsVisible)
                {
                    tile.Trap()!.DrawGameObject(this, light);
                }
                else if (tile.Door() != null && !tile.Door()!.IsHidden)
                {
                    tile.Door()!.DrawGameObject(this, light);
                }
                else if (tile.Vent() != null)
                {
                    tile.Vent()!.DrawGameObject(this, light);
                }
                else
                {
                    var glyph = tile.Appearance.Glyph;
                    var color = tile.Appearance.Foreground;
                    float lightLevel;
                    switch (light)
                    {
                        case LightLevel.None:
                            if (tile.RememberedAppearance != null)
                            {
                                lightLevel = tile.Walkable ? 0.55f : 0.75f;
                            }
                            else
                            {
                                lightLevel = 0.0f;
                            }
                            break;
                        case LightLevel.Dim:
                            lightLevel = tile.Walkable ? 0.65f : 0.85f;
                            break;
                        default:
                            lightLevel = 1.0f;
                            break;
                    }

                    var background = tile.GetBackground();
                    var drawnGlyph = new ColoredGlyph(color * lightLevel, background * lightLevel, glyph);
                    _mapConsole.SetCellAppearance(position.X, position.Y, drawnGlyph);
                }
            }
        }

        public void AdvanceClock()
        {
            if (WorldController.Player.IsDead())
            {
                return;
            }

            HashSet<Entity> Entities = _mapObjects.Where(o => o.GameObjectType() == typeof(Entity)).Select(o => (Entity)o).ToHashSet();

            foreach (var entity in Entities)
            {
                entity.SetAttr("speed", entity.Speed());
            }

            while (WorldController.Player.Work > 0)
            {
                // All entities with Work <= 0 can act
                List<Entity> actors = Entities.Where(e => e.Work <= 0).OrderBy(e => e.Work).ToList();
                foreach (var actor in actors)
                {
                    if (!actor.IsPlayer() && !actor.IsDead())
                    {
                        actor.Act();
                    }
                }

                // Reduce all clocks
                foreach (var entity in Entities)
                {
                    entity.Work -= entity.GetAttr("speed");
                }

                //Perform per-tick actions
                MapTick();
            }
        }

        public List<Entity> GetEntities()
        {
            return _mapObjects.Where(o => o.GameObjectType() == typeof(Entity)).Select(o => (Entity)o).ToList();
        }

        public List<Trap> GetTraps()
        {
            return _mapObjects.Where(o => o.GameObjectType() == typeof(Trap)).Select(o => (Trap)o).ToList();
        }

        public int GetPopulation()
        {
            return _mapObjects.Where(o => o.GameObjectType() == typeof(Entity)).Count();
        }

        public void MoveCursor(Direction direction)
        {
            MapConsole.Cursor.Position += direction;
        }

        public void ApplyCurrents()
        {
            var direction = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(Directions)!;
            var distance = Dice.Roll("1d2+1");
            if (WorldController.Depth == 0) distance--;

            var entities = GetEntities();
            foreach(var entity in entities)
            {
                var destination = entity.Position;
                for (int i = 0; i < distance; i++)
                {
                    var nextPoint = destination + direction;
                    var tile = GetTile(nextPoint);
                    if (tile == null || !tile.IsEmpty())
                    {
                        break;
                    }
                    destination = nextPoint;
                }

                QueueLineEffect(entity.Position, destination, Color.Blue);
                entity.Position = destination;
            }
            ApplyEffects();
        }



        public string DescribeTileFooter(Point pos, string context)
        {
            var tile = GetTile(pos);
            if (tile != null && tile.Occupant() != null && !tile.Occupant()!.IsPlayer())
            {

                return "[m] More info [z] Cancel";
            }
            else
            {
                return "[z] Cancel";
            }
        }

        public string DescribeTile(Point pos, string context)
        {
            var tile = GetTile(pos);
            if (tile == null) return string.Empty;

            var lines = new List<string>();

            var light = WorldController.Player.LightLevel(pos);
            if (light == LightLevel.None)
            {
                if (context == "throw")
                {
                    lines.Add("Out of range.");
                }
                else
                {
                    lines.Add("Darkness.");
                }
            }
            else if (light == LightLevel.Dim)
            {
                if (context == "throw" && !Utils.IsWithinDistance(WorldController.Player.Position, pos, WorldController.Player.GetRange()))
                {
                    lines.Add("Out of range.");
                }
                else
                {
                    // General description
                    if (tile.Occupant() != null)
                    {
                        var entity = tile.Occupant()!;
                        if (entity.IsPlayer())
                        {
                            lines.Add("You.");
                        }
                        else
                        {
                            lines.Add("A creature.");
                        }
                    }

                    if (tile.Door() != null)
                    {
                        if (tile.Door()!.IsClosed)
                        {
                            lines.Add("A closed door.");
                        }
                        else
                        {
                            lines.Add("An open door.");
                        }
                    }

                    if (tile.Items().Count > 0)
                    {
                        if (tile.Items().Count == 1)
                        {
                            lines.Add("An item.");
                        }
                        else
                        {
                            lines.Add("Several items.");
                        }
                    }

                    if (tile.Trap() != null)
                    {
                        lines.Add("A trap.");
                    }

                    switch (tile.Type)
                    {
                        case TerrainType.Floor:
                            lines.Add("Floor.");
                            break;
                        case TerrainType.Wall:
                            lines.Add("Wall.");
                            break;
                        case TerrainType.Kelp:
                            lines.Add("Kelp.");
                            break;
                        case TerrainType.Seaweed:
                            lines.Add("Seaweed.");
                            break;
                        case TerrainType.Coral:
                            lines.Add("Coral.");
                            break;
                        case TerrainType.Pedestal:
                            lines.Add("A pedestal.");
                            break;
                        case TerrainType.Gate:
                            lines.Add("An ancient gate.");
                            break;
                        case TerrainType.StairsDown:
                            lines.Add("Stairs down.");
                            break;
                        case TerrainType.StairsUp:
                            lines.Add("Stairs up.");
                            break;
                        case TerrainType.PortalDown:
                        case TerrainType.PortalUp:
                            lines.Add("A gateway.");
                            break;
                        case TerrainType.Runic:
                            lines.Add("A runic circle.");
                            break;
                    }
                }
            }
            else if (light == LightLevel.Bright)
            {
                // Detailed description
                if (context == "throw")
                {
                    if (!Utils.IsWithinDistance(WorldController.Player.Position, pos, WorldController.Player.GetRange()))
                    {
                        lines.Add("Out of range.");
                    }
                    else
                    {
                        if (tile.Occupant() != null)
                        {
                            var entity = tile.Occupant()!;
                            if (entity.IsPlayer())
                            {
                                lines.Add("You.");
                            }
                            else
                            {
                                bool describeEntity = true;
                                if (!Utils.IsWithinDistance(WorldController.Player.Position, pos, 2.5f))
                                {
                                    if (entity.HasTrait("stealthy"))
                                    {
                                        // Stealthy creatures can only be seen at a close distance
                                        lines.Add("Floor.");
                                        describeEntity = false;
                                    }
                                    else if (entity.HasTrait("disguise") && entity.Disguise != null)
                                    {
                                        lines.Add("Unknown.");
                                        describeEntity = false;
                                    }
                                }
                                if(describeEntity)
                                {
                                    lines.Add($"{Utils.Capitalize(entity.GetName(NameStyle.A))}.");
                                    if (entity.State == EntityState.Hunt)
                                    {
                                        lines.Add("Hostile.");
                                    }
                                    else if (entity.HasTrait("passive"))
                                    {
                                        lines.Add("Passive.");
                                    }
                                }
                            }

                            var hpRate = Math.Min(100, Math.Floor(entity.GetAttr("health") * 100 / entity.GetAttr("maxHealth")));
                            if (hpRate == 100)
                            {
                                lines.Add("Unharmed.");
                            }
                            else if (hpRate >= 75)
                            {
                                lines.Add("Slightly injured.");
                            }
                            else if (hpRate >= 50)
                            {
                                lines.Add("Moderately injured.");
                            }
                            else if (hpRate >= 25)
                            {
                                lines.Add("Severely injured.");
                            }
                            else
                            {
                                lines.Add("Critically injured.");
                            }
                        }
                        else
                        {
                            lines.Add("No target.");
                        }
                    }
                }
                else
                {
                    if (tile.Occupant() != null)
                    {
                        var entity = tile.Occupant()!;
                        if (entity.IsPlayer())
                        {
                            lines.Add("You.");
                        }
                        else
                        {
                            lines.Add($"{Utils.Capitalize(entity.GetName(NameStyle.A))}.");
                            if (entity.State == EntityState.Hunt)
                            {
                                lines.Add("Hostile.");
                            }
                            else if (entity.HasTrait("passive"))
                            {
                                lines.Add("Passive.");
                            }
                        }

                        var hpRate = Math.Min(100, Math.Floor(entity.GetAttr("health") * 100 / entity.GetAttr("maxHealth")));
                        if (hpRate == 100)
                        {
                            lines.Add("Unharmed.");
                        }
                        else if (hpRate >= 75)
                        {
                            lines.Add("Slightly injured.");
                        }
                        else if (hpRate >= 50)
                        {
                            lines.Add("Moderately injured.");
                        }
                        else if (hpRate >= 25)
                        {
                            lines.Add("Severely injured.");
                        }
                        else
                        {
                            lines.Add("Critically injured.");
                        }
                    }

                    if (tile.Door() != null)
                    {
                        var keyType = Utils.KeyTypeToString(tile.Door()!.LockType);
                        var article = "a";
                        if (keyType[0] == 'a' || keyType[0] == 'e' || keyType[0] == 'i' || keyType[0] == 'o' || keyType[0] == 'u')
                        {
                            article = "an";
                        }

                        if (tile.Door()!.IsLocked)
                        {
                            lines.Add($"A locked door with {article} {keyType} lock.");
                        }
                        else if (tile.Door()!.IsClosed)
                        {
                            lines.Add($"A closed door with {article} {keyType} lock.");
                        }
                        else
                        {
                            lines.Add($"An open door with {article} {keyType} lock.");
                        }
                    }

                    if (tile.Items().Count > 0)
                    {
                        if (tile.Items().Count < 3)
                        {
                            foreach (var item in tile.Items())
                            {
                                lines.Add($"{item.DetailedName(NameStyle.A)}.");
                            }
                        }
                        else
                        {
                            lines.Add("Several items.");
                        }
                    }

                    if (tile.Trap() != null && tile.Trap()!.IsVisible)
                    {
                        var trapName = tile.Trap()!.Name;

                        var article = "a";
                        if (trapName[0] == 'a' || trapName[0] == 'e' || trapName[0] == 'i' || trapName[0] == 'o' || trapName[0] == 'u')
                        {
                            article = "an";
                        }

                        lines.Add($"{Utils.Capitalize(article)} {trapName}.");
                    }

                    switch (tile.Type)
                    {
                        case TerrainType.Floor:
                            lines.Add("Floor.");
                            break;
                        case TerrainType.Wall:
                            lines.Add("Wall.");
                            break;
                        case TerrainType.Kelp:
                            lines.Add("Kelp.");
                            break;
                        case TerrainType.Seaweed:
                            lines.Add("Seaweed.");
                            break;
                        case TerrainType.Coral:
                            lines.Add("Coral.");
                            break;
                        case TerrainType.Pedestal:
                            lines.Add("A pedestal.");
                            break;
                        case TerrainType.Gate:
                            lines.Add("An ancient gate.");
                            break;
                        case TerrainType.Runic:
                            lines.Add("A runic circle.");
                            break;
                        case TerrainType.StairsUp:
                            lines.Add("Stairs up.");
                            break;
                        case TerrainType.StairsDown:
                            lines.Add("Stairs down.");
                            break;
                        case TerrainType.PortalDown:
                        case TerrainType.PortalUp:
                            lines.Add("A gateway.");
                            break;
                    }
                }
            }

            return string.Join(" ", lines.ToArray());
        }

        public Point NearestTarget()
        {
            var entities = WorldController.Player.VisibleTargets().Where(e => WorldController.Player.CanSee(e));
            var closestEntity = entities.MinBy(e => Utils.GetActualDistance(WorldController.Player.Position, e.Position));

            if (closestEntity != null)
            {
                return closestEntity.Position;
            }
            else
            {
                return WorldController.Player.Position;
            }
        }

        public Item? NearestRetrieve()
        {
            HashSet<Item> items = _mapObjects.Where(o => o.GameObjectType() == typeof(Item)).Select(o => (Item)o).ToHashSet();
            var closestSpear = items.Where(i => i.Thrown).MinBy(e => Utils.GetActualDistance(WorldController.Player.Position, e.Position));

            if (closestSpear != null)
            {
                return closestSpear;
            }
            else
            {
                return null;
            }
        }

        public void MapTick()
        {
            WorldController.Ticks += ID == "ocean" ? 20 : 1;

            // Monster generation
            if (!Traits.Contains("nospawns"))
            {
                var spawnRoll = MapType == MapType.Cavern ? Dice.Roll("1d400") : Dice.Roll("1d800");
                if (spawnRoll == 1 && ThreatLevel > 0)
                {
                    var monsterName = string.Empty;
                    if (Traits.Contains("salmon") && Dice.Roll("1d20") < 13)
                        monsterName = "red salmon";
                    CreateMonster(monsterName, WorldController.Player.Position);
                }

                if (WorldController.IsMegActive && WorldController.Depth > 2)
                {
                    Countdown--;
                    if (Countdown == 0)
                    {
                        WorldController.Queue.SendMessage("\n{{red}}You feel the presence of death itself.{{end}}\n");
                        var tile = GetUnoccupiedTile(WorldController.Player.Position);
                        var meg = SummonMonster(tile!.Position, "Megalodon");
                        if (meg != null)
                        {
                            meg.SetAttr("level", Math.Max(WorldController.Player.GetAttr("level"), 24));
                            meg.TargetPlayer();
                        }
                    }
                }
            }

            HashSet<Item> items = _mapObjects.Where(o => o.GameObjectType() == typeof(Item)).Select(o => (Item)o).ToHashSet();

            // Process food degradation
            foreach (var item in items)
            {
                item.ProcessTime();
            }

            HashSet<ThermalVent> vents = _mapObjects.Where(o => o.GameObjectType() == typeof(ThermalVent)).Select(o => (ThermalVent)o).ToHashSet();
            foreach (var vent in vents)
            {
                vent.ProcessTime();
            }

            // Fade substances
            foreach (var tile in _mapTerrain.ToArray())
            {
                if (tile.SubstanceAmount > 0)
                {
                    var fade = tile.Substance == Substance.Steam ? (float)Dice.Roll("1d8+12") / 10000 : (float)Dice.Roll("1d4+10") / 10000;
                    tile.SubstanceAmount -= (float)Dice.Roll("1d4+10") / 10000;
                }
            }
        }

        public void QueueTileEffect(Point origin, Color color, bool ignoreLight = false)
        {
            EffectQueue.Add(new MapEffect()
            {
                EffectType = GameSettings.MapEffect.Tile,
                Color = color,
                IgnoreLight = ignoreLight,
                Points = new List<Point> { origin }
            });
        }

        public void QueueTileEntityEffect(Entity entity, Color color, bool ignoreLight = false)
        {
            EffectQueue.Add(new MapEffect()
            {
                EffectType = GameSettings.MapEffect.EntityTile,
                EntityID = entity.ID,
                Points = new List<Point> { entity.Position },
                Color = color,
                IgnoreLight = ignoreLight
            });
        }

        public void QueueLineEffect(Point origin, Point target, Color color)
        {
            EffectQueue.Add(new MapEffect()
            {
                EffectType = GameSettings.MapEffect.Line,
                Color = color,
                Points = new List<Point> { origin, target }
            });
        }

        public void QueuePulseEffect(Point origin, float radius, Color color)
        {
            EffectQueue.Add(new MapEffect()
            {
                EffectType = GameSettings.MapEffect.Pulse,
                Color = color,
                Points = new List<Point> { origin },
                Radius = radius
            });
        }

        public void QueueLinePulseEffect(Point origin, Point target, float radius, Color color, Color color2)
        {
            EffectQueue.Add(new MapEffect()
            {
                EffectType = GameSettings.MapEffect.LinePulse,
                Color = color,
                SecondaryColor = color2,
                Points = new List<Point> { origin, target },
                Radius = radius
            });
        }

        public void QueueMultiLineEffect(List<Point> points, Color color)
        {
            EffectQueue.Add(new MapEffect()
            {
                EffectType = GameSettings.MapEffect.MultiLine,
                Color = color,
                Points = points
            });
        }

        public void QueueMultiPulseEffect(List<Point> points, float radius, Color color)
        {
            EffectQueue.Add(new MapEffect()
            {
                EffectType = GameSettings.MapEffect.MultiPulse,
                Color = color,
                Radius = radius,
                Points = points
            });
        }

        public void ApplyEffects()
        {
            foreach (var effect in EffectQueue)
            {
                switch (effect.EffectType)
                {
                    case GameSettings.MapEffect.Tile:
                        var point = effect.Points.First();
                        TileEffect(point, effect.Color, effect.IgnoreLight);
                        break;
                    case GameSettings.MapEffect.EntityTile:
                        var entity = GetEntities().FirstOrDefault(e => e.ID == effect.EntityID);
                        if (entity != null)
                        {
                            TileEffect(entity.Position, effect.Color, effect.IgnoreLight);
                        }
                        else
                        {
                            TileEffect(effect.Points.First(), effect.Color, effect.IgnoreLight);
                        }
                        break;
                    case GameSettings.MapEffect.Line:
                        LineEffect(effect.Points[0], effect.Points[1], effect.Color);
                        break;
                    case GameSettings.MapEffect.Pulse:
                        PulseEffect(effect.Points[0], effect.Radius, effect.Color);
                        break;
                    case GameSettings.MapEffect.LinePulse:
                        LinePulseEffect(effect.Points[0], effect.Points[1], effect.Radius, effect.Color, effect.SecondaryColor);
                        break;
                    case GameSettings.MapEffect.MultiLine:
                        MultiLineEffect(effect.Points, effect.Color);
                        break;
                    case GameSettings.MapEffect.MultiPulse:
                        MultiPulseEffect(effect.Points, effect.Radius, effect.Color);
                        break;
                }
            }

            EffectQueue.Clear();
        }


        public void TileEffect(Point origin, Color color, bool ignoreLight = false)
        {
            var tile = GetTile(origin);
            var light = WorldController.Player.LightLevel(origin);
            if (ignoreLight) light = LightLevel.Bright;
            if (light == LightLevel.None) return;

            var background = tile.GetBackground();
            if (background == Color.Black)
            {
                var occupant = tile.Occupant();
                if (occupant != null)
                {
                    background = occupant.Appearance.Background;
                }
            }

            var fade = new Fade
            {
                DestinationBackground = new Gradient(color, background),
                FadeDuration = TimeSpan.FromMilliseconds(250),
                FadeBackground = true,
                UseCellBackground = false,
                RemoveOnFinished = true,
                RestoreCellOnRemoved = false
            };

            MapConsole.SetEffect(origin.X, origin.Y, fade);
        }

        public void LineEffect(Point origin, Point target, Color color)
        {
            var line = Lines.GetBresenhamLine(origin, target);
            int delayTime = -30;
            foreach (var point in line)
            {
                if (delayTime >= 0)
                {
                    var tile = _mapTerrain[point.X, point.Y];
                    var light = WorldController.Player.LightLevel(point);
                    if (light == LightLevel.None) continue;
                    DrawTile(point);

                    var effectSet = new EffectSet();
                    var delay = new Delay()
                    {
                        StartDelay = TimeSpan.FromMilliseconds(delayTime)
                    };

                    var background = tile.GetBackground();
                    if (background == Color.Black)
                    {
                        var occupant = tile.Occupant();
                        if (occupant != null)
                        {
                            background = occupant.Appearance.Background;
                        }
                    }

                    var fade = new Fade
                    {
                        DestinationBackground = new Gradient(color, background),
                        FadeDuration = TimeSpan.FromMilliseconds(250),
                        FadeBackground = true,
                        UseCellBackground = false
                    };
                    var tileEffect = new ResetTileEffect(this, point);
                    effectSet.Add(delay);
                    effectSet.Add(fade);
                    effectSet.Add(tileEffect);
                    effectSet.RemoveOnFinished = true;

                    MapConsole.SetEffect(point.X, point.Y, effectSet);
                }
                delayTime += 30;
            }
        }

        public void PulseEffect(Point origin, float radius, Color color)
        {
            var visibilityView = GetVisibilityView();
            var FOV = new RecursiveShadowcastingFOV(visibilityView);
            FOV.Calculate(origin, radius);
            WorldController.Player.PrepareFOV();
            for (float i = origin.X - radius - 1; i < origin.X + radius + 1; i++)
            {
                for (float j = origin.Y - radius - 1; j < origin.Y + radius + 1; j++)
                {
                    if (i < 0 || j < 0 || i >= MapConsole.Width || j >= MapConsole.Height) continue;

                    var visibility = (float)FOV.DoubleResultView[(int)i, (int)j];
                    if (visibility > 0)
                    {
                        var tile = _mapTerrain[(int)i, (int)j];
                        if (tile == null) continue;

                        var light = WorldController.Player.LightLevel(((int)i, (int)j), -1, -1, false);
                        if (light == LightLevel.None) continue;
                        DrawTile(tile.Position);

                        var effectSet = new EffectSet();
                        var delay = new Delay()
                        {
                            StartDelay = TimeSpan.FromMilliseconds((int)((1 - visibility) * 300))
                        };

                        var background = tile.GetBackground();
                        if(background == Color.Black)
                        {
                            var occupant = tile.Occupant();
                            if(occupant != null)
                            {
                                background = occupant.Appearance.Background;
                            }
                        }
                        var fade = new Fade
                        {
                            DestinationBackground = new Gradient(color, background),
                            FadeDuration = TimeSpan.FromMilliseconds(250),
                            FadeBackground = true,
                            UseCellBackground = false
                        };
                        var tileEffect = new ResetTileEffect(this, tile.Position);
                        effectSet.Add(delay);
                        effectSet.Add(fade);
                        effectSet.Add(tileEffect);
                        effectSet.RemoveOnFinished = true;

                        MapConsole.SetEffect(tile.Position.X, tile.Position.Y, effectSet);
                    }
                }
            }
        }


        public void LinePulseEffect(Point origin, Point target, float radius, Color color1, Color color2)
        {
            var line = Lines.GetBresenhamLine(origin, target);
            var usedPoints = new HashSet<Point>();
            int delayTime = -30;

            foreach (var point in line)
            {
                if (delayTime >= 0)
                {
                    var tile = _mapTerrain[point.X, point.Y];
                    var light = WorldController.Player.LightLevel(point);
                    if (light == LightLevel.None) continue;
                    DrawTile(point);

                    var effectSet = new EffectSet();
                    var delay = new Delay()
                    {
                        StartDelay = TimeSpan.FromMilliseconds(delayTime)
                    };

                    var background = tile.GetBackground();
                    if (background == Color.Black)
                    {
                        var occupant = tile.Occupant();
                        if (occupant != null)
                        {
                            background = occupant.Appearance.Background;
                        }
                    }

                    var fade = new Fade
                    {
                        DestinationBackground = new Gradient(color1, background),
                        FadeDuration = TimeSpan.FromMilliseconds(250),
                        FadeBackground = true,
                        UseCellBackground = false
                    };
                    var tileEffect = new ResetTileEffect(this, point);
                    effectSet.Add(delay);
                    effectSet.Add(fade);
                    effectSet.Add(tileEffect);
                    effectSet.RemoveOnFinished = true;

                    MapConsole.SetEffect(point.X, point.Y, effectSet);
                    usedPoints.Add(point);
                }
                delayTime += 30;
            }

            var visibilityView = GetVisibilityView();
            var FOV = new RecursiveShadowcastingFOV(visibilityView);
            FOV.Calculate(target, radius);

            for (float i = target.X - radius - 1; i < target.X + radius + 1; i++)
            {
                for (float j = target.Y - radius - 1; j < target.Y + radius + 1; j++)
                {
                    if (i < 0 || j < 0 || i >= MapConsole.Width || j >= MapConsole.Height) continue;

                    var visibility = (float)FOV.DoubleResultView[(int)i, (int)j];
                    if (visibility > 0 && !usedPoints.Contains(new Point((int)i, (int)j)))
                    {
                        var tile = _mapTerrain[(int)i, (int)j];
                        var light = WorldController.Player.LightLevel(((int)i, (int)j));
                        if (light == LightLevel.None) continue;
                        DrawTile(tile.Position);

                        var effectSet = new EffectSet();
                        var delay = new Delay()
                        {
                            StartDelay = TimeSpan.FromMilliseconds(delayTime + (int)((1 - visibility) * 300))
                        };

                        var background = tile.GetBackground();
                        if (background == Color.Black)
                        {
                            var occupant = tile.Occupant();
                            if (occupant != null)
                            {
                                background = occupant.Appearance.Background;
                            }
                        }

                        var fade = new Fade
                        {
                            DestinationBackground = new Gradient(color2, background),
                            FadeDuration = TimeSpan.FromMilliseconds(250),
                            FadeBackground = true,
                            UseCellBackground = false
                        };
                        effectSet.Add(delay);
                        effectSet.Add(fade);
                        effectSet.RemoveOnFinished = true;
                        effectSet.RestoreCellOnRemoved = true;

                        MapConsole.SetEffect(tile.Position.X, tile.Position.Y, effectSet);
                    }
                }
            }
        }

        public void MultiLineEffect(List<Point> points, Color color)
        {
            Point? lastPoint = null;
            int delayTime = 0;

            foreach (var targetPoint in points)
            {
                if (lastPoint == null)
                {
                    lastPoint = targetPoint;
                    continue;
                }

                var line = Lines.GetBresenhamLine(lastPoint.Value, targetPoint);
                foreach (var point in line)
                {
                    if (point == line.First()) continue;

                    var tile = _mapTerrain[point.X, point.Y];
                    var light = WorldController.Player.LightLevel(point);
                    if (light == LightLevel.None) continue;
                    DrawTile(point);

                    var effect = MapConsole.GetEffect(point.X, point.Y);
                    EffectSet effectSet = new EffectSet();

                    if (effect != null)
                    {
                        if (effect is EffectSet)
                        {
                            foreach (var subEffect in ((EffectSet)effect).Effects)
                            {
                                if (!subEffect.IsFinished)
                                {
                                    effectSet.Add(subEffect);
                                }
                            }
                        }
                        else
                        {
                            if (!effect.IsFinished)
                            {
                                effectSet.Add(effect);
                            }
                        }
                    }

                    var background = tile.GetBackground();
                    if (background == Color.Black)
                    {
                        var occupant = tile.Occupant();
                        if (occupant != null)
                        {
                            background = occupant.Appearance.Background;
                        }
                    }

                    var fade = new Fade
                    {
                        DestinationBackground = new Gradient(color, background),
                        FadeDuration = TimeSpan.FromMilliseconds(250),
                        FadeBackground = true,
                        UseCellBackground = false
                    };

                    if (effectSet.Effects.Count > 0)
                    {
                        var totalDelay = new TimeSpan(0);
                        foreach (var e in effectSet.Effects)
                        {
                            if (e.GetType() == typeof(Delay))
                            {
                                totalDelay += e.StartDelay;
                            }
                        }
                        var interval = TimeSpan.FromMilliseconds(delayTime) - totalDelay;
                        if (interval > TimeSpan.FromMilliseconds(250))
                        {
                            var delay = new Delay()
                            {
                                StartDelay = interval - TimeSpan.FromMilliseconds(250)
                            };
                            effectSet.Add(delay);
                            effectSet.Add(fade);
                        }
                        else
                        {
                            var oldFade = effectSet.LastOrDefault(e => e.GetType() == typeof(Fade));
                            if (oldFade != null)
                            {
                                effectSet.Effects.Remove(oldFade);

                                background = tile.GetBackground();
                                if (background == Color.Black)
                                {
                                    var occupant = tile.Occupant();
                                    if (occupant != null)
                                    {
                                        background = occupant.Appearance.Background;
                                    }
                                }

                                var bgColor = background;
                                var cutBrightness = (250 - interval.TotalMilliseconds) / 250;
                                var cutDarkness = (interval.TotalMilliseconds) / 250;
                                var cutR = (float)(color.R * cutBrightness + bgColor.R * cutDarkness) / 256f;
                                var cutG = (float)(color.G * cutBrightness + bgColor.G * cutDarkness) / 256f;
                                var cutB = (float)(color.B * cutBrightness + bgColor.B * cutDarkness) / 256f;
                                var cutColor = new Color(cutR, cutG, cutB);
                                var cutFade = new Fade
                                {
                                    DestinationBackground = new Gradient(color, cutColor),
                                    FadeDuration = interval,
                                    FadeBackground = true,
                                    UseCellBackground = false
                                };
                                effectSet.Add(cutFade);
                                effectSet.Add(fade);
                            }
                        }
                    }
                    else
                    {

                        var delay = new Delay()
                        {
                            StartDelay = TimeSpan.FromMilliseconds(delayTime)
                        };
                        effectSet.Add(delay);
                        effectSet.Add(fade);
                    }

                    var tileEffect = new ResetTileEffect(this, point);
                    effectSet.Add(tileEffect);
                    effectSet.RemoveOnFinished = true;
                    MapConsole.SetEffect(point.X, point.Y, effectSet);

                    delayTime += 20;
                }

                lastPoint = targetPoint;
            }
        }

        public void MultiPulseEffect(List<Point> points, float radius, Color color)
        {
            int delayTime = 0;
            var rendered = new List<Point>();

            foreach (var origin in points)
            {
                var visibilityView = GetVisibilityView();
                var FOV = new RecursiveShadowcastingFOV(visibilityView);
                FOV.Calculate(origin, radius);
                WorldController.Player.PrepareFOV();
                for (float i = origin.X - radius - 1; i < origin.X + radius + 1; i++)
                {
                    for (float j = origin.Y - radius - 1; j < origin.Y + radius + 1; j++)
                    {
                        Point pos = ((int)i, (int)j);
                        if (i < 0 || j < 0 || i >= MapConsole.Width || j >= MapConsole.Height) continue;

                        var visibility = (float)FOV.DoubleResultView[(int)i, (int)j];
                        if (visibility > 0 && !rendered.Contains(pos))
                        {
                            var tile = _mapTerrain[(int)i, (int)j];
                            var light = WorldController.Player.LightLevel(((int)i, (int)j), -1, -1, false);
                            if (light == LightLevel.None) continue;
                            DrawTile(tile.Position);

                            var effectSet = new EffectSet();
                            var delay = new Delay()
                            {
                                StartDelay = TimeSpan.FromMilliseconds((int)((1 - visibility) * 300 + delayTime))
                            };

                            var background = tile.GetBackground();
                            if (background == Color.Black)
                            {
                                var occupant = tile.Occupant();
                                if (occupant != null)
                                {
                                    background = occupant.Appearance.Background;
                                }
                            }

                            var fade = new Fade
                            {
                                DestinationBackground = new Gradient(color, background),
                                FadeDuration = TimeSpan.FromMilliseconds(250),
                                FadeBackground = true,
                                UseCellBackground = false
                            };
                            var tileEffect = new ResetTileEffect(this, tile.Position);
                            effectSet.Add(delay);
                            effectSet.Add(fade);
                            effectSet.Add(tileEffect);
                            effectSet.RemoveOnFinished = true;

                            MapConsole.SetEffect(pos.X, pos.Y, effectSet);
                            rendered.Add(pos);
                        }
                    }
                }

                delayTime += 50;
            }
        }

        public void UpdateSubstance(Point position, Substance substance, float substanceAmount)
        {
            _mapTerrain[position.X, position.Y].Substance = substance;
            _mapTerrain[position.X, position.Y].SubstanceAmount = substanceAmount;
        }
        public int GetFloor()
        {
            return ThreatLevel - 2;
        }
    }
}
