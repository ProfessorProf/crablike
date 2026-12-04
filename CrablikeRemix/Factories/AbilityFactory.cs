using System;
using CrablikeRemix.GameObjects;
using GoRogue.DiceNotation;
using Newtonsoft.Json;
using ShaiRandom.Generators;

namespace CrablikeRemix.Factories
{
    public class AbilityTemplate
    {
        public string? name { get; set; }
        public int energyCost { get; set; }
        public int difficulty { get; set; }
        public string? description { get; set; }
        public string? target { get; set; }
        public string? type { get; set; }
        public bool isFriendly { get; set; }
        public bool showDamage { get; set; }
        public bool isPlayer { get; set; }
    }

    public static class AbilityFactory
    {
        private static HashSet<AbilityTemplate>? _abilityDatabase;

        private static string? _debugAbility = "";

        private static void LoadDatabase()
        {
            if (_abilityDatabase == null)
            {
                _abilityDatabase = new HashSet<AbilityTemplate>();
                using (StreamReader r = new StreamReader("DataFiles/Abilities.json"))
                {
                    string json = r.ReadToEnd();
                    if (json != null)
                    {
                        _abilityDatabase = JsonConvert.DeserializeObject<List<AbilityTemplate>>(json)!.ToHashSet();
                    }
                }
            }
        }

        public static Ability NewAbility(string abilityName)
        {
            if (_abilityDatabase == null)
            {
                LoadDatabase();
            }

            var ability = _abilityDatabase!.FirstOrDefault(a => a.name == abilityName);

            if (ability == null)
            {
                throw new Exception($"Undefined ability '{abilityName}'.");
            }

            return new Ability(ability);
        }

        public static List<Ability> DraftAbilities(Player player)
        {
            if (_abilityDatabase == null)
            {
                LoadDatabase();
            }

            var spells = new List<Ability>();

            for (int i = 0; i < 3; i++)
            {
                int maxDifficulty = (int)player.GetAttr("molt") * 2 + 1;
                var availableSpells = _abilityDatabase!.Where(a => !player.Abilities.Any(aa => aa.Name == a.name)
                    && !spells.Any(aa => aa.Name == a.name)
                    && a.isPlayer && a.type == "magic"
                    && a.difficulty <= maxDifficulty).ToList();

                if (availableSpells.Count == 0)
                {
                    break;
                }

                var spellTemplate = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(availableSpells);

                if (!string.IsNullOrEmpty(_debugAbility))
                {
                    spellTemplate = _abilityDatabase!.First(t => t.name == _debugAbility);
                }

                // Make ability
                var ability = new Ability(spellTemplate);
                if (ability != null)
                {
                    spells.Add(ability);
                }
            }

            return spells;
        }

        public static AbilityTemplate? GetAbilityTemplate(string abilityName)
        {
            if (_abilityDatabase == null)
            {
                LoadDatabase();
            }

            var ability = _abilityDatabase!.FirstOrDefault(a => a.name == abilityName);

            return ability;
        }
    }
}
