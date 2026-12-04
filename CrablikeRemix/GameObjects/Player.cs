using System;
using System.Security.Principal;
using System.Text;
using CrablikeRemix.Factories;
using GoRogue;
using GoRogue.DiceNotation;
using GoRogue.FOV;
using GoRogue.Pathing;
using Microsoft.Xna.Framework.Graphics;
using SadConsole.UI;
using SadRogue.Primitives;
using SadRogue.Primitives.GridViews;
using ShaiRandom.Generators;
using static GameSettings;

namespace CrablikeRemix.GameObjects
{
    public class Player : Entity
    {
        private readonly string[] _baseAttackSpells = new string[] { "Heat Ray", "Cold Ray", "Salt Ray", "Lightning Bolt" };
        private readonly string[] _utilitySpells = new string[] { "Blink", "Light", "Float", "Telekinesis", "Terror", "Resist Elements" };

        public HashSet<string> IdentifiedItems;
        public HashSet<Perk> Perks;
        public Rune? Rune;

        public bool Alerted { get; set; }
        public PlayerClass PlayerClass { get; set; }
        public int PeaceTimer { get; set; }

        public string Epitaph { get; set; }
        public ScoreTracker ScoreTracker { get; set; }
        public Dictionary<string, Item> Equipment { get; set; } = new Dictionary<string, Item>();
        public Dictionary<string, int> Kills { get; set; } = new Dictionary<string, int>();
        public HashSet<string> SeenEntities { get; set; } = new HashSet<string>();
        public Profile? Profile { get; set; }

        public Player()
            : base(string.Empty, new ColoredGlyph(Color.White), Point.None)
        {
            IdentifiedItems = new HashSet<string>();
            Perks = new HashSet<Perk>();
            Epitaph = string.Empty;
            ScoreTracker = new ScoreTracker();
        }

        public Player(string name, ColoredGlyph appearance, Point position)
            : base(name, appearance, position)
        {
            SetAttr("level", 1);
            SetAttr("experience", 0);
            foreach (string attr in AttributeNames)
            {
                SetAttr(attr, 1);
            }
            SetAttr("maxHealth", GetMaxHealth());
            SetAttr("health", GetMaxHealth());
            SetAttr("energy", GetMaxEnergy());
            SetAttr("satiation", 1500);

            Alerted = false;
            IdentifiedItems = new HashSet<string>();
            Perks = new HashSet<Perk>();
            Epitaph = string.Empty;
            ScoreTracker = new ScoreTracker();

            SaveFastTraits();
        }

        public Player(PlayerData playerData)
            : base(playerData)
        {
            IdentifiedItems = new HashSet<string>();
            Perks = new HashSet<Perk>();
            Epitaph = string.Empty;
            Gold = playerData.Gold;
            ScoreTracker = new ScoreTracker(playerData.ScoreTracker);

            switch (playerData.PlayerClass)
            {
                case "guardian":
                    PlayerClass = PlayerClass.Guardian;
                    Appearance = new ColoredGlyph(Color.Gray, Color.Black, '@');
                    break;
                case "berserker":
                    PlayerClass = PlayerClass.Berserker;
                    Appearance = new ColoredGlyph(Color.Orange, Color.Black, '@');
                    break;
                case "spearfisher":
                    PlayerClass = PlayerClass.Spearfisher;
                    Appearance = new ColoredGlyph(Color.Teal, Color.Black, '@');
                    break;
                case "aquamancer":
                    PlayerClass = PlayerClass.Aquamancer;
                    Appearance = new ColoredGlyph(Color.Purple, Color.Black, '@');
                    break;
                case "lurker":
                    PlayerClass = PlayerClass.Lurker;
                    Appearance = new ColoredGlyph(Color.DarkGreen, Color.Black, '@');
                    break;
            }

            foreach (string identifiedItem in playerData.IdentifiedItems)
            {
                IdentifiedItems.Add(identifiedItem);
            }

            foreach (var perkData in playerData.Perks)
            {
                var perk = PerkFactory.NewPerk(perkData.ID);
                if (perk != null)
                {
                    perk.Level = perkData.Level;
                    Perks.Add(perk);
                }
            }

            foreach (var ability in playerData.Abilities)
            {
                Abilities.Add(AbilityFactory.NewAbility(ability));
            }

            foreach (var attribute in playerData.Attributes)
            {
                SetAttr(attribute.Key, attribute.Value);
            }

            foreach (var traitData in playerData.Traits)
            {
                AddTrait(traitData);
            }

            SaveFastTraits();
        }

        public void Initialize(PlayerClass playerClass, Profile? profile = null)
        {
            Conditions.Clear();
            Inventory.Clear();
            Equipment.Clear();
            Abilities.Clear();
            Traits.Clear();

            Rune = null;
            ScoreTracker = new ScoreTracker();

            if (playerClass == PlayerClass.Guardian)
            {
                Appearance = new ColoredGlyph(Color.Gray, Color.Black, '@');
                SetAttr("strengthWeight", 2);
                SetAttr("toughnessWeight", 3);
                SetAttr("dexterityWeight", 2);
                SetAttr("willpowerWeight", 1);
                SetAttr("vitalityWeight", 3);
                SetAttr("intelligenceWeight", 1);
                SetAttr("perceptionWeight", 2);
                Equipment["rightClaw"] = GameConfig.GetConfig("assistCombat") == "Enabled" ?
                    ItemFactory.NewItem("aragonite short sword", Position)! : ItemFactory.NewItem("short sword", Position)!;
                Equipment["leftClaw"] = GameConfig.GetConfig("assistCombat") == "Enabled" ?
                    ItemFactory.NewItem("aragonite buckler", Position)! : ItemFactory.NewItem("buckler", Position)!;
                Equipment["shell"] = GameConfig.GetConfig("assistCombat") == "Enabled" ?
                    ItemFactory.NewItem("pelagium chainmail armor", Position)! : ItemFactory.NewItem("tunic", Position)!;

                Abilities.Add(AbilityFactory.NewAbility("Stand Ground"));
            }
            else if (playerClass == PlayerClass.Berserker)
            {
                Appearance = new ColoredGlyph(Color.Orange, Color.Black, '@');
                SetAttr("strengthWeight", 3);
                SetAttr("toughnessWeight", 2);
                SetAttr("dexterityWeight", 3);
                SetAttr("willpowerWeight", 2);
                SetAttr("vitalityWeight", 2);
                SetAttr("intelligenceWeight", 1);
                SetAttr("perceptionWeight", 1);
                Equipment["rightClaw"] = GameConfig.GetConfig("assistCombat") == "Enabled" ?
                    ItemFactory.NewItem("aragonite claw axe", Position)! : ItemFactory.NewItem("claw axe", Position)!;
                Equipment["shell"] = GameConfig.GetConfig("assistCombat") == "Enabled" ?
                    ItemFactory.NewItem("pelagium chainmail armor", Position)! : ItemFactory.NewItem("tunic", Position)!;

                Abilities.Add(AbilityFactory.NewAbility("Fury"));
            }
            else if (playerClass == PlayerClass.Spearfisher)
            {
                Appearance = new ColoredGlyph(Color.Teal, Color.Black, '@');
                SetAttr("strengthWeight", 3);
                SetAttr("toughnessWeight", 2);
                SetAttr("dexterityWeight", 2);
                SetAttr("willpowerWeight", 1);
                SetAttr("vitalityWeight", 1);
                SetAttr("intelligenceWeight", 2);
                SetAttr("perceptionWeight", 3);
                Equipment["rightClaw"] = GameConfig.GetConfig("assistCombat") == "Enabled" ?
                    ItemFactory.NewItem("aragonite short spear", Position)! : ItemFactory.NewItem("short spear", Position)!;
                Equipment["shell"] = GameConfig.GetConfig("assistCombat") == "Enabled" ?
                    ItemFactory.NewItem("pelagium chainmail armor", Position)! : ItemFactory.NewItem("tunic", Position)!;
                Equipment["quiver1"] = GameConfig.GetConfig("assistCombat") == "Enabled" ?
                    ItemFactory.NewItem("aragonite javelin", Position)! : ItemFactory.NewItem("javelin", Position)!;

                Abilities.Add(AbilityFactory.NewAbility("Retrieve"));
            }
            else if (playerClass == PlayerClass.Aquamancer)
            {
                Appearance = new ColoredGlyph(Color.Purple, Color.Black, '@');
                SetAttr("strengthWeight", 1);
                SetAttr("toughnessWeight", 2);
                SetAttr("dexterityWeight", 2);
                SetAttr("willpowerWeight", 3);
                SetAttr("vitalityWeight", 1);
                SetAttr("intelligenceWeight", 3);
                SetAttr("perceptionWeight", 2);
                Equipment["rightClaw"] = GameConfig.GetConfig("assistCombat") == "Enabled" ?
                    ItemFactory.NewItem("aragonite rod", Position)! : ItemFactory.NewItem("iron rod", Position)!;
                Equipment["shell"] = GameConfig.GetConfig("assistCombat") == "Enabled" ?
                    ItemFactory.NewItem("pelagium chainmail armor", Position)! : ItemFactory.NewItem("tunic", Position)!;

                var attackSpellName = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(_baseAttackSpells);
                var utilitySpellName = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(_utilitySpells);
                Abilities.Add(AbilityFactory.NewAbility(attackSpellName));
                Abilities.Add(AbilityFactory.NewAbility(utilitySpellName));
            }
            else if (playerClass == PlayerClass.Lurker)
            {
                Appearance = new ColoredGlyph(Color.DarkGreen, Color.Black, '@');
                SetAttr("strengthWeight", 3);
                SetAttr("toughnessWeight", 2);
                SetAttr("dexterityWeight", 3);
                SetAttr("willpowerWeight", 2);
                SetAttr("vitalityWeight", 1);
                SetAttr("intelligenceWeight", 1);
                SetAttr("perceptionWeight", 2);
                Equipment["rightClaw"] = GameConfig.GetConfig("assistCombat") == "Enabled" ?
                    ItemFactory.NewItem("aragonite dagger", Position)! : ItemFactory.NewItem("dagger", Position)!;
                Equipment["shell"] = GameConfig.GetConfig("assistCombat") == "Enabled" ?
                    ItemFactory.NewItem("pelagium chainmail armor", Position)! : ItemFactory.NewItem("tunic", Position)!;

                Abilities.Add(AbilityFactory.NewAbility("Lurk"));
                AddTrait("darkvision");
            }

            PlayerClass = playerClass;

            foreach (string attr in AttributeNames)
            {
                SetAttr(attr, GetAttr($"{attr}Weight") * 2 + Dice.Roll("2d3"));
            }

            if (profile != null)
            {
                Profile = profile;
            }
            else
            {
                Profile = Profile.Load();
            }

            SetAttr("level", 1);
            SetAttr("experience", 0);
            SetAttr("molt", 0);
            SetAttr("maxHealth", GetMaxHealth());
            SetAttr("health", GetAttr("maxHealth"));
            SetAttr("maxEnergy", GetMaxEnergy());
            SetAttr("energy", GetAttr("maxEnergy"));
            SetAttr("satiation", 1500);
            SetAttr("coralCounter", 0);
            
            var ration = ItemFactory.NewItem("travel ration", Position, Map!)!;
            ration.Quantity = 2;
            AddItem(ration);
            var runeshell = ItemFactory.NewItem("runeshell of return", Position, Map!)!;
            AddItem(runeshell);

            if (WorldController.Depth > 3)
            {
                var pearl = ItemFactory.NewItem("dim lightpearl", Position, Map!)!;
                pearl.Mana = 1500;
                Equipment["pearl"] = pearl;
            }

            IdentifiedItems = new HashSet<string>
            {
                "runeshell of return"
            };
            Perks = new HashSet<Perk>();
            Gold = Dice.Roll("10d10");

            foreach (var item in Equipment.Values)
            {
                item.Identified = true;
            }

            SaveFastTraits();
        }

        public override void InitializeForMap(Map map)
        {
            foreach (var item in Equipment.Values)
            {
                item.Map = Map;
            }

            base.InitializeForMap(map);
        }

        public override void DropItem(Item item, Point point, int quantity = 1, bool quiet = false, bool instant = false)
        {
            if (WorldController.CurrentMap!.Traits.Contains("overworld"))
            {
                WorldController.Queue.SendMessage("Not here.");
                return;
            }

            // Can't drop more than quantity of Item
            if (quantity > item.Quantity) quantity = item.Quantity;

            // Must drop at least 1 item
            if (quantity <= 0) quantity = 1;

            bool foundItem = false;
            if (Inventory.Contains(item))
            {
                // Remove from inventory
                item.Quantity -= quantity;

                if (item.Quantity == 0)
                    Inventory.Remove(item);

                foundItem = true;

            }
            else
            {
                // Look for item in equipment
                foreach (var e in Equipment)
                {
                    if (e.Value == item)
                    {
                        Equipment.Remove(e.Key);
                        SaveFastTraits();
                        foundItem = true;
                        break;
                    }
                }
            }

            if (foundItem)
            {
                Item droppedItem = item.Copy();
                droppedItem.Quantity = quantity;
                droppedItem.Position = point;

                if (!quiet)
                {
                    WorldController.Queue.SendMessage($"You drop {droppedItem.ShortName(NameStyle.The)}.");
                }

                // Does a similar item exist on this space?
                var tile = Map!.GetTile(point);
                Item? existingItem = tile!.Items().FirstOrDefault(i => i.IsSameItem(item));
                if (existingItem == null)
                {
                    // Create a new item on the floor
                    Map!.AddObject(droppedItem);
                }
                else
                {
                    // Update Quantity on the floor item
                    existingItem.Quantity += quantity;
                }

                if (!instant) PassTurn(1000);
            }
        }

        public override void SaveFastTraits()
        {
            FastTraits = GetTraits().ToHashSet();
        }

        public override bool Move(Point newPosition, bool instant = false, bool ignoreMinor = false)
        {
            NextWork = 1000;
            Moved = base.Move(newPosition, false, ignoreMinor);

            var tile = Map!.GetTile(newPosition);
            if (tile != null && tile.Type == TerrainType.Runic)
            {
                WorldController.OpenRunicScreen();
            }

            int fortress = PerkLevel("fortress");
            int metal = ConditionStacks("Metal");

            if(fortress > 0 && !Moved)
            {
                AddCondition("fortress", Color.White, 2, false, 1);
                if(ConditionStacks("fortress") == 7 - fortress)
                {
                    Conditions.RemoveWhere(c => c.Name == "fortress");
                    AddCondition("Metal", Color.White, 8 - fortress);
                }
            }

            if (!instant)
                PassTurn(NextWork);

            return Moved;
        }

        public override int GetMaxHealth()
        {
            float level = GetAttr("level");
            float toughness = GetAttr("toughness");
            float maxHealth = (level + 2) * (toughness / 3) + 24;

            if (Rune != null && Rune.Name == "Volcanic")
            {
                maxHealth *= 0.9f;
            }

            if (AffixRank("lifeUp") > 0)
            {
                maxHealth *= 1.075f + AffixRank("lifeUp") * 0.025f;
            }

            if (GameConfig.GetConfig("assistHealth") == "Enabled")
            {
                maxHealth *= 2f;
            }

            if(WorldController.Depth < 5)
                maxHealth *= 1.5f;

            return (int)maxHealth;
        }

        public override int GetMaxEnergy()
        {
            float level = GetAttr("level");
            float willpower = GetAttr("willpower");
            float maxEnergy = willpower + 20 + level / 3;

            if (Rune != null && Rune.Name == "Saltsilver")
            {
                maxEnergy *= 0.9f;
            }

            return (int)maxEnergy;
        }

        public override float GetHealthRegen()
        {
            float level = GetAttr("level");
            float vitality = GetAttr("vitality");

            float baseRegen = ((level + 2) * (vitality / 3) + 24) / 100;
            float multiplier = 1;

            if (Map!.Traits.Contains("overworld"))
            {
                baseRegen *= 20;
            }

            if (AffixRank("regeneration") > 0)
            {
                multiplier += 0.2f + AffixRank("regeneration") * 0.1f;
            }

            if (PerkLevel("vitalEssence") > 0)
            {
                multiplier += 0.1f + 0.1f * PerkLevel("vitalEssence");
            }

            if (Rune != null && Rune.Name == "Metabolic")
            {
                multiplier += 0.2f;
            }

            float restFactor = Math.Min(10, RestTime) * 0.1f;

            int vitalEssence = PerkLevel("vitalEssence");
            if (vitalEssence > 0)
            {
                restFactor = Math.Min(restFactor * 2, 1);
            }
            if (vitalEssence == 3 || GameConfig.GetConfig("assistHealth") == "Enabled") restFactor = 1;

            float regen = baseRegen *= multiplier * restFactor;

            regen += GetAttr("maxHealth") * 0.01f * ConditionStacks("Knit");

            return regen * HP_REGEN_RATE;
        }

        public override float GetEnergyRegen()
        {
            float level = GetAttr("level");
            float intelligence = GetAttr("intelligence");
            float baseRegen = (intelligence + 20 + level / 3) / 50;
            float multiplier = 1;

            if (Conditions.Any(c => c.Name == "Hidden") || Conditions.Any(c => c.Name == "Fury") || Conditions.Any(c => c.Name == "Stand Ground"))
            {
                baseRegen *= 0.1f;
            }

            var traits = GetTraits();
            foreach (var trait in traits)
            {
                switch (trait)
                {
                    case "energyRegen":
                        multiplier += 0.5f;
                        break;
                    case "draining":
                        multiplier -= AffixRank("draining") * 0.1f + 0.1f;
                        break;
                }
            }

            var regen = baseRegen * multiplier;

            regen += GetAttr("maxEnergy") * 0.015f * ConditionStacks("Surge");

            return regen * EN_REGEN_RATE;
        }

