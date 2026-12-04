
using System.ComponentModel.Design;
using System.Data;
using System.Text;
using System.Text.RegularExpressions;
using CrablikeRemix.Factories;
using GoRogue.DiceNotation;
using GoRogue.DiceNotation.Terms;

namespace CrablikeRemix.GameObjects
{
    public class Item : GameObject
    {
        public string PluralName { get; set; }
        public string? UnidentifiedName { get; set; }
        public string? UnidentifiedPluralName { get; set; }
        public GameSettings.ItemType Type { get; set; }
        public GameSettings.SubType? SubType { get; set; }
        public string? UniqueName { get; set; }
        public string? MonsterFamily { get; set; }
        public string? MonsterName { get; set; }
        public int MonsterLevel { get; set; }
        public string? Unlock { get; set; }
        public string DamageDice { get; set; }
        public string Material { get; set; }
        public int DamageBonus { get; set; }
        public int AccuracyBonus { get; set; }
        public int RangedAccuracy { get; set; }
        public int RangedDamage { get; set; }
        public int MagicDamage { get; set; }
        public int MagicAccuracy { get; set; }
        public int MagicResistance { get; set; }
        public int DeflectBonus { get; set; }
        public int GuardBonus { get; set; }
        public int Satiation { get; set; }
        public int Quantity { get; set; }
        public int Lifespan { get; set; }
        public int Weight { get; set; }
        public int TimesUsed { get; set; }
        public int Value { get; set; }
        public bool Buyable { get; set; }
        public bool Thrown { get; set; }
        public bool Cursed { get; set; }
        public bool Identified { get; set; }
        public bool Activated { get; set; }
        public float Mana { get; set; }
        public string ItemDescription { get; set; } = string.Empty;
        public List<Affix> Affixes { get; set; }

        public Item(string name, Point position)
            : base(name, new ColoredGlyph(Color.Yellow, Color.Black, '$'), position)
        {
            Name = name;
            PluralName = name;
            DamageDice = "1d1";
            DamageBonus = 0;
            AccuracyBonus = 0;
            Weight = 0;
            Material = "iron";
            Type = GameSettings.ItemType.Gold;
            Quantity = 1;
            Thrown = false;
            Cursed = false;
            Mana = 0;
            Affixes = new List<Affix>();
        }

        public Item(ItemData itemData)
        {
            ID = itemData.ID;
            Name = itemData.Name;
            var template = ItemFactory.GetItemTemplate(Name);
            if (template == null)
            {
                throw new NullReferenceException($"Item {itemData.Name} could not be found.");
            }

            Type = Utils.StringToItemType(template.type!);
            SubType = Utils.StringToSubType(template.subType!);
            PluralName = template.plural!;
            UnidentifiedName = template.unidentified;
            UnidentifiedPluralName = template.unidentifiedPlural;
            UniqueName = template.uniqueName;
            DamageDice = template.damageDice!;
            Material = template.material!;
            Satiation = template.satiation;
            Appearance = new ColoredGlyph(Utils.StringToColor(template.color!), Color.Black, template.token![0]);
            Quantity = itemData.Quantity;
            Weight = template.weight;
            Value = template.value;
            Buyable = template.buyable;
            Thrown = false;
            Identified = itemData.Identified;
            Activated = itemData.Activated;
            Cursed = itemData.Cursed;
            TimesUsed = itemData.TimesUsed;
            ItemDescription = template.description ?? string.Empty;
            Position = (itemData.X, itemData.Y);

            switch (Type)
            {
                case GameSettings.ItemType.Weapon:
                    DamageBonus = itemData.Attributes["DamageBonus"];
                    AccuracyBonus = itemData.Attributes["AccuracyBonus"];
                    if (SubType == GameSettings.SubType.Spear)
                    {
                        RangedDamage = itemData.Attributes["RangedDamage"];
                        RangedAccuracy = itemData.Attributes["RangedAccuracy"];
                    }
                    if (itemData.Attributes.ContainsKey("MagicDamageBonus"))
                        MagicDamage = itemData.Attributes["MagicDamageBonus"];
                    if (itemData.Attributes.ContainsKey("MagicAccuracyBonus"))
                        MagicAccuracy = itemData.Attributes["MagicAccuracyBonus"];
                    if (itemData.Attributes.ContainsKey("MagicResistanceBonus"))
                        MagicResistance = itemData.Attributes["MagicResistanceBonus"];
                    if (itemData.Attributes.ContainsKey("DeflectBonus"))
                        DeflectBonus = itemData.Attributes["DeflectBonus"];
                    if (itemData.Attributes.ContainsKey("GuardBonus"))
                        GuardBonus = itemData.Attributes["GuardBonus"];
                    break;
                case GameSettings.ItemType.Offhand:
                    DamageBonus = itemData.Attributes["DamageBonus"];
                    AccuracyBonus = itemData.Attributes["AccuracyBonus"];
                    DeflectBonus = itemData.Attributes["DeflectBonus"];
                    GuardBonus = itemData.Attributes["GuardBonus"];
                    break;
                case GameSettings.ItemType.Armor:
                case GameSettings.ItemType.Mask:
                    DeflectBonus = itemData.Attributes["DeflectBonus"];
                    GuardBonus = itemData.Attributes["GuardBonus"];
                    break;
                case GameSettings.ItemType.Food:
                    Lifespan = itemData.Attributes["Lifespan"];
                    break;
                case GameSettings.ItemType.Charm:
                case GameSettings.ItemType.Lightpearl:
                    Mana = itemData.Attributes["Mana"];
                    break;
            }

            Traits = template.traits == null ? new HashSet<string>() : template.traits.ToHashSet();
            Affixes = new List<Affix>();

            foreach (var affixData in itemData.Affixes)
            {
                if (!Affixes.Any(a => a.ID == affixData.ID))
                {
                    var affixTemplate = AffixFactory.GetAffixTemplate(affixData.ID);
                    if (affixTemplate == null) continue;

                    var affix = new Affix(affixTemplate, affixData.option);
                    affix.Rank = affixData.rank;
                    affix.Option = affixData.option;
                    affix.IsHeader = affixData.header;
                    Affixes.Add(affix);
                }
            }

            if (string.IsNullOrEmpty(Name))
            {
                throw new Exception("Item created with no name");
            }
        }

