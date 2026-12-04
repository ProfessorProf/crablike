using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CrablikeRemix.Displays;
using CrablikeRemix.Factories;
using CrablikeRemix.GameObjects;
using GoRogue.DiceNotation;
using Newtonsoft.Json;
using SadConsole.UI;
using ShaiRandom.Generators;
using static GameSettings;
using Map = CrablikeRemix.GameObjects.Map;

namespace CrablikeRemix
{
    public static class WorldController
    {

        private static Console _surface = new Console(GAME_WIDTH, GAME_HEIGHT);
        public static Console MapConsole => _surface;
        public static Player Player { get; set; } = new Player();
        public static HashSet<Quest> Quests { get; set; } = new HashSet<Quest>();
        public static MessageQueue Queue { get; set; } = new MessageQueue();
        public static List<Dungeon> Dungeons { get; set; } = new List<Dungeon>();
        public static Map? CurrentMap { get; set; }
        public static Dungeon? CurrentDungeon { get; set; }
        public static RootScreen? Root { get; set; }
        public static HashSet<string> GeneratedArtifacts { get; set; } = new HashSet<string>();
        public static HashSet<string> GeneratedUniques { get; set; } = new HashSet<string>();
        public static Dictionary<string, MonsterMemory> MonsterMemory { get; set; } = new Dictionary<string, MonsterMemory>();
        public static Profile? Profile { get; set; }
        public static Dictionary<string, string> DungeonIDs { get; set; } = new Dictionary<string, string>();
        public static int Ticks { get; set; }
        public static bool IsMegActive { get; set; }

        public static int Depth { get; set; } = 0;

        public static void SoftInitialize()
        {
            _surface.UseMouse = false;
            _surface.Position = (0, MESSAGEQUEUE_HEIGHT);
        }

        public static void Initialize(Profile? profile = null)
        {
            SoftInitialize();

            ClearDungeons();
            ItemFactory.InitializeDatabase();
            Quests = QuestFactory.GetQuests();

            MonsterMemory = LoadMonsterMemory();
            if(profile == null && Profile == null)
            {
                Profile = new Profile();
            }

            Ticks = 0;
            var dungeon = DungeonFactory.NewDungeon("overworld");
            DungeonIDs["overworld"] = dungeon.ID;
            dungeon.GenerateFloor("ocean");
            Dungeons.Add(dungeon);

            CurrentDungeon = dungeon;
            CurrentMap = dungeon.Floors[0];
            CurrentMap.PlacePlayer(CurrentMap.Start!.Value);
            CurrentMap.RenderMap();
        }

        public static void ClearDungeons()
        {
            Dungeons.Clear();
            DungeonIDs.Clear();
        }

        public static void GoDown()
		{
			var tile = CurrentMap!.GetTile(Player.Position)!;
            if (tile.Type != TerrainType.StairsDown && tile.Type != TerrainType.PortalDown)
            {
                if (CurrentDungeon!.DungeonID == "overworld")
                {
                    if (tile.Type != TerrainType.StairsUp)
                    {
                        Queue.SendMessage("There's nothing to explore here.");
                        return;
                    }
                }
                else
                {
                    Player.RunToStairs(false);
                    return;
                }
            }

            var stairs = tile.Staircase;
            if (stairs == null || stairs.TargetFloor == null)
            {
                if (tile.Type == TerrainType.PortalDown)
                {
                    var portalUpTile = CurrentMap.GetTileByTerrain(TerrainType.PortalUp);
                    if (portalUpTile != null)
                    {
                        Queue.SendMessage("You pass through the gate.");
                        Player.Move(portalUpTile.Position);
                    }
                    else
                    {
                        Queue.SendMessage("The portal is inert.");
                    }
                }
                else
                {
                    Queue.SendMessage("The staircase is collapsed.");
                }
                return;
            }

            if (Depth >= 5)
            {
                var tiles = CurrentMap.GetAdjacentTiles(Player.Position).Values;
                var enemies = tiles.Where(t => t.Occupant() != null && Player.IsHostile(t.Occupant()!));
                if (enemies.Any())
                {
                    Queue.SendMessage("Not while under attack!");
                    return;
                }
            }

            var fromDungeon = CurrentDungeon!.DungeonID;

            GoTo(stairs.TargetDungeon, stairs.TargetFloor);

            if (fromDungeon != "overworld")
            {
                Queue.SendMessage("You climb down.");
            }
        }