        public override void RecoverHealth(float healing, bool boostable = false)
        {
            if (boostable)
            {
                if (PerkLevel("powerfulHeart") > 0)
                {
                    healing *= 1.1f + PerkLevel("powerfulHeart") * 0.1f;
                }

                if(WorldController.Depth > 6)
                {
                    healing *= 0.67f;
                }
            }

            var maxHealth = GetAttr("maxHealth");
            var beforeHealth = GetAttr("health");
            var afterHealth = Math.Min(beforeHealth + healing, maxHealth);

            if (beforeHealth < maxHealth && afterHealth == maxHealth)
                Alerted = true;

            var powerfulHeart = PerkLevel("powerfulHeart");
            if(powerfulHeart > 0 && boostable)
            {
                int chance = powerfulHeart * 6;
                if (powerfulHeart == 3) chance = 20;
                if(Dice.Roll("1d20") <= chance)
                {
                    AddCondition("Knit", Color.White, 10);
                }
            }

            SetAttr("health", afterHealth);
        }

        public List<string> GetTraits()
        {
            var traits = new List<string>(Traits);

            var affixes = Equipment.Values.SelectMany(i => i.Affixes, (i, a) => a);
            foreach (var affix in affixes)
            {
                traits.Add(affix.ID);
            }

            if (Rune != null)
            {
                switch (Rune.Name)
                {
                    case "Volcanic":
                        traits.Add("resistHeat");
                        break;
                    case "Glacial":
                        traits.Add("resistCold");
                        break;
                    case "Saltsilver":
                        traits.Add("resistSalt");
                        break;
                }
            }

            return traits;
        }

        public bool HasItem(string itemName)
        {
            if (Inventory.Any(i => i.Name == itemName)) return true;
            if (Equipment.Values.Any(i => i.Name == itemName)) return true;
            return false;
        }

        public int ToNextLevel()
        {
            int level = (int)GetAttr("level");
            int exp = (int)(Math.Pow(1.4, level) * 100);
            return exp;
        }

        public LightLevel LightLevel(Point position, float dimRadius = -1, float brightRadius = -1, bool recalculate = true)
        {
            if (dimRadius == -1) dimRadius = DimLightRadius();
            if (brightRadius == -1) brightRadius = BrightLightRadius();

            if (recalculate)
            {
                if (FOV == null)
                {
                    var visibilityView = Map!.GetVisibilityView();
                    FOV = new RecursiveShadowcastingFOV(visibilityView);
                }
                FOV.Calculate(Position, dimRadius);
            }

            if (FOV!.BooleanResultView[position.X, position.Y])
            {
                if (Utils.IsWithinDistance(Position, position, brightRadius))
                {
                    return GameSettings.LightLevel.Bright;
                }
                else
                {
                    return GameSettings.LightLevel.Dim;
                }
            }
            return GameSettings.LightLevel.None;
        }

        public float BrightLightRadius()
        {
            int perA = Adjust("perception");

            float light = WorldController.CurrentDungeon!.Light + (float)Math.Floor(perA * 0.5f) - 1;
            var pearl = GetEquipment("pearl");
            if (pearl != null && pearl.Activated)
            {
                light += pearl.GetBrightness();
            }

            if (HasCondition("Radiant"))
            {
                light += 4;
            }

            var weapon = GetEquipment("rightClaw");
            if (weapon != null)
            {
                var radiant = weapon.Affixes.FirstOrDefault(a => a.ID == "radiant");
                if (radiant != null)
                {
                    light += 2 + radiant.Rank;
                }
            }

            if (Rune != null && Rune.Name == "Vigil")
            {
                light -= 0.75f;
            }

            if (PerkLevel("scout") > 0 && ConditionStacks("Focus") > 0)
            {
                light += 1 + ConditionStacks("Focus");
            }

            if (HasCondition("Blind") || HasCondition("Hidden"))
                return Math.Min(light, 1.5f);

            if (Map!.Traits.Contains("dark"))
            {
                light -= 3;
            }

            return Math.Max(light, 1);
        }

        public float DimLightRadius()
        {
            int perA = Adjust("perception");

            float light = WorldController.CurrentDungeon!.Light * 2 + (float)Math.Floor(perA * 0.6f) - 1;
            var pearl = GetEquipment("pearl");
            if (pearl != null && pearl.Activated)
            {
                light += pearl.GetBrightness() * 1.5f;
            }

            if (HasCondition("Radiant"))
            {
                light += 5;
            }

            var weapon = GetEquipment("rightClaw");
            if(weapon != null)
            {
                var radiant = weapon.Affixes.FirstOrDefault(a => a.ID == "radiant");
                if(radiant != null)
                {
                    light += 2 + radiant.Rank;
                }
            }

            if (Rune != null && Rune.Name == "Vigil")
            {
                light -= 0.75f;
            }
            
            if (PerkLevel("scout") > 0 && ConditionStacks("Focus") > 0)
            {
                light += 1 + ConditionStacks("Focus");
            }

            if (HasCondition("Blind") || HasCondition("Hidden") && !HasTrait("darkvision"))
                return Math.Min(light, 2.5f);

            if(Map!.Traits.Contains("dark"))
            {
                light -= 3;
            }

            return Math.Max(light, 2);
        }

        public int TotalWeight()
        {
            return Inventory.Sum(x => x.Weight * x.Quantity) + Equipment.Values.Sum(x => x.Weight);
        }

        public int CarryingCapacity()
        {
            float capacity = 100;
            capacity += (int)GetAttr("strength") * 20;
            capacity += (int)GetAttr("toughness") * 20;

            int beastOfBurdenLevel = PerkLevel("beastOfBurden");
            if (beastOfBurdenLevel > 0)
            {
                capacity *= 1 + (0.05f + 0.05f * beastOfBurdenLevel);
            }

            if (Rune != null && Rune.Name == "Hoarding")
            {
                capacity *= 1.1f;
            }

            if (GameConfig.GetConfig("assistCarry") == "Enabled")
            {
                capacity *= 3;
            }

            return (int)capacity;
        }

        public WeightClass WeightClass()
        {
            int weight = TotalWeight();
            int capacity = CarryingCapacity();
            if (weight < capacity * 0.6)
            {
                return GameSettings.WeightClass.Unencumbered;
            }
            else if (weight < capacity * 0.8)
            {
                return GameSettings.WeightClass.Burdened;
            }
            else if (weight < capacity)
            {
                return GameSettings.WeightClass.Overburdened;
            }
            else
            {
                return GameSettings.WeightClass.Crushed;
            }
        }

        public bool RunToStairs(bool up)
        {
            if (HasCondition("stunned"))
            {
                WorldController.Queue.SendMessage("Not while stunned.");
                return false;
            }
            else if (HasCondition("confused"))
            {
                WorldController.Queue.SendMessage("Not while confused.");
                return false;
            }
            else if (HasCondition("paralyzed"))
            {
                WorldController.Queue.SendMessage("Not while paralyzed.");
                return false;
            }

            var walkabilityView = Map!.GetKnownWalkabilityView();
            var stairs = Map!.GetAllStairs(up);
            var paths = new HashSet<GoRogue.Pathing.Path>();

            foreach (var stair in stairs)
            {
                var astar = new AStar(walkabilityView, Distance.Chebyshev);
                var path = astar.ShortestPath(Position, stair);
                if (path != null)
                {
                    paths.Add(path);
                }
            }

            int shortest = 999;
            Path = null;
            foreach (var path in paths)
            {
                if (path.Length < shortest)
                {
                    shortest = path.Length;
                    Path = path;
                }
            }
            PathStep = 0;


            if (Path == null)
            {
                var upString = up ? "up" : "down";
                WorldController.Queue.SendMessage($"Can't find any {upString} staircases.");
                return false;
            }

            var runCounter = 0;
            Alerted = false;

            // Loop until break
            while (runCounter < 100)
            {
                if (Path.Length <= PathStep)
                {
                    // Past end of path, we're done
                    break;
                }

                // Look ahead
                var nextPoint = Path.GetStep(PathStep);
                var nextTile = Map.GetTile(nextPoint);
                if (!nextTile!.Walkable || (nextTile.Trap() != null && nextTile.Trap()!.IsVisible))
                {
                    // Stop
                    break;
                }

                if (nextTile.Occupant() != null) break;

                Moved = Move(nextPoint, false, true);

                if (Alerted) break;

                PathStep++;
                runCounter++;
            }

            return true;
        }

        public void Run(Direction direction)
        {
            var runCounter = 0;
            int lastExitCount = -1;
            Alerted = false;

            if (direction != Direction.None)
            {
                if (HasCondition("stunned"))
                {
                    WorldController.Queue.SendMessage("Not while stunned.");
                    return;
                }
                else if (HasCondition("confused"))
                {
                    WorldController.Queue.SendMessage("Not while confused.");
                    return;
                }
                else if (HasCondition("paralyzed"))
                {
                    WorldController.Queue.SendMessage("Not while paralyzed.");
                    return;
                }


            }

            Dictionary<Direction, Tile> exits;

            // Loop until break
            while (runCounter < 100)
            {
                // Look ahead
                var nextTile = WorldController.CurrentMap!.GetTile(Position + direction);
                if (nextTile == null) break;
                if (!nextTile.Walkable || (nextTile.Occupant() != null && !nextTile.Occupant()!.IsPlayer()) || (nextTile.Door() != null && nextTile.Door()!.IsClosed) ||
                    (nextTile.Trap() != null && nextTile.Trap()!.IsVisible))
                {
                    // Stop
                    break;
                }
                if (direction != Direction.None && nextTile.Occupant() != null) break;

                Moved = Move(Position + direction);

                if (Alerted) break;

                // Only do advanced pathing on a cardinal run
                if (direction.IsCardinal())
                {
                    // Check available directions
                    exits = Map!.GetAdjacentTiles(Position).Where(t => t.Value.Walkable && t.Value.Position != Position - direction && t.Key.IsCardinal())
                        .ToDictionary(t => t.Key, t => t.Value);
                    int exitCount = exits.Count();
                    if (lastExitCount == -1)
                    {
                        // We just started... don't worry about it
                    }
                    else if (exitCount < lastExitCount)
                    {
                        // Dead end... stop running
                        break;
                    }
                    else if (exitCount == 1 && lastExitCount == 1)
                    {
                        // reorient towards the only exit
                        direction = exits.First().Key;
                    }
                    else if (exitCount >= 2 && lastExitCount < exitCount)
                    {
                        // The path opened up, stop running
                        break;
                    }
                    lastExitCount = exitCount;
                }

                runCounter++;
            }
        }

        public void TogglePearl(bool instant = false)
        {
            if (WorldController.CurrentMap!.Traits.Contains("overworld"))
            {
                WorldController.Queue.SendMessage("Not here.");
                return;
            }

            var pearl = GetEquipment("pearl");
            if (pearl == null)
            {
                WorldController.Queue.SendMessage("You don't have a lightpearl equipped.");
                return;
            }
            else
            {
                if (pearl.Name == "void pearl" || pearl.Name == "pelagic pearl" || pearl.Name == "caloric pearl")
                {
                    WorldController.Queue.SendMessage($"{Utils.Capitalize(pearl.ShortName(NameStyle.The, NameDetail.SuppressWeight, true))} can't be activated.");
                }
                else
                {
                    if (pearl.Activated)
                    {
                        WorldController.Queue.SendMessage($"You darken {pearl.ShortName(NameStyle.The)}.");
                        pearl.Activated = false;
                        Appearance.Background = Color.Black;
                    }
                    else
                    {
                        if (pearl.GetMaxMana() == -1)
                        {
                            WorldController.Queue.SendMessage($"You ignite {pearl.ShortName(NameStyle.The)}.");
                            pearl.Activated = true;
                            Appearance.Background = new Color(0.25f, 0.25f, 0);
                        }
                        else
                        {
                            if (pearl.Mana > 10)
                            {
                                WorldController.Queue.SendMessage($"You ignite {pearl.ShortName(NameStyle.The)}.");
                                pearl.Activated = true;
                                pearl.Mana -= 10;
                                Appearance.Background = new Color(0.25f, 0.25f, 0);
                            }
                            else
                            {
                                WorldController.Queue.SendMessage($"Your {pearl.ShortName()} sputters and crumbles.");
                                Equipment.Remove("pearl");
                            }
                        }
                    }
                }
            }

            var hidden = Conditions.FirstOrDefault(c => c.Name == "Hidden");
            if (hidden != null)
            {
                Conditions.Remove(hidden);
                WorldController.Queue.SendMessage($"You are no longer hidden.");
            }

            Moved = false;
            if (!instant)
            {
                PassTurn(1000);
            }
        }

        public bool EquipItem(Item item, string equipmentSlot = "", bool instant = false)
        {
            if (HasCondition("paralyzed"))
            {
                WorldController.Queue.SendMessage("Not while paralyzed.");
            }

            if (item.Type == ItemType.Jewelry && !KnowsItem(item.Name))
            {
                IdentifiedItems.Add(item.Name);
            }

            if (Inventory.Contains(item))
            {
                if (string.IsNullOrEmpty(equipmentSlot))
                {
                    if (item.Type == ItemType.Weapon)
                    {
                        equipmentSlot = "rightClaw";
                    }
                    else if (item.Type == ItemType.Offhand)
                    {
                        equipmentSlot = "leftClaw";
                    }
                    else if (item.Type == ItemType.Armor)
                    {
                        equipmentSlot = "shell";
                    }
                    else if (item.Type == ItemType.Mask)
                    {
                        equipmentSlot = "face";
                    }
                    else if (item.Type == ItemType.Jewelry)
                    {
                        // Try to pick an empty slot
                        if (!Equipment.ContainsKey("jewelry1"))
                        {
                            equipmentSlot = "jewelry1";
                        }
                        else if (!Equipment.ContainsKey("jewelry2"))
                        {
                            equipmentSlot = "jewelry2";
                        }
                        else
                        {
                            // Both are full, try to find a slot that can be emptied
                            if (!Equipment["jewelry1"].Cursed && GameConfig.GetConfig("assistCurse") != "Enabled")
                            {
                                equipmentSlot = "jewelry1";
                            }
                            else
                            {
                                equipmentSlot = "jewelry2";
                            }
                        }
                    }
                    else if (item.Type == ItemType.Lightpearl)
                    {
                        equipmentSlot = "pearl";
                        item.Activated = false;
                        Appearance.Background = Color.Black;
                    }
                }

                if (string.IsNullOrEmpty(equipmentSlot))
                {
                    return false;
                }

                if (equipmentSlot == "rightClaw")
                {
                    if (item.HasTrait("twoHanded"))
                    {
                        // Unequip your offhand
                        var offhand = GetEquipment("leftClaw");
                        if (offhand != null)
                        {
                            if (offhand.Cursed && GameConfig.GetConfig("assistCurse") != "Enabled")
                            {
                                WorldController.Queue.SendMessage($"The curse prevents you from removing {offhand.ShortName(NameStyle.The)}!");
                                return false;
                            }
                            else
                            {
                                WorldController.Queue.SendMessage($"You put away {offhand.DetailedName(NameStyle.The, false, NameDetail.SuppressWeight, true)}.");
                                AddItem(offhand);
                                Equipment.Remove("leftClaw");
                                SaveFastTraits();
                            }
                        }
                    }
                }

                if (item.Cursed && !item.Identified)
                {
                    int avoidRoll = Dice.Roll("1d100");
                    if (avoidRoll <= PerkLevel("cursedBlood") * 20)
                    {
                        WorldController.Queue.SendMessage("{{orange}}Sensing a curse, you stop right before equipping it!{{end}}");
                        return false;
                    }
                }

                Item? equippedItem = GetEquipment(equipmentSlot);

                if (equippedItem != null)
                {
                    if (equippedItem.Cursed && GameConfig.GetConfig("assistCurse") != "Enabled")
                    {
                        WorldController.Queue.SendMessage($"The curse prevents you from removing {equippedItem.ShortName(NameStyle.The)}!");
                        return false;
                    }
                    WorldController.Queue.SendMessage($"You put away {equippedItem.DetailedName(NameStyle.The, false, NameDetail.SuppressWeight, true)}.");
                    // Unequip the item and put it back in your inventory
                    AddItem(equippedItem);
                }

                if (equipmentSlot == "leftClaw")
                {
                    var weapon = GetEquipment("rightClaw");
                    if (weapon != null && weapon.HasTrait("twoHanded"))
                    {
                        WorldController.Queue.SendMessage($"Your {weapon.ShortName()} requires both claws to wield.");
                        return false;
                    }
                }

                item.Identified = true;

                Equipment[equipmentSlot] = item;

                // Remove from inventory
                Inventory.Remove(item);
                if (item.Quantity > 1)
                {
                    var leftover = item.Copy();
                    item.Quantity = 1;
                    leftover.Quantity--;
                    Inventory.Add(leftover);
                }

                if (IsPlayer())
                {
                    WorldController.Queue.SendMessage($"Equipped {item.DetailedName(NameStyle.The, equipmentSlot.StartsWith("quiver"), NameDetail.Normal, true)}.");
                    if (item.Cursed)
                    {
                        switch (item.Type)
                        {
                            case ItemType.Weapon:
                            case ItemType.Offhand:
                                if (equipmentSlot.StartsWith("quiver"))
                                {
                                    WorldController.Queue.SendMessage("It refuses to leave your quiver!");
                                }
                                else
                                {
                                    WorldController.Queue.SendMessage("Your claw tightens painfully around it!");
                                }
                                break;
                            case ItemType.Armor:
                                WorldController.Queue.SendMessage("It tightens painfully around your shell!");
                                break;
                            case ItemType.Mask:
                                WorldController.Queue.SendMessage("It tightens painfully around your face!");
                                break;
                            case ItemType.Jewelry:
                                WorldController.Queue.SendMessage("It tightens painfully around your leg!");
                                break;
                        }
                    }
                }
            }
            else
            {
                // This should never happen
                if (IsPlayer())
                    WorldController.Queue.SendMessage("You can't equip that.");
            }

            SaveFastTraits();
            SetAttr("maxHealth", GetMaxHealth());
            SetAttr("maxEnergy", GetMaxEnergy());

            if(Equipment.Count(e => e.Value.HasTrait("artifact")) >= 3)
            {
                WorldController.UnlockAchievement("equipArtifacts");
            }
            if (!instant)
            {
                PassTurn(1000);
            }
            return true;
        }

