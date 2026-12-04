using System;
using CrablikeRemix.GameObjects;
using GoRogue.DiceNotation;
using GoRogue.GameFramework;
using Newtonsoft.Json;
using ShaiRandom.Generators;
using static GameSettings;

namespace CrablikeRemix.Factories
{
    public class ItemTemplate
    {
        public string? name { get; set; }
        public string? plural { get; set; }
        public string? unidentified { get; set; }
        public string? unidentifiedPlural { get; set; }
        public string? uniqueName { get; set; }
        public int depth { get; set; }
        public string? type { get; set; }
        public string? subType { get; set; }
        public string? token { get; set; }
        public string? color { get; set; }
        public string? material { get; set; }
        public string? damageDice { get; set; }
        public string? damageBonus { get; set; }
        public string? accuracyBonus { get; set; }
        public string? rangedAccuracy { get; set; }
        public string? rangedDamage { get; set; }
        public string? magicDamageBonus { get; set; }
        public string? magicAccuracyBonus { get; set; }
        public string? magicResistanceBonus { get; set; }
        public string? deflectBonus { get; set; }
        public string? guardBonus { get; set; }
        public string[]? traits { get; set; }
        public string? description { get; set; }
        public string? longDescription { get; set; }
        public string? effectDescription { get; set; }
        public float spawnWeight { get; set; }
        public int weight { get; set; }
        public int satiation { get; set; }
        public int value { get; set; }
        public int score { get; set; }
        public bool buyable { get; set; }
        public string[]? affixes { get; set; }
        public string? forceOption { get; set; }
    }

    public static class ItemFactory
    {
        private static HashSet<ItemTemplate>? _ItemDatabase;

        private static string? _debugItem = "";
        private static string? _debugArtifact = "";

        private static readonly Dictionary<ItemType, float> _itemWeights = new Dictionary<ItemType, float>()
        {
            { ItemType.Weapon, 1 },
            { ItemType.Armor, 0.5f },
            { ItemType.Offhand, 0.75f },
            { ItemType.Mask, 0.5f },
            { ItemType.Gold, 0.75f },
            { ItemType.Food, 0.1f },
            { ItemType.Runeshell, 0.75f },
            { ItemType.Potion, 0.75f },
            { ItemType.Jewelry, 0.1f },
            { ItemType.Charm, 0.05f },
            { ItemType.Lightpearl, 0.05f },
            { ItemType.Runepearl, 0.03f },
            { ItemType.Key, 0.1f },
        };

        private static readonly Dictionary<ItemType, float> _greatItemWeights = new Dictionary<ItemType, float>()
        {
            { ItemType.Weapon, 1 },
            { ItemType.Armor, 0.5f },
            { ItemType.Offhand, 1 },
            { ItemType.Mask, 0.5f },
            { ItemType.Jewelry, 0.1f },
            { ItemType.Charm, 0.05f },
            { ItemType.Runepearl, 0.05f },
            { ItemType.Lightpearl, 0.05f }
        };