        public static void GoUp()
		{
			var tile = CurrentMap!.GetTile(Player.Position)!;
            if (tile.Type != TerrainType.StairsUp && tile.Type != TerrainType.PortalUp)
            {
                if (CurrentDungeon!.DungeonID == "overworld")
                {
                    if (tile.Type != TerrainType.StairsDown)
                    {
                        Queue.SendMessage("There's nothing to explore here.");
                        return;
                    }
                }
                else
                {
                    Player.RunToStairs(true);
                    return;
                }
            }

            var stairs = tile.Staircase;
            if (stairs == null || stairs.TargetFloor == null)
            {
                if (tile.Type == TerrainType.PortalUp)
                {
                    var portalDownTile = CurrentMap.GetTileByTerrain(TerrainType.PortalDown);
                    if (portalDownTile != null)
                    {
                        Player.Move(portalDownTile.Position);
                        Queue.SendMessage("You pass through the gate.");
                    }
                    else
                    {
                        Queue.SendMessage("The portal is inert.");
                    }
                }
                else
                {
                    Queue.SendMessage("The staircase is collapsed.");
                }
                return;
            }

            if (Depth >= 5)
            {
                var tiles = CurrentMap.GetAdjacentTiles(Player.Position).Values;
                var enemies = tiles.Where(t => t.Occupant() != null && Player.IsHostile(t.Occupant()!));
                if (enemies.Any())
                {
                    Queue.SendMessage("Not while under attack!");
                    return;
                }
            }

            if (CurrentDungeon!.DungeonID != "overworld")
            {
                Queue.SendMessage("You climb up.");
            }

            GoTo(stairs.TargetDungeon, stairs.TargetFloor);
        }

        public static void GoUpOrDown()
        {
            var tile = CurrentMap!.GetTile(Player.Position)!;
            if (tile.Type != TerrainType.StairsDown && tile.Type != TerrainType.PortalDown &&
                tile.Type != TerrainType.StairsUp && tile.Type != TerrainType.PortalUp)
            {
                if (CurrentDungeon!.DungeonID == "overworld")
                {
                    Queue.SendMessage("There's nothing to explore here.");
                    return;
                }
                else
                {
                    Queue.SendMessage("There isn't a staircase here.");
                    return;
                }
            }

            var stairs = tile.Staircase;
            if (stairs == null || stairs.TargetFloor == null)
            {
                if (tile.Type == TerrainType.PortalDown)
                {
                    var portalUpTile = CurrentMap.GetTileByTerrain(TerrainType.PortalUp);
                    if (portalUpTile != null)
                    {
                        Queue.SendMessage("You pass through the gate.");
                        Player.Move(portalUpTile.Position);
                    }
                    else
                    {
                        Queue.SendMessage("The portal is inert.");
                    }
                }
                if (tile.Type == TerrainType.PortalUp)
                {
                    var portalDownTile = CurrentMap.GetTileByTerrain(TerrainType.PortalDown);
                    if (portalDownTile != null)
                    {
                        Queue.SendMessage("You pass through the gate.");
                        Player.Move(portalDownTile.Position);
                    }
                    else
                    {
                        Queue.SendMessage("The portal is inert.");
                    }
                }
                else
                {
                    Queue.SendMessage("The staircase is collapsed.");
                }
                return;
            }

            var fromDungeon = CurrentDungeon!.DungeonID;

            GoTo(stairs.TargetDungeon, stairs.TargetFloor);

            if (fromDungeon != "overworld")
            {
                Queue.SendMessage("You climb down.");
            }
        }

        public static void GoOutside()
        {
            GoTo("overworld", "ocean");
            Queue.SendMessage("You return to the sea.");
        }

        public static bool GoToOcean()
        {
            var dungeonId = CurrentDungeon!.DungeonID;

            if (dungeonId == "abyss")
            {
                Queue.SendMessage("You can't remember what the ocean looked like.");
                return false;
            }

            var overworld = Dungeons.FirstOrDefault(d => d.DungeonID == "overworld");
            if (overworld == null)
            {
                // Load this dungeon from memory
                overworld = LoadDungeon("overworld");

                if (overworld == null)
                {
                    // First time entering this dungeon
                    overworld = DungeonFactory.NewDungeon("overworld");
                    Dungeons.Add(overworld);
                    DungeonIDs["overworld"] = overworld.ID;
                }
                overworld.GenerateFloor("ocean");
            }

            CurrentDungeon = overworld;

            var ocean = overworld.Floors.FirstOrDefault(f => f.ID == "ocean");
            if (ocean == null)
            {
                overworld.GenerateFloor("ocean");
                ocean = overworld.Floors.First(f => f.ID == "ocean");
            }

            // Disable lightpearl
            var pearl = Player.GetEquipment("pearl");
            if (pearl != null && pearl.Activated)
            {
                Player.TogglePearl(true);
            }

            var dungeonExit = ocean.GetStairsTo(dungeonId);

            if (dungeonExit == null)
            {
                if (dungeonId == "temple")
                {
                    dungeonExit = ocean.GetStairsTo("acarcinea");
                }
            }

            if (dungeonExit != null)
            {
                var oldMap = CurrentMap!;
                CurrentMap = ocean;
                CurrentMap.PlacePlayer(dungeonExit.Value);
                oldMap.RemoveMapObject(Player);
                if (!CurrentMap.Populated)
                {
                    CurrentMap.PopulateMap();
                }
                CurrentMap.RenderMap();

                var hidden = Player.Conditions.FirstOrDefault(c => c.Name == "Hidden");
                if (hidden != null)
                {
                    Player.Conditions.Remove(hidden);
                }

                return true;
            }

            return false;
        }

