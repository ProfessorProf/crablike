using CrablikeRemix.Factories;

namespace CrablikeRemix.GameObjects
{
    public class Ability
    {
        public string Name { get; set; }
        public int EnergyCost { get; set; }
        public int Difficulty { get; set; }
        public string? Description { get; set; }
        public GameSettings.AbilityTarget Target { get; set; }
        public GameSettings.AbilityType Type { get; set; }
        public bool IsFriendly { get; set; }
        public bool ShowDamage { get; set; }

        public Ability(AbilityTemplate template)
        {
            Name = template.name!;
            EnergyCost = template.energyCost;
            Description = template.description;
            IsFriendly = template.isFriendly;
            ShowDamage = template.showDamage;
            Difficulty = template.difficulty;

            if (template.target != null)
            {
                if (template.target == "none")
                {
                    Target = GameSettings.AbilityTarget.None;
                }
                else if (template.target == "direction")
                {
                    Target = GameSettings.AbilityTarget.Direction;
                }
                else if (template.target == "ranged")
                {
                    Target = GameSettings.AbilityTarget.Ranged;
                }
            }

            if (template.type == "melee")
            {
                Type = GameSettings.AbilityType.Melee;
            }
            else if (template.type == "ranged")
            {
                Type = GameSettings.AbilityType.Ranged;
            }
            else if (template.type == "magic")
            {
                Type = GameSettings.AbilityType.Magic;
            }
            else
            {
                Type = GameSettings.AbilityType.None;
            }
        }
    }
}