        public Item(ItemTemplate template, Point position, int depth)
            : base(position)
        {
            Name = template.name!;
            PluralName = template.plural!;
            UniqueName = template.uniqueName;
            UnidentifiedName = template.unidentified;
            UnidentifiedPluralName = template.unidentifiedPlural;
            DamageDice = template.damageDice!;
            DamageBonus = Dice.Roll(template.damageBonus!);
            AccuracyBonus = Dice.Roll(template.accuracyBonus!);
            RangedAccuracy = Dice.Roll(template.rangedAccuracy ?? "0");
            RangedDamage = Dice.Roll(template.rangedDamage ?? "0");
            MagicDamage = Dice.Roll(template.magicDamageBonus ?? "0");
            MagicAccuracy = Dice.Roll(template.magicAccuracyBonus ?? "0");
            MagicResistance = Dice.Roll(template.magicResistanceBonus ?? "0");
            DeflectBonus = Dice.Roll(template.deflectBonus!);
            GuardBonus = Dice.Roll(template.guardBonus!);
            Material = template.material!;
            Satiation = template.satiation;
            Appearance = new ColoredGlyph(Utils.StringToColor(template.color!), Color.Black, template.token![0]);
            Quantity = 1;
            Weight = template.weight;
            Value = template.value;
            Buyable = template.buyable;
            Thrown = false;
            Cursed = false;
            Mana = 0;
            TimesUsed = 0;
            ItemDescription = template.description ?? string.Empty;

            Type = Utils.StringToItemType(template.type!);
            SubType = Utils.StringToSubType(template.subType!);

            if (Type == GameSettings.ItemType.Weapon)
            {
                // Fudge weapon stats
                if (Dice.Roll("1d20") <= 4)
                {
                    DamageBonus += Dice.Roll("1d3-2");
                }
                if (Dice.Roll("1d20") <= 4)
                {
                    AccuracyBonus += Dice.Roll("1d3-2");
                }
            }
            else if (Type == GameSettings.ItemType.Armor ||
                Type == GameSettings.ItemType.Mask ||
                Type == GameSettings.ItemType.Offhand)
            {
                // Fudge armor stats
                if (Dice.Roll("1d20") <= 4)
                {
                    DeflectBonus = Math.Max(0, DeflectBonus + Dice.Roll("1d3-2"));
                }
                if (Dice.Roll("1d20") <= 2)
                {
                    GuardBonus = Math.Max(0, GuardBonus + Dice.Roll("1d3-2"));
                }
            }
            else if (Type == GameSettings.ItemType.Food)
            {
                Lifespan = Dice.Roll("1d5000+2500");
            }
            else if (Type == GameSettings.ItemType.Charm)
            {
                Mana = Dice.Roll("1d100");
            }
            else if (Type == GameSettings.ItemType.Lightpearl)
            {
                var maxMana = GetMaxMana();
                if (maxMana > 0)
                {
                    Mana = Dice.Roll($"{maxMana / 2}+1d{maxMana / 2}");
                }
            }

            Affixes = new List<Affix>();
            if (template.affixes != null)
            {
                foreach (var affix in template.affixes!)
                {
                    var newAffix = AffixFactory.NewAffix(affix, template.forceOption!);

                    double affixQuality = Dice.Roll($"1d100+{depth * 2}") - 80;
                    int affixRank = (int)(Math.Ceiling(affixQuality / 20) + 1);
                    affixRank = Math.Max(1, Math.Min(5, affixRank));
                    if (!string.IsNullOrEmpty(UniqueName))
                        affixRank = 5;

                    newAffix.Rank = affixRank;
                    newAffix.IsIntrinsic = true;
                    Affixes.Add(newAffix);
                }
            }

            Traits = new HashSet<string>();
            if (template.traits != null)
            {
                foreach (var trait in template.traits)
                {
                    if (trait.StartsWith("intrinsic"))
                    {
                        var parts = trait.Split('.');
                        var affixName = parts[1];
                        var option = parts.Length > 2 ? parts[2] : string.Empty;
                        var affix = AffixFactory.NewAffix(affixName, option);

                        double affixQuality = Dice.Roll($"1d100+{depth * 2}") - 80;
                        int affixRank = (int)(Math.Ceiling(affixQuality / 20) + 1);
                        affixRank = Math.Max(1, Math.Min(5, affixRank));
                        if (!string.IsNullOrEmpty(UniqueName))
                            affixRank = 5;

                        affix.Rank = affixRank;
                        affix.IsIntrinsic = true;
                        Affixes.Add(affix);
                    }
                    AddTrait(trait);
                }
            }

            if ((Type == GameSettings.ItemType.Runeshell || Type == GameSettings.ItemType.Potion) && !HasTrait("single") && Dice.Roll("1d20") <= 5)
            {
                Quantity = Dice.Roll("1d3");
            }

            if (Type == GameSettings.ItemType.Lightpearl ||
                Type == GameSettings.ItemType.Food ||
                Type == GameSettings.ItemType.Key ||
                Type == GameSettings.ItemType.Gold ||
                Type == GameSettings.ItemType.Other)
            {
                // These types are always identified
                Identified = true;
            }

            Cursed = Affixes.Any(a => a.IsCurse);

            if(string.IsNullOrEmpty(Name))
            {
                throw new Exception("Item created with no name");
            }
        }