        public void PurgeEquipment()
        {
            foreach (var item in Equipment.Values)
            {
                Item droppedItem = item.Copy();
                droppedItem.Quantity = 1;
                droppedItem.Position = Position;

                // Does a similar item exist on this space?
                var tile = Map!.GetTile(Position);
                Item? existingItem = tile!.Items().FirstOrDefault(i => i.IsSameItem(item));
                if (existingItem == null)
                {
                    // Create a new item on the floor
                    Map!.AddObject(droppedItem);
                }
                else
                {
                    // Update Quantity on the floor item
                    existingItem.Quantity++;
                }
            }

            Equipment.Clear();
            SaveFastTraits();
        }

        public bool RemoveItem(Item item, bool quiet = false)
        {
            item.Thrown = false;
            string? slot = Equipment.Keys.FirstOrDefault(k => Equipment[k] == item);
            if (!string.IsNullOrEmpty(slot))
            {
                if (item.Cursed && GameConfig.GetConfig("assistCurse") != "Enabled")
                {
                    WorldController.Queue.SendMessage($"The curse prevents you from removing {item.ShortName(NameStyle.The)}!");
                    return false;
                }
                // Unequip the item and put it back in your inventory
                AddItem(item);

                Equipment.Remove(slot);
                if (IsPlayer() && !quiet)
                    WorldController.Queue.SendMessage($"You put away {item.ShortName(NameStyle.The, NameDetail.Normal, true, false, true)}.");
            }
            else
            {
                // This should never happen
                if (IsPlayer())
                    WorldController.Queue.SendMessage("You can't remove that.");
            }

            if (item.Type == ItemType.Lightpearl)
            {
                item.Activated = false;
                Appearance.Background = Color.Black;
            }

            SetAttr("maxHealth", GetMaxHealth());
            SetAttr("maxEnergy", GetMaxEnergy());
            SaveFastTraits();

            return true;
        }

        public Item? GetEquipment(string slot)
        {
            if (Equipment.ContainsKey(slot)) return Equipment[slot];
            return null;
        }

        public string GetNextQuiver()
        {
            string quiver = "quiver1";
            if (!Equipment.ContainsKey(quiver)) quiver = "quiver2";
            if (!Equipment.ContainsKey(quiver)) quiver = "quiver3";
            if (!Equipment.ContainsKey(quiver) && HasTrait("bigQuiver")) quiver = "quiver4";
            if (!Equipment.ContainsKey(quiver)) return string.Empty;

            return quiver;
        }
        public string GetNextEmptyQuiver()
        {
            string quiver = "quiver1";
            if (Equipment.ContainsKey(quiver)) quiver = "quiver2";
            if (Equipment.ContainsKey(quiver)) quiver = "quiver3";
            if (Equipment.ContainsKey(quiver) && HasTrait("bigQuiver")) quiver = "quiver4";
            if (Equipment.ContainsKey(quiver)) return string.Empty;

            return quiver;
        }

        public override bool ApplyItem(Item item)
        {
            bool returnToMap = true;
            if (Inventory.Contains(item))
            {
                if (item.Type == ItemType.Food)
                {
                    if (GetAttr("satiation") > 2500)
                    {
                        WorldController.Queue.SendMessage($"You're too full to eat.");
                    }
                    else
                    {
                        // Remove from inventory
                        item.Quantity--;

                        if (item.Quantity == 0)
                            Inventory.Remove(item);

                        WorldController.Queue.SendMessage($"You eat {item.ShortName(NameStyle.The, NameDetail.Normal, true)}.");
                        SetAttr("satiation", GetAttr("satiation") + item.Satiation);

                        if (item.HasTrait("snack"))
                        {
                            WorldController.Queue.SendMessage($"It isn't very filling...");
                        }
                        else if (item.HasTrait("tasty"))
                        {
                            WorldController.Queue.SendMessage($"What a great meal!");
                        }
                        else if (item.HasTrait("inedible"))
                        {
                            WorldController.Queue.SendMessage($"Disgusting! You vomit!");
                        }
                        else if (item.HasTrait("fatal"))
                        {
                            WorldController.Queue.SendMessage($"You regret this immediately!");
                            Die("ate something they shouldn't have");
                        }
                        var voraciousEater = PerkLevel("voraciousEater");
                        if (item.HasTrait("minorHeal") || voraciousEater > 0)
                        {
                            float healing = 0;
                            if (voraciousEater > 0 && item.Material == "meat")
                            {
                                healing = GetAttr("maxHealth") * (0.1f + 0.075f * PerkLevel("voraciousEater"));
                                if (item.Satiation <= 0)
                                {
                                    healing = 0;
                                }
                                else
                                {
                                    healing *= (float)item.Satiation / 500;
                                }
                                AddCondition("Might", Color.White, 20, true, voraciousEater);

                            }
                            if (item.HasTrait("minorHeal")) healing += Dice.Roll("1d4+4");

                            if (healing > 0)
                            {
                                RecoverHealth(healing, true);
                                WorldController.Queue.SendMessage($"You feel better!");
                            }
                        }

                        int voraciousIntellect = PerkLevel("voraciousIntellect");
                        if (!string.IsNullOrEmpty(item.MonsterName) && voraciousIntellect > 0)
                        {
                            var template = MonsterFactory.GetMonsterTemplate(item.MonsterName);
                            if(template != null)
                            {
                                float exp = (float)Math.Pow(EXPERIENCE_POWER, (item.MonsterLevel + template.threatLevel) / 2) * Dice.Roll("8+1d3") * template.expMultiplier * EXPERIENCE_RATE * voraciousIntellect / 4;
                                GainExperience(exp);
                            }
                        }
                        if (item.HasTrait("hot"))
                        {
                            if (HasTrait("resistHeat"))
                            {
                                WorldController.Queue.SendMessage($"Extra spicy.");
                            }
                            else
                            {
                                int damage = Dice.Roll("2d6");
                                TakeDamage(damage, DamageType.Heat, null, "eating something hot");
                                WorldController.Queue.SendMessage($"It burns your stomach!");
                            }
                        }
                        if (item.HasTrait("minorPoison"))
                        {
                            WorldController.Queue.SendMessage("Urgh, it was poisonous!");

                            if (StatusCheck("Poisoned", "physical", 10))
                            {
                                AddCondition("Poisoned", Color.White, Dice.Roll("40+1d40"));
                            }
                            else
                            {
                                WorldController.Queue.SendMessage("You resist the poison!");
                                if (AffixRank("seaAegis") > 0)
                                {
                                    AddCondition("Metal", Color.White, 10, true, 2);
                                }
                            }
                        }
                        else if (item.HasTrait("poison"))
                        {
                            WorldController.Queue.SendMessage("Urgh, it was poisonous!");

                            if (StatusCheck("Poisoned", "physical", 20))
                            {
                                AddCondition("Poisoned", Color.White, Dice.Roll("50+1d50"));
                            }
                            else
                            {
                                WorldController.Queue.SendMessage("You resist the poison!");
                                if (AffixRank("seaAegis") > 0)
                                {
                                    AddCondition("Metal", Color.White, 10, true, 2);
                                }
                            }
                        }

                        if (item.HasTrait("resistShock") && Dice.Roll("1d4") == 1)
                        {
                            WorldController.Queue.SendMessage("{{orange}}Electricity crackles in your shell!{{end}}");
                            AddTrait("resistShock");
                            SaveFastTraits();
                        }
                        else if (item.HasTrait("resistHeat") && Dice.Roll("1d4") == 1)
                        {
                            WorldController.Queue.SendMessage("{{orange}}Great heat warms you from within!{{end}}");
                            AddTrait("resistHeat");
                            SaveFastTraits();
                        }
                        else if (item.HasTrait("resistCold") && Dice.Roll("1d4") == 1)
                        {
                            WorldController.Queue.SendMessage("{{orange}}Your body fills with tranquil cold!{{end}}");
                            AddTrait("resistCold");
                            SaveFastTraits();
                        }
                        else if (item.HasTrait("resistSalt") && Dice.Roll("1d4") == 1)
                        {
                            WorldController.Queue.SendMessage("{{orange}}You no longer fear the most saline of waters!{{end}}");
                            AddTrait("resistSalt");
                            SaveFastTraits();
                        }

                        if (item.HasTrait("paralyze"))
                        {
                            int paralyzeRoll = Dice.Roll("1d20");
                            WorldController.Queue.SendMessage("Urgh, it was toxic!");
                            if (StatusCheck("Paralyzed", "physical", 10))
                            {
                                WorldController.Queue.SendMessage("You are paralyzed!");
                                AddCondition("Paralyzed", Color.White, Dice.Roll("1d4+6"));
                            }
                            else
                            {
                                WorldController.Queue.SendMessage("You resist the poison!");
                                if (AffixRank("seaAegis") > 0)
                                {
                                    AddCondition("Metal", Color.White, 10, true, 2);
                                }
                            }
                        }

                        if(AffixRank("hermit") > 0)
                        {
                            AddCondition("Knit", Color.White, 10, true, 3);
                        }
                        Moved = false;
                        PassTurn(2500);
                    }
                }
                else if (item.Type == ItemType.Runeshell)
                {
                    if (WorldController.CurrentMap!.Traits.Contains("overworld"))
                    {
                        WorldController.Queue.SendMessage("Not here.");
                        return true;
                    }

                    bool remove = true;
                    if (AffixRank("reefRegalia") > 0 && Dice.Roll("1d20") <= 4)
                    {
                        remove = false;
                    }
                    else
                    {
                        // Remove from inventory
                        item.Quantity--;

                        if (item.Quantity == 0)
                            Inventory.Remove(item);
                    }

                    bool identify = false;
                    switch (item.Name)
                    {
                        case "runeshell of teleportation":
                            if (Map!.Traits.Contains("noteleport"))
                            {
                                WorldController.Queue.SendMessage("A mysterious force prevents teleportation.");
                                identify = true;
                            }
                            else
                            {
                                var tile = Map!.GetUnoccupiedTile(Position);
                                if (tile == null)
                                {
                                    WorldController.Queue.SendMessage("Nothing happens.");
                                }
                                else
                                {
                                    WorldController.Queue.SendMessage("You warp through space!");
                                    Move(tile.Position, true);
                                    identify = true;
                                    int warp = PerkLevel("warp");
                                    if(warp > 0)
                                    {
                                        AddCondition("Blur", Color.White, 10, true, warp);
                                    }
                                }
                            }
                            break;
                        case "runeshell of blink":
                            if (Map!.Traits.Contains("noteleport"))
                            {
                                WorldController.Queue.SendMessage("A mysterious force prevents teleportation.");
                                identify = true;
                            }
                            else
                            {
                                var tiles = VisiblePoints()
                                    .Where(i => Utils.IsWithinDistance(i, Position, 10) && !Utils.IsWithinDistance(i, Position, 2))
                                    .Select(p => Map.GetTile(p))
                                    .Where(t => t != null && t.IsEmpty())
                                    .ToList();

                                if (!tiles.Any())
                                {
                                    WorldController.Queue.SendMessage("Nothing happens.");
                                }
                                var tile = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(tiles);

                                WorldController.Queue.SendMessage("You warp through space!");
                                Map.QueueLineEffect(Position, tile!.Position, Color.White);
                                Move(tile!.Position, true);
                                identify = true;
                            }
                            break;
                        case "runeshell of summoning":
                            var availableSpaces = Map!.GetAdjacentTiles(Position).Select(v => v.Value).Where(t => t.IsEmpty()).ToList();
                            if (availableSpaces.Count > 0)
                            {
                                var summonTile = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(availableSpaces);
                                var monster = Map!.SummonMonster(summonTile.Position);

                                if (monster != null)
                                {
                                    WorldController.Queue.SendMessage($"{Utils.Capitalize(monster.GetName(NameStyle.A))} appears!");
                                    identify = true;
                                }
                                else
                                {
                                    WorldController.Queue.SendMessage("Nothing happens.");
                                }
                            }
                            else
                            {
                                WorldController.Queue.SendMessage("Nothing happens.");
                            }
                            break;
                        case "runeshell of drying":
                            WorldController.Queue.SendMessage("For a brief moment, you feel dry.");
                            identify = true;
                            break;
                        case "runeshell of identify":
                            var otherItems = Inventory.Where(i => i.CanIdentify() && !KnowsItem(i.Name) && i.Name != item.Name);
                            if (otherItems.Count() > 0)
                            {
                                WorldController.Root!.OpenInventory(item.Name);
                                identify = true;
                                returnToMap = false;
                            }
                            else
                            {
                                otherItems = Equipment.Values.Where(i => i.CanIdentify() && !KnowsItem(i.Name));
                                if (otherItems.Count() > 0)
                                {
                                    WorldController.Root!.OpenInventory(item.Name, true);
                                    identify = true;
                                    returnToMap = false;
                                }
                                else
                                {
                                    WorldController.Queue.SendMessage("Nothing happens.");
                                }
                            }
                            break;
                        case "runeshell of enchanting":
                            if (Inventory.Any(i => i.CanEnchant()))
                            {
                                WorldController.Root!.OpenInventory(item.Name);
                                identify = true;
                                returnToMap = false;
                            }
                            else if (Equipment.Values.Any(i => i.CanEnchant()))
                            {
                                WorldController.Root!.OpenInventory(item.Name, true);
                                identify = true;
                                returnToMap = false;
                            }
                            else
                            {
                                WorldController.Queue.SendMessage("Nothing happens.");
                            }
                            break;
                        case "runeshell of uncursing":
                            if (Inventory.Any(i => i.CanUncurse()))
                            {
                                WorldController.Root!.OpenInventory(item.Name);
                                identify = true;
                                returnToMap = false;
                            }
                            else if (Equipment.Values.Any(i => i.CanUncurse()))
                            {
                                WorldController.Root!.OpenInventory(item.Name, true);
                                identify = true;
                                returnToMap = false;
                            }
                            else
                            {
                                WorldController.Queue.SendMessage("Nothing happens.");
                            }
                            break;
                        case "runeshell of cursing":
                            if (Inventory.Any(i => i.CanCurse()))
                            {
                                WorldController.Root!.OpenInventory(item.Name);
                                identify = true;
                                returnToMap = false;
                            }
                            else if (Equipment.Values.Any(i => i.CanCurse()))
                            {
                                WorldController.Root!.OpenInventory(item.Name, true);
                                identify = true;
                                returnToMap = false;
                            }
                            else
                            {
                                WorldController.Queue.SendMessage("Nothing happens.");
                            }
                            break;
                        case "runeshell of clairvoyance":
                            WorldController.Queue.SendMessage("Images of unseen places fill your mind.");
                            for (int i = 0; i < Map!.MapConsole.Width; i++)
                            {
                                for (int j = 0; j < Map.MapConsole.Height; j++)
                                {
                                    if (Dice.Roll("1d3") == 1)
                                    {
                                        var mapTile = Map.GetTile((i, j));
                                        if (mapTile != null)
                                        {
                                            var adjacentTiles = Map.GetAdjacentTiles(mapTile.Position);
                                            if (adjacentTiles.Values.Any(t => t.Walkable))
                                            {
                                                Map.MemorizeTile(mapTile.Position);
                                            }
                                        }
                                    }
                                }
                            }
                            identify = true;
                            break;
                        case "runeshell of trap detection":
                            int trapCount = 0;
                            for (int i = 0; i < GAME_WIDTH; i++)
                            {
                                for (int j = 0; j < GAME_HEIGHT; j++)
                                {
                                    var inspectTile = Map!.GetTile((i, j));
                                    if (inspectTile == null) continue;
                                    if (inspectTile.Trap() != null)
                                    {
                                        inspectTile.Trap()!.IsVisible = true;
                                        Map.MemorizeTile(inspectTile.Position, inspectTile.Trap()!.Appearance);
                                        Map.QueueTileEffect(inspectTile.Position, Color.Pink, true);
                                        trapCount++;
                                    }
                                }
                            }
                            if (trapCount == 0)
                            {
                                WorldController.Queue.SendMessage("You sense no traps nearby.");
                            }
                            else if (trapCount == 1)
                            {
                                WorldController.Queue.SendMessage("You sense a trap nearby.");
                            }
                            else
                            {
                                WorldController.Queue.SendMessage("You sense traps nearby.");
                            }
                            identify = true;
                            break;
                        case "runeshell of item detection":
                            int itemCount = 0;
                            for (int i = 0; i < GAME_WIDTH; i++)
                            {
                                for (int j = 0; j < GAME_HEIGHT; j++)
                                {
                                    var inspectTile = Map!.GetTile((i, j));
                                    if (inspectTile == null) continue;
                                    if (inspectTile.Items().Count > 0)
                                    {
                                        Map.MemorizeTile(inspectTile.Position, inspectTile.Items().First().Appearance);
                                        Map.QueueTileEffect(inspectTile.Position, Color.LightGreen, true);
                                        itemCount++;
                                    }
                                }
                            }
                            if (itemCount == 0)
                            {
                                WorldController.Queue.SendMessage("You sense no items nearby.");
                            }
                            else if (itemCount == 1)
                            {
                                WorldController.Queue.SendMessage("You sense an item nearby.");
                            }
                            else
                            {
                                WorldController.Queue.SendMessage("You sense items nearby.");
                            }
                            identify = true;
                            break;
                        case "runeshell of peace":
                            WorldController.Queue.SendMessage("A wave of peaceful energy washes over you.");
                            var entities = Map!.GetEntities().Where(e => !e.IsPlayer());
                            foreach (var entity in entities)
                            {
                                if (Utils.IsWithinDistance(Position, entity.Position, 10))
                                {
                                    entity.State = EntityState.Idle;
                                    entity.Patience = 30;
                                    entity.AddCondition("Peace", Color.White, Dice.Roll("15+1d15"));
                                }
                            }
                            Map.QueuePulseEffect(Position, 10, Color.Green);
                            identify = true;
                            break;
                        case "runeshell of riches":
                            WorldController.Queue.SendMessage("Your coinpurse feels heavier.");
                            Gold += Dice.Roll("100+10d10");
                            identify = true;
                            break;
                        case "runeshell of satiation":
                            WorldController.Queue.SendMessage("Your stomach fills with energy.");
                            SetAttr("satiation", GetAttr("satiation") + 750);
                            identify = true;
                            break;
                        case "runeshell of hunger":
                            WorldController.Queue.SendMessage("Your stomach groans.");
                            SetAttr("satiation", Math.Max(GetAttr("satiation") - 500, 0));
                            identify = true;
                            break;
                        case "runeshell of confusion":
                            WorldController.Queue.SendMessage("The world no longer makes sense.");
                            AddCondition("Confused", Color.White, Dice.Roll("20+2d10"));
                            identify = true;
                            break;
                        case "runeshell of light":
                            WorldController.Queue.SendMessage("Your shell shines brilliantly!");
                            AddCondition("Radiant", Color.White, Dice.Roll("40+4d10"));
                            identify = true;
                            break;
                        case "runeshell of return":
                            var result = WorldController.GoToOcean();
                            if (result)
                            {
                                WorldController.Queue.SendMessage("You recall the ocean.");
                                identify = true;
                            }
                            else
                            {
                                WorldController.Queue.SendMessage("Nothing happens.");
                            }
                            break;
                        default:
                            WorldController.Queue.SendMessage("Nothing happens.");
                            break;
                    }

                    if (identify && !KnowsItem(item.Name))
                    {
                        if (item.Type == ItemType.Runeshell ||
                            item.Type == ItemType.Charm ||
                            item.Type == ItemType.Potion)
                        {
                            IdentifiedItems.Add(item.Name);
                        }
                    }
                    
                    if(!remove)
                    {
                        WorldController.Queue.SendMessage("{{orange}}The runeshell is preserved!{{end}}");
                    }

                    Moved = false;
                    PassTurn(1000);
                }
                else if (item.Type == ItemType.Potion)
                {
                    // Remove from inventory
                    item.Quantity--;

                    if (item.Quantity == 0)
                        Inventory.Remove(item);

                    bool identify = false;
                    switch (item.Name)
                    {
                        case "potion of healing":
                            if (GetAttr("health") < GetAttr("maxHealth"))
                            {
                                RecoverHealth(Dice.Roll("16+2d8"), true);
                                WorldController.Queue.SendMessage("You are slightly healed.");
                                identify = true;
                            }
                            else
                            {
                                WorldController.Queue.SendMessage("Nothing happens.");
                            }
                            break;
                        case "potion of great healing":
                            if (GetAttr("health") < GetAttr("maxHealth"))
                            {
                                RecoverHealth(Dice.Roll("48+6d8"), true);
                                WorldController.Queue.SendMessage("You are greatly healed.");
                                identify = true;
                            }
                            else
                            {
                                WorldController.Queue.SendMessage("Nothing happens.");
                            }
                            break;
                        case "potion of perfect healing":
                            if (GetAttr("health") < GetAttr("maxHealth"))
                            {
                                RecoverHealth(Dice.Roll("999"), true);
                                WorldController.Queue.SendMessage("You are fully healed.");
                                identify = true;
                            }
                            else
                            {
                                WorldController.Queue.SendMessage("Nothing happens.");
                            }
                            break;
                        case "potion of poison":
                            AddCondition("Poisoned", Color.White, Dice.Roll("50+1d20"));
                            WorldController.Queue.SendMessage("Urgh! It was poison!");
                            identify = true;
                            break;
                        case "potion of recovery":
                            bool recovered = false;
                            if (Conditions.Any(c => c.Name.Equals("Poisoned")))
                            {
                                Conditions.RemoveWhere(c => c.Name.Equals("Poisoned"));
                                recovered = true;
                            }
                            if (Conditions.Any(c => c.Name.Equals("Bleeding")))
                            {
                                Conditions.RemoveWhere(c => c.Name.Equals("Bleeding"));
                                recovered = true;
                            }
                            if (Conditions.Any(c => c.Name.Equals("Stunned")))
                            {
                                Conditions.RemoveWhere(c => c.Name.Equals("Stunned"));
                                recovered = true;
                            }
                            if (recovered)
                            {
                                WorldController.Queue.SendMessage("You feel relieved!");
                                identify = true;
                            }
                            else
                            {
                                WorldController.Queue.SendMessage("Nothing happens.");
                            }
                            break;
                        case "potion of power":
                            var attributeRoll = Dice.Roll("1d7-1");
                            var attributeName = AttributeNames[attributeRoll];
                            WorldController.Queue.SendMessage($"Your {AttributeNames[attributeRoll]} increases!");
                            SetAttr(attributeName, GetAttr(attributeName) + 1);
                            break;
                        case "potion of energy":
                            AddCondition("Surge", Color.White, Dice.Roll("30+1d30"), true, 3);
                            WorldController.Queue.SendMessage("You feel a surge of energy!");
                            identify = true;
                            break;
                        case "potion of regret":
                            WorldController.Queue.SendMessage("Agony fills your body! You really regret drinking that!");
                            SetAttr("health", Math.Min(GetAttr("health"), GetAttr("maxHealth") * 0.1f));
                            identify = true;
                            break;
                        case "potion of water":
                            WorldController.Queue.SendMessage("It's just water.");
                            identify = true;
                            break;
                        case "potion of blindness":
                            WorldController.Queue.SendMessage("Your eyes cloud over!");
                            AddCondition("Blind", Color.White, Dice.Roll("30+1d20"));
                            identify = true;
                            break;
                        case "potion of paralysis":
                            WorldController.Queue.SendMessage("You are paralyzed!");
                            AddCondition("Paralyzed", Color.White, Dice.Roll("8+1d8"));
                            identify = true;
                            break;
                        case "potion of courage":
                            AddCondition("Might", Color.White, Dice.Roll("30+1d30"), true, 3);
                            WorldController.Queue.SendMessage("You feel a rush of might!");
                            identify = true;
                            break;
                        case "potion of awareness":
                            AddCondition("Focus", Color.White, Dice.Roll("30+1d30"), true, 3);
                            WorldController.Queue.SendMessage("You feel your senses sharpen!");
                            identify = true;
                            break;
                        case "potion of iron":
                            AddCondition("Metal", Color.White, Dice.Roll("30+1d30"), true, 3);
                            WorldController.Queue.SendMessage("You feel your shell harden!");
                            identify = true;
                            break;
                        case "potion of vitality":
                            AddCondition("Knit", Color.White, Dice.Roll("30+1d30"), true, 3);
                            WorldController.Queue.SendMessage("You feel your life force overflowing!");
                            identify = true;
                            break;
                        case "potion of swiftness":
                            AddCondition("Blur", Color.White, Dice.Roll("30+1d30"), true, 3);
                            WorldController.Queue.SendMessage("You feel the world slow down!");
                            identify = true;
                            break;
                        default:
                            WorldController.Queue.SendMessage("Nothing happens.");
                            break;
                    }

                    // A little satiation
                    SetAttr("satiation", GetAttr("satiation") + 10);

                    if (identify && !KnowsItem(item.Name))
                    {
                        IdentifiedItems.Add(item.Name);
                    }
                    Moved = false;
                    PassTurn(1000);
                }
                else if (item.Type == ItemType.Charm)
                {
                    if (item.Mana < 100)
                    {
                        WorldController.Queue.SendMessage("It's still charging.");
                    }
                    else
                    {
                        bool identify = false;
                        item.Mana = 0;
                        switch (item.Name)
                        {
                            case "charm of healing":
                                RecoverHealth(GetMaxHealth() * 0.08f, true);
                                WorldController.Queue.SendMessage("You are healed.");
                                identify = true;
                                break;
                            case "charm of great healing":
                                RecoverHealth(GetMaxHealth() * 0.2f, true);
                                WorldController.Queue.SendMessage("You are greatly healed.");
                                identify = true;
                                break;
                            case "charm of teleportation":
                                if (Map!.Traits.Contains("noteleport"))
                                {
                                    WorldController.Queue.SendMessage("A mysterious force prevents teleportation.");
                                    identify = true;
                                }
                                else
                                {
                                    var tile = Map!.GetUnoccupiedTile();
                                    if (tile == null)
                                    {
                                        WorldController.Queue.SendMessage("Nothing happens.");
                                    }
                                    else
                                    {
                                        WorldController.Queue.SendMessage("You warp through space!");
                                        Moved = Move(tile.Position, true);
                                        identify = true;
                                    }
                                }
                                break;
                            case "charm of the currents":
                                AddCondition("Haste", Color.White, Dice.Roll("15+1d15"));
                                WorldController.Queue.SendMessage("Your movements accelerate!");
                                identify = true;
                                break;
                            case "charm of the elements":
                                AddCondition("Resist Elements", Color.White, Dice.Roll("30+1d15"));
                                WorldController.Queue.SendMessage("A magical shroud surrounds you.");
                                identify = true;
                                break;
                            case "charm of the depths":
                                AddCondition("Resist Pressure", Color.White, Dice.Roll("40+1d20"));
                                WorldController.Queue.SendMessage("A magical barrier reinforces your shell.");
                                identify = true;
                                break;
                            case "charm of charm creation":
                                var eligibleItems = Inventory.Where(i => !i.HasTrait("artifact") && i.Name != "charm of charm creation").ToList();
                                if (eligibleItems.Any())
                                {
                                    var toCharm = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(eligibleItems);
                                    if (toCharm.Quantity > 1) toCharm.Quantity--;
                                    else Inventory.Remove(toCharm);
                                    WorldController.Queue.SendMessage($"Your {toCharm.ShortName(NameStyle.Plain, NameDetail.SuppressWeight, true)} turns into a charm!");
                                    var newCharm = item.Copy();
                                    newCharm.Mana = Dice.Roll("1d100");
                                    newCharm.Identified = true;
                                    AddItem(newCharm);
                                    identify = true;
                                }
                                else
                                {
                                    WorldController.Queue.SendMessage("Nothing happens.");
                                    identify = false;
                                }
                                break;
                            case "charm of the octopus":
                                EmitSubstance(Substance.Ink, 3);
                                WorldController.Queue.SendMessage("The charm emits a cloud of ink!");
                                identify = true;
                                break;
                            case "charm of the hagfish":
                                EmitSubstance(Substance.Slime, 3);
                                WorldController.Queue.SendMessage("The charm emits a cloud of slime!");
                                identify = true;
                                break;
                            case "charm of the vents":
                                EmitSubstance(Substance.Steam, 3);
                                WorldController.Queue.SendMessage("The charm emits a cloud of steam!");
                                identify = true;
                                break;
                        }

                        if (identify && !KnowsItem(item.Name))
                        {
                            IdentifiedItems.Add(item.Name);
                        }

                        if (item.BreakCheck())
                        {
                            WorldController.Queue.SendMessage($"{Utils.Capitalize(item.ShortName(NameStyle.The))} shatters!");
                            Inventory.Remove(item);
                        }
                        Moved = false;
                        PassTurn(1000);
                    }
                }
                else if(item.Type == ItemType.Runepearl)
                {
                    var spell = Utils.RunepearlToAbility(item.Name);
                    int spellCap = PlayerClass == PlayerClass.Aquamancer ? 12 : 6;
                    if (Abilities.Any(a => a.Name == spell.Name))
                    {
                        WorldController.Queue.SendMessage($"You already know the spell '{spell.Name}'.");
                    }
                    else if(Abilities.Where(a => a.Type == AbilityType.Magic).Count() >= spellCap)
                    {
                        WorldController.Queue.SendMessage($"You already know too many spells.");
                    }
                    else
                    {
                        int learnRoll = Dice.Roll("1d10") + Adjust("intelligence");
                        if (PlayerClass == PlayerClass.Aquamancer) learnRoll += 2;;

                        if (learnRoll <= spell.Difficulty)
                        {
                            WorldController.Queue.SendMessage($"{{{{orange}}}}{Utils.Capitalize(item.ShortName(NameStyle.The))} shatters!{{{{end}}}}");

                            // Remove from inventory
                            item.Quantity--;

                            if (item.Quantity == 0)
                                Inventory.Remove(item);
                        }
                        else if (learnRoll <= spell.Difficulty + 4)
                        {
                            if (StatusCheck("Confused", "mental", 15))
                            {
                                WorldController.Queue.SendMessage($"You are confused by the shifting runes.");
                                AddCondition("Confused", Color.White, Dice.Roll("20+1d20"));
                            }
                            else
                            {
                                WorldController.Queue.SendMessage($"You fail to decipher the runes.");
                            }
                        }
                        else
                        {
                            WorldController.Queue.SendMessage($"You learn the spell '{spell.Name}'.");
                            Abilities.Add(spell);

                            if(Abilities.Any(a => a.Name == "Heat Ray") &&
                                Abilities.Any(a => a.Name == "Cold Ray") &&
                                Abilities.Any(a => a.Name == "Salt Ray") &&
                                Abilities.Any(a => a.Name == "Lightning Bolt"))
                            {
                                WorldController.UnlockAchievement("masterBolt");
                            }

                            // Remove from inventory
                            item.Quantity--;

                            if (item.Quantity == 0)
                                Inventory.Remove(item);

                            if (!KnowsItem(item.Name))
                            {
                                IdentifiedItems.Add(item.Name);
                            }
                        }

                        PassTurn(3000);
                    }
                }
                else
                {
                    // This should never happen
                    WorldController.Queue.SendMessage("You can't apply that.");
                }
            }

            SetAttr("maxHealth", GetMaxHealth());
            SetAttr("maxEnergy", GetMaxEnergy());
            return returnToMap;
        }