        public static void InitializeDatabase()
        {
            _ItemDatabase = new HashSet<ItemTemplate>();
            using (StreamReader r = new StreamReader("DataFiles/Items.json"))
            {
                string json = r.ReadToEnd();
                if (json != null)
                {
                    _ItemDatabase = JsonConvert.DeserializeObject<List<ItemTemplate>>(json)!.ToHashSet();
                }
            }

            // Shuffle the names of unid'd runeshells
            var runeshells = _ItemDatabase.Where(i => i.type == "runeshell").ToList();
            for (int i = 0; i < runeshells.Count; i++)
            {
                var rune = runeshells[i];
                var targetId = Dice.Roll($"{i}+1d{runeshells.Count - i}-1");
                string unidName = rune.unidentified!;
                string unidPluralName = rune.unidentifiedPlural!;
                string color = rune.color!;
                runeshells[i].unidentified = runeshells[targetId].unidentified;
                runeshells[i].unidentifiedPlural = runeshells[targetId].unidentifiedPlural;
                runeshells[i].color = runeshells[targetId].color;
                runeshells[targetId].unidentified = unidName;
                runeshells[targetId].unidentifiedPlural = unidPluralName;
                runeshells[targetId].color = color;
            }

            // Shuffle the names of unid'd potions
            var potions = _ItemDatabase.Where(i => i.type == "potion").ToList();
            for (int i = 0; i < potions.Count; i++)
            {
                if (potions[i].traits!.Any(t => t.Equals("fixedAppearance"))) continue;

                var potion = potions[i];
                var targetId = Dice.Roll($"{i}+1d{potions.Count - i}-1");
                while (potions[targetId].traits!.Any(t => t.Equals("fixedAppearance")))
                {
                    targetId = Dice.Roll($"{i}+1d{potions.Count - i}-1");
                }
                string unidName = potion.unidentified!;
                string unidPluralName = potion.unidentifiedPlural!;
                string color = potion.color!;
                potions[i].unidentified = potions[targetId].unidentified;
                potions[i].unidentifiedPlural = potions[targetId].unidentifiedPlural;
                potions[i].color = potions[targetId].color;
                potions[targetId].unidentified = unidName;
                potions[targetId].unidentifiedPlural = unidPluralName;
                potions[targetId].color = color;
            }

            // Shuffle the names of unid'd charms
            var charms = _ItemDatabase.Where(i => i.type == "charm").ToList();
            for (int i = 0; i < charms.Count; i++)
            {
                var charm = charms[i];
                var targetId = Dice.Roll($"{i}+1d{charms.Count - i}-1");
                string unidName = charm.unidentified!;
                string unidPluralName = charm.unidentifiedPlural!;
                string color = charm.color!;
                charms[i].unidentified = charms[targetId].unidentified;
                charms[i].unidentifiedPlural = charms[targetId].unidentifiedPlural;
                charms[i].color = charms[targetId].color;
                charms[targetId].unidentified = unidName;
                charms[targetId].unidentifiedPlural = unidPluralName;
                charms[targetId].color = color;
            }

            // Shuffle the names of unid'd runepearls
            var runepearls = _ItemDatabase.Where(i => i.type == "runepearl").ToList();
            for (int i = 0; i < runepearls.Count; i++)
            {
                var runepearl = runepearls[i];
                var targetId = Dice.Roll($"{i}+1d{runepearls.Count - i}-1");
                string unidName = runepearl.unidentified!;
                string unidPluralName = runepearl.unidentifiedPlural!;
                string color = runepearl.color!;
                runepearls[i].unidentified = runepearls[targetId].unidentified;
                runepearls[i].unidentifiedPlural = runepearls[targetId].unidentifiedPlural;
                runepearls[i].color = runepearls[targetId].color;
                runepearls[targetId].unidentified = unidName;
                runepearls[targetId].unidentifiedPlural = unidPluralName;
                runepearls[targetId].color = color;
            }

            // Shuffle the names of unid'd jewelry
            var bands = _ItemDatabase.Where(i => i.type == "jewelry").ToList();
            for (int i = 0; i < bands.Count; i++)
            {
                if (bands[i].traits!.Any(t => t.Equals("fixedAppearance"))) continue;
                var band = bands[i];
                var targetId = Dice.Roll($"{i}+1d{bands.Count - i}-1");
                while (bands[targetId].traits!.Any(t => t.Equals("fixedAppearance")))
                {
                    targetId = Dice.Roll($"{i}+1d{bands.Count - i}-1");
                }
                string unidName = band.unidentified!;
                string unidPluralName = band.unidentifiedPlural!;
                string color = band.color!;
                bands[i].unidentified = bands[targetId].unidentified;
                bands[i].unidentifiedPlural = bands[targetId].unidentifiedPlural;
                bands[i].color = bands[targetId].color;
                bands[targetId].unidentified = unidName;
                bands[targetId].unidentifiedPlural = unidPluralName;
                bands[targetId].color = color;
            }
        }

        private static void LoadDatabase()
        {
            if (_ItemDatabase == null)
            {
                InitializeDatabase();
            }
        }

