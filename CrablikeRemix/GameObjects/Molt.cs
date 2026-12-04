using CrablikeRemix.Factories;

namespace CrablikeRemix.GameObjects
{
    public class Molt
    {
        public string? Name { get; set; }
        public string? ClassName { get; set; }
        public int MoltRank { get; set; }
        public string? Trait { get; set; }
        public string? Ability { get; set; }
        public string? Message { get; set; }
        public string? Description { get; set; }

        public Molt(MoltTemplate template)
        {
            Name = template.name;
            ClassName = template.className;
            MoltRank = template.moltRank;
            Trait = template.trait;
            Ability = template.ability;
            Message = template.message;
            Description = template.description;
        }
    }
}