        public List<Entity> VisibleTargets()
        {
            return VisibleObjects()
                .Where(o => o.GameObjectType() == typeof(Entity))
                .Select(o => (Entity)o)
                .Where(e => !e.IsPlayer() && !e.HasTrait("friendly"))
                .OrderBy(o => o.Position.Y)
                .ThenBy(o => o.Position.X)
                .ToList();
        }

        public override bool UseAbility(Ability ability, Direction? direction = null, Point? pos = null)
        {
            if (ability == null) return false;

            var targetTile = Map!.GetTile(pos ?? Point.None);
            var target = targetTile == null ? null : targetTile.Occupant();
            var quiver = GetNextQuiver();

            if (WorldController.CurrentMap!.Traits.Contains("overworld"))
            {
                WorldController.Queue.SendMessage("Not here.");
                return false;
            }

            if (HasCondition("paralyzed"))
            {
                WorldController.Queue.SendMessage("Not while paralyzed.");
                return false;
            }

            if (ability.EnergyCost > GetAttr("energy") && !(ability.Name == "Lurk" && HasCondition("Hidden")))
            {
                WorldController.Queue.SendMessage("Not enough energy.");
                return false;
            }

            if (ability.Type == AbilityType.Magic && (HasCondition("confused") || HasCondition("stunned")))
            {
                WorldController.Queue.SendMessage("You can't focus enough to cast a spell.");
                return false;
            }

            var energyCost = ability.EnergyCost;
            Item? pearl;

            switch (ability.Name)
            {
                case "Stand Ground":
                    if (HasCondition("Stand Ground"))
                    {
                        WorldController.Queue.SendMessage("You're already standing your ground.");
                        return false;
                    }
                    AddCondition("Stand Ground", Color.White, 100);
                    int molt = (int)GetAttr("molt");
                    if(molt > 0)
                    {
                        AddCondition("Metal", Color.White, 10, true, molt);
                    }
                    WorldController.Queue.SendMessage("You steel yourself and stand your ground!");
                    NextWork = 250;
                    break;
                case "Fury":
                    if (HasCondition("Fury"))
                    {
                        WorldController.Queue.SendMessage("You're already furious.");
                        return false;
                    }
                    else if (HasCondition("Slowed"))
                    {
                        WorldController.Queue.SendMessage("You feel too sluggish.");
                        return false;
                    }
                    AddCondition("Fury", Color.White, 16);
                    WorldController.Queue.SendMessage("Violent rage fills your mind!");
                    NextWork = 250;
                    break;
                case "Retrieve":
                    var quiverSlot = GetNextEmptyQuiver();
                    if (string.IsNullOrEmpty(quiverSlot))
                    {
                        WorldController.Queue.SendMessage("Your quiver is full.");
                        return false;
                    }
                    var spear = Map!.NearestRetrieve();

                    FOV!.Calculate(Position, 6f);
                    if (spear == null || !FOV!.BooleanResultView[spear.Position])
                    {
                        WorldController.Queue.SendMessage("Couldn't find a thrown spear.");
                        return false;
                    }

                    var line = Lines.GetBresenhamLine(spear.Position, Position);
                    WorldController.Queue.SendMessage($"{Utils.Capitalize(spear.ShortName(NameStyle.The, NameDetail.SuppressWeight, true))} flies back to your quiver!");

                    int retrieveHits = 0;
                    foreach (var point in line)
                    {
                        if (point == Position) continue;

                        var tile = Map!.GetTile(point);
                        if (tile != null)
                        {
                            if (!tile.IsWalkable(false))
                                break;
                            var occupant = tile.Occupant();
                            if (occupant != null)
                            {
                                if (Attack(occupant, ability, spear))
                                    retrieveHits++;
                            }
                        }

                        if(retrieveHits >= 4)
                        {
                            WorldController.UnlockAchievement("masterRetrieve");
                        }
                    }

                    Map.QueueLineEffect(spear.Position, Position, Color.White);

                    if (spear.Quantity > 1)
                    {
                        var retrievedSpear = spear.Copy();
                        retrievedSpear.Quantity = 1;
                        spear.Quantity--;
                        Equipment[quiverSlot] = retrievedSpear;
                    }
                    else
                    {
                        Map.RemoveMapObject(spear);
                        Equipment[quiverSlot] = spear;
                    }

                    int tactical = PerkLevel("tactical");
                    if(tactical > 0)
                    {
                        AddCondition("Focus", Color.White, 10, true, tactical);
                    }
                    break;
                case "Lurk":
                    if (HasCondition("Hidden"))
                    {
                        WorldController.Queue.SendMessage("You stop hiding.");
                        var hidden = Conditions.FirstOrDefault(c => c.Name == "Hidden");
                        if (hidden != null)
                        {
                            Conditions.Remove(hidden);
                        }
                        energyCost = 0;
                    }
                    else
                    {
                        var targeted = Map!.GetEntities().Where(e => e.ID != ID && e.Target == this);
                        if (targeted.Any())
                        {
                            var tile = Map!.GetTile(Position, true);
                            if(!HasTrait("hide") || tile!.SubstanceAmount < 0.7f)
                            {
                                foreach (var enemy in targeted)
                                {
                                    if (enemy.CanSee(this))
                                    {
                                        WorldController.Queue.SendMessage("Not while you're being watched.");
                                        return false;
                                    }
                                }
                            }
                        }
                        AddCondition("Hidden", Color.White, 100);
                        WorldController.Queue.SendMessage("You hide in the shadows.");
                        foreach (var enemy in targeted)
                        {
                            enemy.Target = null;
                            enemy.State = EntityState.Idle;
                        }
                        pearl = GetEquipment("pearl");
                        if (pearl != null)
                        {
                            pearl.Activated = false;
                            Appearance.Background = Color.Black;
                        }
                        NextWork = 1000;
                    }
                    break;
                case "Shadowstep":
                    pearl = GetEquipment("pearl");
                    if (pearl != null && pearl.Activated)
                    {
                        WorldController.Queue.SendMessage("Not while your lightpearl is active.");
                    }
                    var destination = Position;
                    var checkTile = destination;
                    for (int i = 0; i < 4; i++)
                    {
                        var tile = Map!.GetTile(checkTile + direction!.Value);
                        if (tile == null) break;
                        if (!tile.IsWalkable(true)) break;
                        if (tile.IsEmpty())
                        {
                            destination = checkTile + direction!.Value;
                        }
                        checkTile = checkTile + direction!.Value;
                    }
                    if (destination != Position)
                    {
                        WorldController.Queue.SendMessage("You slip through the shadows.");
                        Map!.QueueLineEffect(Position, destination, Color.Green);
                        Position = destination;
                    }
                    NextWork = 500;
                    break;
                case "Power Rush":
                    if (HasCondition("Ensnared"))
                    {
                        WorldController.Queue.SendMessage("Not while ensnared.");
                        return false;
                    }
                    destination = Position;
                    Entity? prTarget = null;
                    for (int i = 0; i < 4; i++)
                    {
                        var tile = Map!.GetTile(destination + direction!.Value);
                        if (tile == null) break;
                        if (!tile.IsWalkable(true)) break;
                        var occupant = tile.Occupant();
                        if (occupant != null)
                        {
                            prTarget = occupant;
                            Attack(occupant, ability);
                            break;
                        }
                        destination = destination + direction!.Value;
                    }
                    Map!.QueueLineEffect(Position, destination, Color.White);
                    Position = destination;
                    break;
                case "Whirlwind":
                    var adjacentTiles = Map!.GetAdjacentTiles(Position);
                    bool hitAnyone = false;
                    foreach (var tile in adjacentTiles)
                    {
                        var occupant = tile.Value.Occupant();
                        if (occupant != null)
                        {
                            hitAnyone = true;
                            Attack(occupant, ability);
                        }
                    }
                    if(!hitAnyone)
                    {
                        WorldController.Queue.SendMessage("You swing in a wide arc.");
                    }
                    break;
                case "Ricochet":
                    if (string.IsNullOrEmpty(quiver))
                    {
                        WorldController.Queue.SendMessage("Your quiver is empty.");
                        return true;
                    }

                    if (target == null)
                    {
                        WorldController.Queue.SendMessage("Must target an enemy.");
                        return false;
                    }

                    // First attack
                    Throw(target.Position, ability);

                    var visibilityView = Map!.GetVisibilityView();
                    var range = GetRange();

                    var targets = Map.GetEntities();
                    targets = targets
                        .Where(e => !e.IsPlayer()
                                && Utils.IsWithinDistance(Position, e.Position, range)
                                && IsHostile(e)).ToList();

                    var spearFOV = new RecursiveShadowcastingFOV(visibilityView);
                    var spearPosition = pos!.Value;
                    var spearPositions = new List<Point> { Position, spearPosition };

                    for (int i = 0; i < 3; i++)
                    {
                        spearFOV.Calculate(spearPosition, range);
                        var nextTargets = targets.Where(t => t.Position != spearPosition && spearFOV.BooleanResultView[t.Position]).ToList();
                        if (!nextTargets.Any()) break;

                        var nextTarget = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(nextTargets);
                        if (!Throw(nextTarget.Position, ability)) break;
                        if (nextTarget.IsDead())
                            targets.Remove(nextTarget);
                        spearPosition = nextTarget.Position;
                        spearPositions.Add(spearPosition);
                    }

                    spear = GetEquipment(quiver);
                    DropItem(spear!, spearPosition, 1, true, true);
                    Map.QueueMultiLineEffect(spearPositions, Color.White);
                    break;
                case "Teleport":
                    if (Map!.Traits.Contains("noteleport"))
                    {
                        WorldController.Queue.SendMessage("A mysterious force prevents teleportation.");
                    }
                    else
                    {
                        var destinationTile = Map!.GetUnoccupiedTile(Position);
                        if (destinationTile == null)
                        {
                            WorldController.Queue.SendMessage("Nothing happens.");
                        }
                        else
                        {
                            WorldController.Queue.SendMessage("You warp through space!");
                            Moved = Move(destinationTile.Position, true);
                        }
                    }
                    break;
                case "Banish":
                    if (Map!.Traits.Contains("noteleport"))
                    {
                        WorldController.Queue.SendMessage("A mysterious force prevents teleportation.");
                    }
                    else
                    {
                        if (target == null)
                        {
                            WorldController.Queue.SendMessage("Must target an enemy.");
                            return false;
                        }
                        if(target == this)
                        {
                            WorldController.Queue.SendMessage("Can't banish yourself.");
                            return false;
                        }

                        // Attack the target
                        var attackBonus = GetAccuracy(ability, target);

                        if (Dice.Roll("1d20") + attackBonus >= target!.ReactionSave() + 5 && !target.HasTrait("resistTeleport"))
                        {
                            var destinationTile = Map!.GetUnoccupiedTile(Position);
                            if (destinationTile == null)
                            {
                                WorldController.Queue.SendMessage("Nothing happens.");
                            }
                            else
                            {
                                target.Position = destinationTile.Position;
                                WorldController.Queue.SendMessage($"{Utils.Capitalize(target.GetName(NameStyle.The))} warps through space!");
                            }
                        } 
                        else
                        {
                            WorldController.Queue.SendMessage($"{Utils.Capitalize(target.GetName(NameStyle.The))} shrugs off the spell.");
                        }
                    }
                    break;
                case "Blink":
                    if (Map!.Traits.Contains("noteleport"))
                    {
                        WorldController.Queue.SendMessage("A mysterious force prevents teleportation.");
                    }
                    else
                    {
                        var tiles = VisiblePoints()
                                    .Where(i => Utils.IsWithinDistance(i, Position, 10) && !Utils.IsWithinDistance(i, Position, 2))
                                    .Select(p => Map.GetTile(p))
                                    .Where(t => t != null && t.IsEmpty())
                                    .ToList();

                        if (!tiles.Any())
                        {
                            WorldController.Queue.SendMessage("Nothing happens.");
                        }
                        var tile = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(tiles);

                        WorldController.Queue.SendMessage("You warp through space!");
                        Map.QueueLineEffect(Position, tile!.Position, Color.White);
                        Move(tile!.Position, true);
                    }
                    break;
                case "Knit Shell":
                    WorldController.Queue.SendMessage("Your shell softens and begins to repair itself!");
                    AddCondition("Knit", Color.White, 10, true, 2);
                    AddCondition("Paper Shell", Color.White, 20);
                    AddCondition("Slowed", Color.White, 20);
                    break;
                case "Terror":
                    WorldController.Queue.SendMessage("You emit a pulse of primal terror.");
                    var terrorTiles = Map!.GetAdjacentTiles(Position).Where(t => t.Value.Occupant() != null);
                    foreach (var terrorTile in terrorTiles)
                    {
                        var terrorTarget = terrorTile.Value.Occupant()!;
                        if (!terrorTarget.HasTrait("mindless") && Dice.Roll("1d20") + terrorTarget.MentalSave() < 15 + GetAttr("willpower"))
                        {
                            WorldController.Queue.SendMessage($"{Utils.Capitalize(terrorTarget.GetName(NameStyle.The))} starts to panic!");
                            terrorTarget.State = EntityState.Flee;
                            terrorTarget.Target = this;
                            terrorTarget.Patience = Dice.Roll("1d4+4");
                        }
                        else
                        {
                            WorldController.Queue.SendMessage($"{Utils.Capitalize(terrorTarget.GetName(NameStyle.The))} doesn't respond.");
                        }
                    }
                    break;
                case "Resist Elements":
                    WorldController.Queue.SendMessage("A magical shroud surrounds you.");
                    AddCondition("Resist Elements", Color.White, Dice.Roll("30+1d15") + Adjust("intelligence") * 3);
                    break;
                case "Float":
                    WorldController.Queue.SendMessage("You float lightly through the water.");
                    AddCondition("Float", Color.White, Dice.Roll("50+1d25") + Adjust("intelligence") * 5);
                    break;
                case "Light":
                    WorldController.Queue.SendMessage("Your shell glows.");
                    AddCondition("Radiant", Color.White, Dice.Roll("50+1d25") + Adjust("intelligence") * 5);
                    break;
                case "Cold Ray":
                    WorldController.Queue.SendMessage("You conjure a ray of cold!");
                    CastBolt(ability, direction!.Value, 4 + Adjust("willpower") / 2);
                    break;
                case "Heat Ray":
                    WorldController.Queue.SendMessage("You conjure a ray of heat!");
                    CastBolt(ability, direction!.Value, 4 + Adjust("willpower") / 2);
                    break;
                case "Salt Ray":
                    WorldController.Queue.SendMessage("You conjure a saline ray!");
                    CastBolt(ability, direction!.Value, 4 + Adjust("willpower") / 2);
                    break;
                case "Lightning Bolt":
                    WorldController.Queue.SendMessage("You conjure a lightning bolt!");
                    CastBolt(ability, direction!.Value, 4 + Adjust("willpower") / 2);
                    break;
                case "Ice Burst":
                    WorldController.Queue.SendMessage("You conjure a ripple of cold!");
                    CastBurst(ability, (float)(1 + Adjust("willpower") / 3f));
                    break;
                case "Heat Burst":
                    WorldController.Queue.SendMessage("You conjure a wave of heat!");
                    CastBurst(ability, (float)(1 + Adjust("willpower") / 3f));
                    break;
                case "Saline Burst":
                    WorldController.Queue.SendMessage("You conjure a cloud of salt!");
                    CastBurst(ability, (float)(1 + Adjust("willpower") / 3f));
                    break;
                case "Ball Lightning":
                    WorldController.Queue.SendMessage("You conjure a storm of lightning!");
                    CastBurst(ability, (float)(1 + Adjust("willpower") / 3f));
                    break;
                case "Salt Breath":
                    if(pos == Position)
                    {
                        WorldController.Queue.SendMessage("You can't target yourself.");
                        return false;
                    }
                    WorldController.Queue.SendMessage("You breathe salt!");
                    CastBreath(ability, pos!.Value);
                    SetAttr("satiation", GetAttr("satiation") - 100);
                    break;
                case "Destroy Doors":
                    FOV!.Calculate(Position, 3.5f);
                    var doorsInRange = Map!.GetAllObjects()
                        .Where(o => o.GetType() == typeof(Door) && FOV!.BooleanResultView[o.Position.X, o.Position.Y])
                        .Select(o => (Door)o)
                        .ToList();

                    if (doorsInRange.Any())
                    {
                        foreach (var door in doorsInRange)
                        {
                            Map.DestroyDoor(door.Position);
                            WorldController.Queue.SendMessage("The door explodes!");
                        }
                    }
                    else
                    {
                        WorldController.Queue.SendMessage("No doors in range.");
                    }
                    Map.QueuePulseEffect(Position, 3.5f, Color.DarkBlue);
                    break;
                case "Telekinesis":
                    int telerange = 3 + Adjust("intelligence");
                    FOV!.Calculate(Position, telerange);

                    var itemsInRange = Map!.GetAllObjects()
                        .Where(o => o.GetType() == typeof(Item) && FOV!.BooleanResultView[o.Position.X, o.Position.Y])
                        .Select(o => (Item)o)
                        .ToList();

                    if(!itemsInRange.Any())
                    {
                        WorldController.Queue.SendMessage("No items in range.");
                    }
                    else
                    {
                        for (int i = 0; i < 3; i++)
                        {
                            var nextItem = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(itemsInRange);

                            if (nextItem.Quantity == 1 || nextItem.Name == "gold")
                            {
                                WorldController.Queue.SendMessage($"{Utils.Capitalize(nextItem.ShortName(NameStyle.A))} flies into your backpack!");
                            }
                            else
                            {
                                WorldController.Queue.SendMessage($"{Utils.Capitalize(nextItem.ShortName(NameStyle.A))} fly into your backpack!");
                            }
                            Map.QueueLineEffect(nextItem.Position, Position, Color.White);

                            PickUpItem(true, nextItem, false, true);
                            itemsInRange.Remove(nextItem);
                            if (itemsInRange.Count == 0) break;
                        }
                    }
                    break;
                case "Resist Pressure":
                    AddCondition("Resist Pressure", Color.White, Dice.Roll("40+1d20") + Adjust("intelligence") * 4);
                    WorldController.Queue.SendMessage("A magical barrier reinforces your shell.");
                    break;
                case "Glacial Prison":
                    if (target == null)
                    {
                        WorldController.Queue.SendMessage("Must target an enemy.");
                        return false;
                    }

                    if (target == this)
                    {
                        WorldController.Queue.SendMessage("Can't target yourself.");
                        return false;
                    }

                    Map.QueueLineEffect(Position, pos ?? Point.None, Color.LightBlue);
                    // Attack the target
                    var damage = Dice.Roll(GetDamage(ability, target));
                    var gpAttackBonus = GetAccuracy(ability, target);

                    if (Dice.Roll("1d20") + gpAttackBonus >= target.ReactionSave() + 5)
                    {
                        if (target.GetAttr("health") <= damage)
                        {
                            WorldController.Queue.SendMessage($"You freeze {target.GetName(NameStyle.The)} for {damage} damage, killing it!");
                            OnKill(target, damage, DamageType.Cold);
                        }
                        else
                        {
                            var hpRate = (target.GetAttr("health") - damage) / target.GetAttr("maxHealth");
                            var woundString = Utils.GetWoundString(damage, hpRate);

                            WorldController.Queue.SendMessage($"You freeze {target.GetName(NameStyle.The)}{woundString}.");
                            OnHurt(target, ability, damage, DamageType.Cold);

                            WorldController.Queue.SendMessage($"{Utils.Capitalize(target.GetName(NameStyle.The))} slows down!");
                            target.AddCondition("Slowed", Color.White, Dice.Roll("1d6+6"));
                        }
                    }
                    else
                    {
                        WorldController.Queue.SendMessage($"{Utils.Capitalize(target.GetName(NameStyle.The))} shrugs off the attack!");
                    }

                    break;
                case "Steam Blast":
                    // Attack the target
                    CastBurst(ability, 2.5f, pos, false);
                    EmitSubstance(Substance.Steam, 2.5f, pos ?? Point.None);
                    Map.QueueLinePulseEffect(Position, pos ?? Point.None, 2.5f, Color.Red, Color.White);
                    break;
                case "Thunder Spear":
                    if (string.IsNullOrEmpty(quiver))
                    {
                        WorldController.Queue.SendMessage("Your quiver is empty.");
                        return true;
                    }
                    AddCondition("Charged", Color.White, 30);
                    break;
                case "Saline Shock":
                    Point center = Position;
                    for(int i = 0; i < 2; i++)
                    {
                        var nextTarget = center + direction!.Value;
                        var nextTile = Map.GetTile(nextTarget);
                        if(nextTile != null && nextTile.IsWalkable(true))
                        {
                            center = nextTarget;
                        }
                    }

                    CastBurst(ability, 1.5f, center, true);
                    break;
                case "Abyssal Rift":
                    WorldController.Queue.SendMessage("You tear open the fabric of reality!");
                    CastRift(ability, direction!.Value);
                    break;
            }
            SetAttr("energy", GetAttr("energy") - energyCost);

            if(energyCost > 0)
            {
                var spiritEssence = PerkLevel("spiritEssence");
                var chance = spiritEssence * 6;
                if (spiritEssence == 3) chance = 20;
                if (Dice.Roll("1d40") <= chance)
                {
                    AddCondition("Surge", Color.White, 20);
                }
            }

            var stars = GetAffixes("buffStar");
            foreach(var star in stars)
            {
                if(Dice.Roll("1d10") <= star.Rank + 5)
                {
                    AddCondition(star.Option!, Color.White, 10);
                }
            }

            SetAttr("maxHealth", GetMaxHealth());
            SetAttr("maxEnergy", GetMaxEnergy());
            Moved = false;

            if(ability.Name != "playerBash")
            {
                SetAttr("usedAbility", 1);
            }

            PassTurn(NextWork);
            return true;
        }

