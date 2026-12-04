using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CrablikeRemix.GameObjects
{
    public class MapEffect
    {
        public GameSettings.MapEffect EffectType { get; set; }
        public List<Point> Points { get; set; } = new List<Point>();
        public Color Color { get; set; }
        public Color SecondaryColor { get; set; }
        public string EntityID { get; set; } = string.Empty;
        public float Radius { get; set; }
        public bool IgnoreLight { get; set; }
    }
}
