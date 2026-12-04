using System;
using CrablikeRemix.GameObjects;
using GoRogue.DiceNotation;
using Newtonsoft.Json;
using ShaiRandom.Generators;

namespace CrablikeRemix.Factories
{
    public class AchievementTemplate
    {
        public string? id { get; set; }
        public int order { get; set; }
        public string? name { get; set; }
        public string? description { get; set; }
    }

    public static class AchievementFactory
    {
        private static HashSet<AchievementTemplate>? _achievementDatabase;

        private static void LoadDatabase()
        {
            if (_achievementDatabase == null)
            {
                _achievementDatabase = new HashSet<AchievementTemplate>();
                using (StreamReader r = new StreamReader("DataFiles/Achievements.json"))
                {
                    string json = r.ReadToEnd();
                    if (json != null)
                    {
                        _achievementDatabase = JsonConvert.DeserializeObject<List<AchievementTemplate>>(json)!.ToHashSet();
                    }
                }
            }
        }

        public static AchievementTemplate? GetAchievement(string? id)
        {
            if (_achievementDatabase == null)
            {
                LoadDatabase();
            }
            var achievementTemplate = _achievementDatabase!.FirstOrDefault(t => t.id == id);
            return achievementTemplate;
        }

        public static List<AchievementTemplate> GetAchievements()
        {
            if (_achievementDatabase == null)
            {
                LoadDatabase();
            }
            var achievementTemplates = _achievementDatabase!.OrderBy(a => a.order).ToList();
            return achievementTemplates;
        }
    }
}