        public Item Copy()
        {
            // Create a copy of this item
            var item = new Item(Name, Position);
            item.Map = Map;
            item.PluralName = PluralName;
            item.UniqueName = UniqueName;
            item.UnidentifiedName = UnidentifiedName;
            item.UnidentifiedPluralName = UnidentifiedPluralName;
            item.Quantity = Quantity;
            item.Weight = Weight;
            item.Type = Type;
            item.Material = Material;
            item.SubType = SubType;
            item.DamageBonus = DamageBonus;
            item.AccuracyBonus = AccuracyBonus;
            item.RangedAccuracy = RangedAccuracy;
            item.RangedDamage = RangedDamage;
            item.MagicDamage = MagicDamage;
            item.MagicAccuracy = MagicAccuracy;
            item.MagicResistance = MagicResistance;
            item.DamageDice = DamageDice;
            item.DeflectBonus = DeflectBonus;
            item.GuardBonus = GuardBonus;
            item.Satiation = Satiation;
            item.Lifespan = Lifespan;
            item.Appearance = Appearance;
            item.Traits = Traits;
            item.TimesUsed = TimesUsed;
            item.Value = Value;
            item.Buyable = Buyable;
            item.Thrown = Thrown;
            item.Identified = Identified;
            item.Affixes = Affixes;
            item.Cursed = Cursed;
            item.ItemDescription = ItemDescription;
            item.Mana = Mana;
            item.MonsterFamily = MonsterFamily;
            item.MonsterName = MonsterName;
            item.MonsterLevel = MonsterLevel;

            return item;
        }