        /// <summary>
        /// Fires a bolt spell in the indicated direction
        /// </summary>
        /// <param name="ability"></param>
        /// <param name="direction"></param>
        /// <param name="range"></param>
        /// <returns>True if the spell was cast</returns>
        public bool CastBurst(Ability ability, float radius, Point? pos = null, bool visible = true)
        {
            if (ability == null) return false;
            if (radius < 1) return false;

            if (pos == null) pos = Position;

            string verb = "blast";
            var color = Color.Black;
            switch (ability.Name)
            {
                case "Heat Burst":
                case "Steam Blast":
                    verb = "sear";
                    color = Color.Red;
                    break;
                case "Ice Burst":
                case "Frost Nova":
                    verb = "freeze";
                    color = Color.Blue;
                    break;
                case "Saline Burst":
                case "Saline Shock":
                    verb = "wither";
                    color = Color.White;
                    break;
                case "Ball Lightning":
                case "Thunder Spear":
                    verb = "shock";
                    color = Color.Yellow;
                    break;
            }

            var damageType = GetDamageType(ability);

            var points = VisiblePoints();
            var targets = VisibleObjects()
                .Where(o => o.GameObjectType() == typeof(Entity))
                .Select(o => (Entity)o)
                .Where(e => Utils.IsWithinDistance(pos ?? Position, e.Position, radius))
                .ToHashSet();

            foreach (var target in targets)
            {
                // Attack the target
                var damage = Dice.Roll(GetDamage(ability, target));
                damage = GetEffectiveDamage(damage, damageType, target, false, ability, this);
                var attackBonus = GetAccuracy(ability, target);

                bool hit = Dice.Roll("1d20") + attackBonus >= target.PhysicalSave() + 5;
                if (!hit) damage /= 2;

                if (target.GetAttr("health") <= damage)
                {
                    WorldController.Queue.SendMessage($"You {verb} {target.GetName(NameStyle.The)} for {damage} damage, killing it!");
                    OnKill(target, damage, damageType);
                }
                else
                {
                    var hpRate = (target.GetAttr("health") - damage) / target.GetAttr("maxHealth");
                    var woundString = Utils.GetWoundString(damage, hpRate);

                    if (hit)
                    {
                        WorldController.Queue.SendMessage($"You {verb} {target.GetName(NameStyle.The)}{woundString}.");
                    }
                    else
                    {
                        WorldController.Queue.SendMessage($"{Utils.Capitalize(target.GetName(NameStyle.The))} weathers the blast, taking {damage} damage!");
                    }
                    OnHurt(target, ability, damage, damageType);

                    if (hit && ability.Name == "Saline Shock" && !target.HasTrait("resistStun"))
                    {
                        WorldController.Queue.SendMessage($"{Utils.Capitalize(target.GetName(NameStyle.The))} is stunned!");
                        target.AddCondition("Stunned", Color.White, 2);
                    }

                    if (hit && ability.Name == "Frost Nova" && Dice.Roll("1d20") <= 5)
                    {
                        WorldController.Queue.SendMessage($"{Utils.Capitalize(target.GetName(NameStyle.The))} slows down!");
                        target.AddCondition("Slowed", Color.White, Dice.Roll("3+1d3"));
                    }
                }

                if (PeaceTimer >= 16000)
                {
                    AddCondition("Might", Color.White, 10, true, PerkLevel("hunter"));
                    PeaceTimer = 0;
                }
            }

            if(visible)
                Map!.QueuePulseEffect(pos ?? Position, radius, color);
            return true;
        }

