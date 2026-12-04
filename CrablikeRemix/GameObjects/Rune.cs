using CrablikeRemix.Factories;

namespace CrablikeRemix.GameObjects
{
    public class Rune
    {
        public string Name { get; set; }
        public string Description { get; set; } = string.Empty;

        public Rune(RuneTemplate template)
        {
            Name = template.name;
            Description = template.description;
        }
    }
}