        public bool IsSameItem(Item item)
        {
            if (item == null) return false;

            if (Type == GameSettings.ItemType.Charm || Type == GameSettings.ItemType.Lightpearl) return false;

            bool same = Name == item.Name && UniqueName == item.UniqueName
                && AccuracyBonus == item.AccuracyBonus && DamageBonus == item.DamageBonus
                && DeflectBonus == item.DeflectBonus && GuardBonus == item.GuardBonus
                && Affixes.Count == item.Affixes.Count && Cursed == item.Cursed
                && IsIdentified() == item.IsIdentified();

            foreach (var affix in Affixes)
            {
                if (!item.Affixes.Any(a => a.ID == affix.ID && a.Rank == affix.Rank)) same = false; break;
            }

            return same;
        }

        public bool BreakCheck(bool isThrow = false, bool safeThrow = false)
        {
            if (HasTrait("artifact"))
            {
                // Artifacts never break
                return false;
            }

            bool canBreak = false;
            float breakChance = 0;
            bool brittle = HasTrait("brittle");

            if (Type == GameSettings.ItemType.Weapon)
            {
                if (isThrow || brittle)
                {
                    canBreak = true;
                    breakChance = (TimesUsed - 3) * 30;
                }
            }
            else if (Type == GameSettings.ItemType.Offhand && brittle)
            {
                canBreak = true;
                breakChance = (TimesUsed + 0) * 100;
            }
            else if (Type == GameSettings.ItemType.Charm)
            {
                canBreak = true;
                breakChance = (TimesUsed - 3) * 30;
            }

            if (brittle) breakChance *= 1.5f;

            switch (Material)
            {
                case "stone":
                    breakChance *= 1.2f;
                    break;
                case "calcite":
                    breakChance *= 0.75f;
                    break;
                case "saltsilver":
                case "coralium":
                    breakChance *= 0.5f;
                    break;
                case "aragonite":
                    breakChance *= 0.25f;
                    break;
                case "pelagium":
                    breakChance *= 0.15f;
                    break;
            }

            foreach(var affix in Affixes)
            {
                breakChance *= 0.6f;
            }

            if (safeThrow)
            {
                breakChance = 0;
            }

            if (canBreak)
                TimesUsed++;

            return breakChance > Dice.Roll("1d1000");
        }

        public string NameColorTag(bool forceIdentify = false)
        {
            if (!Identified && !forceIdentify) return string.Empty;

            if(UniqueName != null)
                return "{{orange}}";
            if(Cursed)
                return "{{red}}";

            int rarity = Affixes.Count;
            if (Affixes.Any(a => a.Priority == 0)) rarity--;
            switch (rarity)
            {
                case 1:
                    return "{{lightblue}}";
                case 2:
                    return "{{lightgreen}}";
                case 3:
                    return "{{yellow}}";
                case 4:
                    return "{{magenta}}";
            }

            return string.Empty;
        }

