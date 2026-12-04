using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CrablikeRemix.GameObjects
{
    public class Staircase
    {
        public Point Position { get; set; }
        public string? TargetDungeon { get; set; }
        public string TargetFloor { get; set; }
        public GameSettings.StairDirections Direction { get; set; }
        public string? Description { get; set; }

        public Staircase()
        {
            Position = new Point();
            TargetDungeon = null;
            TargetFloor = string.Empty;
        }

        public Staircase(StaircaseData staircaseData)
        {
            Position = (staircaseData.X, staircaseData.Y);
            TargetDungeon = staircaseData.TargetDungeon;
            TargetFloor = staircaseData.TargetFloor;
            Description = staircaseData.Description;
            Direction = staircaseData.Direction == "up" ? GameSettings.StairDirections.Up : GameSettings.StairDirections.Down;
        }

        public Staircase(Point position, string? targetDungeon, string targetFloor, GameSettings.StairDirections direction)
        {
            Position = position;
            TargetDungeon = targetDungeon;
            TargetFloor = targetFloor;
            Direction = direction;
        }
    }
}