        public static void GoTo(string? dungeonId, string floorId)
		{
			var oldMap = CurrentMap!;
            var currentFloorId = CurrentMap!.ID;
            var currentDungeonId = CurrentDungeon!.DungeonID;

			if (CurrentMap.Traits.Contains("guardian") && CurrentMap.Guardian != null)
            {
                // Cross the barrier
                Player.CrossBarrier();
            }

            oldMap.LastActiveTick = Ticks;

            var inventory = Player.Inventory;
            IsMegActive = PearlQuestComplete() && Quests.First(q => q.ID == "meg").Progress == 0;

            if (IsMegActive)
            {
                var meg = CurrentMap.GetEntities().FirstOrDefault(e => e.Name == "Megalodon");
                if (meg != null)
                {
                    // Meg leaves
                    Queue.SendMessage("\nYou sense death itself moving on from this place.\n");
                    CurrentMap.RemoveMapObject(meg);
                }
            }

            if (dungeonId == "overworld")
            {
                // Disable lightpearl
                var pearl = Player.GetEquipment("pearl");
                if (pearl != null && pearl.Activated)
                {
                    Player.TogglePearl(true);
                }
            }

            if (dungeonId != null)
            {
                var dungeon = Dungeons.FirstOrDefault(d => d.DungeonID == dungeonId);
                if (dungeon == null)
                {
                    // Load this dungeon from memory
                    dungeon = LoadDungeon(dungeonId);

                    if (dungeon == null)
                    {
                        // First time entering this dungeon
                        dungeon = DungeonFactory.NewDungeon(dungeonId);
                        Dungeons.Add(dungeon);
                        DungeonIDs[dungeon.DungeonID] = dungeon.ID;
                        if (!string.IsNullOrEmpty(dungeon.Intro))
                        {
                            Queue.SendMessage(dungeon.Intro);
                        }
                    }

                }
                CurrentDungeon = dungeon;
            }

            var map = CurrentDungeon!.Floors.FirstOrDefault(f => f.ID == floorId);

            if (map == null)
            {
                // First time entering this floor
                CurrentDungeon.GenerateFloor(floorId);
                map = CurrentDungeon!.Floors.FirstOrDefault(f => f.ID == floorId);
            }

            CurrentMap = map;

            if (CurrentMap!.LastActiveTick > -1)
            {
                // Heal enemies based on time passed
                var turns = (Ticks - CurrentMap.LastActiveTick) / 5;
                foreach (var entity in CurrentMap.GetEntities())
                {
                    if (!entity.IsPlayer())
                    {
                        entity.PassTime(turns);
                    }
                }
            }

            var stairsBack = CurrentMap.GetStairsTo(currentDungeonId, currentFloorId);
            if (stairsBack != null)
            {
                CurrentMap.PlacePlayer(stairsBack.Value);
            }
            else if (CurrentMap.Start != null)
            {
                CurrentMap.PlacePlayer(CurrentMap.Start.Value);
            }
            else
            {
                // No stairs back, place at random
                var tile = CurrentMap.GetUnoccupiedTile();
                CurrentMap.PlacePlayer(tile!.Position);
            }

            oldMap.RemoveMapObject(Player);

            if (!CurrentMap.Populated)
            {
                var template = CurrentDungeon.FloorConfig.FirstOrDefault(f => f.id == floorId);
                CurrentMap.PopulateMap(template);
            }

            var hidden = Player.Conditions.FirstOrDefault(c => c.Name == "Hidden");
            if (hidden != null)
            {
                Player.Conditions.Remove(hidden);
            }

            if (GameConfig.GetConfig("assistPressure") != "Enabled")
            {
                var pressureDifferential = CurrentDungeon.Pressure - Player.GetPressureResistance();

                if (pressureDifferential >= 3)
                {
                    // Destroyed instantly
                    Queue.SendMessage("\n{{orange}}You are crushed instantly by overpowering water pressure!{{end}}");
                    Player.Die("crushed by water pressure");
                }
                else if (pressureDifferential == 2)
                {
                    Queue.SendMessage("\n{{orange}}You feel the whole ocean pressing down on you...{{end}}");
                }
                else if (pressureDifferential == 1)
                {
                    Queue.SendMessage("\n{{orange}}The water pressure here is painfully strong...{{end}}");
                }
            }

            if (CurrentMap.Traits.Contains("salty"))
            {
                if (Player.HasTrait("resistSalt") || Player.AffixRank("elementalResist", "salt") > 0)
                {
                    Queue.SendMessage("\nThe water here is very salty.");
                }
                else
                {
                    Queue.SendMessage("\n{{orange}}The salt in the water here is suffocating!{{end}}");
                }
            }

            if (CurrentMap.Traits.Contains("hot"))
            {
                if (Player.HasTrait("resistHeat") || Player.AffixRank("elementalResist", "heat") > 0)
                {
                    Queue.SendMessage("\nThe water here is very hot.");
                }
                else
                {
                    Queue.SendMessage("\n{{orange}}The water here is unbearably hot!");
                }
            }

            if (CurrentMap.Traits.Contains("cold"))
            {
                if (Player.HasTrait("resistCold") || Player.AffixRank("elementalResist", "cold") > 0)
                {
                    Queue.SendMessage("\nThe water here is very cold.");
                }
                else
                {
                    Queue.SendMessage("\n{{orange}}The water here is ice cold!");
                }
            }

            if (CurrentMap.Traits.Contains("dark") && CurrentDungeon.Light > -1)
            {
                Queue.SendMessage("\n{{orange}}It's unusually dark here.");
            }

            if (CurrentMap.Traits.Contains("currents"))
            {
                Queue.SendMessage("\nT{{orange}}he currents here are extremely strong!");
            }

            if (CurrentMap.Traits.Contains("treasure"))
            {
                Queue.SendMessage("\nYou feel excited.");
            }

            if (CurrentMap.Traits.Contains("traps"))
            {
                Queue.SendMessage("\nYou sense imminent danger.");
            }

            if (CurrentMap.Traits.Contains("salmon"))
            {
                Queue.SendMessage("\n{{orange}}It smells like salmon in here.{{end}}");
            }

            if (CurrentMap.Traits.Contains("guardian") && Depth > 1 && CurrentMap.Guardian != null)
            {
                Queue.SendMessage("\n{{orange}}An energy field seals off all exits to this floor!{{end}}");
            }
            if (IsMegActive)
            {
                // Set the meg countdown
                CurrentMap.Countdown = Dice.Roll("1d2000+2000");
            }

            if(!CurrentMap.Traits.Contains("noScore") && !Player.ScoreTracker.ScoredFloors.Any(f => f == floorId))
            {
                Player.ScoreTracker.ScoredFloors.Add(floorId);
            }

            if(CurrentMap.ID == "abyss10")
            {
                var stairsPos = CurrentMap.GetAllStairs(true).FirstOrDefault();
                var tile = CurrentMap.GetTile(stairsPos, true, true);
                if(tile != null)
                {
                    tile.Type = TerrainType.Floor;
                    tile.Staircase = null;
                    tile.Appearance = new ColoredGlyph(Color.White, Color.Black, '.');
                    CurrentMap.SetTile(tile);
					Queue.SendMessage("\nThe stairs collapse behind you!");
				}
            }

            if (CurrentDungeon.DungeonID == "barracudaden" || CurrentDungeon.DungeonID == "temple")
            {
                Player.SetAttr("visitedSideDungeons", 1);
            }

            if (CurrentDungeon.DungeonID == "crabtown" || CurrentDungeon.DungeonID == "remoratown")
            {
                Player.SetAttr("visitedTowns", 1);
            }

            CurrentMap.RenderMap();
        }

