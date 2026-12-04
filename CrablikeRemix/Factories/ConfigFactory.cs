using System;
using CommunityToolkit.HighPerformance.Buffers;
using CrablikeRemix.GameObjects;
using GoRogue.DiceNotation;
using Newtonsoft.Json;
using ShaiRandom.Generators;

namespace CrablikeRemix.Factories
{
    public class ConfigTemplate
    {
        public string id { get; set; } = string.Empty;
        public string name { get; set; } = string.Empty;
        public string[]? options { get; set; }
        public int value { get; set; }
        public string description { get; set; } = string.Empty;
    }

    public static class ConfigFactory
    {
        private static HashSet<ConfigTemplate>? _configDatabase;

        private static void LoadDatabase()
        {
            if (_configDatabase == null)
            {
                _configDatabase = new HashSet<ConfigTemplate>();
                using (StreamReader r = new StreamReader("DataFiles/Config.json"))
                {
                    string json = r.ReadToEnd();
                    if (json != null)
                    {
                        _configDatabase = JsonConvert.DeserializeObject<List<ConfigTemplate>>(json)!.ToHashSet();
                    }
                }
            }
        }

        public static void SaveConfig(List<ConfigItem> config)
        {
            LoadDatabase();
            using (StreamWriter w = new StreamWriter("DataFiles/Config.json", false))
            {
                string json = JsonConvert.SerializeObject(config, Formatting.Indented);
                w.Write(json);
            }
        }

        public static List<ConfigItem> LoadConfig()
        {
            LoadDatabase();

            var config = new List<ConfigItem>();
            foreach (var template in _configDatabase!)
            {
                var item = new ConfigItem()
                {
                    ID = template.id,
                    Name = template.name,
                    Options = template.options!.ToList(),
                    Value = template.value,
                    Description = template.description
                };

                config.Add(item);
            }

            return config;
        }
    }
}
