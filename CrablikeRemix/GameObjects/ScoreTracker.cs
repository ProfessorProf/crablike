using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static GameSettings;

namespace CrablikeRemix.GameObjects
{
    public class ScoreTracker
    {
        public EndingState EndingState { get; set; }
        public ScoreState ScoreState { get; set; }
        public int ScoreSnapshot { get; set; }
        public HashSet<string> ScoredFloors { get; set; }
        public HashSet<string> Bounties { get; set; }

        public ScoreTracker()
        {
            ScoredFloors = new HashSet<string>();
            Bounties = new HashSet<string>();
            ScoreState = ScoreState.Normal;
            EndingState = EndingState.None;
            ScoreSnapshot = -1;
        }

        public ScoreTracker(ScoreTrackerData data)
        {
            ScoredFloors = data.ScoredFloors.ToHashSet();
            Bounties = data.Bounties.ToHashSet();
            ScoreSnapshot = data.ScoreSnapshot;

            switch (data.EndingState)
            {
                case "normal":
                    EndingState = EndingState.Normal;
                    break;
                case "true":
                    EndingState = EndingState.True;
                    break;
                default:
                    EndingState = EndingState.None;
                    break;
            }

            switch (data.ScoreState)
            {
                case "reverted":
                    ScoreState = ScoreState.Reverted;
                    break;
                case "revived":
                    ScoreState = ScoreState.Revived;
                    break;
                default:
                    ScoreState = ScoreState.Normal;
                    break;
            }
        }

        public int GetScore(int gold)
        {
            int score = ScoredFloors.Count * 100;
            score += Bounties.Count * 100;
            score += (int)Math.Pow(gold, 0.7d);

            if (ScoreSnapshot > -1) score = ScoreSnapshot;

            if (EndingState == EndingState.Normal) score *= 2;
            if (EndingState == EndingState.True) score *= 3;

            if (ScoreState == ScoreState.Reverted) score /= 10;
            if (ScoreState == ScoreState.Revived) score = 0;

            return score;
        }
    }
}