        private static ItemType RandomItemType(bool forceEquipment = false)
        {
            var typesList = forceEquipment ? _greatItemWeights.Keys.ToList() : _itemWeights.Keys.ToList();
            var totalWeight = typesList.Sum(t => _itemWeights[t]);
            var weightedRoll = GoRogue.Random.GlobalRandom.DefaultRNG.NextFloat(totalWeight);
            for (int i = 0; i < typesList.Count; i++)
            {
                weightedRoll -= forceEquipment ? _greatItemWeights[typesList[i]] : _itemWeights[typesList[i]];
                if (weightedRoll < 0) return typesList[i];
            }
            return ItemType.Gold;
        }

        private static float AdjustedSpawnWeight(ItemTemplate itemTemplate, string materialFocus)
        {
            float weight = itemTemplate.spawnWeight;

            if (!string.IsNullOrEmpty(materialFocus) && itemTemplate.material == materialFocus)
            {
                weight *= 10;
            }

            return weight;
        }

        private static ItemTemplate? RandomItemTemplate(HashSet<ItemTemplate> templates, string materialFocus)
        {
            var templatesList = templates.ToList();
            var totalWeight = templates.Sum(t => AdjustedSpawnWeight(t, materialFocus));
            var weightedRoll = GoRogue.Random.GlobalRandom.DefaultRNG.NextFloat(totalWeight);
            for (int i = 0; i < templates.Count; i++)
            {
                weightedRoll -= AdjustedSpawnWeight(templatesList[i], materialFocus);
                if (weightedRoll < 0) return templatesList[i];
            }
            return null;
        }

        public static Item? NewItem(int depth, Point position, GameObjects.Map map, int quality, string materialFocus = "", bool forceOOD = false)
        {
            if (_ItemDatabase == null)
            {
                LoadDatabase();
            }

            var availableItems = new HashSet<ItemTemplate>();

            // Determine item type
            var itemType = RandomItemType(quality > 0);

            if (materialFocus == "pearl" && Dice.Roll("1d20") <= 10)
            {
                itemType = ItemType.Lightpearl;
            }

            // Is this an OOD Item?
            int oodItemRoll = Dice.Roll("1d20");
            if (oodItemRoll == 1 || forceOOD)
            {
                availableItems = _ItemDatabase!.Where(t => t.depth > depth && t.depth <= Math.Max(depth + 3, depth * 1.5)
                    && Utils.StringToItemType(t.type!) == itemType
                    && !t.traits!.Contains("artifact")).ToHashSet();
            }

            if (availableItems.Count == 0)
            {
                availableItems = _ItemDatabase!.Where(t => t.depth <= depth
                    && Utils.StringToItemType(t.type!) == itemType
                    && !t.traits!.Contains("artifact")).ToHashSet();
            }

            if (availableItems.Count == 0)
            {
                // This should never happen
                return null;
            }

            int curseChance = WorldController.Depth < 4 ? 1 : 3;
            bool cursed = Dice.Roll("1d100") <= curseChance && quality == 0;

            int itemQuality = Dice.Roll($"1d100+{depth * 2}+{quality}-86");
            if (itemQuality > 80) itemQuality = 80;
            int itemRank = (int)Math.Ceiling(itemQuality / 20d);
            itemRank = Math.Max(0, Math.Min(4, itemRank));

            if (itemRank > 0) availableItems = availableItems.Where(a => a.traits == null || !a.traits.Contains("noMagic")).ToHashSet();

            var itemTemplate = RandomItemTemplate(availableItems, materialFocus);

            if (itemTemplate == null)
            {
                return null;
            }

            if (!string.IsNullOrEmpty(_debugItem))
            {
                itemTemplate = _ItemDatabase!.First(t => t.name == _debugItem);
            }

            if(itemTemplate.traits != null && itemTemplate.traits.Contains("magic"))
            {
                itemRank = Math.Min(itemRank + 1, 4);
            }

            // Make Item
            var item = new Item(itemTemplate!, position, depth);

            if (itemTemplate.name == "gold")
            {
                item.Quantity = Dice.Roll($"{Math.Ceiling(Math.Max(depth / 2.0f, 1))}d10");

                if (WorldController.Player.Rune != null && WorldController.Player.Rune.Name == "Ascetic")
                {
                    item.Quantity = (int)Math.Floor(item.Quantity * 0.75f);
                }
            }
            item.Map = map;

            if (item.Type == ItemType.Weapon ||
                item.Type == ItemType.Armor ||
                item.Type == ItemType.Offhand ||
                item.Type == ItemType.Mask ||
                item.Type == ItemType.Jewelry)
            {
                // Determine item quality
                if ((depth >= 15 && Dice.Roll("1d1000") <= ARTIFACT_RATE + quality) || !string.IsNullOrEmpty(_debugArtifact))
                {
                    var artifact = NewArtifact(depth, position, map);
                    if (artifact != null)
                        item = artifact;
                }
                else
                {
                    if (item.Type == ItemType.Jewelry) itemRank--;
                    AscendItem(item, cursed, itemRank, depth);
                }
            }

            if (item.Quantity == 0)
            {
                return null;
            }

            return item;
        }

