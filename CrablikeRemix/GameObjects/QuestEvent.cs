using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CrablikeRemix.Factories;

namespace CrablikeRemix.GameObjects
{
    public class QuestEvent
    {
        public string ID { get; set; } = string.Empty;
        public int Order { get; set; }
        public string DungeonName { get; set; } = string.Empty;
        public string MapName { get; set; } = string.Empty;
        public GameSettings.QuestEventType Type { get; set; }
        public string EntityName { get; set; } = string.Empty;
        public string ItemName { get; set; } = string.Empty;
        public Point Position { get; set; }
        public List<string> SuccessText { get; set; } = new List<string>();
        public List<string> FailureText { get; set; } = new List<string>();

        public QuestEvent(QuestEventTemplate template)
        {
            ID = template.id;
            Order = template.order;
            DungeonName = template.dungeon;
            MapName = template.map;
            EntityName = template.entity ?? string.Empty;
            ItemName = template.item ?? string.Empty;
            Position = (template.x, template.y);

            switch (template.type)
            {
                case "talk":
                    Type = GameSettings.QuestEventType.Talk;
                    break;
                case "touch":
                    Type = GameSettings.QuestEventType.Touch;
                    break;
                case "kill":
                    Type = GameSettings.QuestEventType.Kill;
                    break;
            }

            if (template.successText != null)
            {
                SuccessText = template.successText.ToList();
            }
            if (template.failureText != null)
            {
                FailureText = template.failureText.ToList();
            }
        }
    }
}