        public static void OpenWiki(string url)
        {
            if (!string.IsNullOrEmpty(url))
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
        }

        private static Map? FindMap(string mapId)
        {
            if (string.IsNullOrEmpty(mapId)) return null;
            return Dungeons.SelectMany(d => d.Floors).FirstOrDefault(m => m.ID == mapId);
        }

        public static void SaveGame()
        {
            var save = GameData.CreateSaveFile();
            save.Save();

            // Purge non-current dungeons to free up memory
            var dungeons = new List<Dungeon>(Dungeons);
            foreach (var dungeon in dungeons)
            {
                if (dungeon.DungeonID != CurrentDungeon!.DungeonID)
                {
                    Dungeons.Remove(dungeon);
                }
            }

            Profile!.Save();
        }

        public static Dungeon? LoadDungeon(DungeonData dungeonData)
        {
            var dungeon = DungeonFactory.NewDungeon(dungeonData.DungeonID);

            foreach (var mapTemplate in dungeon.FloorConfig)
            {
                var mapData = dungeonData.Floors.FirstOrDefault(d => d.ID == mapTemplate.id);
                if (mapData != null)
                {
                    var map = new Map(dungeon, mapTemplate, false);
                    for (int i = 0; i < GAME_HEIGHT; i++)
                    {
                        for (int j = 0; j < GAME_WIDTH; j++)
                        {
                            var tileChar = mapData.TerrainRows[i][j];
                            var terrain = mapData.Terrain.FirstOrDefault(t => t.Key == tileChar);
                            var tile = new Tile(Utils.StringToTerrain(terrain!.Type));
                            if (terrain.Color != null)
                            {
                                tile.Appearance.Foreground = new Color(terrain.Color.R, terrain.Color.G, terrain.Color.B);
                            }
                            if (terrain.Glyph != null)
                            {
                                tile.Appearance.Glyph = terrain.Glyph[0];
                            }
                            bool remembered = mapData.RememberedTerrainRows[i][j] == '1';
                            if (remembered)
                            {
                                tile.RememberedAppearance = tile.Appearance;
                            }
                            tile.BlockNPCs = terrain.BlockNPCs;
                            tile.Position = (j, i);

                            map.SetTile(tile);
                        }
                    }

                    foreach (var itemData in mapData.Items)
                    {
                        var item = new Item(itemData);
                        item.Map = map;
                        if (item.Position == (0, 0))
                        {
                            item.Position = Player.Position;
                        }
                        map.AddObject(item);
                    }

                    foreach (var entityData in mapData.Entities)
                    {
                        var entity = new Entity(entityData);
                        if (entity.ID == Player.ID) continue;
                        entity.Map = map;
                        map.AddObject(entity);
                        foreach (var itemData in entityData.Inventory)
                        {
                            var item = new Item(itemData);
                            entity.Inventory.Add(item);
                        }
                    }

					if (!string.IsNullOrEmpty(mapData.GuardianID))
					{
                        var guardian = map.GetEntities().FirstOrDefault(e => e.ID == mapData.GuardianID);
                        if(guardian != null)
                        {
                            map.Guardian = guardian;
                        }
					}

					foreach (var doorData in mapData.Doors)
                    {
                        var door = new Door(doorData);
                        door.Map = map;
                        map.AddObject(door);
                        var doorTile = map.GetTile(door.Position, true, true);
                        doorTile!.Transparent = !door.IsClosed;
                        map.SetTile(doorTile);
                    }

                    foreach (var trapData in mapData.Traps)
                    {
                        var trap = new Trap(trapData);
                        trap.Map = map;
                        map.AddObject(trap);
                    }

                    foreach (var stairData in mapData.Staircases)
                    {
                        var staircase = new Staircase(stairData);
                        map.AddStaircase(staircase.Position, staircase);
                    }

                    map.Populated = true;
                    dungeon.Floors.Add(map);
                }
            }

            dungeon.ID = dungeonData.ID;

            Dungeons.Add(dungeon);

            return dungeon;
        }