        public static Item? NewShopItem(int depth, Point position, GameObjects.Map map)
        {
            if (_ItemDatabase == null)
            {
                LoadDatabase();
            }

            var availableItems = new HashSet<ItemTemplate>();
            // Determine item type
            var itemType = RandomItemType();
            while (itemType == ItemType.Gold)
            {
                itemType = RandomItemType();
            }

            // Is this an OOD Item?
            int oodItemRoll = Dice.Roll("1d20");
            if (oodItemRoll <= 2)
            {
                availableItems = _ItemDatabase!.Where(t => t.depth > depth && t.depth <= Math.Max(depth + 3, depth * 1.5)
                    && Utils.StringToItemType(t.type!) == itemType
                    && t.buyable
                    && !t.traits!.Contains("artifact")).ToHashSet();
            }

            if (availableItems.Count == 0)
            {
                availableItems = _ItemDatabase!.Where(t => t.depth <= depth
                    && Utils.StringToItemType(t.type!) == itemType
                    && t.buyable
                    && !t.traits!.Contains("artifact")).ToHashSet();
            }

            if (availableItems.Count == 0)
            {
                // This should never happen
                return null;
            }

            var ItemTemplate = RandomItemTemplate(availableItems, "");

            if (!string.IsNullOrEmpty(_debugItem))
            {
                ItemTemplate = _ItemDatabase!.First(t => t.name == _debugItem);
            }

            // Make Item
            var item = new Item(ItemTemplate!, position, depth);
            if (ItemTemplate!.name == "gold")
            {
                item.Quantity = Dice.Roll($"{Math.Ceiling(Math.Max(depth, 1) / 2.0f)}d10");

                if (WorldController.Player.Rune != null && WorldController.Player.Rune.Name == "Ascetic")
                {
                    item.Quantity = (int)Math.Floor(item.Quantity * 0.75f);
                }
            }

            // Is this a magic Item?
            int magicItemRoll = Dice.Roll("1d20");
            if (oodItemRoll <= 4 && depth > 9)
            {
                int itemQuality = Dice.Roll($"1d100+{depth * 2}") - 86;
                if (item.HasTrait("magic")) itemQuality += 20;
                int itemRank = (int)(Math.Ceiling(itemQuality / 20d) + 1);
                itemRank = Math.Max(0, Math.Min(4, itemRank));

                AscendItem(item, false, itemRank, depth);
            }

            item.Map = map;

            if (item.Quantity == 0)
            {
                return null;
            }

            return item;
        }

