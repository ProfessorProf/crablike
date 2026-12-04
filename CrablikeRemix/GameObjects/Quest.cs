using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CrablikeRemix.Factories;

namespace CrablikeRemix.GameObjects
{
    public class Quest
    {
        public string ID { get; set; }
        public int Progress { get; set; }
        public List<QuestEvent> Events { get; set; } = new List<QuestEvent>();

        public Quest(QuestTemplate template)
        {
            ID = template.id;
            Progress = 0;
            Events = template.events.Select(e => new QuestEvent(e)).ToList();
        }
    }
}
