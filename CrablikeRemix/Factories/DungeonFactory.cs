using System;
using CrablikeRemix.GameObjects;
using GoRogue.DiceNotation;
using Newtonsoft.Json;
using ShaiRandom.Generators;

namespace CrablikeRemix.Factories
{
    public class MapTileTemplate
    {
        public int id { get; set; }
        public string? tile { get; set; }
        public MapTileRandomTemplate[]? tileRandom { get; set; }
        public string? glyph { get; set; }
        public string? color { get; set; }
        public bool? blockNPC { get; set; }

    }
    public class MapTileRandomTemplate
    {
        public float weight { get; set; }
        public string? tile { get; set; }
        public string? glyph { get; set; }
        public string? color { get; set; }
    }
    public class MapSpawnTemplate
    {
        public string? name { get; set; }
        public int count { get; set; }
        public int xPos { get; set; } = -1;
        public int yPos { get; set; } = -1;
        public int xVariance { get; set; }
        public int yVariance { get; set; }
    }

    public class ExitTemplate
    {
        public string? Direction { get; set; }
        public string? TargetDungeon { get; set; }
        public string? TargetFloor { get; set; }
        public string? glyph { get; set; }
        public string? color { get; set; }
        public string? description { get; set; }
        public int? xPos { get; set; }
        public int? yPos { get; set; }
    }

    public class MapTemplate
    {
        public string? id { get; set; }
        public string? name { get; set; }
        public string[]? layout { get; set; }
        public int threatLevel { get; set; }
        public int entityLevel { get; set; }
        public int? xStart { get; set; }
        public int? yStart { get; set; }
        public string? floorColor { get; set; }
        public string? wallColor { get; set; }
        public ExitTemplate[]? exits { get; set; }
        public bool outside { get; set; }
        public MapTileTemplate[]? mapKey { get; set; }
        public MapSpawnTemplate[]? fixedSpawns { get; set; }
        public string[]? traits { get; set; }
    }

    public class DungeonTemplate
    {
        public string? id { get; set; }
        public string? name { get; set; }
        public string? intro { get; set; }
        public int pressure { get; set; }
        public float light { get; set; }
        public int rank { get; set; }
        public MapTemplate[]? floors { get; set; }
    }

    public static class DungeonFactory
    {
        private static HashSet<DungeonTemplate>? _dungeonDatabase;

        private static void LoadDatabase()
        {
            if (_dungeonDatabase == null)
            {
                _dungeonDatabase = new HashSet<DungeonTemplate>();
                using (StreamReader r = new StreamReader("DataFiles/Dungeons.json"))
                {
                    string json = r.ReadToEnd();
                    if (json != null)
                    {
                        _dungeonDatabase = JsonConvert.DeserializeObject<List<DungeonTemplate>>(json)!.ToHashSet();
                    }
                }
            }
        }

        public static Dungeon NewDungeon(string dungeonId)
        {
            if (_dungeonDatabase == null)
            {
                LoadDatabase();
            }

            var dungeon = _dungeonDatabase!.FirstOrDefault(a => a.id == dungeonId);

            if (dungeon == null)
            {
                throw new Exception($"Undefined dungeon '{dungeonId}'.");
            }

            var outputDungeon = new Dungeon(dungeon);

            return outputDungeon;
        }

        public static HashSet<DungeonTemplate> GetDungeonData()
        {
            if (_dungeonDatabase == null)
            {
                LoadDatabase();
            }

            return _dungeonDatabase!;
        }
    }
}
