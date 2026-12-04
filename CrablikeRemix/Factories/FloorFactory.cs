using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using CrablikeRemix.GameObjects;
using GoRogue.DiceNotation;
using GoRogue.MapGeneration;
using Microsoft.Xna.Framework.Graphics;
using Newtonsoft.Json;
using SadRogue.Primitives.GridViews;
using ShaiRandom.Generators;
using static GameSettings;

namespace CrablikeRemix.Factories
{
    public class VaultTileTemplate
    {
        public int id { get; set; }
        public string terrain { get; set; } = string.Empty;
        public string[]? objects { get; set; }
    }
    public class VaultTemplate
    {
        public string id { get; set; } = string.Empty;
        public string[]? layout { get; set; }
        public VaultTileTemplate[]? mapKey { get; set; }
    }
    public class DungeonFeature
    {
        public GameSettings.DungeonFeature Type { get; set; }
        public Point Position { get; set; }
        public int Height { get; set; }
        public int Width { get; set; }
        public VaultTemplate? VaultTemplate { get; set; }

        public DungeonFeature(GameSettings.DungeonFeature type)
        {
            Type = type;
        }
    }
    public class PotentialTile
    {
        public TerrainType Terrain { get; set; }
        public SpawnType ForceMonster { get; set; } = SpawnType.None;
        public SpawnType ForceItem { get; set; } = SpawnType.None;
        public bool ForceDoor { get; set; }
        public bool IsVault { get; set; }

        public PotentialTile(TerrainType terrain)
        {
            Terrain = terrain;
        }
    }
    public static class FloorFactory
    {
        private static HashSet<VaultTemplate>? _vaultDatabase;

        private static string _debugVault = "";

        private static void LoadDatabase()
        {
            if (_vaultDatabase == null)
            {
                _vaultDatabase = new HashSet<VaultTemplate>();
                using (StreamReader r = new StreamReader("DataFiles/Vaults.json"))
                {
                    string json = r.ReadToEnd();
                    if (json != null)
                    {
                        _vaultDatabase = JsonConvert.DeserializeObject<List<VaultTemplate>>(json)!.ToHashSet();
                    }
                }
            }
        }
        private static void ApplyFeature(ArrayView2D<PotentialTile> tiles, DungeonFeature feature)
        {
            for (int i = 0; i < feature.Width; i++)
            {
                for (int j = 0; j < feature.Height; j++)
                {
                    tiles[feature.Position.X + i, feature.Position.Y + j].Terrain = TerrainType.Floor;
                }
            }
        }