        public static Dungeon? LoadDungeon(string dungeonId)
        {
            if (!DungeonIDs.ContainsKey(dungeonId))
            {
                return null;
            }

            var id = DungeonIDs[dungeonId];

            var dungeonData = GameData.LoadDungeon(id);

            if (dungeonData != null)
            {
                return LoadDungeon(dungeonData);
            }
            else
            {
                return null;
            }
        }

        public static void LoadGame(GameData gameData)
        {
            // Load and equip player
            Player = new Player(gameData.Player!);
            foreach (var item in gameData.Player!.Inventory)
            {
                Player.Inventory.Add(new Item(item));
            }
            foreach (var equipmentData in gameData.Player.Equipment)
            {
                Player.Equipment[equipmentData.Slot] = new Item(equipmentData.Item!);
            }
            foreach (var traitDdata in gameData.Player.Traits)
            {
                Player.AddTrait(traitDdata);
            }
            foreach (var item in gameData.Player.IdentifiedItems)
            {
                Player.IdentifiedItems.Add(item);
            }
            if (gameData.Player.MapID != null)
            {
                Player.Map = FindMap(gameData.Player.MapID);
            }
            if (!string.IsNullOrEmpty(gameData.Player.Rune))
            {
                Player.Rune = RuneFactory.NewRune(gameData.Player.Rune);
            }

            var pearl = Player.GetEquipment("pearl");
            if (pearl != null && pearl.Activated)
            {
                Player.Appearance.Background = new Color(0.25f, 0.25f, 0);
            }

            Player.Kills = gameData.Player.Kills;

            Player.ID = gameData.Player.ID;
            switch (gameData.Player.ScoreTracker.ScoreState)
            {
                case "normal":
                    Player.ScoreTracker.ScoreState = ScoreState.Normal;
                    break;
                case "reverted":
                    Player.ScoreTracker.ScoreState = ScoreState.Reverted;
                    break;
                case "revived":
                    Player.ScoreTracker.ScoreState = ScoreState.Revived;
                    break;
            }

            Player.SaveFastTraits();

            Quests = QuestFactory.GetQuests();
            foreach (var questData in gameData.Quests)
            {
                var quest = Quests.FirstOrDefault(q => q.ID == questData.ID);
                if (quest != null)
                    quest.Progress = questData.Progress;
            }

            DungeonIDs = gameData.DungeonIDs;

            CurrentDungeon = LoadDungeon(gameData.CurrentDungeonId);

            CurrentDungeon = Dungeons.FirstOrDefault(d => d.DungeonID == gameData.CurrentDungeonId);
            CurrentMap = CurrentDungeon!.Floors.FirstOrDefault(m => m.ID == gameData.CurrentMapId);

            CurrentMap!.PlacePlayer((gameData.Player.X, gameData.Player.Y));
            Player.InitializeForMap(CurrentMap!);
            Ticks = gameData.Ticks;
            GeneratedArtifacts = gameData.GeneratedArtifacts;
            GeneratedUniques = gameData.GeneratedUniques;
            Depth = gameData.Depth;

            MonsterMemory = LoadMonsterMemory();
        }

