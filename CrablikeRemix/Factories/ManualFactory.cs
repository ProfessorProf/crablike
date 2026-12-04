using System;
using CrablikeRemix.GameObjects;
using GoRogue.DiceNotation;
using Newtonsoft.Json;
using ShaiRandom.Generators;

namespace CrablikeRemix.Factories
{
    public class ManualPageTemplate
    {
        public string id { get; set; } = string.Empty;
        public string title { get; set; } = string.Empty;
        public string text { get; set; } = string.Empty;
    }

    public static class ManualFactory
    {
        private static HashSet<ManualPageTemplate>? _manualDatabase;

        private static void LoadDatabase()
        {
            if (_manualDatabase == null)
            {
                _manualDatabase = new HashSet<ManualPageTemplate>();
                using (StreamReader r = new StreamReader("DataFiles/Manual.json"))
                {
                    string json = r.ReadToEnd();
                    if (json != null)
                    {
                        _manualDatabase = JsonConvert.DeserializeObject<List<ManualPageTemplate>>(json)!.ToHashSet();
                    }
                }
            }
        }

        public static ManualPage NewManualPage(string pageId)
        {
            LoadDatabase();

            var page = _manualDatabase!.FirstOrDefault(a => a.id == pageId);

            if (page == null)
            {
                throw new Exception($"Undefined manual page '{pageId}'.");
            }

            return new ManualPage(page);
        }
    }
}