        // Returns false if the room will collide with something
        private static bool CheckRoom(ArrayView2D<PotentialTile> generatedMap, Point start, int width, int height)
        {
            for (int i = start.X - 1; i < start.X + width + 1; i++)
            {
                for (int j = start.Y - 1; j < start.Y + height + 1; j++)
                {
                    if (!generatedMap.Bounds().Contains((i, j))
                        || generatedMap[i, j].Terrain == TerrainType.Floor)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        // Returns the length of a hallway that can be dug in this direction, or -1 if it's invalid
        private static int CheckHallway(ArrayView2D<PotentialTile> generatedMap, Point start, int length, Direction dir)
        {
            var tunnelPoint = start;
            for (int i = 0; i < length; i++)
            {
                // Check adjacent tiles
                Point side1;
                Point side2;
                if (dir == Direction.Left || dir == Direction.Right)
                {
                    side1 = (tunnelPoint.X, tunnelPoint.Y + 1);
                    side2 = (tunnelPoint.X, tunnelPoint.Y - 1);
                }
                else
                {
                    side1 = (tunnelPoint.X - 1, tunnelPoint.Y);
                    side2 = (tunnelPoint.X + 1, tunnelPoint.Y);
                }

                // If either side tile is floor, abandon hallway
                if ((generatedMap.Bounds().Contains(side1) && generatedMap[side1].Terrain == TerrainType.Floor) ||
                    (generatedMap.Bounds().Contains(side2) && generatedMap[side2].Terrain == TerrainType.Floor))
                {
                    return -1;
                }

                tunnelPoint += dir;
                if (generatedMap[tunnelPoint].Terrain == TerrainType.Floor)
                {
                    return i + 1;
                }
            }

            return length;
        }

        private static List<DungeonFeature>? NewDungeonFeature(ArrayView2D<PotentialTile> generatedMap, bool vaultPossible)
        {
            var featureList = new List<DungeonFeature>();

            int vaultChance = string.IsNullOrEmpty(_debugVault) ? 5 : 100;
            // Step 1: Choose feature type
            var featureRoll = Dice.Roll("1d100");
            var featureType = GameSettings.DungeonFeature.Hall;
            if (featureRoll < 75)
                featureType = GameSettings.DungeonFeature.Room;
            if (featureRoll < vaultChance && vaultPossible)
                featureType = GameSettings.DungeonFeature.Vault;

            // Step 2: Find an anchor point
            var anchorPoints = generatedMap.Positions().Where(p =>
                generatedMap[p].Terrain == TerrainType.Wall && NeighboringWalls(generatedMap, p) == 3).ToList();

            if (anchorPoints.Any())
            {
                var anchorPoint = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(anchorPoints);

                // Step 3: Determine which way we're facing
                Direction dir;
                if (anchorPoint.X > 0 && generatedMap[anchorPoint.X - 1, anchorPoint.Y].Terrain == TerrainType.Floor)
                {
                    dir = Direction.Right;
                }
                else if (anchorPoint.X < GAME_WIDTH - 1 && generatedMap[anchorPoint.X + 1, anchorPoint.Y].Terrain == TerrainType.Floor)
                {
                    dir = Direction.Left;
                }
                else if (anchorPoint.Y > 0 && generatedMap[anchorPoint.X, anchorPoint.Y - 1].Terrain == TerrainType.Floor)
                {
                    dir = Direction.Down;
                }
                else if (anchorPoint.Y < GAME_HEIGHT - 1 && generatedMap[anchorPoint.X, anchorPoint.Y + 1].Terrain == TerrainType.Floor)
                {
                    dir = Direction.Up;
                }
                else
                {
                    throw new Exception("Invalid anchor point");
                }

                var feature = new DungeonFeature(featureType);

                // Step 4: Create the feature
                switch (featureType)
                {
                    case GameSettings.DungeonFeature.Hall:
                        int maxLength = 0;
                        if (dir == Direction.Left)
                        {
                            maxLength = anchorPoint.X - 2;
                        }
                        else if (dir == Direction.Right)
                        {
                            maxLength = GAME_WIDTH - anchorPoint.X - 2;
                        }
                        else if (dir == Direction.Up)
                        {
                            maxLength = anchorPoint.Y - 2;
                        }
                        else if (dir == Direction.Down)
                        {
                            maxLength = GAME_HEIGHT - anchorPoint.Y - 2;
                        }

                        if (maxLength < 3)
                        {
                            return null;
                        }

                        int length = Dice.Roll($"1d{maxLength - 2} + 2");

                        length = CheckHallway(generatedMap, anchorPoint, length, dir);
                        if (length < 1)
                        {
                            return null;
                        }

                        // Create the hallway
                        if (dir == Direction.Left)
                        {
                            feature.Position = (anchorPoint.X - length + 1, anchorPoint.Y);
                            feature.Width = length;
                            feature.Height = 1;
                        }
                        else if (dir == Direction.Right)
                        {
                            feature.Position = (anchorPoint.X, anchorPoint.Y);
                            feature.Width = length;
                            feature.Height = 1;
                        }
                        else if (dir == Direction.Up)
                        {
                            feature.Position = (anchorPoint.X, anchorPoint.Y - length + 1);
                            feature.Width = 1;
                            feature.Height = length;
                        }
                        else
                        {
                            feature.Position = (anchorPoint.X, anchorPoint.Y);
                            feature.Width = 1;
                            feature.Height = length;
                        }
                        break;

                    case GameSettings.DungeonFeature.Room:
                        // Random room height/width
                        feature.Width = Dice.Roll("1d7+3");
                        feature.Height = Dice.Roll("1d5+2");

                        // Determine offset from anchorPoint
                        int offset;
                        if (dir == Direction.Down || dir == Direction.Up)
                        {
                            int leftMost = Math.Max(0, anchorPoint.X - feature.Width + 1);
                            int rightMost = anchorPoint.X;
                            offset = GoRogue.Random.GlobalRandom.DefaultRNG.NextInt(leftMost, rightMost + 1);
                        }
                        else
                        {
                            int upMost = Math.Max(0, anchorPoint.Y - feature.Height + 1);
                            int downMost = anchorPoint.Y;
                            offset = GoRogue.Random.GlobalRandom.DefaultRNG.NextInt(upMost, downMost + 1);
                        }

                        // Determine distance from anchor
                        int hallLength = -1;
                        int maxHallLength = 0;
                        if (dir == Direction.Left)
                        {
                            maxHallLength = anchorPoint.X - feature.Width + 1;
                        }
                        else if (dir == Direction.Right)
                        {
                            maxHallLength = GAME_WIDTH - anchorPoint.X - feature.Width + 1;
                        }
                        else if (dir == Direction.Up)
                        {
                            maxHallLength = anchorPoint.Y - feature.Height + 1;
                        }
                        else if (dir == Direction.Down)
                        {
                            maxHallLength = GAME_HEIGHT - anchorPoint.Y - feature.Height + 1;
                        }

                        if (maxHallLength < 3)
                        {
                            return null;
                        }

                        hallLength = Dice.Roll($"1d{maxHallLength - 2} + 2");
                        var check = CheckHallway(generatedMap, anchorPoint, hallLength, dir);
                        if (check < hallLength)
                        {
                            return null;
                        }

                        // Create the subhall and set up the room after it
                        var subFeature = new DungeonFeature(GameSettings.DungeonFeature.Hall);
                        Point hallEnd = (0, 0);
                        if (dir == Direction.Left)
                        {
                            subFeature.Position = (anchorPoint.X - hallLength + 1, anchorPoint.Y);
                            subFeature.Width = hallLength;
                            subFeature.Height = 1;
                            feature.Position = (anchorPoint.X - feature.Width - hallLength + 1, offset);

                        }
                        else if (dir == Direction.Right)
                        {
                            subFeature.Position = (anchorPoint.X, anchorPoint.Y);
                            subFeature.Width = hallLength;
                            subFeature.Height = 1;
                            feature.Position = (anchorPoint.X + hallLength, offset);
                        }
                        else if (dir == Direction.Up)
                        {
                            subFeature.Position = (anchorPoint.X, anchorPoint.Y - hallLength + 1);
                            subFeature.Width = 1;
                            subFeature.Height = hallLength;
                            feature.Position = (offset, anchorPoint.Y - hallLength - feature.Height + 1);
                        }
                        else
                        {
                            subFeature.Position = (anchorPoint.X, anchorPoint.Y);
                            subFeature.Width = 1;
                            subFeature.Height = hallLength;
                            feature.Position = (offset, anchorPoint.Y + hallLength);
                        }

                        featureList.Add(subFeature);
                        if (!CheckRoom(generatedMap, feature.Position, feature.Width, feature.Height))
                        {
                            return null;
                        }

                        break;
                    case GameSettings.DungeonFeature.Vault:
                        // Get a vault
                        LoadDatabase();

                        var vault = string.IsNullOrEmpty(_debugVault)
                            ? GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(_vaultDatabase!.ToList())
                            : _vaultDatabase!.First(v => v.id == _debugVault)!;

                        feature.Width = vault.layout![0].Length;
                        feature.Height = vault.layout!.Length;

                        // Determine offset from anchorPoint based on vault entrance
                        var entrances = VaultEntrances(vault, dir);
                        var entrance = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(entrances);

                        if (dir == Direction.Down || dir == Direction.Up)
                        {
                            offset = anchorPoint.X - entrance.X;
                        }
                        else
                        {
                            offset = anchorPoint.Y - entrance.Y;
                        }

                        // Determine distance from anchor
                        hallLength = -1;
                        maxHallLength = 0;
                        if (dir == Direction.Left)
                        {
                            maxHallLength = anchorPoint.X - feature.Width + 1;
                        }
                        else if (dir == Direction.Right)
                        {
                            maxHallLength = GAME_WIDTH - anchorPoint.X - feature.Width + 1;
                        }
                        else if (dir == Direction.Up)
                        {
                            maxHallLength = anchorPoint.Y - feature.Height + 1;
                        }
                        else if (dir == Direction.Down)
                        {
                            maxHallLength = GAME_HEIGHT - anchorPoint.Y - feature.Height + 1;
                        }

                        if (maxHallLength < 3)
                        {
                            return null;
                        }

                        hallLength = Dice.Roll($"1d{maxHallLength - 2} + 2");
                        check = CheckHallway(generatedMap, anchorPoint, hallLength, dir);
                        if (check < hallLength)
                        {
                            return null;
                        }

                        subFeature = new DungeonFeature(GameSettings.DungeonFeature.Hall);
                        hallEnd = (0, 0);
                        if (dir == Direction.Left)
                        {
                            subFeature.Position = (anchorPoint.X - hallLength + 1, anchorPoint.Y);
                            subFeature.Width = hallLength;
                            subFeature.Height = 1;
                            feature.Position = (anchorPoint.X - feature.Width - hallLength + 1, offset);

                        }
                        else if (dir == Direction.Right)
                        {
                            subFeature.Position = (anchorPoint.X, anchorPoint.Y);
                            subFeature.Width = hallLength;
                            subFeature.Height = 1;
                            feature.Position = (anchorPoint.X + hallLength, offset);
                        }
                        else if (dir == Direction.Up)
                        {
                            subFeature.Position = (anchorPoint.X, anchorPoint.Y - hallLength + 1);
                            subFeature.Width = 1;
                            subFeature.Height = hallLength;
                            feature.Position = (offset, anchorPoint.Y - hallLength - feature.Height + 1);
                        }
                        else
                        {
                            subFeature.Position = (anchorPoint.X, anchorPoint.Y);
                            subFeature.Width = 1;
                            subFeature.Height = hallLength;
                            feature.Position = (offset, anchorPoint.Y + hallLength);
                        }

                        featureList.Add(subFeature);
                        if (!CheckRoom(generatedMap, feature.Position, feature.Width, feature.Height))
                        {
                            return null;
                        }

                        feature.VaultTemplate = vault;
                        break;
                }

                featureList.Add(feature);
            }

            return featureList;
        }

        private static List<Point> VaultEntrances(VaultTemplate vault, Direction dir)
        {
            var points = new List<Point>();

            if (dir == Direction.Up)
            {
                for (int i = 0; i < vault.layout![0].Length; i++)
                {
                    if (vault.layout[0][i] == '0')
                    {
                        points.Add((i, 0));
                    }
                }
            }
            else if (dir == Direction.Down)
            {
                var last = vault.layout!.Length - 1;
                for (int i = 0; i < vault.layout![last].Length; i++)
                {
                    if (vault.layout[last][i] == '0')
                    {
                        points.Add((i, last));
                    }
                }
            }
            else if (dir == Direction.Left)
            {
                for (int i = 0; i < vault.layout!.Length; i++)
                {
                    if (vault.layout[i][0] == '0')
                    {
                        points.Add((0, i));
                    }
                }
            }
            else if (dir == Direction.Right)
            {
                var last = vault.layout![0].Length - 1;
                for (int i = 0; i < vault.layout!.Length; i++)
                {
                    if (vault.layout[i][last] == '0')
                    {
                        points.Add((last, i));
                    }
                }
            }

            return points;
        }

        private static int NeighboringWalls(ArrayView2D<PotentialTile> tiles, Point position)
        {
            int neighboringWalls = 0;
            if (position.X > 0)
            {
                neighboringWalls += tiles[position.X - 1, position.Y].Terrain == TerrainType.Wall ? 1 : 0;
            }
            else
            {
                neighboringWalls++;
            }
            if (position.X < GAME_WIDTH - 1)
            {
                neighboringWalls += tiles[position.X + 1, position.Y].Terrain == TerrainType.Wall ? 1 : 0;
            }
            else
            {
                neighboringWalls++;
            }
            if (position.Y > 0)
            {
                neighboringWalls += tiles[position.X, position.Y - 1].Terrain == TerrainType.Wall ? 1 : 0;
            }
            else
            {
                neighboringWalls++;
            }
            if (position.Y < GAME_HEIGHT - 1)
            {
                neighboringWalls += tiles[position.X, position.Y + 1].Terrain == TerrainType.Wall ? 1 : 0;
            }
            else
            {
                neighboringWalls++;
            }

            return neighboringWalls;
        }

        private static bool DoorPosition(ArrayView2D<PotentialTile> tiles, Point position)
        {
            var eastDoor = false;
            var northDoor = false;
            var westDoor = false;
            var southDoor = false;

            if (position.X > 0)
            {
                westDoor = tiles[position.X - 1, position.Y].Terrain == TerrainType.Wall;
            }
            else
            {
                westDoor = true;
            }

            if (position.X < GAME_WIDTH - 1)
            {
                eastDoor = tiles[position.X + 1, position.Y].Terrain == TerrainType.Wall;
            }
            else
            {
                eastDoor = true;
            }

            if (position.Y > 0)
            {
                northDoor = tiles[position.X, position.Y - 1].Terrain == TerrainType.Wall;
            }
            else
            {
                northDoor = true;
            }

            if (position.Y < GAME_HEIGHT - 1)
            {
                southDoor = tiles[position.X, position.Y + 1].Terrain == TerrainType.Wall;
            }
            else
            {
                southDoor = true;
            }

            if (eastDoor && westDoor && !northDoor && !southDoor)
                return true;
            if (!eastDoor && !westDoor && northDoor && southDoor)
                return true;

            return false;
        }

        public static ArrayView2D<PotentialTile> Generate(MapTemplate template, int depth, MapType type = MapType.Normal)
        {
            if (template == null)
                throw new NullReferenceException();
            var generatedMap = new ArrayView2D<PotentialTile>(new PotentialTile[GAME_WIDTH, GAME_HEIGHT]);

            for (int i = 0; i < GAME_WIDTH; i++)
            {
                for (int j = 0; j < GAME_HEIGHT; j++)
                {
                    generatedMap[i, j] = new PotentialTile(TerrainType.Wall);
                }
            }

            if (type == MapType.Cavern)
            {
                var generator = new Generator(GAME_WIDTH, GAME_HEIGHT);
                List<GenerationStep> mapSteps;
                mapSteps = DefaultAlgorithms.CellularAutomataGenerationSteps().ToList();

                generator.ConfigAndGenerateSafe(gen =>
                {
                    gen.AddSteps(mapSteps);
                });

                var wallFloorValues = generator.Context.GetFirst<ISettableGridView<bool>>("WallFloor");
                foreach (var pos in wallFloorValues.Positions())
                {
                    PotentialTile newTile;
                    if (wallFloorValues[pos] == true)
                    {
                        // Floor
                        newTile = new PotentialTile(TerrainType.Floor);
                    }
                    else
                    {
                        // Wall
                        newTile = new PotentialTile(TerrainType.Wall);
                    }
                    generatedMap[pos.X, pos.Y] = newTile;
                }
            }
            else if (type == MapType.Maze)
            {
                var generator = new Generator(GAME_WIDTH, GAME_HEIGHT);
                List<GenerationStep> mapSteps;
                mapSteps = DefaultAlgorithms.DungeonMazeMapSteps().ToList();

                generator.ConfigAndGenerateSafe(gen =>
                {
                    gen.AddSteps(mapSteps);
                });

                var wallFloorValues = generator.Context.GetFirst<ISettableGridView<bool>>("WallFloor");
                foreach (var pos in wallFloorValues.Positions())
                {
                    PotentialTile newTile;
                    if (wallFloorValues[pos] == true)
                    {
                        // Floor
                        newTile = new PotentialTile(TerrainType.Floor);
                    }
                    else
                    {
                        // Wall
                        newTile = new PotentialTile(TerrainType.Wall);
                    }
                    generatedMap[pos.X, pos.Y] = newTile;
                }

            }
            else
            {
                // Custom floor generation logic
                var rooms = new List<DungeonFeature>();

                var vaultSpawned = false;

                // Step 1: Central room
                var centralRoom = new DungeonFeature(GameSettings.DungeonFeature.Room);
                var width = Dice.Roll("1d7+3");
                var height = Dice.Roll("1d5+2");
                var x = Dice.Roll("1d20") + GAME_WIDTH / 2 - 10 - width;
                var y = Dice.Roll("1d6") + GAME_HEIGHT / 2 - 4 - height;
                centralRoom.Position = (x, y);
                centralRoom.Width = width;
                centralRoom.Height = height;
                rooms.Add(centralRoom);
                ApplyFeature(generatedMap, centralRoom);

                // Step 2: Generate extra features
                int featureCount = Dice.Roll("1d8+16");
                if (template != null && template.traits != null && template.traits.Contains("maze"))
                {
                    featureCount *= 5;
                }

                for (int repeat = 0; repeat < 1000 && featureCount > 0; repeat++)
                {
                    var newFeatures = NewDungeonFeature(generatedMap, !vaultSpawned && (!string.IsNullOrEmpty(_debugVault) || depth >= 10));

                    if (newFeatures == null || newFeatures.Count == 0)
                        continue;

                    foreach (var newFeature in newFeatures)
                    {
                        featureCount--;
                        if (newFeature.Type == GameSettings.DungeonFeature.Room || newFeature.Type == GameSettings.DungeonFeature.Vault)
                        {
                            rooms.Add(newFeature);
                        }

                        // Dig out the feature
                        if (newFeature.Type == GameSettings.DungeonFeature.Vault)
                        {
                            vaultSpawned = true;
                            var vault = newFeature.VaultTemplate;
                            for (int i = newFeature.Position.X; i < newFeature.Position.X + newFeature.Width; i++)
                            {
                                for (int j = newFeature.Position.Y; j < newFeature.Position.Y + newFeature.Height; j++)
                                {
                                    int tileId = vault!.layout![j - newFeature.Position.Y][i - newFeature.Position.X] - '0';
                                    var mapKey = vault.mapKey![tileId];
                                    generatedMap[i, j].Terrain = Utils.StringToTerrain(mapKey.terrain);
                                    if (mapKey.objects != null)
                                    {
                                        if (mapKey.objects.Contains("item"))
                                        {
                                            generatedMap[i, j].ForceItem = SpawnType.Normal;
                                        }
                                        if (mapKey.objects.Contains("monster"))
                                        {
                                            generatedMap[i, j].ForceMonster = SpawnType.Normal;
                                        }
                                        if (mapKey.objects.Contains("greatItem"))
                                        {
                                            generatedMap[i, j].ForceItem = SpawnType.Great;
                                        }
                                        if (mapKey.objects.Contains("greatMonster"))
                                        {
                                            generatedMap[i, j].ForceMonster = SpawnType.Great;
                                        }
                                        if (mapKey.objects.Contains("door"))
                                        {
                                            generatedMap[i, j].ForceDoor = true;
                                        }
                                    }

                                    if (i != newFeature.Position.X && i != newFeature.Position.X + newFeature.Width - 1
                                        && j != newFeature.Position.Y && j != newFeature.Position.Y + newFeature.Height - 1)
                                        generatedMap[i, j].IsVault = true;
                                }
                            }

                        }
                        else
                        {

                            for (int i = newFeature.Position.X; i < newFeature.Position.X + newFeature.Width; i++)
                            {
                                for (int j = newFeature.Position.Y; j < newFeature.Position.Y + newFeature.Height; j++)
                                {
                                    generatedMap[i, j].Terrain = TerrainType.Floor;
                                }
                            }
                        }
                    }
                }

                // Step 3: Prune dead ends

                if (!(template != null && template.traits != null && template.traits.Contains("maze")))
                {
                    var pruneComplete = false;
                    while (!pruneComplete)
                    {
                        var deadEnds = generatedMap.Positions().Where(p =>
                            generatedMap[p].Terrain == TerrainType.Floor
                            && !generatedMap[p].IsVault
                            && NeighboringWalls(generatedMap, p) == 3);
                        if (deadEnds.Any())
                        {
                            foreach (var deadEnd in deadEnds)
                            {
                                generatedMap[deadEnd].Terrain = TerrainType.Wall;
                            }
                        }
                        else
                        {
                            pruneComplete = true;
                        }
                    }
                }

                // Step 4: Add doors
                foreach (var room in rooms)
                {
                    var roomArea = new Rectangle(room.Position.X - 1, room.Position.Y - 1, room.Width + 2, room.Height + 2);
                    var edges = roomArea.PerimeterPositions().Where(p => generatedMap[p].Terrain == TerrainType.Floor);
                    foreach (var edgePoint in edges)
                    {
                        if (DoorPosition(generatedMap, edgePoint))
                        {
                            generatedMap[edgePoint].ForceDoor = true;
                        }
                    }
                }
            }

            return generatedMap;
        }
    }
}