        public string ShortName(GameSettings.NameStyle style = GameSettings.NameStyle.Plain, GameSettings.NameDetail nameDetail = GameSettings.NameDetail.Normal, bool suppressQuantity = false, bool forceIdentify = false, bool useColor = false)
        {
            var identified = Identified || WorldController.Player.IsDead() || forceIdentify;

            string name = string.Empty;
            int effectiveQuantity = suppressQuantity ? 1 : Quantity;
            if (effectiveQuantity != 1)
            {
                name += $"{effectiveQuantity} ";
            }

            if ((Type == GameSettings.ItemType.Weapon || Type == GameSettings.ItemType.Offhand ||
                Type == GameSettings.ItemType.Armor || Type == GameSettings.ItemType.Mask) && (identified || nameDetail == GameSettings.NameDetail.ShopBuy))
            {
                var prefix = Affixes.FirstOrDefault(a => a.IsPrefix && !a.IsIntrinsic && a.IsHeader);
                if (prefix != null) name += $"{prefix.Name} ";
            }

            string itemName = effectiveQuantity == 1 ? Name : PluralName;
            if ((Type == GameSettings.ItemType.Runeshell || Type == GameSettings.ItemType.Potion ||
                Type == GameSettings.ItemType.Jewelry || Type == GameSettings.ItemType.Charm ||
                Type == GameSettings.ItemType.Runepearl)
                && !WorldController.Player.KnowsItem(Name)
                && nameDetail != GameSettings.NameDetail.ShopBuy
                && !identified)
            {
                itemName = effectiveQuantity == 1 ? UnidentifiedName! : UnidentifiedPluralName!;
            }
            name += itemName;

            if ((Type == GameSettings.ItemType.Weapon || Type == GameSettings.ItemType.Offhand ||
                Type == GameSettings.ItemType.Armor || Type == GameSettings.ItemType.Mask || Type == GameSettings.ItemType.Jewelry) 
                && (identified || nameDetail == GameSettings.NameDetail.ShopBuy))
            {
                var suffix = Affixes.FirstOrDefault(a => !a.IsPrefix && !a.IsIntrinsic && Type != GameSettings.ItemType.Jewelry && a.IsHeader);
                if (suffix != null) name += $" of {suffix.Name}";

                int plus = Affixes.Where(a => a.Priority > 0).Count() - 1;
                if(plus > 0 && UniqueName == null)
                {
                    name += $"+{plus}";
                }
            }

            if (UniqueName != null && (identified))
            {
                name += $" \"{UniqueName}\"";
            }

            if (Type == GameSettings.ItemType.Charm)
            {
                if (Mana == GetMaxMana())
                {
                    name += " (charged)";
                }
                else
                {
                    name += $" ({Math.Ceiling(Mana * 100f / GetMaxMana())}%)";
                }
            }
            if (Type == GameSettings.ItemType.Lightpearl)
            {
                if (GetMaxMana() > 0)
                {
                    name += $" ({Math.Ceiling(Mana * 100f / GetMaxMana())}%)";
                }
            }
            if (style != GameSettings.NameStyle.Plain && effectiveQuantity == 1)
            {
                var article = "a";
                if (style == GameSettings.NameStyle.A)
                {
                    try
                    {
                        if (name[0] == 'a' || name[0] == 'e' || name[0] == 'i' || name[0] == 'o' || name[0] == 'u' ||
                            name[0] == 'A' || name[0] == 'E' || name[0] == 'I' || name[0] == 'O' || name[0] == 'U')
                        {
                            article = "an";
                        }
                    }
                    catch
                    {

                    }
                }
                else if (style == GameSettings.NameStyle.The)
                {
                    article = "the";
                }
                var tag = useColor ? NameColorTag(forceIdentify) : string.Empty;
                name = $"{article} {tag}{name}";
                if (!string.IsNullOrEmpty(tag))
                    name += "{{end}}";
            }
            else
            {
                var tag = useColor ? NameColorTag(forceIdentify) : string.Empty;
                name = $"{tag}{name}";
                if (!string.IsNullOrEmpty(tag))
                    name += "{{end}}";
            }
                return name;
        }

        public string DetailedName(GameSettings.NameStyle style = GameSettings.NameStyle.Plain, bool ranged = false, GameSettings.NameDetail nameDetail = GameSettings.NameDetail.Normal, bool useColor = false)
        {
            var sr = new StringBuilder();
            var forceIdentify = false;
            if (nameDetail == GameSettings.NameDetail.ShopBuy || WorldController.Player.IsDead())
                forceIdentify = true;

            sr.Append(ShortName(style, nameDetail, false, forceIdentify, useColor));
            if (Identified || forceIdentify)
            {
                if (Type == GameSettings.ItemType.Weapon)
                {
                    if (DeflectBonus != 0 || GuardBonus != 0)
                    {
                        sr.Append($" [{Utils.IntToBonus(DeflectBonus, true)}, {Utils.IntToBonus(GuardBonus, true)}]");
                    }
                    if (ranged)
                    {
                        sr.Append($" ({DamageDice}{Utils.IntToBonus(RangedDamage)}, {Utils.IntToBonus(RangedAccuracy, true)})");
                    }
                    else
                    {
                        sr.Append($" ({DamageDice}{Utils.IntToBonus(DamageBonus)}, {Utils.IntToBonus(AccuracyBonus, true)})");
                    }
                }
                else if (Type == GameSettings.ItemType.Armor ||
                    Type == GameSettings.ItemType.Mask ||
                    Type == GameSettings.ItemType.Offhand)
                {
                    sr.Append($" [{Utils.IntToBonus(DeflectBonus, true)}, {Utils.IntToBonus(GuardBonus, true)}]");
                }

                if (MagicDamage != 0 || MagicAccuracy != 0 || MagicResistance != 0)
                {
                    sr.Append($" <{MagicDamage}/{MagicAccuracy}/{MagicResistance}>");
                }
            }

            if (nameDetail == GameSettings.NameDetail.Normal)
            {
                sr.Append($" [{Weight * Quantity}w]");
            }

            return sr.ToString();
        }

