using CrablikeRemix.Factories;

namespace CrablikeRemix.GameObjects
{
    public class Achievement
    {
        public string ID { get; set; }
        public string Name { get; set; }
        public DateTime? UnlockTime { get; set; }
        public string UnlockPlayerID { get; set; }
        public string UnlockName { get; set; }

        public Achievement(AbilityTemplate template)
        {
            Name = template.name!;
        }
    }
}
