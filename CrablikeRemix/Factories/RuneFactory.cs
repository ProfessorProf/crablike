using System;
using CrablikeRemix.GameObjects;
using GoRogue.DiceNotation;
using Newtonsoft.Json;
using ShaiRandom.Generators;

namespace CrablikeRemix.Factories
{
    public class RuneTemplate
    {
        public string name { get; set; } = string.Empty;
        public string description { get; set; } = string.Empty;
    }

    public static class RuneFactory
    {
        private static HashSet<RuneTemplate>? _runicDatabase;

        private static void LoadDatabase()
        {
            if (_runicDatabase == null)
            {
                _runicDatabase = new HashSet<RuneTemplate>();
                using (StreamReader r = new StreamReader("DataFiles/Runes.json"))
                {
                    string json = r.ReadToEnd();
                    if (json != null)
                    {
                        _runicDatabase = JsonConvert.DeserializeObject<List<RuneTemplate>>(json)!.ToHashSet();
                    }
                }
            }
        }

        public static Rune NewRune(string runicName)
        {
            LoadDatabase();

            var runic = _runicDatabase!.FirstOrDefault(a => a.name == runicName);

            if (runic == null)
            {
                throw new Exception($"Undefined runic '{runicName}'.");
            }

            return new Rune(runic);
        }

        public static List<Rune> GetRunesByTier(int tier)
        {
            LoadDatabase();

            var runics = new List<Rune>();

            var runicTemplates = _runicDatabase!.ToList();

            foreach (var template in runicTemplates)
            {
                runics.Add(new Rune(template));
            }

            return runics;
        }

        public static RuneTemplate? GetRuneTemplate(string runicName)
        {
            if (_runicDatabase == null)
            {
                LoadDatabase();
            }

            var runic = _runicDatabase!.FirstOrDefault(a => a.name == runicName);

            return runic;
        }
    }
}