        public string Description(bool rangedSlot = false, bool shopMode = false)
        {
            var lines = new List<string>();

            if (Type == GameSettings.ItemType.Weapon)
            {
                string clawed = HasTrait("twoHanded") ? "Two-clawed" : "One-clawed";
                switch (SubType)
                {
                    case GameSettings.SubType.Dagger:
                        lines.Add($"{clawed} dagger");
                        break;
                    case GameSettings.SubType.Sword:
                        lines.Add($"{clawed} sword");
                        break;
                    case GameSettings.SubType.Spear:
                        lines.Add($"{clawed} spear");
                        break;
                    case GameSettings.SubType.Axe:
                        lines.Add($"{clawed} axe");
                        break;
                }

                if (!shopMode && !Identified)
                {
                    lines.Add($"Deals {DamageDice}(?) damage");
                    lines.Add($"Equip to learn more");
                }
                else
                {
                    if (rangedSlot)
                    {
                        lines.Add($"Deals {DamageDice}{Utils.IntToBonus(RangedDamage)} damage");
                        if (AccuracyBonus != 0)
                            lines.Add($"{Utils.IntToBonus(RangedAccuracy, true)} to attack roll");
                    }
                    else
                    {
                        lines.Add($"Deals {DamageDice}{Utils.IntToBonus(DamageBonus)} damage");
                        if (AccuracyBonus != 0)
                            lines.Add($"{Utils.IntToBonus(AccuracyBonus, true)} to attack roll");
                    }
                }

                if (DeflectBonus != 0 || GuardBonus != 0)
                {
                    if (GuardBonus == 0)
                    {
                        lines.Add($"Deflect {Utils.IntToBonus(DeflectBonus, true)}");
                    }
                    else if (DeflectBonus == 0)
                    {
                        lines.Add($"Guard {Utils.IntToBonus(GuardBonus, true)}");
                    }
                    else
                    {
                        lines.Add($"Deflect {Utils.IntToBonus(DeflectBonus, true)}, Guard {Utils.IntToBonus(GuardBonus)}");
                    }
                }
            }
            else if (Type == GameSettings.ItemType.Armor ||
                Type == GameSettings.ItemType.Mask ||
                Type == GameSettings.ItemType.Offhand)
            {
                if (!shopMode && !Identified)
                {
                    lines.Add($"Deflect +???, Guard +???");
                    lines.Add($"Equip to learn more");
                }
                else
                {
                    lines.Add($"Deflect {Utils.IntToBonus(DeflectBonus, true)}, Guard {Utils.IntToBonus(GuardBonus, true)}");
                }
            }

            if (Identified || shopMode || WorldController.Player.IsDead())
            {
                foreach (var affix in Affixes)
                {
                    if (!string.IsNullOrEmpty(affix.Description))
                    {
                        var affixDesc = affix.Description
                            .Replace("{r}", affix.Rank.ToString())
                            .Replace("{o}", affix.Option);
                        var regex = new Regex("\\[.+]");
                        var match = regex.Match(affixDesc);
                        if(match.Success)
                        {
                            var equation = match.Value.Substring(1, match.Value.Length - 2);
                            var answer = Convert.ToDouble(new DataTable().Compute(equation, null));
                            affixDesc = affixDesc.Replace(match.Value, answer.ToString());
                        }

                        if (!string.IsNullOrEmpty(affixDesc))
                        {
                            lines.AddRange(affixDesc.Split('\n'));
                        }
                    }
                }
            }

            if (MagicDamage != 0 || MagicAccuracy != 0 || MagicResistance != 0)
            {
                if (MagicDamage != 0)
                {
                    lines.Add($"Magic Damage {Utils.IntToBonus(MagicDamage)}");
                }
                if (MagicAccuracy != 0)
                {
                    lines.Add($"Magic Accuracy {Utils.IntToBonus(MagicAccuracy)}");
                }
                if (MagicResistance != 0)
                {
                    lines.Add($"Magic Resistance {Utils.IntToBonus(MagicResistance)}");
                }
            }

            if (!string.IsNullOrEmpty(ItemDescription) && (Identified || shopMode || WorldController.Player.IdentifiedItems.Contains(Name)))
            {
                lines.Add(ItemDescription);
            }

            lines.Add($"Weight: {Weight * Quantity}w");

            return string.Join("\n", lines);
        }