        public static Item? NewArtifact(int depth, Point position, GameObjects.Map map)
        {
            if (_ItemDatabase == null)
            {
                LoadDatabase();
            }

            var availableItems = new HashSet<ItemTemplate>();

            // Is this an OOD Item?
            int oodItemRoll = Dice.Roll("1d10");
            if (oodItemRoll == 1)
            {
                availableItems = _ItemDatabase!.Where(t => t.depth > depth && t.depth <= Math.Max(depth + 3, depth * 1.5)
                    && t.traits!.Contains("artifact")
                    && !WorldController.GeneratedArtifacts.Contains(t.uniqueName!)).ToHashSet();
            }

            if (availableItems.Count == 0)
            {
                availableItems = _ItemDatabase!.Where(t => t.depth <= depth
                    && t.traits!.Contains("artifact")
                    && !WorldController.GeneratedArtifacts.Contains(t.uniqueName!)).ToHashSet();
            }

            if (availableItems.Count == 0)
            {
                // No spawnable artifacts
                return null;
            }

            var itemTemplate = RandomItemTemplate(availableItems, string.Empty);

            if (!string.IsNullOrEmpty(_debugArtifact))
            {
                itemTemplate = _ItemDatabase!.First(t => t.uniqueName == _debugArtifact);
            }

            if (itemTemplate == null) return null;

            // Make Item
            var item = new Item(itemTemplate!, position, depth);
            if (itemTemplate.name == "gold")
            {
                item.Quantity = Dice.Roll($"{Math.Ceiling(Math.Max(depth / 2.0f, 1))}d10");

                if (WorldController.Player.Rune != null && WorldController.Player.Rune.Name == "Ascetic")
                {
                    item.Quantity = (int)Math.Floor(item.Quantity * 0.75f);
                }
            }
            item.Map = map;

            WorldController.GeneratedArtifacts.Add(item.UniqueName!);
            return item;
        }

        public static Item? NewItem(string? name, Point position, GameObjects.Map map)
        {
            if (_ItemDatabase == null)
            {
                LoadDatabase();
            }

            var depth = map != null ? map.ThreatLevel : 1;

            if (string.IsNullOrEmpty(name)) return null;

            var itemTemplate = _ItemDatabase!.FirstOrDefault(t => t.name == name);

            if (itemTemplate == null) return null;
            var item = new Item(itemTemplate!, position, depth);
            if (item.Type == ItemType.Gold)
            {
                item.Quantity = Dice.Roll($"{Math.Max(depth, 1)}d10");

                if (WorldController.Player.Rune != null && WorldController.Player.Rune.Name == "Ascetic")
                {
                    item.Quantity = (int)Math.Floor(item.Quantity * 0.75f);
                }
            }
            item.Map = map;

            if (item.Quantity == 0)
            {
                return null;
            }

            return item;
        }

        public static Item? NewItem(string? name, Point position)
        {
            if (_ItemDatabase == null)
            {
                LoadDatabase();
            }

            if (string.IsNullOrEmpty(name)) return null;

            var depth = WorldController.CurrentMap != null ? WorldController.CurrentMap.ThreatLevel : 1;

            var itemTemplate = _ItemDatabase!.FirstOrDefault(t => t.name == name);

            if (itemTemplate == null) return null;
            var item = new Item(itemTemplate!, position, depth);
            if (item.Name == "gold")
            {
                item.Quantity = Dice.Roll($"{Math.Floor(Math.Max(depth, 1) / 2.0f)}d10");

                if (WorldController.Player.Rune != null && WorldController.Player.Rune.Name == "Ascetic")
                {
                    item.Quantity = (int)Math.Floor(item.Quantity * 0.75f);
                }
            }

            if (item.Quantity == 0)
            {
                return null;
            }

            return item;
        }

        public static ItemTemplate? GetItemTemplate(string? name)
        {
            if (_ItemDatabase == null)
            {
                LoadDatabase();
            }
            var itemTemplate = _ItemDatabase!.FirstOrDefault(t => t.name == name);
            return itemTemplate;
        }

