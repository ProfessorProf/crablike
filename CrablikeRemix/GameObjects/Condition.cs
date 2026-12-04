using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CrablikeRemix.GameObjects
{
    public class Condition
    {
        public string Name { get; set; }
        public int Duration { get; set; }
        public Color Color { get; set; }
        public bool Visible { get; set; }
        public int Stacks { get; set; }

        public Condition(string name, Color color, int duration = -1, bool visible = true)
        {
            Name = name;
            Color = color;
            Duration = duration;
            Visible = visible;
            Stacks = 1;
        }
    }
}