        public bool CastRift(Ability? ability, Direction direction)
        {
            if (ability == null) return false;

            var damageType = GetDamageType(ability);
            Point pos = Position;
            var centers = new List<Point>();
            var usedTargets = new List<Entity>();
            bool lastBlast = false;

            for(int i = 0; i < 5; i++)
            {
                // Move twice in direction
                for(int j = 0; j < 2; j++)
                {
                    var nextPos = pos + direction;
                    var nextTile = Map!.GetTile(nextPos);
                    if (nextTile != null && nextTile.IsWalkable(true))
                    {
                        pos = nextPos;
                    } 
                    else
                    {
                        lastBlast = true;
                    }
                }

                var possibleCenters = Map!.GetAdjacentTiles(pos).Select(v => v.Value).Where(t => t.IsWalkable(true)).ToList();
                possibleCenters.Add(Map.GetTile(pos)!);
                var center = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(possibleCenters);

                centers.Add(center.Position);

                var points = VisiblePoints();
                var targets = VisibleObjects()
                    .Where(o => o.GameObjectType() == typeof(Entity))
                .Select(o => (Entity)o)
                    .Where(e => Utils.IsWithinDistance(pos, e.Position, 2.5f))
                    .ToHashSet();

                foreach (var target in targets)
                {
                    if (usedTargets.Contains(target)) continue;
                    usedTargets.Add(target);

                    // Attack the target
                    var damage = Dice.Roll(GetDamage(ability, target));
                    var attackBonus = GetAccuracy(ability, target);

                    bool hit = Dice.Roll("1d20") + attackBonus >= target.PhysicalSave() + 5;
                    if (!hit) damage /= 2;

                    if (target.GetAttr("health") <= damage)
                    {
                        WorldController.Queue.SendMessage($"You devastate {target.GetName(NameStyle.The)} for {damage} damage, killing it!");
                        OnKill(target, damage, damageType);
                    }
                    else
                    {
                        var hpRate = (target.GetAttr("health") - damage) / target.GetAttr("maxHealth");
                        var woundString = Utils.GetWoundString(damage, hpRate);

                        if (hit)
                        {
                            WorldController.Queue.SendMessage($"You devastate {target.GetName(NameStyle.The)}{woundString}.");
                        }
                        else
                        {
                            WorldController.Queue.SendMessage($"{Utils.Capitalize(target.GetName(NameStyle.The))} weathers the blast, taking {damage} damage!");
                        }
                        OnHurt(target, ability, damage, damageType);
                    }

                    if (PeaceTimer >= 16000)
                    {
                        AddCondition("Might", Color.White, 10, true, PerkLevel("hunter"));
                        PeaceTimer = 0;
                    }
                }

                if (lastBlast) break;
            }
            
            Map!.QueueMultiPulseEffect(centers, 3.5f, Color.Purple);
            return true;
        }

        /// <summary>
        /// Fires a bolt spell in the indicated direction
        /// </summary>
        /// <param name="ability"></param>
        /// <param name="direction"></param>
        /// <param name="range"></param>
        /// <returns>True if the spell was cast</returns>
        public bool CastBolt(Ability ability, Direction direction, int range)
        {
            if (ability == null) return false;
            if (range < 1) return false;
            if (direction == Direction.None)
            {
                WorldController.Queue.SendMessage("You can't shoot yourself.");
                return false;
            }

            Point pos = Position;
            string verb = "blast";
            var color = Color.Black;
            switch (ability.Name)
            {
                case "Heat Ray":
                    verb = "sear";
                    color = Color.Red;
                    break;
                case "Cold Ray":
                    verb = "freeze";
                    color = Color.Blue;
                    break;
                case "Salt Ray":
                    verb = "wither";
                    color = Color.White;
                    break;
                case "Lightning Bolt":
                    verb = "shock";
                    color = Color.Yellow;
                    break;
            }

            var targets = new List<Entity>();
            var items = new List<Item>();
            var damageType = GetDamageType(ability);
            for (int i = 0; i < range; i++)
            {
                pos += direction;
                var tile = Map!.GetTile(pos);
                if (tile == null || (!tile.IsWalkable(true) && tile.Type != TerrainType.Empty))
                {
                    pos -= direction;
                    break;
                }
                var occupant = tile.Occupant();
                if (occupant != null)
                {
                    targets.Add(occupant);
                }

                foreach (var item in tile.Items())
                {
                    items.Add(item);
                }
            }

            foreach (var target in targets)
            {
                if (((target.State != EntityState.Hunt && target.State != EntityState.Flee) || target.Target != this) && target.HasTrait("friendly"))
                {
                    // Bolts never hit passive friendly monsters
                    WorldController.Queue.SendMessage($"The bolt passes harmlessly past {target.GetName(NameStyle.The)}.");
                }
                else
                {
                    // Attack the target
                    var damage = Dice.Roll(GetDamage(ability, target));
                    damage = GetEffectiveDamage(damage, damageType, target, false, ability, this);
                    var attackBonus = GetAccuracy(ability, target);

                    if (Dice.Roll("1d20") + attackBonus >= target.ReactionSave() + 5)
                    {
                        if (target.GetAttr("health") <= damage)
                        {
                            WorldController.Queue.SendMessage($"You {verb} {target.GetName(NameStyle.The)} for {damage} damage, killing it!");
                            OnKill(target, damage, damageType);
                        }
                        else
                        {
                            var hpRate = (target.GetAttr("health") - damage) / target.GetAttr("maxHealth");
                            var woundString = Utils.GetWoundString(damage, hpRate);

                            WorldController.Queue.SendMessage($"You {verb} {target.GetName(NameStyle.The)}{woundString}.");
                                OnHurt(target, ability, damage, damageType);
                        }
                    }
                    else
                    {
                        WorldController.Queue.SendMessage($"{Utils.Capitalize(target.GetName(NameStyle.The))} shrugs off the attack!");
                    }

                    if (PeaceTimer >= 16000)
                    {
                        AddCondition("Might", Color.White, 10, true, PerkLevel("hunter"));
                        PeaceTimer = 0;
                    }
                }
            }

            foreach (var item in items)
            {
                if (Dice.Roll("1d20") < 11)
                {
                    bool destroy = false;
                    switch (damageType)
                    {
                        case DamageType.Shock:
                            if (item.Material == "glass")
                            {
                                WorldController.Queue.SendMessage($"{item.ShortName(NameStyle.The)} shatters!");
                                destroy = true;
                            }
                            break;
                    }
                    if (destroy)
                    {
                        if (item.Quantity > 1)
                        {
                            item.Quantity--;
                        }
                        else
                        {
                            Map!.RemoveMapObject(item);
                        }
                    }
                }
            }
            Map!.QueueLineEffect(Position, pos, color);
            return true;
        }

        public void Bash(Direction direction)
        {
            var tile = Map!.GetTile(Position + direction);
            if (tile == null) return;

            if (HasCondition("paralyzed"))
            {
                WorldController.Queue.SendMessage("Not while paralyzed.");
                return;
            }

            if (tile.Door() != null && tile.Door()!.IsClosed && !tile.Door()!.IsHidden)
            {
                var offhand = GetEquipment("leftClaw");

                if(offhand != null && offhand.HasAffix("stoneSlab"))
                {
                    WorldController.Queue.SendMessage("You obliterate the door!");
                    Map.DestroyDoor(tile.Position);
                }
                else
                {
                    // Bash the door
                    int bashCheck = Dice.Roll("1d20") + Adjust("strength");
                    if (bashCheck >= 10)
                    {
                        WorldController.Queue.SendMessage("You bash the door apart!");
                        tile.Door()!.SpringTrap(this);
                        Map.DestroyDoor(tile.Position);
                    }
                    else
                    {
                        WorldController.Queue.SendMessage("You bash the door, but it holds!");
                        tile.Door()!.SpringTrap(this);
                    }
                }
            }
            else if (tile.Occupant() != null)
            {
                if (tile.Occupant() == this)
                {
                    WorldController.Queue.SendMessage("There's no reason to beat yourself up.");
                    return;
                }
                else
                {
                    Attack(tile.Occupant()!, AbilityFactory.NewAbility("playerBash"));
                }
            }
            else if (tile.Items().Count > 0)
            {
                // Push the item
                var item = tile.Items().First();
                if (item != null)
                {
                    if (item.Material == "glass")
                    {
                        WorldController.Queue.SendMessage($"{Utils.Capitalize(item.ShortName(NameStyle.The))} shatters!");
                        Map.RemoveMapObject(item);
                    }
                    else
                    {
                        var pushTile = Map.GetTile(Position + direction + direction);
                        if (pushTile != null && pushTile.Walkable)
                        {
                            var pushItem = item.Copy();
                            pushItem.Quantity = 1;
                            item.Quantity--;
                            if (item.Quantity == 0) Map.RemoveMapObject(item);

                            // Does a similar item exist on this space?
                            Item? existingItem = pushTile!.Items().FirstOrDefault(i => i.IsSameItem(item));
                            if (existingItem == null)
                            {
                                // Move the item
                                pushItem.Position = pushTile.Position;
                                Map.AddObject(pushItem);
                            }
                            else
                            {
                                // Merge the stacks
                                existingItem.Quantity++;
                            }

                            WorldController.Queue.SendMessage($"{Utils.Capitalize(pushItem.ShortName(NameStyle.The))} slides across the floor.");
                        }
                        else
                        {
                            WorldController.Queue.SendMessage($"There's nowhere for {item.ShortName(NameStyle.The)} to go.");
                            return;
                        }
                    }
                }
            }
            else if (!tile.Walkable)
            {
                if (tile.Type == TerrainType.Coral)
                {
                    if (Dice.Roll("1d20") + Adjust("strength") >= 10)
                    {
                        WorldController.Queue.SendMessage("You smash the coral!");
                        tile.Type = TerrainType.Floor;
                        tile.Appearance.Glyph = '.';
                        tile.Appearance.Foreground = Map.FloorColor;
                        tile.Walkable = true;
                        tile.Transparent = true;
                        Map.SetTile(tile);

                        var coralRoll = Dice.Roll("1d10");
                        if (coralRoll == 1)
                        {
                            WorldController.Queue.SendMessage("There was a monster inside!");
                            var typeRoll = Dice.Roll("1d3");
                            switch (typeRoll)
                            {
                                case 1:
                                    Map.CreateMonster("coral walker", null, tile.Position);
                                    break;
                                case 2:
                                    Map.CreateMonster("coral mind", null, tile.Position);
                                    break;
                                case 3:
                                    Map.CreateMonster("coral golem", null, tile.Position);
                                    break;
                            }
                        }
                        else if (coralRoll == 2)
                        {
                            WorldController.Queue.SendMessage("There was something inside!");
                            Map.CreateItem(tile.Position);
                        }

                        var coralCounter = GetAttr("coralCounter");
                        coralCounter++;
                        if (coralCounter == 12)
                        {
                            // You provoked the wrath of the reef
                            Map.CreateMonster("Coral Vengeance", Position);
                            WorldController.Queue.SendMessage("\n{{red}}You feel like you have committed some great transgression.{{end}}");
                        }
                        SetAttr("coralCounter", coralCounter);
                    }
                    else
                    {
                        WorldController.Queue.SendMessage("You hit the coral.");
                    }
                }
                else
                {
                    WorldController.Queue.SendMessage("You hit the wall.");
                }
            }
            else
            {
                WorldController.Queue.SendMessage("You swing at the water.");
            }

            var hidden = Conditions.FirstOrDefault(c => c.Name == "Hidden");
            if (hidden != null)
            {
                Conditions.Remove(hidden);
                WorldController.Queue.SendMessage($"You are no longer hidden.");
            }

            SetAttr("energy", GetAttr("energy") - 5);
            Moved = false;
            PassTurn(1500);
        }

        public void ForceAttack(Direction direction)
        {
            var tile = Map!.GetTile(Position + direction);
            if (tile == null) return;

            if (tile.Occupant() != null)
            {
                if (tile.Occupant() == this)
                {
                    WorldController.Queue.SendMessage("There's no reason to beat yourself up.");
                    return;
                }
                else
                {
                    Attack(tile.Occupant()!);
                }
            }
            else if (!tile.Walkable)
            {
                WorldController.Queue.SendMessage("You hit the wall.");
            }
            else if (tile.Type == TerrainType.Kelp)
            {
                WorldController.Queue.SendMessage("This kelp isn't fit for harvesting.");
            }
            else if (tile.Type == TerrainType.Seaweed)
            {
                WorldController.Queue.SendMessage("This seaweed isn't fit for harvesting.");
            }
            else
            {
                WorldController.Queue.SendMessage("You swing at the water.");
            }

            Moved = false;
            PassTurn(1000);
        }

        public void Talk(Direction direction)
        {
            var tile = Map!.GetTile(Position + direction);
            if (tile == null) return;

            if (HasCondition("paralyzed"))
            {
                WorldController.Queue.SendMessage("Not while paralyzed.");
                return;
            }

            if (tile.Occupant() != null)
            {
                var target = tile.Occupant()!;
                var targetTarget = tile.Occupant()!.Target;
                if (target == this)
                {
                    WorldController.Queue.SendMessage("You take a moment to psyche yourself up.");
                    return;
                }
                else
                {
                    if (target.Shop != null && target.Inventory.Count == 0)
                    {
                        WorldController.Queue.SendMessage($"{Utils.Capitalize(target.GetName(NameStyle.The))} has nothing left to sell.");
                    }
                    else
                    {
                        var talkEvent = WorldController.GetTalkEvent(target);
                        if (talkEvent != null)
                        {
                            var eventSuccess = true;
                            if (!string.IsNullOrEmpty(talkEvent.ItemName))
                            {
                                if (!Inventory.Any(i => i.Name == talkEvent.ItemName))
                                    eventSuccess = false;
                            }

                            if (eventSuccess)
                            {
                                WorldController.Root!.ShowMessage(target.GetName().ToUpper(), talkEvent.SuccessText);
                                WorldController.Root.DoShowMessage = false;
                                WorldController.CompleteEvent(talkEvent, target);
                            }
                            else
                            {
                                WorldController.Root!.ShowMessage(target.Name.ToUpper(), talkEvent.FailureText);
                            }
                        }
                        else
                        {
                            if ((target.State == EntityState.Idle || target.State == EntityState.Explore) && target.HasTrait("friendly"))
                            {
                                WorldController.Queue.SendMessage($"{Utils.Capitalize(target.GetName(NameStyle.The))} greets you cheerfully.");
                            }
                            else
                            {
                                WorldController.Queue.SendMessage($"{Utils.Capitalize(target.GetName(NameStyle.The))} doesn't seem to be much for conversation.");
                            }
                        }
                    }
                }
            }
            else if (!tile.Walkable)
            {
                WorldController.Queue.SendMessage("You talk to the wall.");
            }
            else
            {
                WorldController.Queue.SendMessage("There's nobody there to talk to.");
            }

            Moved = false;
            PassTurn(1000);
        }