        public static Entity? MerchantInDirection(Direction direction)
        {
            var tile = CurrentMap!.GetTile(Player.Position + direction);
            if (tile != null && tile.Occupant() != null && tile.Occupant()!.Shop != null)
            {
                return tile.Occupant();
            }
            return null;
        }

        public static void DeleteSave(string playerId)
        {
            var saveData = GameData.Load(playerId);


            if (saveData != null)
            {
                foreach (var dungeonId in saveData.DungeonIDs.Values)
                {
                    var dungeonFile = $"DataFiles/Save/dungeons/{dungeonId}.json";
                    if (File.Exists(dungeonFile))
                    {
                        File.Delete(dungeonFile);
                    }

                }
            }

            var saves = WorldController.Profile!.Saves;
            var save = saves.FirstOrDefault(s => s.ID == playerId);
            if (save != null)
            {
                saves.Remove(save);
            }

            var metaFile = "DataFiles/Save/save.json";
            var sw = new StreamWriter(metaFile, false);
            var outjson = JsonConvert.SerializeObject(saves, DEBUG_MODE ? Formatting.Indented : Formatting.None);
            sw.Write(outjson);
            sw.Close();

            var filename = $"DataFiles/Save/{Player!.ID}.json";
            if (File.Exists(filename))
            {
                File.Delete(filename);
            }
        }

        public static void OpenRunicScreen()
        {
            int tier = CurrentMap!.ID == "remoravillage" ? 2 : 1;
            Root!.RunicScreen.Initialize(tier);
            Root.RunicScreen.RenderScreen();
        }

        public static List<QuestEvent> GetEvents()
        {
            return Quests
                .Select(q => q.Events[q.Progress])
                .Where(e => (e.DungeonName == CurrentDungeon!.DungeonID || string.IsNullOrEmpty(e.DungeonName))
                    && (e.MapName == CurrentMap!.ID || string.IsNullOrEmpty(e.MapName)))
                .ToList();
        }

        public static QuestEvent? GetTalkEvent(Entity speaker)
        {
            return GetEvents()
                .FirstOrDefault(e => e.Type == QuestEventType.Talk && e.EntityName == speaker.Name);
        }

        public static QuestEvent? GetTouchEvent(Point pos)
        {
            return GetEvents()
                .FirstOrDefault(e => e.Type == QuestEventType.Touch && pos == e.Position);
        }

        public static QuestEvent? GetKillEvent(Entity target)
        {
            return GetEvents()
                .FirstOrDefault(e => e.Type == QuestEventType.Kill && e.EntityName == target.Name);
        }

