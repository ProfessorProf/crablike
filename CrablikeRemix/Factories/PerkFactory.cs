using System;
using CrablikeRemix.GameObjects;
using GoRogue.DiceNotation;
using Newtonsoft.Json;
using ShaiRandom.Generators;

namespace CrablikeRemix.Factories
{
    public class PerkTemplate
    {
        public string? id { get; set; }
        public string? name { get; set; }
        public int maxLevel { get; set; }
        public string[]? description { get; set; }
    }

    public static class PerkFactory
    {
        private static HashSet<PerkTemplate>? _PerkDatabase;

        private static string? _debugPerk = "";

        private static void LoadDatabase()
        {
            if (_PerkDatabase == null)
            {
                _PerkDatabase = new HashSet<PerkTemplate>();
                using (StreamReader r = new StreamReader("DataFiles/Perks.json"))
                {
                    string json = r.ReadToEnd();
                    if (json != null)
                    {
                        _PerkDatabase = JsonConvert.DeserializeObject<List<PerkTemplate>>(json)!.ToHashSet();
                    }
                }
            }
        }

        public static List<Perk> NewPerks(Player player)
        {
            if (_PerkDatabase == null)
            {
                LoadDatabase();
            }

            var perks = new List<Perk>();

            for (int i = 0; i < 3; i++)
            {
                var availablePerks = _PerkDatabase!.Where(p => (!player.Perks.Any(pp => pp.ID == p.id) || player.Perks.First(pp => pp.ID == p.id).Level < p.maxLevel)
                    && !perks.Any(pp => pp.ID == p.id)).ToList();

                if (availablePerks.Count == 0)
                {
                    break;
                }

                var PerkTemplate = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(availablePerks);

                if (!string.IsNullOrEmpty(_debugPerk))
                {
                    PerkTemplate = _PerkDatabase!.First(t => t.id == _debugPerk);
                }

                // Make Perk
                var perk = new Perk(PerkTemplate!);
                if (perk != null)
                {
                    perks.Add(perk);
                }
            }

            return perks;
        }


        public static Perk? NewPerk(string perkId)
        {
            if (_PerkDatabase == null)
            {
                LoadDatabase();
            }

            var perk = _PerkDatabase!.FirstOrDefault(p => p.id == perkId);

            if (perk == null) return null;

            return new Perk(perk);
        }
    }
}
