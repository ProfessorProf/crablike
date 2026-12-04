using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CrablikeRemix.GameObjects;
using GoRogue.DiceNotation;
using GoRogue.DiceNotation.Terms;
using Newtonsoft.Json;
using ShaiRandom.Generators;

namespace CrablikeRemix.Factories
{
    public class MonsterTemplate
    {
        public string? name { get; set; }
        public string? uniqueName { get; set; }
        public string? description { get; set; }
        public int threatLevel { get; set; }
        public string? token { get; set; }
        public string? color { get; set; }
        public string[]? spawnLocations { get; set; }
        public string? spawnType { get; set; }
        public string? family { get; set; }
        public int strength { get; set; }
        public int toughness { get; set; }
        public int dexterity { get; set; }
        public int willpower { get; set; }
        public int vitality { get; set; }
        public int intelligence { get; set; }
        public int perception { get; set; }
        public float healthMultiplier { get; set; }
        public int speed { get; set; }
        public string? damageDice { get; set; }
        public string[]? traits { get; set; }
        public string[]? abilities { get; set; }
        public string[]? diet { get; set; }
        public string? corpse { get; set; }
        public float spawnWeight { get; set; }
        public int dropRate { get; set; }
        public float expMultiplier { get; set; }
        public int abilityRate { get; set; }
        public string[]? fixedDrops { get; set; }
        public string? wiki { get; set; }
        public string? attackVerb { get; set; }
    }

    public static class MonsterFactory
    {
        private static HashSet<MonsterTemplate>? _monsterDatabase;

        private static string? _debugMonster = "";
        private static string? _debugUnique = "";

        private static void LoadDatabase()
        {
            if (_monsterDatabase == null)
            {
                _monsterDatabase = new HashSet<MonsterTemplate>();
                using (StreamReader r = new StreamReader("DataFiles/Monsters.json"))
                {
                    string json = r.ReadToEnd();
                    if (json != null)
                    {
                        _monsterDatabase = JsonConvert.DeserializeObject<List<MonsterTemplate>>(json)!.ToHashSet();
                    }
                }
            }
        }

        private static MonsterTemplate? RandomMonsterTemplate(HashSet<MonsterTemplate> templates)
        {
            var templatesList = templates.ToList();
            var totalWeight = templates.Sum(t => t.spawnWeight);
            var weightedRoll = GoRogue.Random.GlobalRandom.DefaultRNG.NextFloat(totalWeight);
            for (int i = 0; i < templates.Count; i++)
            {
                weightedRoll -= templatesList[i].spawnWeight;
                if (weightedRoll < 0) return templatesList[i];
            }
            return null;
        }