        public bool Search()
        {
            if (HasCondition("paralyzed"))
            {
                WorldController.Queue.SendMessage("Not while paralyzed.");
                return false;
            }

            WorldController.Queue.SendMessage("You search your surroundings.");
            var tiles = Map!.GetAdjacentTiles(Position);
            foreach (var tile in tiles)
            {
                if (tile.Value.Trap() != null && !tile.Value.Trap()!.IsVisible)
                {
                    // Perception check!
                    if (Dice.Roll("1d20") + Adjust("perception") >= 11)
                    {
                        WorldController.Queue.SendMessage("You find a trap!");
                        tile.Value.Trap()!.IsVisible = true;
                    }
                }
                if (tile.Value.Door() != null && tile.Value.Door()!.IsHidden)
                {
                    // Perception check!
                    if (Dice.Roll("1d20") + Adjust("perception") >= 11)
                    {
                        WorldController.Queue.SendMessage("You find a hidden door!");
                        tile.Value.Door()!.IsHidden = false;
                        tile.Value.Type = TerrainType.Floor;
                        tile.Value.Appearance = new ColoredGlyph(Map.FloorColor, Color.Black, '.');
                        Map.SetTile(tile.Value);
                    }
                }
            }
            Moved = false;
            PassTurn(1000);
            return true;
        }

        public override int GetPressure()
        {
            int pressure = WorldController.CurrentDungeon!.Pressure;
            var monsters = Map!.GetEntities();
            foreach(var monster in monsters)
            {
                if(monster.HasTrait("pressureAura") && Utils.IsWithinDistance(Position, monster.Position, 3.5f))
                {
                    pressure++;
                }
            }

            return pressure;
        }

        public bool Molt()
        {
            if (WorldController.CurrentMap!.Traits.Contains("overworld"))
            {
                WorldController.Queue.SendMessage("Not here.");
                return true;
            }
            if (HasCondition("paralyzed"))
            {
                WorldController.Queue.SendMessage("Not while paralyzed.");
                return false;
            }
            else if (!HasCondition("Molt Ready"))
            {
                WorldController.Queue.SendMessage("You aren't ready to molt.");
                return false;
            }
            else if (GetAttr("satiation") <= (WorldController.Depth >= 5 ? 750 : 500))
            {
                WorldController.Queue.SendMessage("You're too hungry to molt.");
                return false;
            }

            // Drop all equipment
            if (Equipment.Values.Any())
            {
                WorldController.Queue.SendMessage("You purge your equipment.");
                PurgeEquipment();
            }

            // Pressure damage
            int pressure = GetPressure();
            if (pressure > 0 && GameConfig.GetConfig("assistPressure") == "Disabled")
            {
                var pressureResist = GetPressureResistance();
                var differential = pressure - pressureResist;
                if (differential >= 3)
                {
                    // Destroyed instantly
                    WorldController.Queue.SendMessage("Your soft body is crushed by the pressure as you molt!");
                    Die("was crushed by water pressure");
                }
                else if (differential == 2)
                {
                    WorldController.Queue.SendMessage("Your soft body is crushed by the pressure as you molt!");
                    TakeDamage(GetAttr("maxHealth") * 0.7f, DamageType.True, null, "was crushed by water pressure");
                }
                else if (differential == 1)
                {
                    WorldController.Queue.SendMessage("Your soft body is crushed by the pressure as you molt!");
                    TakeDamage(GetAttr("maxHealth") * 0.25f, DamageType.True, null, "was crushed by water pressure");
                }
            }

            // Increase attributes
            SetAttr("molt", GetAttr("molt") + 1);
            foreach (var attr in AttributeNames)
            {
                var weight = GetAttr($"{attr}Weight");
                switch (weight)
                {
                    case 1:
                        SetAttr(attr, GetAttr(attr) + 1);
                        break;
                    case 2:
                        SetAttr(attr, GetAttr(attr) + Dice.Roll("1d3"));
                        break;
                    case 3:
                        SetAttr(attr, GetAttr(attr) + Dice.Roll("1d3+1"));
                        break;
                }
            }

            WorldController.Queue.SendMessage("You finish molting. You feel stronger. Your shell feels soft.");

            if (Rune != null)
            {
                WorldController.Queue.SendMessage($"Your {Rune.Name} Rune is gone.");
                Rune = null;
            }

            // Learn new ability/trait
            var molt = MoltFactory.NewMolt(Utils.PlayerClassToString(PlayerClass), (int)GetAttr("molt"));
            if(molt != null)
            {
                if (!string.IsNullOrEmpty(molt.Trait))
                {
                    AddTrait(molt.Trait);
                    WorldController.Queue.SendMessage($"\n{molt.Message}");
                }
                else if (!string.IsNullOrEmpty(molt.Ability))
                {
                    Abilities.Add(AbilityFactory.NewAbility(molt.Ability));
                    WorldController.Queue.SendMessage($"\nLearned the ability '{molt.Ability}'.");
                }
            }

            var oldMolt = ItemFactory.NewItem("crab molt", Position)!;
            Map!.AddObject(oldMolt);

            SetAttr("satiation", GetAttr("satiation") - WorldController.Depth >= 5 ? 450 : 700);
            SaveFastTraits();
            Moved = false;
            PassTurn(WorldController.Depth >= 5 ? 7500 : 5000);

            return true;
        }

        public bool Throw(Point target, Ability? ability = null)
        {
            var tile = Map!.GetTile(target);
            if (tile == null) return false;

            if (HasCondition("paralyzed"))
            {
                WorldController.Queue.SendMessage("Not while paralyzed.");
                return false;
            }

            if (ability == null)
            {
                ability = AbilityFactory.NewAbility("throw");
            }

            if (FOV == null)
            {
                var visibilityView = Map.GetVisibilityView();
                FOV = new RecursiveShadowcastingFOV(visibilityView);
            }
            FOV!.Calculate(Position, GetRange());

            if (target == Position || !tile.Walkable || !FOV.BooleanResultView[target.X, target.Y])
            {
                if (ability.Name == "throw")
                {
                    WorldController.Queue.SendMessage("You can't throw there.");
                }
                return false;
            }

            if (!Utils.IsWithinDistance(Position, target, GetRange()))
            {
                WorldController.Queue.SendMessage("Out of range.");
                return false;
            }

            var quiver = new List<Item>();
            var spear = GetEquipment("quiver1");
            if (spear != null) quiver.Add(spear);
            spear = GetEquipment("quiver2");
            if (spear != null) quiver.Add(spear);
            spear = GetEquipment("quiver3");
            if (spear != null) quiver.Add(spear);
            if (HasTrait("bigQuiver"))
            {
                spear = GetEquipment("quiver4");
                if (spear != null) quiver.Add(spear);
            }

            if (!quiver.Any())
            {
                WorldController.Queue.SendMessage("Nothing to throw.");
                return false;
            }

            if (!quiver.Any(i => !i.Cursed) && GameConfig.GetConfig("assistCurse") != "Enabled")
            {
                WorldController.Queue.SendMessage("Cursed spears can't be thrown.");
                return false;
            }

            spear = quiver.First(i => !i.Cursed || GameConfig.GetConfig("assistCurse") == "Enabled");

            if (tile.Occupant() == null)
            {
                WorldController.Queue.SendMessage($"You throw {spear!.ShortName(NameStyle.The, NameDetail.Normal, true)}.");
            }
            else
            {
                Attack(tile.Occupant()!, ability, spear);

                if(HasCondition("Charged"))
                {
                    WorldController.Queue.SendMessage("There is an explosion of lightning!");
                    Conditions.RemoveWhere(c => c.Name.Equals("Charged"));
                    var thunderSpear = AbilityFactory.NewAbility("Thunder Spear");
                    CastBurst(thunderSpear, 2.5f, target);
                }
            }

            spear!.Thrown = true;

            if (ability.Name != "Ricochet")
            {
                if(Equipment.Values.Contains(spear))
                {
                    if (spear.HasAffix("returning") && Dice.Roll("1d20") <= 6 + spear.AffixRank("returning") * 2)
                    {
                        // Return
                        WorldController.Queue.SendMessage($"It flies back to your quiver!");
                        var points = new List<Point> { Position, target, Position };
                        Map!.QueueMultiLineEffect(points, Color.White);
                    }
                    else
                    {
                        DropItem(spear, target, 1, true, true);
                        Map!.QueueLineEffect(Position, target, Color.White);
                    }
                } 
                else
                {

                    Map!.QueueLineEffect(Position, target, Color.White);
                }
            }

            Moved = false;

            if (ability.Name != "Ricochet")
                PassTurn(1000);

            return true;
        }

        public bool ReceiveMessage(Point origin, BroadcastType type, string message)
        {
            bool canReceive = false;
            switch (type)
            {
                case BroadcastType.Dim:
                    FOV!.Calculate(Position, DimLightRadius());
                    canReceive = FOV.BooleanResultView[origin.X, origin.Y];
                    break;
                case BroadcastType.Bright:
                    FOV!.Calculate(Position, BrightLightRadius());
                    canReceive = FOV.BooleanResultView[origin.X, origin.Y];
                    break;
                case BroadcastType.Sound:
                    var range = GetAttr("perception") + 5;
                    canReceive = Utils.IsWithinDistance(Position, origin, range);
                    break;
                case BroadcastType.True:
                    canReceive = true;
                    break;
            }

            if (canReceive)
            {
                WorldController.Queue.SendMessage(message);
            }
            return canReceive;
        }

        public override int Speed()
        {
            int dexA = Adjust("dexterity");
            int speed = 100 + dexA;
            var conditions = GetConditions();
            if (conditions.Any(c => c.Name.Equals("Satiated")) || conditions.Any(c => c.Name.Equals("Burdened")))
            {
                speed -= 5;
            }
            if (conditions.Any(c => c.Name.Equals("Full")) || conditions.Any(c => c.Name.Equals("Overburdened")))
            {
                speed -= 10;
            }
            if (conditions.Any(c => c.Name.Equals("Starving")) || conditions.Any(c => c.Name.Equals("Overburdened!")))
            {
                speed -= 15;
            }

            var lightningSpeed = PerkLevel("lightningSpeed");
            if (lightningSpeed > 0)
            {
                speed += PerkLevel("lightningSpeed") * 2 + 1;
                if (GetAttr("health") <= GetAttr("maxHealth") / 2)
                {
                    speed += PerkLevel("lightningSpeed") * 2 + 1;
                }
            }

            if (HasTrait("speedUp"))
                speed += AffixRank("speedUp") * 2 + 6;

            speed += ConditionStacks("Blur") * 5;

            if (conditions.Any(c => c.Name.Equals("Haste")))
            {
                speed = (int)(speed * 1.5);
            }

            return speed;
        }

        public override int Deflect()
        {
            int dexA = Adjust("dexterity");
            int equipmentBonus = Equipment.Values.Sum(e => e.DeflectBonus);
            int deflect = equipmentBonus + dexA + 6;

            var conditions = GetConditions();
            if (conditions.Any(c => c.Name.Equals("Burdened")))
            {
                deflect--;
            }
            else if (conditions.Any(c => c.Name.Equals("Overburdened")))
            {
                deflect -= 2;
            }
            else if (conditions.Any(c => c.Name.Equals("Overburdened!")))
            {
                deflect -= 4;
            }

            if (PerkLevel("shieldExpert") > 0)
            {
                var offhand = GetEquipment("leftClaw");
                if (offhand != null && offhand.SubType == SubType.Shield)
                {
                    deflect += 2 * PerkLevel("shieldExpert") - 1;
                }
            }

            if (Moved && PerkLevel("dancer") > 0)
            {
                deflect += 1 + PerkLevel("dancer") * 2;
            }

            if(PerkLevel("swordExpert") > 1)
            {
                var weaponType = GetWeaponType();
                if(weaponType == SubType.Sword)
                {
                    deflect += (PerkLevel("swordExpert") - 1) * 3 ;
                }
            }

            if (conditions.Any(c => c.Name.Equals("Stand Ground")))
            {
                deflect += 4;
            }

            if (Rune != null && Rune.Name == "Glacial")
            {
                deflect -= 3;
            }

            deflect += 2 * ConditionStacks("Blur");

            return Math.Max(0, deflect);
        }

        public override int PhysicalSave()
        {
            float vitA = Adjust("vitality");
            float level = GetAttr("level");

            var save = vitA + level / 3f;

            var weapon = GetEquipment("rightClaw");
            var offHand = GetEquipment("rightClaw");
            if (weapon != null)
                save += weapon.MagicResistance;
            if(offHand != null)
                save += offHand.MagicResistance;

            return (int)save;
        }

        public override int MentalSave()
        {
            float intA = Adjust("intelligence");
            float level = GetAttr("level");

            var save = intA + level / 3f;

            var weapon = GetEquipment("rightClaw");
            var offHand = GetEquipment("rightClaw");
            if (weapon != null)
                save += weapon.MagicResistance;
            if (offHand != null)
                save += offHand.MagicResistance;

            return (int)save;
        }

        public override int ReactionSave()
        {
            float dexA = Adjust("dexterity");
            float level = GetAttr("level");

            var save = dexA + level / 3f;

            var weapon = GetEquipment("rightClaw");
            var offHand = GetEquipment("rightClaw");
            if (weapon != null)
                save += weapon.MagicResistance;
            if (offHand != null)
                save += offHand.MagicResistance;

            return (int)save;
        }

        // Calculated damage formula, returns a dice expression
        public override string GetDamage(Ability? ability = null, Entity? target = null, bool info = false, Item? weapon = null)
        {
            string dice = "1d1";
            int level = (int)GetAttr("level");
            bool useWeapon = true;
            int damageBonus = 0;
            int extraDice = 0;

            Item? offhand = GetEquipment("leftClaw");
            if(weapon == null)
            {
                if (ability?.Type == AbilityType.Ranged)
                {
                    weapon = GetEquipment(GetNextQuiver());
                }
                else
                {
                    weapon = GetEquipment("rightClaw");
                    offhand = GetEquipment("leftClaw");
                }
            }

            int might = ConditionStacks("Might");
            int surge = ConditionStacks("Surge");

            if (ability != null)
            {
                switch (ability.Name)
                {
                    case "playerBash":
                        if (offhand == null || offhand.SubType != SubType.Shield)
                        {
                            dice = "1d2";
                            damageBonus--;
                        }
                        else
                        {
                            dice = offhand.DamageDice;
                            damageBonus += offhand.DamageBonus;
                        }

                        useWeapon = false;
                        break;
                    case "Power Rush":
                        extraDice = 1;
                        break;
                    case "Heat Ray":
                    case "Cold Ray":
                    case "Salt Ray":
                    case "Lightning Bolt":
                        dice = "1d6";
                        extraDice = (int)GetAttr("molt") + 1;
                        useWeapon = false;
                        break;
                    case "Heat Burst":
                    case "Ice Burst":
                    case "Saline Burst":
                    case "Ball Lightning":
                    case "Thunder Spear":
                    case "Steam Blast":
                        dice = "1d10";
                        extraDice = (int)GetAttr("molt") + 1;
                        damageBonus = 2;
                        useWeapon = false;
                        break;
                    case "Glacial Prison":
                    case "Saline Shock":
                        dice = "1d13";
                        extraDice = (int)GetAttr("molt") + 2;
                        damageBonus = 4;
                        useWeapon = false;
                        break;
                    case "Abyssal Rift":
                        dice = "1d16";
                        extraDice = (int)GetAttr("molt") + 3;
                        damageBonus = 6;
                        useWeapon = false;
                        break;
                    case "Salt Breath":
                        dice = "1d10";
                        extraDice = (int)GetAttr("molt") + 3;
                        damageBonus = 3;
                        useWeapon = false;
                        break;
                    case "Frost Nova":
                        return "10";
                }
            }

            int molt = (int)GetAttr("molt");
            int adjustMultiplier = (int)Math.Floor(molt / 2f) + 1;

            if (HasCondition("Fury"))
            {
                extraDice++;
                adjustMultiplier *= 2;
            }

            var isMagic = ability != null && ability.Type == AbilityType.Magic;

            int adjust = isMagic ? Adjust("willpower") : Adjust("strength");

            if(!isMagic)
                adjust += might * 2;
            if (PerkLevel("evoker") > 0 && isMagic)
                adjust += surge * 2;

            damageBonus += adjust * adjustMultiplier;

            if (isMagic)
            {
                if (weapon != null)
                {
                    damageBonus += weapon.MagicDamage;
                    if(weapon.SubType == SubType.Staff && PerkLevel("staffExpert") > 1)
                    {
                        damageBonus += (PerkLevel("staffExpert") - 1) * 2;
                    }

                    if (weapon.SubType == SubType.Staff || weapon.SubType == SubType.Rod)
                        extraDice++;
                }
                if (offhand != null)
                    damageBonus += offhand.MagicDamage;
            }

            if (useWeapon)
            {
                if (ability?.Type == AbilityType.Ranged)
                {
                    dice = Utils.AddDice(weapon!.DamageDice!, 1);
                    if (weapon != null)
                        damageBonus += weapon.RangedDamage;
                }
                else
                {
                    if (weapon != null)
                    {
                        dice = weapon.DamageDice!;
                        damageBonus += weapon.DamageBonus;
                    }
                    else
                    {
                        dice = UnarmedDamage == null ? "1d3" : UnarmedDamage;
                    }
                }

                if (weapon != null)
                {
                    if (weapon.HasAffix("heavy") && HasCondition("Metal"))
                    {
                        damageBonus += weapon.AffixRank("heavy") + 1;
                    }

                    if (weapon.HasAffix("light") && HasCondition("Blur"))
                    {
                        damageBonus += weapon.AffixRank("light") + 1;
                    }

                    if (weapon.HasAffix("executioner") && target != null)
                    {
                        var maxHealth = target.GetMaxHealth();
                        var health = target.GetAttr("health");
                        if (maxHealth / 2 > health)
                        {
                            damageBonus += 10;
                        }
                    }

                    if (AffixRank("gouge") > 0 && target != null && target.HasCondition("Bleeding"))
                    {
                        damageBonus += 10;
                    }

                    var slay = weapon.GetAffixes().FirstOrDefault(a => a.ID == "slay");
                    if (slay != null)
                    {
                        if (slay.Option == "shrimplings" && target != null && target.Family == "shrimp")
                        {
                            extraDice += 2;
                        }
                        if (slay.Option == "lobsters" && target != null && target.Family == "lobster")
                        {
                            extraDice += 2;
                        }
                        if (slay.Option == "crabs" && target != null && target.Family == "crab")
                        {
                            extraDice += 2;
                        }
                        if (slay.Option == "sharks" && target != null && target.Family == "shark")
                        {
                            extraDice += 2;
                        }
                        if (slay.Option == "fish" && target != null && (target.Family == "smallfish" || target.Family == "largefish"))
                        {
                            extraDice += 2;
                        }
                        if (slay.Option == "undead" && target != null && target.HasTrait("undead"))
                        {
                            extraDice += 2;
                        }
                        if (slay.Option == "dragon" && target != null && target.Family == "dragons")
                        {
                            extraDice += 2;
                        }
                    }

                    if (AffixRank("toxic") > 0 && target != null && target.HasCondition("Poisoned"))
                    {
                        damageBonus += AffixRank("toxic") * 5 / 2;
                    }

                    if (AffixRank("cruel") > 0 && target != null && target.HasCondition("Bleeding"))
                    {
                        damageBonus += AffixRank("cruel") * 5 / 2;
                    }

                    if (AffixRank("flickering") > 0 && target != null && target.HasCondition("Slowed"))
                    {
                        damageBonus += AffixRank("flickering") * 5 / 2;
                    }
                }

                var weaponType = GetWeaponType();
                var expertPerkLevel = 0;
                if (weaponType == SubType.Dagger)
                {
                    expertPerkLevel = PerkLevel("daggerExpert");
                }
                else if (weaponType == SubType.Sword)
                {
                    expertPerkLevel = PerkLevel("swordExpert");
                }
                else if (weaponType == SubType.Spear)
                {
                    expertPerkLevel = PerkLevel("spearExpert");
                }
                else if (weaponType == SubType.Axe)
                {
                    expertPerkLevel = PerkLevel("axeExpert");
                }
                else if (weaponType == SubType.Staff)
                {
                    expertPerkLevel = PerkLevel("staffExpert");
                }
                else if (weaponType == SubType.Rod)
                {
                    expertPerkLevel = PerkLevel("rodExpert");
                }

                if (expertPerkLevel > 0)
                {
                    extraDice++;
                    if (expertPerkLevel == 3) extraDice++;
                }
            }

            if (ability != null && ability.Type == AbilityType.Ranged)
            {
                if (PerkLevel("goodAim") > 0)
                    extraDice++;
                if (PerkLevel("goodAim") == 3)
                    extraDice++;
            }

            if (HasCondition("Hidden"))
            {
                extraDice++;
            }

            if (extraDice != 0)
                dice = Utils.AddDice(dice, extraDice);

            if (damageBonus != 0) dice += $"{Utils.IntToBonus(damageBonus)}";
            return dice;
        }

