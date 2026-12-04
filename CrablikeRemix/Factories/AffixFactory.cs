using System;
using CrablikeRemix.GameObjects;
using GoRogue.DiceNotation;
using Newtonsoft.Json;
using ShaiRandom.Generators;

namespace CrablikeRemix.Factories
{
    public class AffixTemplate
    {
        public string? id { get; set; }
        public int priority { get; set; }
        public string? name { get; set; }
        public string[]? options { get; set; }
        public string[]? nameOptions { get; set; }
        public string[]? suppress { get; set; }
        public string? description { get; set; }
        public string? longDescription { get; set; }
        public float weight { get; set; }
        public bool isPrefix { get; set; }
        public bool hasLevel { get; set; }
        public bool isCurse { get; set; }
        public string? level { get; set; }
        public float value { get; set; }
        public string[]? itemTypes { get; set; }
    }

    public static class AffixFactory
    {
        public static string _debugAffix = "";

        private static HashSet<AffixTemplate>? _affixDatabase;

        private static void LoadDatabase()
        {
            if (_affixDatabase == null)
            {
                _affixDatabase = new HashSet<AffixTemplate>();
                using (StreamReader r = new StreamReader("DataFiles/Affixes.json"))
                {
                    string json = r.ReadToEnd();
                    if (json != null)
                    {
                        _affixDatabase = JsonConvert.DeserializeObject<List<AffixTemplate>>(json)!.ToHashSet();
                    }
                }
            }
        }

        private static AffixTemplate? RandomAffixTemplate(HashSet<AffixTemplate> templates)
        {
            var templatesList = templates.ToList();
            var totalWeight = templates.Sum(t => t.weight);
            var weightedRoll = GoRogue.Random.GlobalRandom.DefaultRNG.NextFloat(totalWeight);
            for (int i = 0; i < templates.Count; i++)
            {
                weightedRoll -= templatesList[i].weight;
                if (weightedRoll < 0) return templatesList[i];
            }
            return null;
        }

        public static Affix? NewAffix(Item item, bool curse = true, bool priorityZero = true)
        {
            if (_affixDatabase == null)
            {
                LoadDatabase();
            }

            var usedAffixes = item.Affixes.Select(a => a.ID).ToList();
            var affixes = _affixDatabase!.Where(a => a.itemTypes!.Any(t => item.Type == Utils.StringToItemType(t))).ToHashSet()
                .Where(a => !usedAffixes.Contains(a.id!))
                .Where(a => (priorityZero && a.priority == 0) || (!priorityZero && a.priority > 0))
                .ToHashSet();

            affixes = affixes.Where(a => a.isCurse == curse).ToHashSet();

            if(item.Type == GameSettings.ItemType.Jewelry)
            {
                // Jewelry ascensions never exceed the priority of the intrinsic
                int highestPriority = item.Affixes.Max(a => a.Priority);
                affixes = affixes.Where(a => a.priority <= highestPriority).ToHashSet();
            }

            // Hack - only give Returning to spears
            if (item.Type == GameSettings.ItemType.Weapon && item.SubType != GameSettings.SubType.Spear)
            {
                var returning = affixes.FirstOrDefault(a => a.id == "returning");
                if (returning != null) affixes.Remove(returning);
            }

            if (item.Affixes.Any(a => a.Name == "light"))
            {
                var heavy = affixes.FirstOrDefault(a => a.id == "heavy");
                if (heavy != null) affixes.Remove(heavy);
            }
            if (item.Affixes.Any(a => a.Name == "heavy"))
            {
                var light = affixes.FirstOrDefault(a => a.id == "light");
                if (light != null) affixes.Remove(light);
            }

            var affix = RandomAffixTemplate(affixes);

            if (!string.IsNullOrEmpty(_debugAffix))
            {
                affix = _affixDatabase!.FirstOrDefault(a => a.id == _debugAffix);
            }

            if (affix == null)
            {
                return null;
            }

            return new Affix(affix);
        }

        public static Affix? NewPrefix(Item item, bool cursesAllowed = true)
        {
            if (_affixDatabase == null)
            {
                LoadDatabase();
            }

            var affixes = _affixDatabase!.Where(a => a.itemTypes!.Any(t => item.Type == Utils.StringToItemType(t) && a.isPrefix)).ToHashSet()
                .Where(a => !item.Affixes.Any(aa => aa.ID == a.id)).ToHashSet();

            if (!cursesAllowed)
                affixes = affixes.Where(a => !a.isCurse).ToHashSet();

            // Hack - only give Returning to spears
            if (item.Type == GameSettings.ItemType.Weapon && item.SubType != GameSettings.SubType.Spear)
            {
                var returning = affixes.FirstOrDefault(a => a.id == "returning");
                if (returning != null) affixes.Remove(returning);
            }

            var affix = RandomAffixTemplate(affixes);

            if (!string.IsNullOrEmpty(_debugAffix))
            {
                affix = _affixDatabase!.FirstOrDefault(a => a.id == _debugAffix);
            }

            if (affix == null)
            {
                return null;
            }

            return new Affix(affix);
        }

        public static Affix? NewSuffix(Item item, bool cursesAllowed = true)
        {
            if (_affixDatabase == null)
            {
                LoadDatabase();
            }

            var affixes = _affixDatabase!.Where(a => a.itemTypes!.Any(t => item.Type == Utils.StringToItemType(t) && !a.isPrefix))
                .Where(a => !item.Affixes.Any(aa => aa.ID == a.id)).ToHashSet();

            if (!cursesAllowed)
                affixes = affixes.Where(a => !a.isCurse).ToHashSet();

            var affix = RandomAffixTemplate(affixes);

            if (!string.IsNullOrEmpty(_debugAffix))
            {
                affix = _affixDatabase!.FirstOrDefault(a => a.id == _debugAffix);
            }

            if (affix == null)
            {
                return null;
            }

            return new Affix(affix);
        }

        public static Affix NewAffix(string affixId, string forceOption = "")
        {
            if (_affixDatabase == null)
            {
                LoadDatabase();
            }

            var affixTemplate = _affixDatabase!.FirstOrDefault(a => a.id == affixId);

            if (affixTemplate == null)
            {
                throw new Exception($"Undefined affix '{affixId}'.");
            }

            return new Affix(affixTemplate, forceOption);
        }

        public static AffixTemplate? GetAffixTemplate(string? affixId)
        {
            if (_affixDatabase == null)
            {
                LoadDatabase();
            }
            var affixTemplate = _affixDatabase!.FirstOrDefault(t => t.id == affixId);
            return affixTemplate;
        }
    }
}