        public static List<Entity> NewMonsters(int threat, int level, Point position, Map map, bool forceOOD = false)
        {
            if (_monsterDatabase == null)
            {
                LoadDatabase();
            }

            var monsters = new List<Entity>();

            HashSet<MonsterTemplate> availableMonsters;

            // Is this an OOD monster?
            int oodMonsterChance = 1;
            if (WorldController.Depth > 7)
                oodMonsterChance++;
            bool oodMonster = Dice.Roll("1d20") <= oodMonsterChance || forceOOD;
            if (oodMonster)
            {
                var newDepth = WorldController.Depth > 6 ? Math.Max(threat + 5, threat * 1.3) : Math.Max(threat + 3, threat * 1.2);
                availableMonsters = _monsterDatabase!.Where(t => t.threatLevel > threat && t.threatLevel <= newDepth)
                    .Where(t => t.spawnLocations == null || t.spawnLocations.Contains(Utils.MapNameToDungeonName(map.ID)))
                    .Where(t => !t.traits!.Contains("boss")).ToHashSet();
            }
            else
            {
                availableMonsters = _monsterDatabase!.Where(t => t.threatLevel <= threat)
                    .Where(t => t.spawnLocations == null || t.spawnLocations.Contains(Utils.MapNameToDungeonName(map.ID)))
                    .Where(t => !t.traits!.Contains("boss")).ToHashSet();
            }

            if (availableMonsters.Count == 0)
            {
                // This should never happen
                return monsters;
            }

            // Roll 2 monsters and pick the higher threat one
            var monsterTemplate1 = RandomMonsterTemplate(availableMonsters);
            var monsterTemplate2 = RandomMonsterTemplate(availableMonsters);
            var monsterTemplate = monsterTemplate1!.threatLevel > monsterTemplate2!.threatLevel ? monsterTemplate1 : monsterTemplate2;

            if (!string.IsNullOrEmpty(_debugMonster))
            {
                monsterTemplate = _monsterDatabase!.First(t => t.name == _debugMonster);
            }

            // Get count of monsters
            int count = 1;
            switch (monsterTemplate.spawnType)
            {
                case "single":
                    count = 1;
                    break;
                case "smallGroup":
                    count = Dice.Roll("1d4");
                    break;
                case "largeGroup":
                    count = Dice.Roll("1d10");
                    break;
            }

            for (int i = 0; i < count; i++)
            {
                int finalLevel = Math.Max(1, level + Dice.Roll("1d3-1d3"));
                if (oodMonster) finalLevel += 2;
                Entity monster = new Entity(monsterTemplate, finalLevel, position, map);

                if(WorldController.Depth > 1 && monster.HasTrait("elitePotential") && i == 0 && threat >= 10 && Dice.Roll("1d100") < GameSettings.ELITE_RATE)
                {
                    monster = EliteFactory.PromoteToElite(monster);
                }

                monsters.Add(monster);

                // Find an adjacent space
                var tiles = map.GetAdjacentTiles(monster.Position).Values.Where(t => t.IsEmpty()
                        && !monsters.Any(m => m.Position == t.Position) && t.Type != GameSettings.TerrainType.StairsUp).ToList();
                if (tiles.Count == 0) break;
                var tile = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(tiles);
                position = tile.Position;
            }

            if (monsterTemplate.traits!.Contains("friend"))
            {
                // Give it friends!
                var leader = monsters.First();
                string friendType = string.Empty;
                int friendCount = 0;
                switch (monsterTemplate.name)
                {
                    case "sea anemone":
                        friendType = "clownfish";
                        if (Dice.Roll("1d4") > 1)
                        {
                            friendCount = 1;
                        }
                        break;
                    case "lobster shaman":
                        friendType = "lobster";
                        friendCount = Dice.Roll("1d2+1");
                        break;
                    case "Abyssal Priest":
                        friendType = "crab cultist";
                        friendCount = 2;
                        break;
                    case "cleaner wrasse":
                    case "cleaner mimic":
                        friendType = "cleaner wrasse";
                        friendCount = Dice.Roll("1d3+1");
                        break;
                    case "shrimpling siren":
                        var shrimpRoll = Dice.Roll("1d20");
                        if (shrimpRoll <= 5)
                        {
                            friendType = "shrimpling spearfisher";
                        }
                        else if (shrimpRoll <= 10)
                        {
                            friendType = "shrimpling raider";
                        }
                        else
                        {
                            friendType = "shrimpling";
                        }
                        friendCount = Dice.Roll("1d3+1");
                        break;
                    case "sea ant queen":
                        friendType = "sea ant";
                        friendCount = Dice.Roll("1d6+4");
                        break;
                    case "lobster lord":
                        friendType = "lobster knight";
                        friendCount = Dice.Roll("1d3+2");
                        break;
                    case "thresher shark":
                        friendType = "thresher shark";
                        if (Dice.Roll("1d4") > 1)
                        {
                            friendCount = 1;
                        }
                        break;
                    case "Elder Thermal Wyrm":
                        friendType = "thermal dragon";
                        friendCount = 1;
                        break;
                    case "Acarcinean priest":
                    case "Acarcinean commander":
                        friendType = "Acarcinean soldier";
                        friendCount = Dice.Roll("1d4-1");
                        break;
                }

                if (!string.IsNullOrEmpty(friendType))
                {
                    for (int i = 0; i < friendCount; i++)
                    {
                        // Find an adjacent space
                        var tiles = map.GetAdjacentTiles(position).Values.Where(t => t.IsEmpty()
                            && !monsters.Any(m => m.Position == t.Position) && t.Type != GameSettings.TerrainType.StairsUp).ToList();
                        if (tiles.Count > 0)
                        {
                            var tile = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(tiles);
                            position = tile.Position;
                            var friends = NewMonsters(friendType, level, position, map);
                            foreach (var friend in friends)
                            {
                                friend.Friend = leader;
                            }
                            monsters.AddRange(friends);
                        }
                    }
                }
            }
            // Make monster
            return monsters;
        }