        public static void AscendItem(Item item, bool curse, int rank, int depth)
        {
            var intrinsic = item.Affixes.FirstOrDefault(a => a.IsIntrinsic);

            if (rank > 4)
            {
                throw new Exception("Rank is too high");
            }
            if(rank == 0)
            {
                if(Dice.Roll("1d100") <= 10)
                {
                    double affixQuality = Dice.Roll($"1d100+{depth * 2}") - 86;
                    int affixRank = (int)(Math.Ceiling(affixQuality / 20) + 1);
                    affixRank = Math.Max(1, Math.Min(5, affixRank));

                    var affix = AffixFactory.NewAffix(item, curse, true);
                    if (affix != null)
                    {
                        affix.Rank = affixRank;
                        switch (affix.ID)
                        {
                            case "masterwork":
                                item.AccuracyBonus += Dice.Roll($"1d3+{affixRank}");
                                item.DamageBonus += Dice.Roll($"1d2-1+{affixRank}");
                                break;
                            case "savage":
                                item.AccuracyBonus -= Dice.Roll("1d3");
                                item.DamageBonus += Dice.Roll($"1d4+{affixRank + 1}");
                                break;
                            case "ethereal":
                                item.MagicDamage += Dice.Roll($"1d4+{affixRank}");
                                item.MagicAccuracy += Dice.Roll($"1d{affixRank + 2}-1");
                                item.MagicResistance += Dice.Roll($"1d{affixRank + 2}-1");
                                break;
                            case "dull":
                                item.AccuracyBonus -= 1;
                                item.DamageBonus -= Dice.Roll($"1d3+1");
                                break;
                            case "lowQuality":
                                item.DeflectBonus = Math.Max(item.DeflectBonus - Dice.Roll("1d3"), 0);
                                item.GuardBonus = Math.Max(item.GuardBonus - Dice.Roll("1d3"), 0);
                                break;
                        }

                        item.Affixes.Add(affix);
                    }
                }
            } 
            else
            {
                for (int i = 0; i < rank; i++)
                {
                    double affixQuality = Dice.Roll($"1d100+{depth * 2}") - 86;
                    int affixRank = (int)(Math.Ceiling(affixQuality / 20) + 1);
                    affixRank = Math.Max(1, Math.Min(5, affixRank));

                    var affix = AffixFactory.NewAffix(item, curse, false);
                    if (affix != null)
                    {
                        affix.Rank = affixRank;
                        switch (affix.ID)
                        {
                            case "masterwork":
                                item.AccuracyBonus += Dice.Roll($"1d3+{affixRank}");
                                item.DamageBonus += Dice.Roll($"1d2-1+{affixRank}");
                                break;
                            case "savage":
                                item.AccuracyBonus -= Dice.Roll("1d3");
                                item.DamageBonus += Dice.Roll($"1d4+{affixRank + 1}");
                                break;
                            case "ethereal":
                                item.MagicDamage += Dice.Roll($"1d4+{affixRank}");
                                item.MagicAccuracy += Dice.Roll($"1d{affixRank + 2}-1");
                                item.MagicResistance += Dice.Roll($"1d{affixRank + 2}-1");
                                break;
                        }

                        if (affix.IsCurse)
                        {
                            item.Cursed = true;
                        }

                        item.Affixes.Add(affix);
                    }
                }
            }

            if (item.Affixes.Any())
            {
                int damageAdjust = item.HasTrait("twoHanded") ?
                    (rank * 3 / 2) :
                    rank;


                // Name logic
                Affix? header;
                if (item.Type == ItemType.Jewelry)
                {
                    header = null;
                }
                else
                {
                    int highestPriority = item.Affixes.Max(a => a.Priority);
                    var highestPriorityAffixes = item.Affixes.Where(a => a.Priority == highestPriority).ToList();
                    header = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(highestPriorityAffixes);
                }

                foreach (var a in item.Affixes)
                {
                    a.IsHeader = a == header;
                }

                // Base upgrades
                if (item.Type == ItemType.Weapon)
                {
                    item.AccuracyBonus += rank;
                    item.DamageBonus += damageAdjust;
                    if (item.SubType == SubType.Spear)
                    {
                        item.RangedAccuracy += rank;
                        item.RangedDamage += rank;
                    }
                }
                else if (item.Type == ItemType.Offhand)
                {
                    if (item.SubType == SubType.Shield)
                    {
                        item.DeflectBonus += rank;
                        item.GuardBonus += rank / 2;
                    }
                    else if (item.SubType == SubType.Focus)
                    {
                        item.MagicAccuracy += rank;
                        item.MagicResistance += rank / 2;
                    }
                    else if (item.SubType == SubType.Ward)
                    {
                        item.MagicResistance += rank;
                        item.DeflectBonus += rank / 2;
                    }
                }
                else if (item.Type == ItemType.Mask)
                {
                    item.DeflectBonus += rank;
                }
                else if (item.Type == ItemType.Armor)
                {
                    item.DeflectBonus += rank;
                    item.GuardBonus += rank / 2;
                }
            }
        }
    }
}