        // Calculated accuracy formula for basic melee attack
        public override int GetAccuracy(Ability? ability = null, Entity? target = null)
        {
            int accuracyBonus = (ability != null && ability.Type == AbilityType.Magic) ? Adjust("intelligence") : Adjust("dexterity");
            var conditions = GetConditions();

            Item? weapon = null;
            Item? offhand = null;
            var abilityType = ability == null ? AbilityType.Melee : ability.Type;

            if (abilityType == AbilityType.Ranged)
            {
                weapon = GetEquipment(GetNextQuiver());
                if (weapon == null) return 0;
                accuracyBonus += weapon.RangedAccuracy + 3;
            }
            else if (abilityType == AbilityType.Melee)
            {
                weapon = GetEquipment("rightClaw");
                if (weapon != null)
                {
                    accuracyBonus += weapon.AccuracyBonus;
                }
            }
            else if (abilityType == AbilityType.Magic)
            {
                weapon = GetEquipment("rightClaw");
                offhand = GetEquipment("leftClaw");
                accuracyBonus += 2;
                if (weapon != null)
                {
                    accuracyBonus += weapon.MagicAccuracy;
                    if (weapon.SubType == SubType.Rod && PerkLevel("rodExpert") > 1)
                    {
                        accuracyBonus += (PerkLevel("rodExpert") - 1) * 2;
                    }
                }
                if (offhand != null)
                    accuracyBonus += offhand.MagicAccuracy;
            }

            if (ability?.Name == "Power Rush")
            {
                accuracyBonus += 4;
            }
            else if (ability?.Name == "Whirlwind")
            {
                accuracyBonus += 2;
            }

            var weaponType = GetWeaponType();
            if (weaponType == SubType.Dagger)
            {
                accuracyBonus += PerkLevel("daggerExpert") + 1;
            }
            else if (weaponType == SubType.Sword)
            {
                accuracyBonus += PerkLevel("swordExpert") + 1;
            }
            else if (weaponType == SubType.Spear)
            {
                accuracyBonus += PerkLevel("spearExpert") + 1;
            }
            else if (weaponType == SubType.Axe)
            {
                accuracyBonus += PerkLevel("axeExpert") + 1;
            }

            if (conditions.Any(c => c.Name.Equals("Stunned")))
            {
                accuracyBonus -= 5;
            }

            if (conditions.Any(c => c.Name.Equals("Stand Ground")))
            {
                accuracyBonus += 4;
            }

            accuracyBonus += 2 * ConditionStacks("Focus");

            return accuracyBonus;
        }

        public override float GetAttr(string attr)
        {
            float attribute = base.GetAttr(attr);

            switch (attr)
            {
                case "strength":
                    if (AffixRank("statUp", "strength") > 0)
                        attribute += AffixRank("statUp", "strength") + 2;
                    if (Conditions.Any(c => c.Name.Equals("Strength Drain")))
                    {
                        attribute = Math.Max(1, attribute - 6);
                    }
                    attribute = Math.Min(attribute, 30);
                    break;
                case "toughness":
                    if (AffixRank("statUp", "toughness") > 0)
                        attribute += AffixRank("statUp", "toughness") + 2;
                    if (Conditions.Any(c => c.Name.Equals("Toughness Drain")))
                    {
                        attribute = Math.Max(1, attribute - 6);
                    }
                    attribute = Math.Min(attribute, 30);
                    break;
                case "dexterity":
                    if (AffixRank("statUp", "dexterity") > 0)
                        attribute += AffixRank("statUp", "dexterity") + 2;
                    if (Conditions.Any(c => c.Name.Equals("Dexterity Drain")))
                    {
                        attribute = Math.Max(1, attribute - 6);
                    }
                    attribute = Math.Min(attribute, 30);
                    break;
                case "willpower":
                    if (AffixRank("statUp", "willpower") > 0)
                        attribute += AffixRank("statUp", "willpower") + 2;
                    if (Conditions.Any(c => c.Name.Equals("Willpower Drain")))
                    {
                        attribute = Math.Max(1, attribute - 6);
                    }
                    attribute = Math.Min(attribute, 30);
                    break;
                case "intelligence":
                    if (AffixRank("statUp", "intelligence") > 0)
                        attribute += AffixRank("statUp", "intelligence") + 2;
                    if (Conditions.Any(c => c.Name.Equals("Intelligence Drain")))
                    {
                        attribute = Math.Max(1, attribute - 6);
                    }
                    attribute = Math.Min(attribute, 30);
                    break;
                case "vitality":
                    if (AffixRank("statUp", "vitality") > 0)
                        attribute += AffixRank("statUp", "vitality") + 2;
                    if (Conditions.Any(c => c.Name.Equals("Vitality Drain")))
                    {
                        attribute = Math.Max(1, attribute - 6);
                    }
                    attribute = Math.Min(attribute, 30);
                    break;
                case "perception":
                    if(AffixRank("statUp", "perception") > 0)
                        attribute += AffixRank("statUp", "perception") + 2;
                    attribute += AffixRank("vigil");
                    if (Conditions.Any(c => c.Name.Equals("Perception Drain")))
                    {
                        attribute = Math.Max(1, attribute - 6);
                    }
                    attribute = Math.Min(attribute, 30);
                    break;

            }

            return attribute;
        }


        public override int Adjust(string attribute)
        {
            var attr = GetAttr(attribute);
            return (int)Math.Ceiling(attr / 3) - 1;
        }

        public override int Guard()
        {
            int equipmentBonus = Equipment.Values.Sum(e => e.GuardBonus);
            float guard = equipmentBonus;
            var molt = GetAttr("molt");

            var conditions = GetConditions();

            guard += AffixRank("guardUp");

            if (PerkLevel("shieldExpert") > 1)
            {
                var offhand = GetEquipment("leftClaw");
                if (offhand != null && offhand.SubType == SubType.Shield)
                {
                    guard += PerkLevel("shieldExpert") - 1;
                }
            }

            if (HasCondition("Stand Ground"))
            {
                guard += Adjust("toughness");
            }

            guard += ConditionStacks("Metal");

            int pressure = WorldController.CurrentDungeon!.Pressure;
            if (pressure > 0)
            {
                if (PerkLevel("sturdyShell") > 1)
                    guard++;
                if (PerkLevel("sturdyShell") > 2)
                    guard++;
            }

            if (conditions.Any(c => c.Name.Equals("Paper Shell")))
            {
                guard /= 4f;
            }

            return Math.Max(0, (int)Math.Floor(guard));
        }

        public override int MagicResistance()
        {
            int resistance = 0;
            var weapon = GetEquipment("rightClaw");
            var offhand = GetEquipment("leftClaw");

            if (weapon != null)
            {
                resistance += weapon.MagicResistance;
            }
            if (offhand != null)
            {
                resistance += offhand.MagicResistance;
            }

            return resistance;
        }

        public override int CriticalChance()
        {
            int perA = Adjust("perception");
            int critChance = 3 + perA;
            critChance += PerkLevel("lethalHunter") * 3;

            var weapon = GetEquipment("rightClaw");
            if (weapon != null && weapon.HasAffix("killer"))
            {
                critChance += 4 + weapon.AffixRank("killer");
            }

            var axeExpert = PerkLevel("axeExpert");
            if(axeExpert > 1&& GetWeaponType() == SubType.Axe)
            {
                critChance += (axeExpert - 1) * 8;
            }

            critChance += 5 * ConditionStacks("Focus");

            return critChance;
        }

        public override int MoveWork(Point from, Point to)
        {
            float work = base.MoveWork(from, to);

            work *= 1 - 0.07f * PerkLevel("longLegs");

            if (Rune != null && Rune.Name == "Hoarding")
            {
                work *= 1.08f;
            }

            int blur = ConditionStacks("Blur");
            float blurMultiplier = 1;
            blurMultiplier -= 0.1f * Math.Min(blur, 5);
            if (blur > 5)
                blurMultiplier -= 0.025f * (blur - 5);
            work *= blurMultiplier;

            return (int)work;
        }

        public SubType GetWeaponType()
        {
            var weapon = GetEquipment("rightClaw");
            if (weapon == null)
            {
                return SubType.None;
            }
            else
            {
                return weapon.SubType ?? SubType.None;
            }
        }

        public override int AttackWork()
        {
            double work = base.AttackWork();

            var weapon = GetEquipment("rightClaw");
            if (weapon != null)
            {
                if (HasTrait("bladedance") && !weapon.HasTrait("twoHanded"))
                        work *= 0.7f;
                if (weapon.AffixRank("light") > 0)
                    work /= 1.3f;
                if (weapon.AffixRank("heavy") > 0)
                    work *= 1.2;
            }

            return (int)work;
        }

        public bool HasAmmo()
        {
            return Equipment.ContainsKey("quiver1") ||
                Equipment.ContainsKey("quiver2") ||
                Equipment.ContainsKey("quiver3") ||
                (HasTrait("bigQuiver") && Equipment.ContainsKey("quiver4"));
        }

        public override bool IsPlayer()
        {
            return true;
        }

        public bool KnowsItem(string name)
        {
            return IdentifiedItems.Any(i => i.Equals(name));
        }

        public override int PerkLevel(string id)
        {
            if (Perks == null) return 0;

            var perk = Perks.FirstOrDefault(i => i.ID.Equals(id));
            return perk == null ? 0 : perk.Level;
        }

        public bool LevelUp()
        {
            var levelCap = Math.Min((GetAttr("molt") + 1) * 6, 30);
            return GetAttr("experience") >= ToNextLevel() && GetAttr("level") < levelCap;
        }

        public int GetScore()
        {
            if (Epitaph == "gave up")
                ScoreTracker.ScoreState = ScoreState.Revived;

            if (ScoreTracker.ScoreState == ScoreState.Normal && (GameConfig.GetConfig("assistHunger") == "Enabled" ||
                GameConfig.GetConfig("assistCombat") == "Enabled" ||
                GameConfig.GetConfig("assistPressure") == "Enabled" ||
                GameConfig.GetConfig("assistCurse") == "Enabled" ||
                GameConfig.GetConfig("assistHidden") == "Enabled" ||
                GameConfig.GetConfig("assistCarry") == "Enabled" ||
                GameConfig.GetConfig("assistHealth") == "Enabled"))
                ScoreTracker.ScoreState = ScoreState.Reverted;

            return ScoreTracker.GetScore(Gold);
        }

        public bool NeedsNewPerk()
        {
            int perks = Perks.Sum(p => p.Level);
            int expectedPerks = (int)Math.Ceiling(GetAttr("level"));
            return perks < expectedPerks;
        }

        public List<Ability> GetAbilities()
        {
            var abilities = Abilities.ToList();

            if (AffixRank("imperius") > 0)
            {
                var saltBreath = AbilityFactory.NewAbility("Salt Breath");
                abilities.Add(saltBreath);
            }

            if (AffixRank("edict") > 0 && !abilities.Any(a => a.Name == "Abyssal Rift"))
            {
                var abyssalRift = AbilityFactory.NewAbility("Abyssal Rift");
                abilities.Add(abyssalRift);
            }

            return abilities;
        }

        public string GetAbilityList()
        {
            var sb = new StringBuilder();

            var abilities = GetAbilities();

            for (int i = 0; i < abilities.Count; i++)
            {
                char label = 'a';
                label += (char)i;
                sb.Append($"{label} - {abilities[i].Name}");
                if (abilities[i].EnergyCost > 0)
                {
                    sb.Append($" ({abilities[i].EnergyCost} energy)");
                }
                if (abilities[i].ShowDamage)
                {
                    var accuracy = GetAccuracy(abilities[i]);
                    var damage = GetDamage(abilities[i], null, true);
                    sb.Append($" ({damage}, {Utils.IntToBonus(accuracy)})");
                }
                sb.Append("\n");
            }

            return sb.ToString();
        }

        public override int GetPressureResistance()
        {
            var sources = 0;

            if (Traits.Contains("resistPressure"))
                sources++;

            var affixes = Equipment.Values.SelectMany(i => i.Affixes, (i, a) => a).Where(a => a.ID == "resistPressure").ToList();
            if (affixes != null)
            {
                sources += affixes.Count;
            }

            if (HasCondition("Resist Pressure"))
                sources++;

            return sources;
        }


        public void Revive()
        {
            SetAttr("health", GetAttr("maxHealth"));
            SetAttr("energy", GetAttr("maxEnergy"));
            SetAttr("satiation", 1500);

            Conditions.Clear();

            AddCondition("Revived", Color.White, 10, true);
        }

        public override int AffixRank(string name, string option = "")
        {
            var affixes = GetAffixes(name, option);

            return affixes.Sum(a => a.Rank);
        }


        public List<Affix> GetAffixes(string id, string option = "")
        {
            var affixes = Equipment.Values.SelectMany(e => e.Affixes)
                .Where(a => a.ID == id && (string.IsNullOrEmpty(option) || a.Option == option)).ToList();
            return affixes;
        }

        public void CrossBarrier()
        {
            WorldController.Queue.SendMessage("The barrier tears at your soul!");
            SetAttr("health", Math.Min(GetAttr("health"), GetAttr("maxHealth") * 0.1f));
            SetAttr("energy", Math.Min(GetAttr("energy"), GetAttr("maxEnergy") * 0.1f));
            SetAttr("satiation", Math.Min(GetAttr("satiation") - 500, 100));

            // Take off a piece of equipment
            var equipSlots = new List<string>
            {
                "leftClaw", "face", "jewelry1", "jewelry2", "quiver1", "quiver2", "quiver3", "quiver4", "pearl"
            };
            var slots = new List<string>();
            foreach(var slot in equipSlots)
            {
                if (Equipment.ContainsKey(slot) && !Equipment[slot].Cursed)
                {
                    slots.Add(slot);
                }
            }
            
            Item? item = null;

            if (slots.Any())
            {
                var slot = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(slots);
                item = Equipment[slot];
                Equipment.Remove(slot);
            }

            if(item == null)
            {
                // Take something from your inventory instead
                var inventory = Inventory.ToList();

                if (inventory.Any())
                {
                    item = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(inventory);
                    Inventory.Remove(item);
                }
            }

            if(item != null)
            {
                item.Position = Position;
                WorldController.Queue.SendMessage($"Your {item.ShortName()} is left behind!");

                var tile = Map!.GetTile(Position);
                Item? existingItem = tile!.Items().FirstOrDefault(i => i.IsSameItem(item));
                if (existingItem == null)
                {
                    // Create a new item on the floor
                    Map!.AddObject(item);
                }
                else
                {
                    // Update Quantity on the floor item
                    existingItem.Quantity += item.Quantity;
                }
            }
        }

        public void Die(string epitaph = "gave up")
        {
            TakeDamage(Dice.Roll($"10d10+{GetAttr("maxHealth")}"), DamageType.True, null, epitaph);
            AddCondition("dead", Color.White, 1000, false);
        }

        public void PrepareFOV()
        {

            if (FOV == null)
            {
                var visibilityView = Map!.GetVisibilityView();
                FOV = new RecursiveShadowcastingFOV(visibilityView);
            }

            FOV.Calculate(WorldController.Player.Position, DimLightRadius());
        }
    }
}
