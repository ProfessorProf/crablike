using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CrablikeRemix.Factories;

namespace CrablikeRemix.GameObjects
{
    public class Perk
    {
        public string ID { get; set; }
        public string Name { get; set; }
        public int Level { get; set; }
        public List<string> Description { get; set; }

        public string GetDescription()
        {
            return Description[Level - 1];
        }

        public Perk(PerkTemplate template)
        {
            ID = template.id!;
            Name = template.name!;
            Level = 1;

            Description = new List<string>();
            foreach (var desc in template.description!)
            {
                Description.Add(desc);
            }
        }
    }
}
