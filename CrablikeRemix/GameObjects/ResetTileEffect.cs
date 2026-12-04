using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using GoRogue.Effects;
using SadConsole.Effects;

namespace CrablikeRemix.GameObjects
{
    public class ResetTileEffect : CellEffectBase
    {
        private Map? _map;
        private Point _position;

        public ResetTileEffect(Map? map, Point position)
        {
            _map = map;
            _position = position;

            // If you use this effect directly (not in a set) make sure you
            // Remove it from the cell when finished
            RemoveOnFinished = true;

            // Since you're using this effect to set the final cell look, you
            // don't want this effect to restore the cell to it's original state
            // You'll need to also set this on the effect set if this is the last effect
            RestoreCellOnRemoved = false;
        }

        public override bool ApplyToCell(ColoredGlyphBase cell, ColoredGlyphBase originalState)
        {
            _map!.DrawTile(_position);
            return true; // true when this effect modified the surface
        }

        public override void Update(TimeSpan delta)
        {
            // Instantly finish this effect. Apply will still run once after this
            IsFinished = true;
        }

        public override ICellEffect Clone() =>
            new ResetTileEffect(null, Point.Zero)
            {
                IsFinished = IsFinished,
                StartDelay = StartDelay,
                CloneOnAdd = CloneOnAdd,
                RemoveOnFinished = RemoveOnFinished,
                RestoreCellOnRemoved = RestoreCellOnRemoved,
                RunEffectOnApply = RunEffectOnApply,
                _timeElapsed = _timeElapsed,
                _map = _map,
                _position = _position,
            };
    }

}
