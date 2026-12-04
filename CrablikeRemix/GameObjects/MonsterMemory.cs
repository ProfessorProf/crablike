using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CrablikeRemix.GameObjects
{
    public class MonsterMemory
    {
        public int Kills { get; set; }
        public List<string> Memories { get; set; } = new List<string>();
        public bool Complete;
    }
}
