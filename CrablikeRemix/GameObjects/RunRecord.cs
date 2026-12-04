using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace CrablikeRemix.GameObjects
{
    public class RunRecord
    {
        public string PlayerName { get; set; }
        public string Epitaph { get; set; }
        public int Score { get; set; }
        [JsonIgnore]
        public bool IsLatest { get; set; }

        public RunRecord()
        {
            PlayerName = string.Empty;
            Epitaph = string.Empty;
        }

        public RunRecord(Player player)
        {
            PlayerName = $"{player.Name}, L{player.GetAttr("level")} {player.PlayerClass}";
            Epitaph = string.IsNullOrEmpty(player.Epitaph) ? "escaped the dungeon alive" : player.Epitaph;
            Score = player.GetScore();
            IsLatest = true;
        }
    }
}