        public Dictionary<char, string> InventoryActions()
        {
            var actions = new Dictionary<char, string>();

            actions['m'] = "More";
            if (WorldController.Player.IsDead())
            {
                return actions;
            }

            if (Type == GameSettings.ItemType.Weapon ||
                Type == GameSettings.ItemType.Offhand ||
                Type == GameSettings.ItemType.Armor ||
                Type == GameSettings.ItemType.Mask ||
                Type == GameSettings.ItemType.Jewelry ||
                Type == GameSettings.ItemType.Lightpearl)
            {
                actions['e'] = "Equip";
            }
            if (Type == GameSettings.ItemType.Runeshell ||
                Type == GameSettings.ItemType.Charm ||
                Type == GameSettings.ItemType.Food ||
                Type == GameSettings.ItemType.Potion)
            {
                actions['a'] = "Apply";
            }
            actions['d'] = "Drop";

            return actions;
        }
        public Dictionary<char, string> EquipmentActions()
        {
            var actions = new Dictionary<char, string>();

            actions['m'] = "More";
            if (WorldController.Player.IsDead())
            {
                return actions;
            }

            if (CanEquip()) actions['r'] = "Remove";
            if (CanApply()) actions['a'] = "Apply";

            return actions;
        }

        public bool CanApply()
        {
            if (Type == GameSettings.ItemType.Runeshell ||
                Type == GameSettings.ItemType.Charm ||
                Type == GameSettings.ItemType.Food ||
                Type == GameSettings.ItemType.Potion ||
                Type == GameSettings.ItemType.Runepearl)
            {
                return true;
            }
            return false;
        }

        public bool CanEquip()
        {
            if (Type == GameSettings.ItemType.Weapon ||
               Type == GameSettings.ItemType.Offhand ||
               Type == GameSettings.ItemType.Armor ||
               Type == GameSettings.ItemType.Mask ||
               Type == GameSettings.ItemType.Jewelry ||
               Type == GameSettings.ItemType.Lightpearl)
            {
                return true;
            }
            return false;
        }

        public HashSet<string> GetEquipSlots()
        {
            var slots = new HashSet<string>();
            switch (Type)
            {
                case GameSettings.ItemType.Weapon:
                    slots.Add("rightClaw");
                    if (SubType == GameSettings.SubType.Spear)
                    {
                        slots.Add("quiver1");
                        slots.Add("quiver2");
                        slots.Add("quiver3");
                        if (WorldController.Player.HasTrait("bigQuiver"))
                            slots.Add("quiver4");
                    }
                    break;
                case GameSettings.ItemType.Offhand:
                    slots.Add("leftClaw");
                    break;
                case GameSettings.ItemType.Armor:
                    slots.Add("shell");
                    break;
                case GameSettings.ItemType.Mask:
                    slots.Add("face");
                    break;
                case GameSettings.ItemType.Jewelry:
                    slots.Add("jewelry1");
                    slots.Add("jewelry2");
                    break;
                case GameSettings.ItemType.Lightpearl:
                    slots.Add("pearl");
                    break;
            }
            return slots;
        }

        public bool CanIdentify()
        {
            if (Type == GameSettings.ItemType.Runeshell ||
                Type == GameSettings.ItemType.Charm ||
                Type == GameSettings.ItemType.Potion ||
                Type == GameSettings.ItemType.Jewelry)
            {
                return true;
            }
            if (Type == GameSettings.ItemType.Weapon ||
                Type == GameSettings.ItemType.Offhand ||
                Type == GameSettings.ItemType.Armor ||
                Type == GameSettings.ItemType.Mask)
            {
                return !Identified;
            }
            return false;
        }

        public bool CanEnchant()
        {
            if (Type == GameSettings.ItemType.Weapon ||
                Type == GameSettings.ItemType.Offhand ||
                Type == GameSettings.ItemType.Armor ||
                Type == GameSettings.ItemType.Mask)
            {
                return true;
            }

            return false;
        }

