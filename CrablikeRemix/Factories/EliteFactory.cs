using System;
using CrablikeRemix.GameObjects;
using GoRogue.DiceNotation;
using Newtonsoft.Json;
using ShaiRandom.Generators;

namespace CrablikeRemix.Factories
{
    public class EliteTemplate
    {
        public string? name { get; set; }
        public bool isPrefix { get; set; }
        public string? trait { get; set; }
        public string? ability { get; set; }
    }

    public static class EliteFactory
    {
        private static HashSet<EliteTemplate>? _eliteDatabase;

        private static string? _debugPrefix = "";

        private static void LoadDatabase()
        {
            if (_eliteDatabase == null)
            {
                _eliteDatabase = new HashSet<EliteTemplate>();
                using (StreamReader r = new StreamReader("DataFiles/Elites.json"))
                {
                    string json = r.ReadToEnd();
                    if (json != null)
                    {
                        _eliteDatabase = JsonConvert.DeserializeObject<List<EliteTemplate>>(json)!.ToHashSet();
                    }
                }
            }
        }

        public static Entity PromoteToElite(Entity entity)
        {
            if (_eliteDatabase == null)
            {
                LoadDatabase();
            }

            var prefixes = _eliteDatabase!.Where(a => a.isPrefix).ToList();
            var suffixes = _eliteDatabase!.Where(a => !a.isPrefix).ToList();

            if(!string.IsNullOrEmpty(_debugPrefix))
            {
                prefixes = prefixes.Where(p => p.name ==  _debugPrefix).ToList();
            }

            var prefixTemplate = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(prefixes);
            var suffixTemplate = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(suffixes);

            if (prefixTemplate == null || suffixTemplate == null)
            {
                throw new Exception($"Couldn't find an elite template.");
            }

            if (!string.IsNullOrEmpty(prefixTemplate.trait))
            {
                bool addTrait = true;
                switch (prefixTemplate.trait)
                {
                    case "heatDamage":
                        if (entity.HasTrait("heatDamage") || entity.HasTrait("coldDamage") || entity.HasTrait("saltDamage"))
                        {
                            addTrait = false;
                        }
                        break;
                    case "coldDamage":
                        if (entity.HasTrait("heatDamage") || entity.HasTrait("shockDamage") || entity.HasTrait("saltDamage"))
                        {
                            addTrait = false;
                        }
                        break;
                    case "shockDamage":
                        if (entity.HasTrait("coldDamage") || entity.HasTrait("heatDamage") || entity.HasTrait("saltDamage"))
                        {
                            addTrait = false;
                        }
                        break;
                    case "saltDamage":
                        if (entity.HasTrait("coldDamage") || entity.HasTrait("heatDamage") || entity.HasTrait("shockDamage"))
                        {
                            addTrait = false;
                        }
                        break;
                    case "damageUp":
                        addTrait = false;
                        entity.SetAttr("strength", entity.GetAttr("strength") + 1);
                        break;
                    case "randomSpell":
                        addTrait = false;
                        string[] spells = new string[] { "heatBolt", "coldBolt", "saltBolt" };
                        var spell = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(spells);
                        entity.Abilities.Add(AbilityFactory.NewAbility(spell));
                        entity.AbilityRate = Math.Max(entity.AbilityRate, 25);

                        break;
                }

                if (addTrait)
                {
                    entity.AddTrait(prefixTemplate.trait);
                }
            }

            if(!string.IsNullOrEmpty(prefixTemplate.ability))
            {
                entity.Abilities.Add(AbilityFactory.NewAbility(prefixTemplate.ability));
                entity.AbilityRate = Math.Max(entity.AbilityRate, 25);
            }

            entity.AddTrait("elite");
            entity.SetAttr("maxHealth", entity.GetMaxHealth());
            entity.SetAttr("health", entity.GetMaxHealth());
            entity.SetAttr("level", entity.GetAttr("level") + 1);
            entity.SetAttr("experience", entity.GetAttr("experience") * 3);

            int count = Dice.Roll("1d3");
            for (int i = 0; i < count; i++)
            {
                var item = ItemFactory.NewItem(entity.Threat, entity.Position, entity.Map!, 0);
                if(item != null) entity.AddItem(item);
            }
            var niceItem = ItemFactory.NewItem(entity.Threat, entity.Position, entity.Map!, 20);
            if (niceItem != null) entity.AddItem(niceItem);

            entity.UniqueName = $"{prefixTemplate.name} {suffixTemplate.name}";
            entity.Appearance.Background = Color.DarkViolet * 0.88f;

            return entity;
        }

        public static EliteTemplate? GetEliteTemplate(string eliteName)
        {
            if (_eliteDatabase == null)
            {
                LoadDatabase();
            }

            var elite = _eliteDatabase!.FirstOrDefault(a => a.name == eliteName);

            return elite;
        }
    }
}