        public static List<Entity> NewUnique(int threat, int level, Point position, Map map, bool forceOOD = false)
        {
            if (_monsterDatabase == null)
            {
                LoadDatabase();
            }

            var monsters = new List<Entity>();

            if (threat < 10)
                return monsters;

            HashSet<MonsterTemplate> availableMonsters;

            // Is this an OOD monster?
            int oodMonsterRoll = Dice.Roll("1d10");
            if (oodMonsterRoll == 1 || forceOOD)
            {
                availableMonsters = _monsterDatabase!.Where(t => t.threatLevel > threat && t.threatLevel <= Math.Max(threat + 3, threat * 1.2))
                    .Where(t => t.spawnLocations == null || t.spawnLocations.Contains(Utils.MapNameToDungeonName(map.ID)))
                    .Where(t => t.traits!.Contains("boss")
                    && !WorldController.GeneratedUniques.Contains(t.uniqueName!)).ToHashSet();
            }
            else
            {
                availableMonsters = _monsterDatabase!.Where(t => t.threatLevel <= threat)
                    .Where(t => t.spawnLocations == null || t.spawnLocations.Contains(Utils.MapNameToDungeonName(map.ID)))
                    .Where(t => t.traits!.Contains("boss")
                    && !WorldController.GeneratedUniques.Contains(t.uniqueName!)).ToHashSet();
            }

            if (availableMonsters.Count == 0)
            {
                return monsters;
            }

            // Roll 2 monsters and pick the higher threat one
            var monsterTemplate1 = RandomMonsterTemplate(availableMonsters);
            var monsterTemplate2 = RandomMonsterTemplate(availableMonsters);

            if (monsterTemplate1 == null || monsterTemplate2 == null)
            {
                return monsters;
            }

            var monsterTemplate = monsterTemplate1!.threatLevel > monsterTemplate2!.threatLevel ? monsterTemplate1 : monsterTemplate2;

            if (!string.IsNullOrEmpty(_debugUnique))
            {
                monsterTemplate = _monsterDatabase!.First(t => t.name == _debugUnique);
            }

            int finalLevel = Math.Max(1, level + Dice.Roll("1d3-1d3"));
            Entity monster = new Entity(monsterTemplate, finalLevel, position, map);
            monsters.Add(monster);

            // Find an adjacent space
            var tiles = map.GetAdjacentTiles(monster.Position).Values.Where(t => t.IsEmpty()
                    && !monsters.Any(m => m.Position == t.Position) && t.Type != GameSettings.TerrainType.StairsUp).ToList();
            if (tiles.Count == 0)
            {
                return monsters;
            }

            var tile = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(tiles);
            position = tile.Position;

            if (monsterTemplate.traits!.Contains("friend"))
            {
                // Give it friends!
                var leader = monsters.First();
                string friendType = string.Empty;
                int friendCount = 0;
                switch (monsterTemplate.uniqueName)
                {
                    case "Skitterscratch":
                        friendType = "shrimpling";
                        friendCount = 4;
                        break;
                }

                if (!string.IsNullOrEmpty(friendType))
                {
                    for (int i = 0; i < friendCount; i++)
                    {
                        // Find an adjacent space
                        tiles = map.GetAdjacentTiles(position).Values.Where(t => t.IsEmpty()
                            && !monsters.Any(m => m.Position == t.Position) && t.Type != GameSettings.TerrainType.StairsUp).ToList();
                        if (tiles.Count > 0)
                        {
                            tile = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(tiles);
                            position = tile.Position;
                            var friends = NewMonsters(friendType, level, position, map);
                            foreach (var friend in friends)
                            {
                                friend.Friend = leader;
                            }
                            monsters.AddRange(friends);
                        }
                    }
                }
            }

            if (monsters.Count > 0)
            {
                WorldController.GeneratedUniques.Add(monsters[0].UniqueName!);
            }

            return monsters;
        }

        public static List<Entity> NewMonsters(string? name, int level, Point position, Map map)
        {
            if (_monsterDatabase == null)
            {
                LoadDatabase();
            }

            var monsters = new List<Entity>();

            if (string.IsNullOrEmpty(name)) return monsters;

            var monsterTemplate = _monsterDatabase!.FirstOrDefault(t => t.name == name);

            if (monsterTemplate == null) return monsters;
            var monster = new Entity(monsterTemplate!, level, position, map);

            monsters.Add(monster);

            if (monsterTemplate.traits!.Contains("friend"))
            {
                // Give it friends!
                string friendType = string.Empty;
                int friendCount = 0;
                switch (monsterTemplate.name)
                {
                    case "sea anemone":
                        friendType = "clownfish";
                        if (Dice.Roll("1d4") > 1)
                        {
                            friendCount = 1;
                        }
                        break;
                    case "Abyssal Priest":
                        friendType = "crab cultist";
                        friendCount = 2;
                        break;
                }

                if (!string.IsNullOrEmpty(friendType))
                {
                    for (int i = 0; i < friendCount; i++)
                    {
                        // Find an adjacent space
                        var tiles = map.GetAdjacentTiles(position).Values.Where(t => t.IsEmpty()
                            && !monsters.Any(m => m.Position == t.Position) && t.Type != GameSettings.TerrainType.StairsUp).ToList();
                        if (tiles.Count > 0)
                        {
                            var tile = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(tiles);
                            position = tile.Position;
                            var friends = NewMonsters(friendType, level, position, map);
                            monsters.AddRange(friends);
                        }
                    }
                }
            }
            return monsters;
        }