        public static void CompleteEvent(QuestEvent questEvent, Entity? entity = null)
        {
            var quest = Quests.First(q => q.Events.Contains(questEvent));

            if (quest != null && quest.Progress < quest.Events.Count)
            {
                // Reward
                switch (questEvent.ID)
                {
                    case "elder2":
                        string? rewardName = null;

                        // Pick a reward weapon
                        // First: Look for weapon perks
                        var preferredWeaponType = SubType.None;
                        int highestPerkLevel = 0;

                        if (Player.PerkLevel("swordExpert") > highestPerkLevel)
                        {
                            preferredWeaponType = SubType.Sword;
                            highestPerkLevel = Player.PerkLevel("swordExpert");
                        }
                        if (Player.PerkLevel("spearExpert") > highestPerkLevel)
                        {
                            preferredWeaponType = SubType.Spear;
                            highestPerkLevel = Player.PerkLevel("spearExpert");
                        }
                        if (Player.PerkLevel("daggerExpert") > highestPerkLevel)
                        {
                            preferredWeaponType = SubType.Dagger;
                            highestPerkLevel = Player.PerkLevel("daggerExpert");
                        }
                        if (Player.PerkLevel("axeExpert") > highestPerkLevel)
                        {
                            preferredWeaponType = SubType.Axe;
                            highestPerkLevel = Player.PerkLevel("axeExpert");
                        }
                        if (Player.PerkLevel("staffExpert") > highestPerkLevel)
                        {
                            preferredWeaponType = SubType.Staff;
                            highestPerkLevel = Player.PerkLevel("staffExpert");
                        }
                        if (Player.PerkLevel("rodExpert") > highestPerkLevel)
                        {
                            preferredWeaponType = SubType.Rod;
                            highestPerkLevel = Player.PerkLevel("rodExpert");
                        }

                        switch (preferredWeaponType)
                        {
                            case SubType.Sword:
                                if (Player.PlayerClass == PlayerClass.Berserker)
                                {
                                    rewardName = "saltsilver greatsword";
                                }
                                else
                                {
                                    rewardName = "saltsilver long sword";
                                }
                                break;
                            case SubType.Spear:
                                if (Player.PlayerClass == PlayerClass.Berserker)
                                {
                                    rewardName = "saltsilver halberd";
                                }
                                else
                                {
                                    rewardName = "saltsilver short spear";
                                }
                                break;
                            case SubType.Axe:
                                if (Player.PlayerClass == PlayerClass.Berserker)
                                {
                                    rewardName = "saltsilver greataxe";
                                }
                                else
                                {
                                    rewardName = "saltsilver hatchet";
                                }
                                break;
                            case SubType.Dagger:
                                rewardName = "saltsilver dagger";
                                break;
                            case SubType.Rod:
                                rewardName = "saltsilver rod";
                                break;
                            case SubType.Staff:
                                rewardName = "saltsilver staff";
                                break;
                            case SubType.None:
                                // No perk preference, go by class defaults
                                switch (Player.PlayerClass)
                                {
                                    case PlayerClass.Guardian:
                                        rewardName = "saltsilver long sword";
                                        break;
                                    case PlayerClass.Berserker:
                                        rewardName = "saltsilver greatsword";
                                        break;
                                    case PlayerClass.Spearfisher:
                                        rewardName = "saltsilver short spear";
                                        break;
                                    case PlayerClass.Aquamancer:
                                        rewardName = "saltsilver rod";
                                        break;
                                    case PlayerClass.Lurker:
                                        rewardName = "saltsilver short sword";
                                        break;
                                }
                                break;
                        }

                        var reward = ItemFactory.NewItem(rewardName, Player.Position, CurrentMap!);
                        Player.AddItem(reward!);
                        Queue.SendMessage($"{Utils.Capitalize(entity!.GetName(NameStyle.The))} gives you {reward!.ShortName(NameStyle.A, NameDetail.SuppressWeight, true)}.");
                        break;
                    case "remora2":
                        var skull = Player.Inventory.FirstOrDefault(i => i.Name == "barracuda skull");
                        if (skull != null)
                            Player.Inventory.Remove(skull);
                        reward = ItemFactory.NewItem("charm of the depths", Player.Position, CurrentMap!);
                        reward!.Mana = 100;
                        Queue.SendMessage($"{Utils.Capitalize(entity!.GetName(NameStyle.The))} gives you {reward!.ShortName(NameStyle.A, NameDetail.SuppressWeight, true)}.");
                        Player.Inventory.Add(reward);
                        break;
                    case "meg1":
                        IsMegActive = false;
                        break;
                }

                if (quest.Events.Count > quest.Progress + 1)
                    quest.Progress++;
            }
        }

