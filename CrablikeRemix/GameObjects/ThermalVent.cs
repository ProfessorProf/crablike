using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GoRogue.DiceNotation;

namespace CrablikeRemix.GameObjects
{
    public class ThermalVent : GameObject
    {
        public int Timer { get; set; }

        public ThermalVent(Point position)
            : base(position)
        {
            Timer = Dice.Roll("1d2000");
            Appearance = new ColoredGlyph(Color.White, Color.Black, ':');
        }

        public void ProcessTime()
        {
            Timer--;
            if (Timer <= 0)
            {
                Timer = Dice.Roll("1d300+900");
                EmitSubstance(GameSettings.Substance.Steam, WorldController.Depth == 0 ? 2 : 3);
                if (WorldController.Player.ReceiveMessage(Position, GameSettings.BroadcastType.Dim, "A thermal vent emits a cloud of steam!"))
                    WorldController.Player.Alerted = true;
            }
        }
    }
}