        public static List<Entity> NewMonstersByFamily(string? family, int level, Point position, Map map)
        {
            if (_monsterDatabase == null)
            {
                LoadDatabase();
            }

            var monsters = new List<Entity>();

            if (string.IsNullOrEmpty(family)) return monsters;

            var monsterTemplates = _monsterDatabase!.Where(t => t.family == family)
                    .Where(t => t.spawnLocations == null || t.spawnLocations.Contains(Utils.MapNameToDungeonName(map.ID)))
                    .Where(t => !t.traits!.Contains("boss")).ToHashSet();
            var monsterTemplate = RandomMonsterTemplate(monsterTemplates);

            if (monsterTemplate == null) return monsters;
            var monster = new Entity(monsterTemplate!, level, position, map);

            monsters.Add(monster);

            if (monsterTemplate.traits!.Contains("friend"))
            {
                // Give it friends!
                string friendType = string.Empty;
                int friendCount = 0;
                switch (monsterTemplate.name)
                {
                    case "sea anemone":
                        friendType = "clownfish";
                        if (Dice.Roll("1d4") > 1)
                        {
                            friendCount = 1;
                        }
                        break;
                    case "Abyssal Priest":
                        friendType = "crab cultist";
                        friendCount = 2;
                        break;
                }

                if (!string.IsNullOrEmpty(friendType))
                {
                    for (int i = 0; i < friendCount; i++)
                    {
                        // Find an adjacent space
                        var tiles = map.GetAdjacentTiles(position).Values.Where(t => t.IsEmpty()
                            && !monsters.Any(m => m.Position == t.Position) && t.Type != GameSettings.TerrainType.StairsUp).ToList();
                        if (tiles.Count > 0)
                        {
                            var tile = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(tiles);
                            position = tile.Position;
                            var friends = NewMonsters(friendType, level, position, map);
                            monsters.AddRange(friends);
                        }
                    }
                }
            }
            return monsters;
        }

        public static List<Entity> NewMonstersByTrait(string? trait, int level, Point position, Map map)
        {
            if (_monsterDatabase == null)
            {
                LoadDatabase();
            }

            var monsters = new List<Entity>();

            if (string.IsNullOrEmpty(trait)) return monsters;

            var monsterTemplates = _monsterDatabase!.Where(t => t.traits != null && t.traits.Contains(trait))
                    .Where(t => t.spawnLocations == null || t.spawnLocations.Contains(Utils.MapNameToDungeonName(map.ID)))
                    .Where(t => !t.traits!.Contains("boss") && t.name != "Acarcinean lich").ToHashSet();
            var monsterTemplate = RandomMonsterTemplate(monsterTemplates);

            if (monsterTemplate == null) return monsters;
            var monster = new Entity(monsterTemplate!, level, position, map);

            monsters.Add(monster);

            if (monsterTemplate.traits!.Contains("friend"))
            {
                // Give it friends!
                string friendType = string.Empty;
                int friendCount = 0;
                switch (monsterTemplate.name)
                {
                    case "sea anemone":
                        friendType = "clownfish";
                        if (Dice.Roll("1d4") > 1)
                        {
                            friendCount = 1;
                        }
                        break;
                    case "Abyssal Priest":
                        friendType = "crab cultist";
                        friendCount = 2;
                        break;
                }

                if (!string.IsNullOrEmpty(friendType))
                {
                    for (int i = 0; i < friendCount; i++)
                    {
                        // Find an adjacent space
                        var tiles = map.GetAdjacentTiles(position).Values.Where(t => t.IsEmpty()
                            && !monsters.Any(m => m.Position == t.Position) && t.Type != GameSettings.TerrainType.StairsUp).ToList();
                        if (tiles.Count > 0)
                        {
                            var tile = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(tiles);
                            position = tile.Position;
                            var friends = NewMonsters(friendType, level, position, map);
                            monsters.AddRange(friends);
                        }
                    }
                }
            }
            return monsters;
        }

        public static MonsterTemplate? GetMonsterTemplate(string name)
        {
            if (_monsterDatabase == null)
            {
                LoadDatabase();
            }

            if (string.IsNullOrEmpty(name)) return null;

            var monsterTemplate = _monsterDatabase!.FirstOrDefault(t => t.name == name);

            return monsterTemplate;
        }
    }
}
