using System;
using CrablikeRemix.GameObjects;
using GoRogue.DiceNotation;
using Newtonsoft.Json;
using ShaiRandom.Generators;

namespace CrablikeRemix.Factories
{
    public class MoltTemplate
    {
        public string? name { get; set; }
        public string? className { get; set; }
        public int moltRank { get; set; }
        public string? trait { get; set; }
        public string? ability { get; set; }
        public string? message { get; set; }
        public string? description { get; set; }
    }

    public static class MoltFactory
    {
        private static HashSet<MoltTemplate>? _moltDatabase;

        private static void LoadDatabase()
        {
            if (_moltDatabase == null)
            {
                _moltDatabase = new HashSet<MoltTemplate>();
                using (StreamReader r = new StreamReader("DataFiles/Molts.json"))
                {
                    string json = r.ReadToEnd();
                    if (json != null)
                    {
                        _moltDatabase = JsonConvert.DeserializeObject<List<MoltTemplate>>(json)!.ToHashSet();
                    }
                }
            }
        }

        public static Molt? NewMolt(string className, int moltRank)
        {
            if (_moltDatabase == null)
            {
                LoadDatabase();
            }

            var molt = _moltDatabase!.FirstOrDefault(m => m.className == className && m.moltRank == moltRank);

            if (molt == null)
            {
                return null;
            }

            return new Molt(molt);
        }
    }
}