        public static bool PearlQuestComplete()
        {
            var quest1 = Quests.First(q => q.ID == "voidpearl");
            var quest2 = Quests.First(q => q.ID == "pelagicpearl");
            var quest3 = Quests.First(q => q.ID == "caloricpearl");

            var clear1 = quest1.Progress == 1 || Player.HasItem("void pearl");
            var clear2 = quest2.Progress == 1 || Player.HasItem("pelagic pearl");
            var clear3 = quest3.Progress == 1 || Player.HasItem("caloric pearl");

            return clear1 && clear2 && clear3;
        }

        public static Dictionary<string, MonsterMemory> LoadMonsterMemory()
        {
            var memoryFile = $"DataFiles/Save/Memory.json";
            if (File.Exists(memoryFile))
            {
                using (StreamReader r = new StreamReader(memoryFile))
                {
                    string json = r.ReadToEnd();
                    if (json != null)
                    {
                        return JsonConvert.DeserializeObject<Dictionary<string, MonsterMemory>>(json)!;
                    }
                }
            }
            else
            {
                // Create a new memory file

                var filename = $"DataFiles/Save/Memory.json";
                var sw = new StreamWriter(filename);
                sw.Write("{}");
                sw.Close();
            }

            return new Dictionary<string, MonsterMemory>();
        }

        public static void SaveMonsterMemory()
        {
            var filename = $"DataFiles/Save/Memory.json";
            var sw = new StreamWriter(filename);
            var json = JsonConvert.SerializeObject(MonsterMemory, DEBUG_MODE ? Formatting.Indented : Formatting.None);
            sw.Write(json);
            sw.Close();
        }

        public static void RecordKills()
        {
            if (Player.ScoreTracker.ScoreState == ScoreState.Revived)
                return;

            foreach (var key in Player.Kills.Keys)
            {
                var memory = MonsterMemory.ContainsKey(key) ? MonsterMemory[key] : new MonsterMemory();

                if (memory != null && memory.Complete)
                    continue;

                var template = MonsterFactory.GetMonsterTemplate(key);
                if (template == null) continue;

                float killTarget = 2.5f;
                if (template!.traits!.Contains("boss"))
                {
                    killTarget = 1;
                }
                else
                {
                    if (template.spawnType == "smallGroup") killTarget *= 2.5f;
                    if (template.spawnType == "largeGroup") killTarget *= 5.5f;
                    killTarget /= template.spawnWeight;

                    killTarget = (float)Math.Max(Math.Floor(killTarget), 1);
                }

                var insights = memory!.Memories.Count;

                memory.Kills += Player.Kills[key] / (Player.ScoreTracker.ScoreState == ScoreState.Reverted ? 2 : 1);

                while (memory.Kills >= (insights + 1) * killTarget)
                {
                    var possibleInsights = new List<string>();
                    possibleInsights.AddRange(AttributeNames.Where(a => !memory.Memories.Contains($"attribute.{a}")).Select(a => $"attribute.{a}"));
                    possibleInsights.AddRange(template.traits!.Where(t => !memory.Memories.Contains($"trait.{t}")).Select(t => $"trait.{t}"));
                    possibleInsights.AddRange(template.abilities!.Where(a => !memory.Memories.Contains($"ability.{a}")).Select(a => $"ability.{a}"));

                    if (!possibleInsights.Any())
                    {
                        memory.Complete = true;
                        break;
                    }
                    var insight = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(possibleInsights);
                    memory.Memories.Add(insight);
                    insights++;
                }

                MonsterMemory[key] = memory;
            }

            SaveMonsterMemory();
        }

        public static void EnterAbyss()
        {
            var pressure = Player.GetPressureResistance();

            if ((pressure == 0 && GameConfig.GetConfig("assistPressure") != "Enabled") || !Player.HasItem("abyssal pearl"))
            {
                Queue.SendMessage($"You are crushed by the pressure!");
                Player.Die("was forever lost in the abyss");
            }
            else
            {
                WorldController.UnlockAchievement("enterAbyss");
                GoTo("abyss", "abyss1");
            }
        }

        public static void UnlockAchievement(string id)
        {
            if(Player.ScoreTracker.ScoreState != ScoreState.Normal) return;
            if (Profile!.Achievements!.Any(a => a.ID == id)) return;

            var achievement = AchievementFactory.GetAchievement(id);

            if (achievement == null) return;

            var newAchievement = new AchievementData()
            {
                ID = id,
                PlayerID = Player.ID,
                PlayerName = Player.Name,
                UnlockTime = DateTime.Now
            };

            Profile.Achievements!.Add(newAchievement);
            Profile.Save();

            Queue.SendMessage($"{{{{lightgreen}}}}Achievement Unlocked: \"{achievement!.name}\".{{{{end}}}}\n");

        }
    }
}
