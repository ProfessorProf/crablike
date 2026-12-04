using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CrablikeRemix.GameObjects;
using Newtonsoft.Json;

namespace CrablikeRemix.Factories
{
    public class QuestTemplate
    {
        public string id { get; set; } = string.Empty;
        public List<QuestEventTemplate> events { get; set; } = new List<QuestEventTemplate>();
    }

    public class QuestEventTemplate
    {
        public string id { get; set; } = string.Empty;
        public int order { get; set; }
        public string dungeon { get; set; } = string.Empty;
        public string map { get; set; } = string.Empty;
        public string type { get; set; } = string.Empty;
        public string? entity { get; set; } = string.Empty;
        public string? item { get; set; } = string.Empty;
        public int x { get; set; }
        public int y { get; set; }
        public string[]? successText { get; set; }
        public string[]? failureText { get; set; }
    }

    public static class QuestFactory
    {
        private static HashSet<QuestTemplate>? _questDatabase;

        private static void LoadDatabase()
        {
            _questDatabase = new HashSet<QuestTemplate>();
            using (StreamReader r = new StreamReader("DataFiles/Quests.json"))
            {
                string json = r.ReadToEnd();
                if (json != null)
                {
                    _questDatabase = JsonConvert.DeserializeObject<List<QuestTemplate>>(json)!.ToHashSet();
                }
            }
        }

        public static HashSet<Quest> GetQuests()
        {
            LoadDatabase();
            return _questDatabase!.Select(q => new Quest(q)).ToHashSet();
        }

        public static QuestTemplate? GetQuestTemplate(string? questId)
        {
            if (_questDatabase == null)
            {
                LoadDatabase();
            }
            var questTemplate = _questDatabase!.FirstOrDefault(t => t.id == questId);
            return questTemplate;
        }
    }
}