        public bool CanCurse()
        {
            if (Type == GameSettings.ItemType.Weapon ||
                Type == GameSettings.ItemType.Offhand ||
                Type == GameSettings.ItemType.Armor ||
                Type == GameSettings.ItemType.Mask)
            {
                return true;
            }

            return false;
        }

        public bool CanUncurse()
        {
            return Cursed;
        }

        public bool Enchant()
        {
            if (Affixes.Count > 3 && !Cursed) return false;

            if (Cursed)
            {
                Cursed = false;
            }
            else
            {
                ItemFactory.AscendItem(this, false, 1, WorldController.CurrentMap!.ThreatLevel);
            }

            return true; ;
        }

        public bool HasAffix(string id)
        {
            var affixes = Affixes.ToList();
            if (id != "meteorite" && HasAffix("meteorite"))
            {
                affixes.AddRange(InheritQuiver());
            }

            return affixes.Any(a => a.ID == id);
        }

        public int AffixRank(string id)
        {
            var affixes = Affixes.ToList();
            if (HasAffix("meteorite"))
            {
                affixes.AddRange(InheritQuiver());
            }

            var affix = affixes.FirstOrDefault(a => a.ID == id);
            if (affix == null) return 0;
            return affix.Rank;
        }

        public List<Affix> GetAffixes()
        {
            var affixes = Affixes.ToList();
            if(HasAffix("meteorite"))
            {
                affixes.AddRange(InheritQuiver());
            }

            return affixes;
        }

        private List<Affix> InheritQuiver()
        {
            var affixes = new List<Affix>();
            // Add affixes of other held spears
            var quiver = new List<Item>();

            if (WorldController.Player.Equipment.ContainsKey("quiver1")) quiver.Add(WorldController.Player.GetEquipment("quiver1")!);
            if (WorldController.Player.Equipment.ContainsKey("quiver2")) quiver.Add(WorldController.Player.GetEquipment("quiver2")!);
            if (WorldController.Player.Equipment.ContainsKey("quiver3")) quiver.Add(WorldController.Player.GetEquipment("quiver3")!);
            if (WorldController.Player.Equipment.ContainsKey("quiver4")) quiver.Add(WorldController.Player.GetEquipment("quiver4")!);
            foreach (var spear in quiver)
            {
                if (spear.HasAffix("meteorite")) continue;
                affixes.AddRange(spear.GetAffixes());
            }

            return affixes;
        }

        public void ProcessTime(int ticks = 1)
        {
            if (Type == GameSettings.ItemType.Food && !HasTrait("enduring"))
            {
                Lifespan -= ticks;
                if (Lifespan == 0)
                {
                    if (WorldController.Player.Inventory.Contains(this))
                    {
                        WorldController.Queue.SendMessage($"Your {ShortName()} rots away...");
                        Quantity--;
                        if (Quantity == 0)
                            WorldController.Player.Inventory.Remove(this);
                    }
                    else
                    {

                        Quantity--;
                        if (Quantity == 0)
                            Map!.RemoveMapObject(this);
                    }

                    if (Quantity > 0)
                    {
                        Lifespan = Dice.Roll("1d2500+1000");
                    }
                }
            }
            else if (Type == GameSettings.ItemType.Charm)
            {
                if (Mana < 100) Mana += 0.1f * ticks;
                if (Mana > 100) Mana = 100;
            }
        }

        public float GetBrightness()
        {
            if (Type != GameSettings.ItemType.Lightpearl)
            {
                return 0;
            }
            switch (Name)
            {
                case "nova lightpearl":
                    return 5;
                case "dim lightpearl":
                    return 2;
                default:
                    return 3;
            }
        }

        public int GetMaxMana()
        {
            if (Type == GameSettings.ItemType.Charm)
            {
                return 100;
            }
            else if (Type == GameSettings.ItemType.Lightpearl)
            {
                switch (Name)
                {
                    case "stellar lightpearl":
                        return 5000;
                    case "lightpearl":
                        return 2000;
                    case "nova lightpearl":
                    case "dim lightpearl":
                        return 1500;
                    default:
                        return -1;
                }
            }
            return -1;
        }

        public bool IsIdentified()
        {
            return Identified || WorldController.Player.IdentifiedItems.Contains(Name);
        }
    }
}
