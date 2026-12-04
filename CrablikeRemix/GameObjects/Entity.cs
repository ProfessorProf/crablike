using CrablikeRemix.Factories;
using GoRogue.DiceNotation;
using GoRogue.FOV;
using GoRogue.Pathing;
using SadRogue.Primitives.GridViews;
using ShaiRandom.Generators;
using static GameSettings;
using static System.Net.Mime.MediaTypeNames;

namespace CrablikeRemix.GameObjects
{
    public class Entity : GameObject
    {
        public string? UniqueName { get; set; }
        public Dictionary<string, float> Attributes { get; set; }
        public HashSet<Condition> Conditions { get; set; }
        public HashSet<Item> Inventory { get; set; }
        public Entity? Friend { get; set; }
        public Entity? Hooked { get; set; }
        public string? UnarmedDamage { get; set; }
        public List<Ability> Abilities { get; set; }
        public List<string> Diet { get; set; }
        public int AbilityRate { get; set; }
        public Item? Corpse { get; set; }
        public float Work { get; set; }
        public float NextWork { get; set; }
        public float LastWork { get; set; }
        public int Gold { get; set; }
        public string? Wiki { get; set; }
        public string? AttackVerb { get; set; }
        public string Family { get; set; }
        public Shop? Shop { get; set; }
        public ColoredGlyph? Disguise { get; set; }
        public bool Moved { get; set; } = false;
        public int RestTime { get; set; }
        public HashSet<string> FastTraits { get; set; } = new HashSet<string>();
        public bool Touched { get; set; } = false;
        public int Threat { get; set; } = 0;

        // AI values
        public EntityState State { get; set; }
        public Point? Destination { get; set; }
        public Entity? Target { get; set; }
        internal GoRogue.Pathing.Path? Path { get; set; }
        internal int PathStep { get; set; }
        internal IFOV? FOV { get; set; }
        public int Patience { get; set; }

        public Entity(string name, ColoredGlyph appearance, Point position)
            : base(name, appearance, position)
        {
            Attributes = new Dictionary<string, float>();
            Inventory = new HashSet<Item>();
            Conditions = new HashSet<Condition>();
            Abilities = new List<Ability>();
            Diet = new List<string>();
            Work = 0;
            Gold = 0;
            Family = string.Empty;
        }

        public Entity(EntityData entityData)
        {
            ID = entityData.ID;
            Name = entityData.Name;
            var template = MonsterFactory.GetMonsterTemplate(Name);
            if(template != null) 
                Threat = template!.threatLevel;

            Attributes = new Dictionary<string, float>();
            Inventory = new HashSet<Item>();
            Conditions = new HashSet<Condition>();
            Abilities = new List<Ability>();
            Diet = new List<string>();

            SetAttr("level", entityData.Level);
            SetAttr("health", entityData.Health);
            SetAttr("baseSpeed", entityData.Speed);
            SetAttr("experience", entityData.Experience);

            Position = (entityData.X, entityData.Y);

            if (!IsPlayer() && template != null)
            {
                Appearance = new ColoredGlyph(Utils.StringToColor(template.color!), Color.Black, template.token![0]);
                UniqueName = template.uniqueName;
                UnarmedDamage = template.damageDice;
                AbilityRate = template.abilityRate;

                foreach (var trait in template.traits!)
                {
                    AddTrait(trait);
                }

                if (template.diet != null)
                {
                    foreach (var family in template.diet)
                    {
                        Diet.Add(family);
                    }
                }

                Family = template.family ?? string.Empty;

                switch (template.spawnType)
                {
                    case "single":
                        SetAttr("corpseRate", 1);
                        break;
                    case "smallGroup":
                        SetAttr("corpseRate", 0.4f);
                        break;
                    case "largeGroup":
                        SetAttr("corpseRate", 0.15f);
                        break;
                }

                if (HasTrait("disguise"))
                {
                    switch (Name)
                    {
                        case "kelpwalker":
                            Disguise = new ColoredGlyph(Color.Goldenrod, Appearance.Background, '%');
                            break;
                        case "bull kelpwalker":
                            Disguise = new ColoredGlyph(Color.DarkGreen, Appearance.Background, '%');
                            break;
                        case "giant kelpwalker":
                            Disguise = new ColoredGlyph(Color.LightGreen, Appearance.Background, '%');
                            break;
                        case "shambling seaweed":
                            Disguise = new ColoredGlyph(Color.Teal, Appearance.Background, '%');
                            break;
                        case "shambling kombu":
                            Disguise = new ColoredGlyph(Color.Brown, Appearance.Background, '%');
                            break;
                        case "shambling dulse":
                            Disguise = new ColoredGlyph(Color.Red, Appearance.Background, '%');
                            break;
                        case "anglerfish":
                            Disguise = new ColoredGlyph(Color.LightBlue, Appearance.Background, '*');
                            break;
                        case "mimic octopus":
                            char glyph = (char)('A' - 1 + Dice.Roll("1d52"));
                            if (Dice.Roll("1d3") == 1)
                            {
                                glyph += (char)('a' - 'A');
                            }

                            Disguise = new ColoredGlyph(Color.Brown, Appearance.Background, glyph);
                            break;
                    }
                }

                SetAttr("strength", template!.strength, false);
                SetAttr("toughness", template.toughness, false);
                SetAttr("dexterity", template.dexterity, false);
                SetAttr("willpower", template.willpower, false);
                SetAttr("vitality", template.vitality, false);
                SetAttr("intelligence", template.intelligence, false);
                SetAttr("perception", template.perception, false);
                SetAttr("speed", Speed(), false);
                SetAttr("healthMultiplier", template.healthMultiplier, false);
                SetAttr("maxHealth", GetMaxHealth());

                foreach (var abilityName in template.abilities!)
                {
                    Abilities.Add(AbilityFactory.NewAbility(abilityName));
                }

                Corpse = ItemFactory.NewItem(template.corpse, Position, Map!);
                if (Corpse != null)
                {
                    Corpse.MonsterFamily = Family;
                    Corpse.MonsterName = Name;
                    Corpse.MonsterLevel = (int)GetAttr("level");
                }

                switch (template.spawnType)
                {
                    case "single":
                        SetAttr("corpseRate", 1);
                        break;
                    case "smallGroup":
                        SetAttr("corpseRate", 0.4f);
                        break;
                    case "largeGroup":
                        SetAttr("corpseRate", 0.15f);
                        break;
                }

                Wiki = template.wiki;
                AttackVerb = template.attackVerb;
            }
            else
            {
                Family = string.Empty;
            }

            foreach (var condition in entityData.Conditions)
            {
                AddCondition(condition.Name, Color.White, condition.Duration, condition.Visible);
            }

            if (entityData.Shop != null)
            {
                Shop = new Shop(entityData.Shop);
            }

            if (Map != null)
            {
                var visibilityView = Map.GetVisibilityView(HasTrait("phasing"));
                FOV = new RecursiveShadowcastingFOV(visibilityView);
            }

            SaveFastTraits();
        }

        public Entity(MonsterTemplate template, int level, Point position, Map? map = null)
            : base(position)
        {
            if (template == null) throw new Exception("Monster Template can't be null.");

            Map = map;
            Name = template.name!;
            UniqueName = template.uniqueName;
            Threat = template.threatLevel;
            Appearance = new ColoredGlyph(Utils.StringToColor(template.color!), Color.Black, template.token![0]);

            Inventory = new HashSet<Item>();
            Conditions = new HashSet<Condition>();
            Diet = new List<string>();
            Family = template.family ?? string.Empty;

            Attributes = new Dictionary<string, float>();
            SetAttr("strength", template.strength, false);
            SetAttr("toughness", template.toughness, false);
            SetAttr("dexterity", template.dexterity, false);
            SetAttr("willpower", template.willpower, false);
            SetAttr("vitality", template.vitality, false);
            SetAttr("intelligence", template.intelligence, false);
            SetAttr("perception", template.perception, false);

            if (template.traits != null)
            {
                if (template.traits.Contains("shop"))
                {
                    level += 10;
                }
                else if (template.traits.Contains("boss"))
                {
                    level += 1;
                }
            }
            SetAttr("level", level, false);

            SetAttr("baseSpeed", template.speed + Dice.Roll("1d6-1d6"));
            SetAttr("healthMultiplier", template.healthMultiplier, false);
            SetAttr("maxHealth", GetMaxHealth());
            SetAttr("health", GetAttr("maxHealth"));
            UnarmedDamage = template.damageDice;
            AbilityRate = template.abilityRate;
            SetAttr("experience", (float)Math.Pow(EXPERIENCE_POWER, (level + template.threatLevel) / 2) * Dice.Roll("8+1d3") * template.expMultiplier * EXPERIENCE_RATE);

            foreach (var trait in template.traits!)
            {
                AddTrait(trait);
                if (trait == "vigil")
                {
                    State = EntityState.Vigil;
                }
            }

            Abilities = new List<Ability>();
            foreach (var ability in template.abilities!)
            {
                Abilities.Add(AbilityFactory.NewAbility(ability));
            }

            if (template.diet != null)
            {
                foreach (var family in template.diet)
                {
                    Diet.Add(family);
                }
            }

            Corpse = ItemFactory.NewItem(template.corpse, position, Map!);
            if (Corpse != null)
            {
                Corpse.MonsterFamily = Family;
                Corpse.MonsterName = Name;
                Corpse.MonsterLevel = (int)GetAttr("level");
            }

            switch (template.spawnType)
            {
                case "single":
                    SetAttr("corpseRate", 1);
                    break;
                case "smallGroup":
                    SetAttr("corpseRate", 0.4f);
                    break;
                case "largeGroup":
                    SetAttr("corpseRate", 0.15f);
                    break;
            }

            if (template.traits.Contains("shop"))
            {
                GenerateShop(Map!.ThreatLevel + 5);
            }
            else
            {
                var materialFocus = string.Empty;
                if (HasTrait("dropCalcite"))
                {
                    materialFocus = "calcite";
                }
                else if (HasTrait("dropCoralium"))
                {
                    materialFocus = "coralium";
                }
                else if (HasTrait("dropAragonite"))
                {
                    materialFocus = "aragonite";
                }
                else if (HasTrait("dropPelagium"))
                {
                    materialFocus = "pelagium";
                }
                else if (HasTrait("dropPearl"))
                {
                    materialFocus = "pearl";
                }

                int itemRolls = 1;
                while(Dice.Roll("1d1000") <= EXTRA_ITEM_RATE)
                {
                    itemRolls++;
                }

                var itemQualities = new List<int>();
                for (int i = 0; i < itemRolls; i++)
                {
                    var itemRoll = Dice.Roll("1d100");
                    if (itemRoll <= template.dropRate)
                    {
                        itemQualities.Add(0);
                    }
                }

                if (HasTrait("epicDrop"))
                {
                    int count = Dice.Roll("1d2");
                    for (int i = 0; i < count; i++)
                    {
                        itemQualities.Add(0);
                    }
                    count = Dice.Roll("1d2");
                    for (int i = 0; i < count; i++)
                    {
                        itemQualities.Add(10);
                    }
                    count = Dice.Roll("1");
                    for (int i = 0; i < count; i++)
                    {
                        itemQualities.Add(20);
                    }
                }
                else if (HasTrait("niceDrop"))
                {
                    int count = Dice.Roll("1d2");
                    for (int i = 0; i < count; i++)
                    {
                        itemQualities.Add(0);
                    }
                    itemQualities.Add(10);
                }

                foreach (var itemQuality in itemQualities)
                {
                    var item = ItemFactory.NewItem(template.threatLevel, Position, Map!, itemQuality, materialFocus);

                    if (item != null)
                        AddItem(item);
                }
            }

            if (HasTrait("dropClams") && Dice.Roll("1d20") <= 10)
            {
                var clam = ItemFactory.NewItem("clam", Position, Map!);
                if (clam != null)
                {
                    AddItem(clam);
                }
            }

            if (template.fixedDrops != null)
            {
                foreach (var drop in template.fixedDrops)
                {
                    var item = ItemFactory.NewItem(drop, Position, Map!);
                    if(item!.Name != "abyssal pearl" || WorldController.Depth > 2)
                        AddItem(item);
                }
            }

            if (HasTrait("disguise"))
            {
                switch (Name)
                {
                    case "kelpwalker":
                        Disguise = new ColoredGlyph(Color.Goldenrod, Appearance.Background, '%');
                        break;
                    case "bull kelpwalker":
                        Disguise = new ColoredGlyph(Color.DarkGreen, Appearance.Background, '%');
                        break;
                    case "giant kelpwalker":
                        Disguise = new ColoredGlyph(Color.LightGreen, Appearance.Background, '%');
                        break;
                    case "shambling seaweed":
                        Disguise = new ColoredGlyph(Color.Teal, Appearance.Background, '%');
                        break;
                    case "shambling kombu":
                        Disguise = new ColoredGlyph(Color.Brown, Appearance.Background, '%');
                        break;
                    case "shambling dulse":
                        Disguise = new ColoredGlyph(Color.Red, Appearance.Background, '%');
                        break;
                    case "anglerfish":
                        Disguise = new ColoredGlyph(Color.LightBlue, Appearance.Background, '*');
                        break;
                    case "mimic octopus":
                        Disguise = new ColoredGlyph(Utils.RandomColor(), Appearance.Background, Utils.RandomGlyph());
                        break;
                }
            }

            if (map != null)
            {
                Map = map;
                var visibilityView = Map.GetVisibilityView(HasTrait("phasing"));
                FOV = new RecursiveShadowcastingFOV(visibilityView);
            }

            Wiki = template.wiki;
            AttackVerb = template.attackVerb;
            SaveFastTraits();

            Work = Dice.Roll("1d1000");
        }

        public void GenerateShop(int threatLevel)
        {
            int itemCount = Dice.Roll("1d4+6");

            if (Map!.ID == "crabvillage")
            {
                // Surface shops get a guaranteed travel ration
                var rations = ItemFactory.NewItem("travel ration", Position);
                rations!.Quantity = Dice.Roll("1d4+2");
                AddItem(rations);
                var niceItem = ItemFactory.NewItem(threatLevel, Position, Map, 20);
                AddItem(niceItem!);
            }
            else if (Map!.ID == "remoravillage")
            {
                itemCount += 3;
                var rations = ItemFactory.NewItem("travel ration", Position);
                rations!.Quantity = Dice.Roll("1d4+2");
                var lightpearl = ItemFactory.NewItem("lightpearl", Position);
                lightpearl!.Mana = lightpearl.GetMaxMana();
                var niceItem = ItemFactory.NewItem(threatLevel, Position, Map, 20);
                AddItem(niceItem!);
                AddItem(rations);
                AddItem(lightpearl!);
            }
            else if (Name == "snailfish merchant")
            {
                itemCount += 3;
                var rations = ItemFactory.NewItem("travel ration", Position);
                rations!.Quantity = Dice.Roll("1d2+1");
                var niceItem = ItemFactory.NewItem(threatLevel, Position, Map, 20);
                var greatItem = ItemFactory.NewItem(threatLevel, Position, Map, 40);
                AddItem(rations);
                AddItem(niceItem!);
                AddItem(greatItem!);
            }

            for (int i = 0; i < itemCount; i++)
            {
                var item = ItemFactory.NewShopItem(threatLevel, Position, Map!);
                if (item != null)
                {
                    if ((item.Type == ItemType.Food ||
                        item.Type == ItemType.Potion ||
                        item.Type == ItemType.Runeshell)
                        && !item.HasTrait("single"))
                        item.Quantity = Dice.Roll("1d6");

                    if (item.Type == ItemType.Lightpearl)
                        item.Mana = item.GetMaxMana();
                    else if (item.Type == ItemType.Charm)
                        item.Mana = 100;

                    AddItem(item);
                }
            }

            Shop = new Shop(this);
        }

        public string GetName(NameStyle style = NameStyle.Plain)
        {
            string name;

            if (!string.IsNullOrEmpty(UniqueName))
            {
                name = $"{UniqueName} the {Name}";
                style = NameStyle.Plain;
            }
            else
            {
                name = Name;
            }

            switch (style)
            {
                case NameStyle.A:
                    var article = "a";
                    var lower = name.ToLower();
                    if (lower[0] == 'a' || lower[0] == 'e' || lower[0] == 'i' || lower[0] == 'o' || lower[0] == 'u')
                    {
                        article = "an";
                    }
                    return $"{article} {name}";
                case NameStyle.The:
                    return $"the {name}";
                default:
                    return name;
            }
        }

        public virtual void InitializeForMap(Map map)
        {
            Map = map;
            var visibilityView = map.GetVisibilityView(HasTrait("phasing"));
            FOV = new RecursiveShadowcastingFOV(visibilityView);

            foreach (var item in Inventory)
            {
                item.Map = Map;
            }

            // Memorize tiles near start
            FOV!.Calculate(Position, ((Player)this).DimLightRadius());
            foreach (var pos in FOV.BooleanResultView.Positions().Where(p => FOV.BooleanResultView[p.X, p.Y]))
            {
                var seenTile = Map!.GetTile(pos);
                if (seenTile != null)
                {
                    Map.MemorizeTile(pos);
                }
            }
        }

        public Entity Copy()
        {
            var entity = new Entity(Name, Appearance, Position);
            entity.Map = Map;
            entity.UniqueName = UniqueName;

            foreach (var attr in Attributes)
            {
                entity.SetAttr(attr.Key, attr.Value);
            }
            foreach (var condition in Conditions)
            {
                entity.Conditions.Add(condition);
            }
            foreach (var trait in Traits)
            {
                entity.AddTrait(trait);
            }
            foreach (var ability in Abilities)
            {
                entity.Abilities.Add(ability);
            }

            entity.UnarmedDamage = UnarmedDamage;
            entity.AbilityRate = AbilityRate;
            entity.Corpse = Corpse;
            entity.Gold = Gold;
            entity.Work = Dice.Roll("1d1000");
            entity.Wiki = Wiki;
            entity.SaveFastTraits();

            return entity;
        }

        public virtual void SaveFastTraits()
        {
            FastTraits = new HashSet<string>(Traits);
        }

        public override void AddTrait(string trait)
        {
            if (!Traits.Contains(Name))
            {
                Traits.Add(trait);
                SaveFastTraits();
            }
        }

        public override bool HasTrait(string name)
        {
            return FastTraits.Contains(name);
        }

        public virtual int AffixRank(string name, string option = "")
        {
            return 0;
        }

        public virtual int GetPressure()
        {
            return 0;
        }

        public virtual int GetPressureResistance()
        {
            return 0;
        }

        public override bool Move(Point newPosition, bool instant = false, bool ignoreMinor = false)
        {
            bool canMove = true;
            var oldTile = Map!.GetTile(Position, true);

            var conditions = GetConditions();
            var adjacentTiles = Map.GetAdjacentTiles(Position);
            bool stunned = false;
            bool paralyzed = false;
            bool crushed = false;
            bool confused = false;
            bool brinePit = false;
            bool ensnared = false;
            bool hooked = false;
            bool grabbed = false;

            foreach (var condition in conditions)
            {
                switch (condition.Name)
                {
                    case "Stunned":
                        stunned = true;
                        break;
                    case "Paralyzed":
                        paralyzed = true;
                        break;
                    case "Confused":
                        confused = true;
                        break;
                    case "Brine Pit":
                        brinePit = true;
                        break;
                    case "Ensnared":
                        ensnared = true;
                        break;
                    case "grab":
                        grabbed = true;
                        break;
                    case "hook":
                        hooked = true;
                        break;
                    case "Overburdened!":
                        crushed = true;
                        break;
                }
            }

            if (Utils.GetStepDistance(Position, newPosition) == 1)
            {
                if (paralyzed)
                {
                    int paralysisRoll = Dice.Roll("1d20");
                    int target = 19;
                    int strongConstitution = PerkLevel("strongConstitution");
                    if (strongConstitution > 0)
                    {
                        target -= (strongConstitution + 1) * 2;
                    }
                    if (paralysisRoll < target)
                    {
                        if (IsPlayer() && newPosition != Position)
                        {
                            WorldController.Queue.SendMessage("You can't move!");
                        }
                        newPosition = Position;
                    }
                    else
                    {
                        if (IsPlayer() && newPosition != Position)
                        {
                            WorldController.Queue.SendMessage("You manage to power through!");
                        }
                    }
                }
                else if (crushed)
                {
                    if (IsPlayer() && newPosition != Position)
                    {
                        WorldController.Queue.SendMessage("You're too overencumbered to move!");
                    }
                    newPosition = Position;
                }
                else if (stunned)
                {
                    // 25% to move normally, 25% to stand still, 50% to wander
                    int stunRoll = Dice.Roll("1d20");
                    if (stunRoll <= 5)
                    {
                        if (IsPlayer())
                        {
                            WorldController.Queue.SendMessage("You stop to regain your balance...");
                        }
                        newPosition = Position;
                    }
                    else if (stunRoll <= 15)
                    {
                        var availableTiles = adjacentTiles.Values.Where(t => t.IsWalkable(IsPlayer())).ToList();
                        if (availableTiles.Count > 0)
                        {
                            var destinationTile = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(availableTiles);
                            newPosition = destinationTile.Position;
                        }
                        else
                        {
                            newPosition = Position;
                        }
                        if (IsPlayer())
                        {
                            WorldController.Queue.SendMessage("You stagger...");
                        }
                        else
                        {
                            WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} staggers...");
                        }
                    }
                }
                else if (confused)
                {
                    if (IsPlayer())
                    {
                        int confusionTarget = 20;
                        if(PerkLevel("strongMind") > 0)
                        {
                            confusionTarget -= (PerkLevel("strongMind") + 1) * 2;
                        }

                        if (Dice.Roll("1d20") <= confusionTarget)
                        {
                            WorldController.Queue.SendMessage("You wander...");

                            var availableTiles = adjacentTiles.Values.Where(t => t.IsWalkable(IsPlayer())).ToList();
                            if (availableTiles.Count > 0)
                            {
                                var destinationTile = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(availableTiles);
                                newPosition = destinationTile.Position;
                            }
                            else
                            {
                                newPosition = Position;
                            }
                        }
                    }
                }
            }

            if ((Dice.Roll("1d20") <= 2 && HasTrait("erratic")) || (Dice.Roll("1d20") <= 6 && !IsPlayer() && HasCondition("Blind")))
            {
                // Wander
                var availableTiles = adjacentTiles.Values.Where(t => t.IsWalkable(IsPlayer())).ToList();
                if (availableTiles.Count > 0)
                {
                    var destinationTile = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(availableTiles);
                    newPosition = destinationTile.Position;
                }
                else
                {
                    newPosition = Position;
                }
            }

            var moveDirection = newPosition - Position;

            // Check new position is valid
            var tile = Map!.GetTile(newPosition);
            if (tile == null)
            {
                if (Map.Outside)
                {
                    // Leave map
                    WorldController.GoOutside();
                    return true;
                }
                else
                {
                    return false;
                }
            }

            if (Position == newPosition)
            {
                // Wait in place
                canMove = false;

                if (IsPlayer())
                {
                    // Check for enemies
                    var objects = VisibleObjects();
                    foreach (var entity in objects.Where(o => o.GameObjectType() == typeof(Entity)))
                    {
                        var seen = true;

                        if (entity.HasTrait("stealthy") && !Utils.IsWithinDistance(entity.Position, Position, 2.5f))
                            seen = false;
                        if (entity.HasTrait("friendly"))
                            seen = false;

                        if (seen)
                        {
                            // Saw an enemy
                            ((Player)this).Alerted = true;
                        }
                    }
                }
            }
            else
            {
                var occupant = tile.Occupant();
                if (!tile.IsWalkable(IsPlayer()) && !HasTrait("phasing") && occupant == null)
                {
                    // Non-entity collision
                    if (IsPlayer())
                    {
                        // Check for a plot event
                        var touchEvent = WorldController.GetTouchEvent(newPosition);

                        if (touchEvent != null)
                        {
                            var questItem = Inventory.FirstOrDefault(i => i.Name == touchEvent.ItemName);
                            if (questItem != null)
                            {
                                Inventory.Remove(questItem);
                                WorldController.Root!.ShowMessage("EVENT", touchEvent.SuccessText);
                                WorldController.Root.DoShowMessage = false;
                                WorldController.CompleteEvent(touchEvent);
                                tile.Type = TerrainType.Floor;
                                tile.Walkable = true;
                                tile.Appearance = new ColoredGlyph(Color.Gold, Color.Black, '.');
                                Map.SetTile(tile);

                                if (WorldController.PearlQuestComplete())
                                {
                                    // Open the gate to Acarcinea
                                    var positions = Map.GetVisibilityView().Positions();
                                    foreach (var pos in positions)
                                    {
                                        var gateTile = Map.GetTile(pos, true);
                                        if (gateTile != null && gateTile.Type == TerrainType.Gate)
                                        {
                                            gateTile.Type = TerrainType.Floor;
                                            gateTile.Walkable = true;
                                            gateTile.Transparent = true;
                                            gateTile.Appearance = new ColoredGlyph(Color.Teal, Color.Black, '.');
                                            Map.SetTile(gateTile);
                                        }
                                    }
                                    WorldController.Queue.SendMessage("You hear the sound of grinding stone.");
                                    WorldController.UnlockAchievement("enterAcarcinea");
                                }
                            }
                        }
                        else
                        {
                            if (WorldController.CurrentMap!.Traits.Contains("overworld"))
                            {
                                WorldController.Queue.SendMessage("Better to stay on the roads.");
                            }
                            else if (tile != null && tile.Type == TerrainType.Empty)
                            {
                                if (Map!.ID == "acarcinea10" && WorldController.Depth >= 3)
                                {
                                    WorldController.Root!.ShowMessage("YOU STAND ON THE PRECIPICE", new List<string>() { "Do you want to jump into the abyss?" }, MessageWindowInputType.YesNo, "abyss");
                                }
                                else
                                {
                                    WorldController.Queue.SendMessage("That would be a very bad idea.");
                                }
                            }
                            else if (tile != null && tile.Type == TerrainType.Coral)
                            {
                                WorldController.Queue.SendMessage("Bonk! You run into the coral.");
                            }
                            else if (tile != null && tile.Type == TerrainType.Pedestal)
                            {
                                WorldController.Queue.SendMessage("There's a place to put a pearl in this pedestal.");
                            }
                            else if (tile != null && tile.Type == TerrainType.Gate)
                            {
                                WorldController.Queue.SendMessage("The gate refuses to budge.");
                            }
                            else
                            {
                                WorldController.Queue.SendMessage("Bonk! You run straight into the wall.");
                            }
                        }
                    }
                    canMove = false;
                }
                else
                {
                    var door = tile.Door();
                    // Check if blocking objects are there
                    if (occupant != null)
                    {
                        if (IsPlayer() && !ignoreMinor) ((Player)this).Alerted = true;
                        if (occupant.IsPlayer()) ((Player)occupant).Alerted = true;
                        canMove = Touch(occupant!);
                    }
                    else if (door != null)
                    {
                        if (IsPlayer() && !ignoreMinor) ((Player)this).Alerted = true;
                        canMove = Touch(door);
                    }
                }
            }

            Point oldPosition = Position;

            if (canMove)
            {
                if (brinePit)
                {
                    if (Dice.Roll("1d20") + Adjust("strength") > 15)
                    {
                        if (IsPlayer())
                        {
                            WorldController.Queue.SendMessage("You climb out of the pit.");
                        }
                        Conditions.RemoveWhere(c => c.Name == "Brine Pit");
                    }
                    else
                    {
                        if (IsPlayer())
                        {
                            WorldController.Queue.SendMessage("You're trapped in the brine pit! The salt drains water from your body!");
                        }
                        newPosition = Position;
                        tile = Map.GetTile(Position);
                        var damage = GetAttr("maxHealth") * 0.08f * GetEffectiveness(DamageType.Salt);
                        if (WorldController.Depth >= 4) damage *= 1.33f;
                        TakeDamage(GetAttr("maxHealth") * 0.08f, DamageType.Salt, null, "drowned in brine");
                    }
                }
                else if (ensnared)
                {
                    if (Dice.Roll("1d20") + Adjust("strength") > 15)
                    {
                        if (IsPlayer())
                        {
                            WorldController.Queue.SendMessage("You break free of the net!");
                        }
                        Conditions.RemoveWhere(c => c.Name == "Ensnared");
                    }
                    else
                    {
                        if (IsPlayer())
                        {
                            WorldController.Queue.SendMessage("You struggle to escape!");
                        }
                        newPosition = Position;
                        tile = Map.GetTile(Position);
                    }
                }
                else if (Hooked != null)
                {
                    if (Hooked.IsDead() || Utils.GetStepDistance(Position, Hooked.Position) > 3)
                    {
                        Hooked = null;
                    }
                    else
                    {
                        if (Dice.Roll("1d20") + PhysicalSave() >= 15 + Hooked.Adjust("strength"))
                        {
                            // Break free
                            if (IsPlayer())
                                WorldController.Queue.SendMessage($"You break free of {Hooked.GetName(NameStyle.The)}'s grip!");

                            var hookConditions = Conditions.Where(c => c.Name == "hook");
                            foreach (var condition in hookConditions)
                            {
                                Conditions.Remove(condition);
                            }
                            Hooked = null;
                        }
                        else
                        {
                            if (grabbed)
                            {
                                WorldController.Queue.SendMessage($"You can't break free!");
                                newPosition = Position;
                                tile = Map.GetTile(Position);
                            }
                        }
                    }
                }

                if (tile!.Type == TerrainType.StairsUp)
                {
                    if (IsPlayer())
                    {
                        var stairs = tile.Staircase;
                        if (stairs != null && !string.IsNullOrEmpty(stairs.Description))
                        {
                            WorldController.Queue.SendMessage(stairs.Description);
                        }
                        else
                        {
                            WorldController.Queue.SendMessage("Stairs leading upwards are here.");
                        }
                        ((Player)this).Alerted = true;
                    }
                }
                else if (tile.Type == TerrainType.StairsDown)
                {
                    if (IsPlayer())
                    {
                        var stairs = tile.Staircase;
                        if (stairs != null && !string.IsNullOrEmpty(stairs.Description))
                        {
                            WorldController.Queue.SendMessage(stairs.Description);
                        }
                        else
                        {
                            WorldController.Queue.SendMessage("Stairs leading downwards are here.");
                        }
                        ((Player)this).Alerted = true;
                    }
                }
                else if (tile!.Type == TerrainType.Kelp)
                {
                    if (IsPlayer())
                    {
                        WorldController.Queue.SendMessage("You push through the kelp.");
                        if (!ignoreMinor) ((Player)this).Alerted = true;
                    }
                }
                else if (tile!.Type == TerrainType.Seaweed)
                {
                    if (IsPlayer())
                    {
                        WorldController.Queue.SendMessage("You push through the seaweed.");
                        if (!ignoreMinor) ((Player)this).Alerted = true;
                    }
                }
                else if (tile!.Type == TerrainType.PortalDown || tile.Type == TerrainType.PortalUp)
                {
                    if (IsPlayer())
                    {
                        WorldController.Queue.SendMessage("Some kind of strange gateway is here.");
                        ((Player)this).Alerted = true;
                    }
                }
                else if (tile!.Vent() != null)
                {
                    if (IsPlayer())
                    {
                        WorldController.Queue.SendMessage("You pass over a thermal vent.");
                        if (!ignoreMinor) ((Player)this).Alerted = true;
                    }
                }

                int oldPlayerPressure = WorldController.Player.GetPressure();

                if (!HasTrait("immobile") && !conditions.Any(c => c.Name == "Immobilized"))
                {
                    Position = newPosition;
                    tile = Map.GetTile(Position);
                }

                int newPlayerPressure = WorldController.Player.GetPressure();

                if (newPlayerPressure > oldPlayerPressure)
                {
                    if (newPlayerPressure > GetPressureResistance())
                    {
                        WorldController.Queue.SendMessage("{{orange}}The water pressure suddenly increases!{{end}}");
                    }
                    else
                    {
                        WorldController.Queue.SendMessage("The water pressure increases.");
                    }
                }
                else if (oldPlayerPressure > newPlayerPressure)
                {
                    WorldController.Queue.SendMessage("The water pressure returns to normal.");
                }

                if (IsPlayer())
                {
                    var player = (Player)this;

                    // Update seen terrain
                    FOV!.Calculate(Position, ((Player)this).DimLightRadius());
                    foreach (var pos in FOV.BooleanResultView.Positions().Where(p => FOV.BooleanResultView[p.X, p.Y]))
                    {
                        var seenTile = Map!.GetTile(pos);
                        if (seenTile != null)
                        {
                            Map.MemorizeTile(pos);
                            var occupant = seenTile.Occupant();
                            if (occupant != null && !occupant.IsPlayer() && !occupant.HasTrait("friendly") && CanSee(occupant))
                            {
                                // Saw an enemy
                                player.Alerted = true;
                            }
                        }
                    }

                    foreach (var item in tile!.Items())
                    {
                        // Pick up gold and thrown spears
                        if (item.Name == "gold")
                        {
                            Gold += item.Quantity;
                            WorldController.Queue.SendMessage($"You found {item.Quantity} gold.");
                            if (!ignoreMinor) player.Alerted = true;
                            Map!.RemoveMapObject(item);
                            if(Gold >= 5000)
                            {
                                WorldController.UnlockAchievement("getGold");
                            }
                        }
                        else if (item.Thrown)
                        {
                            int quantity = item.Quantity;
                            for (int i = 0; i < quantity; i++)
                            {
                                var slot = "quiver1";
                                if (player.Equipment.ContainsKey(slot)) slot = "quiver2";
                                if (player.Equipment.ContainsKey(slot)) slot = "quiver3";
                                if (player.Equipment.ContainsKey(slot) && HasTrait("bigQuiver")) slot = "quiver4";
                                if (player.Equipment.ContainsKey(slot)) break;
                                item.Quantity--;

                                var retrievedSpear = item.Copy();
                                retrievedSpear.Quantity = 1;
                                player.Equipment[slot] = retrievedSpear;
                                WorldController.Queue.SendMessage($"You add the {retrievedSpear.ShortName()} to your quiver.");
                                if (!ignoreMinor) player.Alerted = true;

                                int tactical = PerkLevel("tactical");
                                if (tactical > 0)
                                {
                                    AddCondition("Focus", Color.White, 10, true, tactical);
                                }
                            }

                            if (item.Quantity <= 0)
                                Map!.RemoveMapObject(item);
                        }
                    }

                    if (tile.Trap() != null && oldPosition != Position)
                    {
                        // Stepped on a trap!
                        tile.Trap()!.Activate(this);
                        player.Alerted = true;
                    }

                    bool lunge = HasTrait("lunge");
                    if(PerkLevel("spearExpert") > 1 &&
                        player.GetWeaponType() == SubType.Spear)
                    {
                        lunge = true;
                    }
                    if (lunge)
                    {
                        var nextTile = Map.GetTile(newPosition + moveDirection);
                        if (nextTile != null)
                        {
                            var occupant = nextTile.Occupant();
                            if (occupant != null)
                            {
                                if (IsHostile(occupant))
                                {
                                    // Lunge attack
                                    Attack(occupant);
                                }
                            }
                        }
                    }

                    // Refresh tile - we may have changed the item stack
                    tile = Map!.GetTile(newPosition);

                    // Describe seen items
                    if (tile != null)
                    {
                        if (tile.Items().Count == 1)
                        {
                            var item = tile.Items().First();
                            string isAre = item.Quantity == 1 ? "is" : "are";
                            WorldController.Queue.SendMessage($"{Utils.Capitalize(item.DetailedName(NameStyle.A, false, NameDetail.Normal, true))} {isAre} lying here.");
                            player.Alerted = true;
                        }
                        else if (tile.Items().Count > 1)
                        {
                            WorldController.Queue.SendMessage($"Several items are lying here.");
                            ((Player)this).Alerted = true;
                        }
                    }

                    // End Stand Ground
                    if (conditions.Any(c => c.Name.Equals("Stand Ground")))
                    {
                        Conditions.RemoveWhere(c => c.Name == "Stand Ground");
                        WorldController.Queue.SendMessage("You stop standing your ground.");
                        SetAttr("standGroundKills", 0);
                    }

                    // Check for a plot event
                    var touchEvent = WorldController.GetTouchEvent(newPosition);

                    if (touchEvent != null)
                    {
                        if (touchEvent.ID == "emperor2")
                        {
                            WorldController.UnlockAchievement("normalEnding");

                            if (GetAttr("visitedSideDungeons") == 0)
                            {
                                WorldController.UnlockAchievement("beeline");
                            }
                            if (GetAttr("visitedTowns") == 0)
                            {
                                WorldController.UnlockAchievement("ironman");
                            }
                            if (GetAttr("usedAbility") == 0)
                            {
                                WorldController.UnlockAchievement("bruteForce");
                            }

                            WorldController.Root!.ShowBigMessage("EVENT", touchEvent.SuccessText);
                            WorldController.Root.DoShowMessage = false;
                            WorldController.CompleteEvent(touchEvent);
                            ((Player)this).ScoreTracker.EndingState = EndingState.Normal;
                        }
                    }
                }
                else
                {
                    if (HasTrait("scavenger"))
                    {
                        Item? food = tile!.Items().FirstOrDefault(i => i.Type == ItemType.Food);
                        if (food != null)
                        {
                            if (food.Quantity > 1)
                            {
                                food.Quantity--;
                            }
                            else
                            {
                                Map.RemoveMapObject(food);
                            }
                            WorldController.Player.ReceiveMessage(newPosition, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} eats {food.ShortName(NameStyle.The)}.");
                            State = EntityState.Idle;
                            Patience = Dice.Roll("3d10");
                        }
                    }
                    if (HasTrait("greedy"))
                    {
                        Item? treasure = tile!.Items().FirstOrDefault(i => i.Type == ItemType.Gold);
                        if (treasure != null)
                        {
                            PickUpItem(false, treasure, true);
                            State = EntityState.Idle;
                            Patience = Dice.Roll("3d10");
                        }
                    }
                    if (HasTrait("predator"))
                    {
                        var food = tile!.Items().FirstOrDefault(i => i.Type == ItemType.Food && Diet.Contains(i.MonsterFamily ?? string.Empty));
                        if (food != null)
                        {
                            if (food.Quantity > 1)
                            {
                                food.Quantity--;
                            }
                            else
                            {
                                Map.RemoveMapObject(food);
                            }
                            WorldController.Player.ReceiveMessage(newPosition, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} eats {food.ShortName(NameStyle.The)}.");
                            State = EntityState.Idle;
                            Patience = Dice.Roll("3d10");
                        }
                    }
                }

                if (Hooked != null)
                {
                    if (hooked)
                    {
                        // Hooked monster follows
                        WorldController.Queue.SendMessage($"You drag {Hooked.GetName(NameStyle.The)} with you!");
                        Hooked.Position = oldTile!.Position;
                    }
                }

                NextWork = MoveWork(oldTile!.Position, tile!.Position);
                if (IsPlayer() && oldTile.Substance == Substance.Slime && oldTile.SubstanceAmount > 0.5f)
                {
                    WorldController.Queue.SendMessage("The slime slows you down!");
                }
            }

            return canMove;
        }

        public virtual float GetHealthRegen()
        {
            float level = GetAttr("level");
            float vitality = GetAttr("vitality");

            float regen = (0.4f + 0.1f * vitality) * (level + 5) / 100;

            if (HasTrait("regeneration"))
            {
                regen += Math.Min(GetAttr("maxHealth") * 0.05f, 2);
            }

            return regen * HP_REGEN_RATE;
        }

        public virtual float GetEnergyRegen()
        {
            // Non-player entities don't use Energy
            return 0;
        }

        public bool IsHostile(Entity entity)
        {
            var innocent = entity.HasTrait("passive") || entity.HasTrait("friendly");
            if (entity.Target == this && (entity.State == EntityState.Hunt || entity.State == EntityState.Flee))
                innocent = false;

            return !innocent;
        }

        public void PassTime(int turns)
        {
            var healthRegen = GetHealthRegen();
            RecoverHealth(healthRegen * turns);
        }

        public virtual void PassTurn(float work)
        {
            if (IsDead()) return;

            var player = IsPlayer() ? (Player)this : null;

            var conditions = new List<Condition>(Conditions);

            if (work == 0) return;

            RestTime++;
            LastWork = work;

            if (player != null)
            {
                var traits = player.GetTraits();
                var pearl = player.GetEquipment("pearl");
                if (pearl != null && pearl.Activated && pearl.GetMaxMana() > 0)
                {
                    pearl.Mana -= LIGHT_RATE;
                    if (pearl.Mana <= 0)
                    {
                        pearl.Mana = 0;
                        WorldController.Queue.SendMessage("{{orange}}Your lightpearl crumbles.{{end}}");
                        player.Equipment.Remove("pearl");
                        Appearance.Background = Color.Black;
                        player.Alerted = true;
                    }
                    if (pearl.Mana <= 251 && pearl.Mana > 250)
                    {
                        WorldController.Queue.SendMessage("{{orange}}Your pearl flickers unsteadily.{{end}}");
                        Appearance.Background = Color.Black;
                        player.Alerted = true;
                    }
                }

                float satiationLoss = HUNGER_RATE;
                bool ghostCheck = HasTrait("haunted");
                bool plagueCheck = HasTrait("plague");
                bool fortuneCheck = HasTrait("lucky");
                bool hatefulCheck = HasTrait("hateful");

                float oldSatiation = GetAttr("satiation");

                if (player.Rune != null)
                {
                    if (player.Rune.Name == "Ascetic")
                    {
                        satiationLoss *= 0.75f;
                    }
                    else if (player.Rune.Name == "Metabolic")
                    {
                        satiationLoss *= 1.25f;
                    }
                }

                if (WorldController.CurrentMap!.Traits.Contains("overworld"))
                {
                    satiationLoss *= 20;
                }

                if (traits.Contains("lowHunger"))
                {
                    satiationLoss *= 0.8f - AffixRank("lowHunger") * 0.05f;
                }

                if (traits.Contains("hunger"))
                {
                    satiationLoss *= 1.1f + AffixRank("hunger") * 0.1f;
                }

                if (GameConfig.GetConfig("assistHunger") == "Enabled" && GetAttr("satiation") < 1500)
                {
                    satiationLoss *= 0.2f;
                }

                if(WorldController.Depth == 0)
                    satiationLoss *= 0.75f;

                SetAttr("satiation", Math.Max(0, GetAttr("satiation") - satiationLoss));

                if (GetAttr("satiation") <= 250 && oldSatiation > 250)
                {
                    WorldController.Queue.SendMessage("{{orange}}You are really hungry!{{end}}");
                    player.Alerted = true;
                }
                else if (GetAttr("satiation") <= 500 && oldSatiation > 500)
                {
                    WorldController.Queue.SendMessage("You are hungry.");
                    player.Alerted = true;
                }
                if (GetAttr("satiation") <= 0)
                {
                    // Starve to death
                    WorldController.Queue.SendMessage("{{orange}}You are starving!{{end}}");
                    TakeDamage(GetAttr("maxHealth") * 0.03f, DamageType.True, null, "starved to death");
                    player.Alerted = true;
                }

                // Trap checks
                var traps = Map!.GetTraps()
                    .Where(t => !t.HintGiven && !t.IsVisible && Utils.IsWithinDistance(Position, t.Position, 5))
                    .Where(t => CanSee(t.Position));
                foreach (var trap in traps)
                {
                    if (Dice.Roll("1d300") == Adjust("perception"))
                    {
                        WorldController.Queue.SendMessage("You sense a trap somewhere nearby...");
                        trap.HintGiven = true;
                        player.Alerted = true;
                    }
                }

                if (ghostCheck && !WorldController.CurrentMap!.Traits.Contains("overworld"))
                {
                    if (Dice.Roll("1d150") == 1)
                    {
                        // Summon a ghost
                        var availableTiles = WorldController.CurrentMap!.GetAdjacentTiles(Position).Values.Where(t => t.IsEmpty()).ToList();
                        if (availableTiles.Any())
                        {
                            var spawnTile = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(availableTiles);
                            var ghost = WorldController.CurrentMap!.SummonMonsterByFamily(spawnTile.Position, "ghost");
                            if (ghost != null)
                            {
                                // Give the player a chance to react
                                ghost.Work += 1000;
                                ghost.SetAttr("level", ghost.GetAttr("level") + AffixRank("haunted"));
                                ghost.SetAttr("health", ghost.GetMaxHealth());
                                WorldController.Queue.SendMessage($"{{{{orange}}}}{Utils.Capitalize(ghost.GetName(NameStyle.A))} appears to haunt you!{{{{end}}}}");
                            }
                        }
                    }
                }

                if (hatefulCheck && !WorldController.CurrentMap!.Traits.Contains("overworld"))
                {
                    if (Dice.Roll("1d30") == 1)
                    {
                        // Enrage an enemy
                        var availableEnemies = WorldController.CurrentMap!.GetEntities()
                            .Where(e => e != this && CanSee(e)).ToList();
                        if (availableEnemies.Any())
                        {
                            var enemy = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(availableEnemies);
                            if (enemy != null)
                            {
                                Map.QueuePulseEffect(enemy.Position, 1.5f, Color.Red);
                                enemy.AddCondition("hate", Color.White, 10, true, AffixRank("hateful"));
                                WorldController.Queue.SendMessage($"{{{{orange}}}}{Utils.Capitalize(enemy.GetName(NameStyle.The))} is infused with hatred!{{{{end}}}}");
                            }
                        }
                    }
                }

                if (plagueCheck && !WorldController.CurrentMap!.Traits.Contains("overworld") && !HasCondition("Poisoned") && Dice.Roll("1d200") == 1)
                {
                    WorldController.Queue.SendMessage("{{orange}}You are poisoned!{{end}}");
                    int duration = 12 + AffixRank("plague") * 8;
                    AddCondition("Poisoned", Color.White, duration);
                    player.Alerted = true;
                }

                if (fortuneCheck && !WorldController.CurrentMap!.Traits.Contains("overworld") && Dice.Roll("1d1000") == AffixRank("lucky") * 5 + 5)
                {
                    switch(Dice.Roll("1d6"))
                    {
                        case 1:
                            AddCondition("Might", Color.White, 10);
                            break;
                        case 2:
                            AddCondition("Metal", Color.White, 10);
                            break;
                        case 3:
                            AddCondition("Focus", Color.White, 10);
                            break;
                        case 4:
                            AddCondition("Blur", Color.White, 10);
                            break;
                        case 5:
                            AddCondition("Knit", Color.White, 10);
                            break;
                        case 6:
                            AddCondition("Surge", Color.White, 10);
                            break;
                    }
                    WorldController.Queue.SendMessage("You feel lucky.");
                }

                int pressure = player.GetPressure();
                if (pressure > 0 && GameConfig.GetConfig("assistPressure") == "Disabled")
                {
                    var pressureResist = player.GetPressureResistance();
                    var differential = pressure - pressureResist;
                    var pressurePerk = PerkLevel("sturdyShell");
                    var pressureChance = 20 - pressurePerk * 4;
                    if (WorldController.Depth == 0) pressureChance /= 2;

                    var pressureCheck = Dice.Roll("1d100") <= pressureChance;
                    if (pressureCheck)
                    {
                        if (differential >= 3)
                        {
                            // Destroyed instantly
                            WorldController.Queue.SendMessage("The pressure crushes your body instantly!");
                            player.Die("was crushed by water pressure");
                        }
                        else if (differential == 2)
                        {
                            WorldController.Queue.SendMessage("The pressure is overwhelming!");
                            TakeDamage(GetAttr("maxHealth") * 0.1f, DamageType.True, null, "was crushed by water pressure");
                        }
                        else if (differential == 1)
                        {
                            WorldController.Queue.SendMessage("Your shell creaks.");
                            TakeDamage(GetAttr("maxHealth") * 0.02f, DamageType.True, null, "was crushed by water pressure");
                        }
                    }
                }

                if (WorldController.CurrentMap.Traits.Contains("salty"))
                {
                    int salineChance = 5;
                    if (WorldController.Depth == 0) salineChance -= 3;

                    var salineCheck = Dice.Roll("1d20") < salineChance;
                    if (salineCheck)
                    {
                        if (!player.HasTrait("resistSalt") && player.AffixRank("elementalResist", "salt") == 0)
                        {
                            WorldController.Queue.SendMessage("Your gills burn.");
                            TakeDamage(GetAttr("maxHealth") * 0.03f, DamageType.True, null, "withered");
                        }
                    }
                }

                if (WorldController.CurrentMap.Traits.Contains("hot"))
                {
                    int heatChance = 5;
                    if (WorldController.Depth == 0) heatChance -= 3;

                    var heatCheck = Dice.Roll("1d20") < heatChance;
                    if (heatCheck)
                    {
                        if (!player.HasTrait("resistHeat") && player.AffixRank("elementalResist", "heat") == 0 && !player.HasCondition("Resist Elements"))
                        {
                            WorldController.Queue.SendMessage("The heat is unbearable!");
                            TakeDamage(GetAttr("maxHealth") * 0.03f, DamageType.True, null, "was cooked");
                        }
                    }
                }

                if (WorldController.CurrentMap.Traits.Contains("cold"))
                {
                    int coldChance = 5;
                    if (WorldController.Depth == 0) coldChance -= 3;

                    var coldCheck = Dice.Roll("1d20") < coldChance;
                    if (coldCheck)
                    {
                        if (!player.HasTrait("resistCold") && player.AffixRank("elementalResist", "cold") == 0 && !player.HasCondition("Resist Elements"))
                        {
                            WorldController.Queue.SendMessage("The cold seeps into you!");
                            TakeDamage(GetAttr("maxHealth") * 0.03f, DamageType.True, null, "froze");
                        }
                    }
                }

                if (WorldController.CurrentMap.Traits.Contains("currents"))
                {
                    int currentChance = 3;
                    if (WorldController.Depth == 0) currentChance -= 2;

                    var currentCheck = Dice.Roll("1d20") < currentChance;
                    if (currentCheck)
                    {
                        var pos = Position;
                        Map.ApplyCurrents();
                        if(pos != Position)
                        {
                            WorldController.Queue.SendMessage("You are buffeted by the currents!");
                            player!.Alerted = true;
                        }
                    }
                }

                if(HasCondition("Fury"))
                {
                    SetAttr("furyTurns", GetAttr("furyTurns") + 1);
                    if (GetAttr("furyTurns") == 25)
                        WorldController.UnlockAchievement("masterFury");
                }

                player.PeaceTimer += (int)work;
            }

            RecoverHealth(GetHealthRegen());
            RecoverEnergy(GetEnergyRegen());

            bool doctor = PerkLevel("doctor") > 0;
            int knit = ConditionStacks("Knit");
            foreach (var condition in conditions)
            {
                if (condition.Name == "Poisoned")
                {
                    // Chance to take damage each turn
                    int poisonRoll = Dice.Roll("1d20");
                    if (poisonRoll < 5)
                    {
                        if (IsPlayer())
                        {
                            WorldController.Queue.SendMessage("Poison courses through your body!");
                            player!.Alerted = true;
                        }
                        else
                        {
                            WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} is weakened by poison!");
                        }
                        var damage = GetAttr("maxHealth") * 0.05f;
                        if(IsPlayer())
                        {
                            int strongConstitution = PerkLevel("strongConstitution");
                            if(strongConstitution > 0)
                            {
                                damage *= 1 - (strongConstitution + 1) * 0.1f;
                            }
                        }
                        TakeDamage(damage, DamageType.True, Touched ? WorldController.Player : null, "died of poison");
                        if (IsDead() && !IsPlayer())
                        {
                            WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} collapses!");
                            WorldController.Player.OnKill(this, (int)damage, DamageType.True);
                        }
                    }
                }
                else if (condition.Name == "Bleeding")
                {
                    if (IsPlayer())
                    {
                        WorldController.Queue.SendMessage("You lose blood!");
                    }
                    else
                    {
                        WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} loses blood!");
                    }
                    var damage = GetAttr("maxHealth") * 0.05f;
                    TakeDamage(damage, DamageType.True, Touched ? WorldController.Player : null, "bled to death");
                    if (IsDead() && !IsPlayer())
                    {
                        WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} collapses!");
                        WorldController.Player.OnKill(this, (int)damage, DamageType.True);
                    }
                    else
                    {
                        if (Dice.Roll("1d20") + PhysicalSave() > 15)
                        {
                            // Stop bleeding
                            condition.Duration = 0;
                        }
                    }
                }
                else if (condition.Name == "Energy Surge")
                {
                    SetAttr("energy", Math.Min(GetAttr("energy") + 0.75f, GetAttr("maxEnergy")));
                }

                int decay = 1;
                if(doctor && knit > 0)
                {
                    if (BadConditions.Contains(condition.Name))
                    {
                        decay += knit;
                    }
                }
                if (condition.Stacks > 5) decay += 2;
                condition.Duration -= decay;

                if (condition.Name == "Stunned" && HasTrait("boss"))
                {
                    condition.Duration = 0;
                }

                if (condition.Duration <= 0)
                {
                    if (player != null)
                    {
                        bool remove = true;
                        if (StackableConditions.Contains(condition.Name))
                        {
                            if(condition.Stacks > 1)
                            {
                                remove = false;
                                condition.Stacks--;
                                condition.Duration = 5;
                            }
                        }
                        if(remove) { 
                            Conditions.Remove(condition);
                            switch (condition.Name)
                            {
                                case "Poisoned":
                                    WorldController.Queue.SendMessage("You no longer feel poisoned.");
                                    player.Alerted = true;
                                    break;
                                case "Paralyzed":
                                    WorldController.Queue.SendMessage("You can move again.");
                                    player.Alerted = true;
                                    break;
                                case "Stunned":
                                case "Confused":
                                    WorldController.Queue.SendMessage("You can think clearly again.");
                                    player.Alerted = true;
                                    break;
                                case "Bleeding":
                                    WorldController.Queue.SendMessage("The bleeding stops.");
                                    player.Alerted = true;
                                    break;
                                case "Blind":
                                    WorldController.Queue.SendMessage("You can see again.");
                                    player.Alerted = true;
                                    break;
                                case "Strength Drain":
                                    WorldController.Queue.SendMessage("Your strength returns.");
                                    player.Alerted = true;
                                    break;
                                case "Willpower Drain":
                                    WorldController.Queue.SendMessage("Your willpower returns.");
                                    player.Alerted = true;
                                    break;
                                case "Vitality Drain":
                                    WorldController.Queue.SendMessage("Your vitality returns.");
                                    player.Alerted = true;
                                    break;
                                case "Fury":
                                    WorldController.Queue.SendMessage("You calm down.");
                                    if (!HasTrait("fastFury"))
                                    {
                                        WorldController.Queue.SendMessage("You feel sluggish.");
                                        AddCondition("Slowed", Color.White, 5);
                                    }
                                    SetAttr("furyTurns", 0);
                                    player.Alerted = true;
                                    break;
                                case "Hidden":
                                    WorldController.Queue.SendMessage("You are no longer hidden.");
                                    player.Alerted = true;
                                    break;
                                case "Slowed":
                                    WorldController.Queue.SendMessage("You speed up.");
                                    player.Alerted = true;
                                    break;
                                case "Haste":
                                    WorldController.Queue.SendMessage("You slow down.");
                                    player.Alerted = true;
                                    break;
                                case "Float":
                                    WorldController.Queue.SendMessage("You fall back to the floor.");
                                    player.Alerted = true;
                                    break;
                            }
                        }
                    }
                    else
                    {
                        Conditions.Remove(condition);
                        switch (condition.Name)
                        {
                            case "Bleeding":
                                WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} stops bleeding.");
                                break;
                            case "Poisoned":
                                WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} is no longer poisoned.");
                                break;
                            case "Slowed":
                                WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} speeds up.");
                                break;
                        }
                    }
                }
            }

            // Process food degradation
            Inventory.RemoveWhere(i => i == null);
            foreach (var item in Inventory)
            {
                item.ProcessTime(10);
            }

            Work += work;
            if (Work > 0 && IsPlayer())
            {
                Map!.AdvanceClock();
            }

            if (HasTrait("reproduce"))
            {
                var population = Map!.GetPopulation();
                var reproduceChance = 50 - population;
                if (Dice.Roll("1d1000") < reproduceChance)
                {
                    // Spawn a copy
                    var spawn = Copy();
                    var availableTiles = Map!.GetAdjacentTiles(Position).Values.Where(t => t.IsEmpty()).ToList();
                    if (availableTiles.Count > 0)
                    {
                        var spawnTile = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(availableTiles.ToList());
                        spawn.Position = spawnTile.Position;
                        Map.AddObject(spawn);
                    }
                }
            }

            bool floating = HasCondition("Float");
            var tile = Map!.GetTile(Position, true);
            if (tile!.Substance == Substance.Steam && tile.SubstanceAmount > 0.7f && !floating)
            {
                if (IsPlayer())
                {
                    WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"You are scalded by the steam!");
                    if (HasTrait("adaptation") && ConditionStacks("Knit") == 0)
                    {
                        AddCondition("Knit", Color.White, 3);
                    }
                }
                else
                {
                    WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} is scalded by the steam!");
                }
                var damage = Math.Min(GetAttr("maxHealth") * 0.08f * GetEffectiveness(DamageType.Heat), 10);
                TakeDamage(damage, DamageType.Heat, Touched ? WorldController.Player : null, "was burned by steam");
            }
            else if (tile!.Substance == Substance.Chaos && tile.SubstanceAmount > 0.7f && !floating)
            {
                if (IsPlayer())
                {
                    WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"You feel your soul eroding!");
                    AddCondition("Chaos", Color.White, 3);
                    if(ConditionStacks("Chaos") >= 5)
                    {
                        ((Player)this).Die("was transformed into a Qthonian");
                    }
                }
            }
            if (IsPlayer() && tile.Substance != null && tile.SubstanceAmount > 0.5f && HasTrait("adaptation") && ConditionStacks("Knit") == 0)
            {
                AddCondition("Knit", Color.White, 3);
            }

            if (player != null)
            {
                // Check for new seen entities

                var oldSeenEntities = new HashSet<string>(player.SeenEntities);
                player.SeenEntities.Clear();
                var newSeenEntities = VisibleObjects()
                    .Where(o => o.GameObjectType() == typeof(Entity))
                    .Select(o => (Entity)o)
                    .Where(e => e.ID != ID && CanSee(e));

                foreach (var entity in newSeenEntities)
                {
                    if (!oldSeenEntities.Contains(entity.ID))
                    {
                        if (entity.HasTrait("stealthy"))
                        {
                            WorldController.Queue.SendMessage($"{Utils.Capitalize(entity.GetName(NameStyle.A))} suddenly emerges from hiding!");
                            player.Alerted = true;
                        }
                    }
                    player.SeenEntities.Add(entity.ID);
                }
            }
        }

        public virtual void PickUpItem(bool quiet = false, Item? targetItem = null, bool single = false, bool remote = false)
        {
            var tile = Map!.GetTile(Position);
            if (tile == null) return;
            var items = tile.Items();
            if (items.Count == 0 && !remote)
            {
                if (IsPlayer())
                {
                    // There's nothing to pick up
                    WorldController.Queue.SendMessage("There's nothing here to pick up.");
                }
            }
            else
            {
                var item = targetItem != null ? items.FirstOrDefault(i => i.Equals(targetItem)) : items[0];
                if (item == null && remote) item = targetItem;
                if (item != null)
                {
                    if (single)
                    {
                        if (!quiet)
                        {
                            // Message picking the item up
                            if (IsPlayer())
                            {
                                WorldController.Queue.SendMessage($"You pick up {item.ShortName(NameStyle.The, NameDetail.Normal, true, false, true)}.");
                            }
                            else
                            {
                                WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} picks up {item.ShortName(NameStyle.The, NameDetail.Normal, true, false, true)}.");

                            }
                        }

                        var newItem = item.Copy();
                        newItem.Quantity = 1;
                        AddItem(newItem);

                        item.Quantity--;
                        if (item.Quantity <= 0)
                        {
                            Map!.RemoveMapObject(item);
                        }
                    }
                    else
                    {
                        if (IsPlayer() && !quiet)
                        {
                            // Message picking the item up
                            WorldController.Queue.SendMessage($"You pick up {item.ShortName(NameStyle.The, NameDetail.Normal, false, false, true)}.");
                        }
                        AddItem(item);
                        Map!.RemoveMapObject(item);
                    }

                    PassTurn(1000);
                }
                else
                {
                    // Something weird happened
                    WorldController.Queue.SendMessage("You can't pick that up.");
                }
            }
        }

        public virtual void DropItem(Item item, Point point, int quantity = 1, bool quiet = false, bool instant = false)
        {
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

            if (foundItem)
            {
                Item droppedItem = item.Copy();
                droppedItem.Quantity = quantity;
                droppedItem.Position = point;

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

        public virtual bool ApplyItem(Item item)
        {
            // Only players can apply items
            return false;
        }

        public override bool Touch(GameObject touched)
        {
            if (touched == null) return false;

            if (touched.GameObjectType() == typeof(Entity))
            {
                var target = (Entity)touched;
                if (!IsPlayer())
                {
                    if (HasTrait("passive") && State != EntityState.Hunt)
                    {
                        // They're just vibing
                        return false;
                    }
                    if (!target.IsPlayer() && (!HasTrait("predator") || !Diet.Contains(target.Family)))
                    {
                        // Only attack prey animals
                        return false;
                    }
                }

                if (IsPlayer()) ((Player)this).Alerted = true;
                if (target.IsPlayer()) ((Player)target).Alerted = true;

                if (IsPlayer() && target.HasTrait("friendly") && target.State != EntityState.Hunt)
                {
                    // Get the NPC out of the way
                    var availableTiles = Map!.GetAdjacentTiles(target.Position)
                        .Select(a => a.Value)
                        .Where(t => t.IsWalkable(false) && (t.IsEmpty() || t.Occupant() != null && t.Occupant()!.IsPlayer()));
                    var swapTile = availableTiles.Any() ? GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(availableTiles.ToList()) : null;
                    var swapPosition = swapTile == null ? Position : swapTile.Position;
                    target.Position = swapPosition;
                    WorldController.Queue.SendMessage($"You move past {target.GetName(NameStyle.The)}.");
                    return true;
                }

                if (!target.IsDead())
                {
                    Ability? ability = null;
                    if (!HasTrait("noAttack"))
                    {
                        if (Dice.Roll("1d100") < AbilityRate)
                        {
                            var meleeAbilities = Abilities.Where(a => a.Type == AbilityType.Melee).ToList();
                            if (meleeAbilities.Count > 0)
                            {
                                ability = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(meleeAbilities);
                            }
                        }
                        Attack(target, ability);
                        if(ability == null && AffixRank("babel") > 0)
                        {
                            // Line attack
                            var direction = target.Position - Position;
                            var nextTile = Map!.GetTile(target.Position + direction, false, true);
                            if(nextTile != null)
                            {
                                var nextOccupant = nextTile.Occupant();
                                if(nextOccupant != null && IsHostile(nextOccupant))
                                {
                                    Attack(nextOccupant);
                                }
                            }
                        }
                    }
                }

                return false;
            }
            else if (touched.GameObjectType() == typeof(Door))
            {
                var door = (Door)touched;
                if (door == null) return true;

                if (door.IsClosed)
                {
                    // Door is closed - try to open it
                    door.Open(this);
                    var doorTile = Map!.GetTile(door.Position);
                    if (doorTile != null && doorTile.Door() != null)
                    {
                        doorTile!.Transparent = !door.IsClosed;
                        Map.SetTile(doorTile);
                    }

                    if(!IsPlayer())
                    {
                        // We opened the door, so look through it
                        var seenObjects = VisibleObjects();
                        var player = WorldController.Player;
                        
                        IGridView<bool> walkabilityView;
                        AStar astar;

                        // Search for player
                        if (seenObjects.Contains(player))
                        {
                            if (!HasTrait("patient") || !Utils.IsWithinDistance(Position, player.Position, 1.5f))
                            {
                                // Player seen!
                                var seen = true;

                                if (HasTrait("lightLover"))
                                {
                                    var pearl = player.GetEquipment("pearl");
                                    if (((pearl != null && pearl.Activated) || player.HasCondition("Radiant") || player.HasTrait("radiant")) && !Utils.IsWithinDistance(Position, player.Position, 1.5f))
                                    {
                                        player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} is drawn by the light!");
                                    }
                                    else
                                    {
                                        seen = false;
                                    }
                                }

                                if (HasTrait("ambush"))
                                {
                                    if (!Utils.IsWithinDistance(Position, player.Position, 3.5f))
                                        seen = false;
                                }

                                if (seen)
                                {
                                    Target = player;
                                    Destination = null;
                                    State = EntityState.Hunt;
                                    walkabilityView = Map!.GetWalkabilityView(HasTrait("phasing"), IsPlayer());
                                    astar = new AStar(walkabilityView, Distance.Chebyshev);
                                    Path = astar.ShortestPath(Position, Target.Position);
                                    PathStep = 0;
                                    Patience = HasTrait("lazy") ? 5 : Dice.Roll("10d10");
                                }
                            }
                        }
                        else if (HasTrait("predator"))
                        {
                            var preyEntities = seenObjects.Where(o => o.GameObjectType() == typeof(Entity)).Select(o => (Entity)o)
                                .Where(e => Diet.Contains(e.Family) && e.Name != Name && !e.HasTrait("inedible")).ToList();
                            if (preyEntities.Any())
                            {
                                // Prey sighted!
                                var prey = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(preyEntities);

                                Target = prey;
                                Destination = null;
                                State = EntityState.Hunt;
                                walkabilityView = Map!.GetWalkabilityView(HasTrait("phasing"), false);
                                astar = new AStar(walkabilityView, Distance.Chebyshev);
                                Path = astar.ShortestPath(Position, Target.Position);
                                PathStep = 0;
                                Patience = HasTrait("lazy") ? 5 : Dice.Roll("10d10");
                            }
                        }
                    }
                    return false;
                }
                else
                {
                    return true;
                }
            }

            return true;
        }

        public bool Attack(Entity target, Ability? ability = null, Item? weapon = null)
        {
            if (!IsPlayer())
            {
                // Never get bored when attacking
                Patience++;
            }

            bool hit = false;

            // Determine attack speed
            NextWork = AttackWork();

            Player? player = IsPlayer() ? (Player)this : null;

            var abilityName = ability?.Name;
            if (weapon == null && player != null)
            {
                weapon = abilityName == "playerBash" ? player.GetEquipment("leftClaw") : player.GetEquipment("rightClaw");
            }

            var attackBonus = GetAccuracy(ability, target);
            var targetRoll = (ability != null && ability.Type == AbilityType.Magic) ? target.MentalSave() + 5 : target.Deflect();

            if (HasTrait("undead") && target.AffixRank("deathwarden") > 0)
            {
                targetRoll += 5;
            }

            var attackRoll = Dice.Roll($"1d20");
            if (HasCondition("Hidden"))
            {
                // Ambush attack always hits
                attackRoll = 20;
            }

            if (attackRoll + attackBonus >= targetRoll || attackRoll >= 17)
            {
                hit = true;
                int damage = 0, baseDamage = 0, oldHealth = (int)target.GetAttr("health");
                DamageType damageType = GetDamageType(ability, weapon);
                string damageString = GetDamage(ability, target, false, weapon);

                bool criticalHit = false;
                if (string.IsNullOrEmpty(abilityName))
                {
                    criticalHit = Dice.Roll("1d100") <= CriticalChance();
                }
                if (HasCondition("Hidden"))
                {
                    // Ambush attack always crits
                    criticalHit = true;
                }

                string hitString = GetHitString(ability, damageType, target, criticalHit);

                if (criticalHit && weapon != null && weapon.HasAffix("lethal"))
                {
                    damageString = Utils.AddDice(damageString, 2);
                }

                if (criticalHit)
                {
                    SetAttr("chainCrits", GetAttr("chainCrits") + 1);
                    if (GetAttr("chainCrits") == 5)
                    {
                        WorldController.UnlockAchievement("masterLurk");
                    }
                }
                else
                {
                    SetAttr("chainCrits", 0);
                }

                    baseDamage = Dice.Roll(damageString);

                bool shellBreak = false;
                if (baseDamage > 0)
                {
                    // Check to break shell
                    if (target.HasTrait("hardShell") && damageType == DamageType.Physical)
                    {
                        var breakRoll = Dice.Roll("1d20");

                        if (HasTrait("breaker") && ability != null && ability.Type == AbilityType.Ranged)
                        {
                            breakRoll = 20;
                        }

                        if (criticalHit || breakRoll >= 17 || (ability != null && ability.Name == "playerBash"))
                        {
                            target.Traits.Remove("hardShell");
                            target.SaveFastTraits();
                            shellBreak = true;
                        }
                    }

                    damage = GetEffectiveDamage(baseDamage, damageType, target, criticalHit, ability, this);

                    if (target.GetAttr("health") <= damage)
                    {
                        // The target died
                        if (IsPlayer())
                        {
                            WorldController.Queue.SendMessage($"You {hitString} for {damage} damage, killing it.");
                        }
                        else if (target.IsPlayer())
                        {
                            WorldController.Queue.SendMessage($"{Utils.Capitalize(GetName(NameStyle.The))} {hitString} for {damage} damage.");
                        }
                        else
                        {
                            WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} {hitString} for {damage} damage, killing it.");
                        }
                        OnKill(target, damage, damageType, ability, weapon);
                    }
                    else
                    {
                        //The target survived
                        if (IsPlayer())
                        {
                            if (damage == 0)
                            {
                                WorldController.Queue.SendMessage($"You {hitString} but fail to harm it.");
                            }
                            else
                            {
                                var hpRate = (target.GetAttr("health") - damage) / target.GetAttr("maxHealth");
                                var woundString = Utils.GetWoundString(damage, hpRate);

                                WorldController.Queue.SendMessage($"You {hitString}{woundString}.");
                            }
                            if(shellBreak)
                            {
                                WorldController.Queue.SendMessage($"{Utils.Capitalize(target.GetName(NameStyle.The))}'s shell breaks!");
                            }
                        }
                        else if (target.IsPlayer())
                        {
                            //The player was attacked
                            if (damage == 0)
                            {
                                WorldController.Queue.SendMessage($"{Utils.Capitalize(GetName(NameStyle.The))} {hitString}, but fails to harm you.");
                            }
                            else
                            {
                                WorldController.Queue.SendMessage($"{Utils.Capitalize(GetName(NameStyle.The))} {hitString} for {damage} damage.");
                            }
                        }
                        else
                        {
                            if (damage == 0)
                            {
                                WorldController.Player.ReceiveMessage(target.Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} {hitString} but fails to harm it.");
                            }
                            else
                            {
                                WorldController.Player.ReceiveMessage(target.Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} {hitString} for {damage} damage.");
                            }
                        }

                        OnHurt(target, ability, damage, damageType, weapon, criticalHit);
                    }
                }
                else
                {
                    if (IsPlayer())
                    {
                        WorldController.Queue.SendMessage($"You {hitString}.");
                    }
                    else if (target.IsPlayer())
                    {
                        //The player was attacked
                        WorldController.Queue.SendMessage($"{Utils.Capitalize(GetName(NameStyle.The))} {hitString}.");
                    }
                    else
                    {
                        WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} {hitString}.");
                    }
                    OnHurt(target, ability, damage, damageType, weapon, criticalHit);
                }
                OnHit(target, ability, damage);
            }
            else
            {
                if (IsPlayer())
                {
                    bool teamDeflect = false;
                    if (target.HasTrait("teamwork") && attackRoll + attackBonus >= targetRoll - 4)
                    {
                        var adjacentTiles = Map!.GetAdjacentTiles(target.Position);
                        if (adjacentTiles.Values.Any(t => t.Occupant() != null && t.Occupant()!.Name == target.Name))
                        {
                            teamDeflect = true;
                        }
                    }
                    if (teamDeflect)
                    {
                        WorldController.Queue.SendMessage($"{Utils.Capitalize(target.GetName(NameStyle.The))} stops you from hitting its ally!");
                    }
                    else
                    {
                        WorldController.Queue.SendMessage($"You miss {target.GetName(NameStyle.The)}.");
                    }
                    if (weapon != null && weapon.HasAffix("fickle"))
                    {
                        // Punishment time!
                        int fickleDamage = Dice.Roll($"{weapon.AffixRank("fickle")}d4");
                        WorldController.Queue.SendMessage($"{{{{orange}}}}{Utils.Capitalize(weapon.ShortName(NameStyle.The, NameDetail.Normal, false, false, true))} turns against you for {fickleDamage} damage!{{{{end}}}}");
                        TakeDamage(fickleDamage, DamageType.True, this, "was killed by their own weapon");
                    }
                }
                else if (target.IsPlayer())
                {
                    var targetPlayer = (Player)target;

                    var offhand = targetPlayer.GetEquipment("leftClaw");
                    int offhandDeflect = offhand != null ? offhand.DeflectBonus : 0;
                    if (offhand != null && targetRoll - attackRoll <= offhandDeflect)
                    {
                        WorldController.Queue.SendMessage($"You block the {Name}.");
                        if (offhand.HasTrait("brittle"))
                        {
                            // Chance to break
                            if (offhand.BreakCheck())
                            {
                                WorldController.Queue.SendMessage($"{{{{orange}}}}Your {offhand.ShortName(NameStyle.Plain, NameDetail.Normal, false, false, true)} breaks!{{{{end}}}}");
                                targetPlayer.Equipment.Remove("leftClaw");
                                SaveFastTraits();
                            }
                        }

                        var shieldExpert = PerkLevel("shieldExpert");
                        if (shieldExpert > 0 && offhand.SubType == SubType.Shield)
                        {
                            var chance = shieldExpert * 6;
                            if (shieldExpert == 3) chance = 20;
                            if(Dice.Roll("1d20") <= chance)
                            {
                                target.AddCondition("Metal", Color.White, 10);
                            }
                        }

                        if(target.HasTrait("parrying") && Dice.Roll("1d20") <= 10)
                        {
                            target.AddCondition("Focus", Color.White, 10);
                        }
                    }
                    else
                    {
                        if (target.HasTrait("reflect") && ability != null && offhand != null && offhand.SubType == SubType.Shield)
                        {
                            if (ability.Name == "rangedAttack" ||
                                ability.Name == "coldBolt" ||
                                ability.Name == "saltBolt" ||
                                ability.Name == "heatBolt" ||
                                ability.Name == "shockBolt")
                            {
                                // Deflect!
                                DamageType damageType = GetDamageType(ability);
                                string damageString = GetDamage(ability, target);
                                var baseDamage = Dice.Roll(damageString);
                                var damage = GetEffectiveDamage(baseDamage, damageType, this, false, ability, target);

                                var hpRate = (target.GetAttr("health") - damage) / target.GetAttr("maxHealth");
                                var woundString = Utils.GetWoundString(damage, hpRate);

                                TakeDamage(damage, damageType, target, string.Empty);
                                if (IsDead())
                                {
                                    WorldController.Queue.SendMessage($"You deflect {GetName(NameStyle.The)}'s attack for {damage} damage, killing it!");
                                    target.OnKill(this, damage, damageType);
                                    Map!.RemoveMapObject(this);
                                }
                                else
                                {
                                    WorldController.Queue.SendMessage($"You deflect {GetName(NameStyle.The)}'s attack{woundString}!");
                                    target.OnHurt(this, ability, damage, damageType);
                                }
                            }
                        }
                        else
                        {
                            WorldController.Queue.SendMessage($"{Utils.Capitalize(GetName(NameStyle.The))} misses you.");
                        }
                    }
                }

                OnMiss(target);
            }

            if(IsPlayer())
            {
                if(player!.PeaceTimer >= 24000)
                {
                    AddCondition("Might", Color.White, 10, true, PerkLevel("stalker"));
                    player.PeaceTimer = 0;
                }
            }

            return hit;
        }

        // Take a turn
        public void Act()
        {
            if (IsDead()) return;

            var player = WorldController.Player;
            NextWork = 1000;
            var weapon = player.GetEquipment("rightClaw");

            IGridView<bool> walkabilityView;
            AStar astar;
            Point nextStep;
            HashSet<GameObject> seenObjects;

            // Step 1: Determine State
            switch (State)
            {
                case EntityState.Idle:
                    if (HasTrait("relentless"))
                    {
                        TargetPlayer();
                    }
                    else
                    {
                        Patience--;
                        if (Patience <= 0)
                        {
                            // Get bored
                            var dieRoll = Dice.Roll("1d20");
                            if (dieRoll == 1 && !HasTrait("ambush") && !HasTrait("immobile"))
                            {
                                // Find a destination and explore
                                Tile? tile = null;
                                if (Friend != null && Dice.Roll("1d10") < 10)
                                {
                                    tile = Map!.GetTile(Friend.Position, true);
                                }
                                else if (!HasTrait("wander"))
                                {
                                    tile = Map!.GetUnoccupiedTile();
                                }

                                if (tile != null)
                                {
                                    Destination = tile.Position;
                                    State = EntityState.Explore;
                                    Patience = Dice.Roll("3d10");
                                    walkabilityView = Map!.GetWalkabilityView(HasTrait("phasing"), IsPlayer());
                                    astar = new AStar(walkabilityView, Distance.Chebyshev);
                                    Path = astar.ShortestPath(Position, (Point)Destination);
                                    PathStep = 0;
                                }
                            }
                        }

                        seenObjects = VisibleObjects();

                        if (!HasCondition("Peace"))
                        {
                            if (!HasTrait("passive"))
                            {
                                // Search for player
                                if (seenObjects.Contains(player))
                                {
                                    if (!HasTrait("patient") || !Utils.IsWithinDistance(Position, player.Position, 1.5f))
                                    {
                                        var seen = true;

                                        // Player seen!
                                        if (HasTrait("lightLover"))
                                        {
                                            var pearl = player.GetEquipment("pearl");
                                            if (((pearl != null && pearl.Activated) || player.HasCondition("Radiant") || player.HasTrait("radiant")) && !Utils.IsWithinDistance(Position, player.Position, 1.5f))
                                            {
                                                player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} is drawn by the light!");
                                            }
                                            else
                                            {
                                                seen = false;
                                            }
                                        }
                                        if (HasTrait("ambush"))
                                        {
                                            if (!Utils.IsWithinDistance(Position, player.Position, 3.5f))
                                                seen = false;
                                        }
                                        if (seen)
                                        {
                                            Target = player;
                                            Destination = null;
                                            State = EntityState.Hunt;
                                            walkabilityView = Map!.GetWalkabilityView(HasTrait("phasing"), false);
                                            astar = new AStar(walkabilityView, Distance.Chebyshev);
                                            Path = astar.ShortestPath(Position, Target.Position);
                                            PathStep = 0;
                                            Patience = HasTrait("lazy") ? 5 : Dice.Roll("10d10");
                                        }
                                    }
                                }
                                else if (HasTrait("predator"))
                                {
                                    var preyEntities = seenObjects.Where(o => o.GameObjectType() == typeof(Entity)).Select(o => (Entity)o)
                                        .Where(e => Diet.Contains(e.Family) && e.Name != Name && !e.HasTrait("inedible")).ToList();
                                    if (preyEntities.Any())
                                    {
                                        // Prey sighted!
                                        var prey = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(preyEntities);

                                        Target = prey;
                                        Destination = null;
                                        State = EntityState.Hunt;
                                        walkabilityView = Map!.GetWalkabilityView(HasTrait("phasing"), false);
                                        astar = new AStar(walkabilityView, Distance.Chebyshev);
                                        Path = astar.ShortestPath(Position, Target.Position);
                                        PathStep = 0;
                                        Patience = HasTrait("lazy") ? 5 : Dice.Roll("10d10");
                                    }
                                }
                            }
                        }
                        if (HasTrait("scavenger"))
                        {
                            // Search for food
                            var foodItems = seenObjects.Where(o => o.GameObjectType() == typeof(Item) && ((Item)o).Type == ItemType.Food).ToList();
                            if (foodItems.Count > 0)
                            {
                                var food = (Item)GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(foodItems);
                                if (food != null)
                                {
                                    // Food seen!
                                    Destination = food.Position;
                                    State = EntityState.Explore;
                                    walkabilityView = Map!.GetWalkabilityView(HasTrait("phasing"), IsPlayer());
                                    astar = new AStar(walkabilityView, Distance.Chebyshev);
                                    Path = astar.ShortestPath(Position, food.Position);
                                    PathStep = 0;
                                    Patience = Dice.Roll("10d10");
                                }
                            }
                        }
                    }
                    break;
                case EntityState.Vigil:
                    // Stand in place until it sees the player
                    seenObjects = VisibleObjects();

                    if (!HasCondition("Peace"))
                    {
                        if (!HasTrait("passive"))
                        {
                            // Search for player
                            if (seenObjects.Contains(player))
                            {
                                if (!HasTrait("patient") || !Utils.IsWithinDistance(Position, player.Position, 1.5f))
                                {
                                    // Player seen!
                                    var seen = true;

                                    if (HasTrait("lightLover"))
                                    {
                                        var pearl = player.GetEquipment("pearl");
                                        if (((pearl != null && pearl.Activated) || player.HasCondition("Radiant") || player.HasTrait("radiant")) && !Utils.IsWithinDistance(Position, player.Position, 1.5f))
                                        {
                                            player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} is drawn by the light!");
                                        }
                                        else
                                        {
                                            seen = false;
                                        }
                                    }

                                    if (HasTrait("ambush"))
                                    {
                                        if (!Utils.IsWithinDistance(Position, player.Position, 3.5f))
                                            seen = false;
                                    }

                                    if (seen)
                                    {
                                        Target = player;
                                        Destination = null;
                                        State = EntityState.Hunt;
                                        walkabilityView = Map!.GetWalkabilityView(HasTrait("phasing"), IsPlayer());
                                        astar = new AStar(walkabilityView, Distance.Chebyshev);
                                        Path = astar.ShortestPath(Position, Target.Position);
                                        PathStep = 0;

                                        // End all vigils
                                        var vigils = Map.GetEntities().Where(e => e.State == EntityState.Vigil);
                                        foreach (var entity in vigils)
                                        {
                                            entity.State = EntityState.Idle;
                                        }
                                    }
                                    Patience = HasTrait("lazy") ? 5 : Dice.Roll("10d10");
                                }
                            }
                            else if (HasTrait("predator"))
                            {
                                var preyEntities = seenObjects.Where(o => o.GameObjectType() == typeof(Entity)).Select(o => (Entity)o)
                                        .Where(e => Diet.Contains(e.Family) && e.Name != Name && !e.HasTrait("inedible")).ToList();
                                if (preyEntities.Any())
                                {
                                    // Prey sighted!
                                    var prey = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(preyEntities);

                                    Target = prey;
                                    Destination = null;
                                    State = EntityState.Hunt;
                                    walkabilityView = Map!.GetWalkabilityView(HasTrait("phasing"), false);
                                    astar = new AStar(walkabilityView, Distance.Chebyshev);
                                    Path = astar.ShortestPath(Position, Target.Position);
                                    PathStep = 0;
                                    Patience = HasTrait("lazy") ? 5 : Dice.Roll("10d10");
                                }
                            }
                        }
                        else
                        {
                            State = EntityState.Idle;
                        }
                    }
                    break;
                case EntityState.Explore:
                    if (HasTrait("relentless"))
                    {
                        TargetPlayer();
                    }
                    else
                    {
                        if (Destination == null)
                        {
                            State = EntityState.Idle;
                            Patience = 0;
                        }
                        else
                        {
                            if (Path == null || Path.Steps.Count() == 0)
                            {
                                // No path found - back to idling
                                Destination = null;
                                State = EntityState.Idle;
                                Patience = 0;
                            }
                            else
                            {
                                seenObjects = VisibleObjects();
                                if (!HasTrait("passive"))
                                {
                                    // Search for player
                                    if (seenObjects.Contains(player))
                                    {
                                        if (!HasTrait("patient") || !Utils.IsWithinDistance(Position, player.Position, 1.5f))
                                        {
                                            // Player seen!
                                            var seen = true;

                                            if (HasTrait("lightLover"))
                                            {
                                                var pearl = player.GetEquipment("pearl");
                                                if (((pearl != null && pearl.Activated) || player.HasCondition("Radiant") || player.HasTrait("radiant")) && !Utils.IsWithinDistance(Position, player.Position, 1.5f))
                                                {
                                                    player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} is drawn by the light!");
                                                }
                                                else
                                                {
                                                    seen = false;
                                                }
                                            }

                                            if (HasTrait("ambush"))
                                            {
                                                if (!Utils.IsWithinDistance(Position, player.Position, 3.5f))
                                                    seen = false;
                                            }

                                            if (seen)
                                            {
                                                Target = player;
                                                Destination = null;
                                                State = EntityState.Hunt;
                                                walkabilityView = Map!.GetWalkabilityView(HasTrait("phasing"), IsPlayer());
                                                astar = new AStar(walkabilityView, Distance.Chebyshev);
                                                Path = astar.ShortestPath(Position, Target.Position);
                                                PathStep = 0;
                                                Patience = HasTrait("lazy") ? 5 : Dice.Roll("10d10");
                                            }
                                        }
                                    }
                                    else if (HasTrait("predator"))
                                    {
                                        var preyEntities = seenObjects.Where(o => o.GameObjectType() == typeof(Entity)).Select(o => (Entity)o)
                                            .Where(e => Diet.Contains(e.Family) && e.Name != Name && !e.HasTrait("inedible")).ToList();
                                        if (preyEntities.Any())
                                        {
                                            // Prey sighted!
                                            var prey = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(preyEntities);

                                            Target = prey;
                                            Destination = null;
                                            State = EntityState.Hunt;
                                            walkabilityView = Map!.GetWalkabilityView(HasTrait("phasing"), false);
                                            astar = new AStar(walkabilityView, Distance.Chebyshev);
                                            Path = astar.ShortestPath(Position, Target.Position);
                                            PathStep = 0;
                                            Patience = HasTrait("lazy") ? 5 : Dice.Roll("10d10");
                                        }
                                    }
                                }

                                if (HasTrait("scavenger") && Destination != null)
                                {
                                    var tile = Map!.GetTile((Point)Destination!);
                                    if (!tile!.Items().Any(i => i.Type == ItemType.Food))
                                    {
                                        // Search for food
                                        var foodItems = seenObjects.Where(o => o.GameObjectType() == typeof(Item) && ((Item)o).Type == ItemType.Food).ToList();
                                        if (foodItems.Count > 0)
                                        {
                                            var food = (Item)GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(foodItems);
                                            if (food != null)
                                            {
                                                // Food seen!
                                                Destination = food.Position;
                                                State = EntityState.Explore;
                                                walkabilityView = Map!.GetWalkabilityView(HasTrait("phasing"), IsPlayer());
                                                astar = new AStar(walkabilityView, Distance.Chebyshev);
                                                Path = astar.ShortestPath(Position, food.Position);
                                                PathStep = 0;
                                                Patience = Dice.Roll("10d10");
                                            }
                                        }
                                    }
                                }
                                else if (HasTrait("greedy") && Destination != null)
                                {
                                    var tile = Map!.GetTile((Point)Destination!);
                                    if (!tile!.Items().Any(i => i.Type == ItemType.Gold))
                                    {
                                        // Search for treasure
                                        var treasureItems = seenObjects.Where(o => o.GameObjectType() == typeof(Item) && ((Item)o).Type == ItemType.Gold).ToList();
                                        if (treasureItems.Count > 0)
                                        {
                                            var treasure = (Item)GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(treasureItems);
                                            if (treasure != null)
                                            {
                                                // Food seen!
                                                Destination = treasure.Position;
                                                State = EntityState.Explore;
                                                walkabilityView = Map!.GetWalkabilityView(HasTrait("phasing"), IsPlayer());
                                                astar = new AStar(walkabilityView, Distance.Chebyshev);
                                                Path = astar.ShortestPath(Position, treasure.Position);
                                                PathStep = 0;
                                                Patience = Dice.Roll("10d10");
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                    break;
                case EntityState.Hunt:
                    if (Target == null)
                    {
                        State = EntityState.Idle;
                    }
                    else
                    {
                        if (FOV == null)
                        {
                            var visibilityView = Map!.GetVisibilityView(HasTrait("phasing"));
                            FOV = new RecursiveShadowcastingFOV(visibilityView);
                        }
                        if (Path == null || Path!.End != Target.Position)
                        {
                            // Repath to target
                            walkabilityView = Map!.GetWalkabilityView(HasTrait("phasing"), IsPlayer());
                            astar = new AStar(walkabilityView, Distance.Chebyshev);
                            Path = astar.ShortestPath(Position, Target.Position);
                            PathStep = 0;
                        }
                        else if (Path!.Length == 0)
                        {
                            // No path found - back to idling
                            Destination = null;
                            State = EntityState.Idle;
                        }

                        // Search for player
                        if (!CanSee(Target))
                        {
                            // Player lost!
                            Destination = Target.Position;
                            walkabilityView = Map!.GetWalkabilityView(HasTrait("phasing"), IsPlayer());
                            astar = new AStar(walkabilityView, Distance.Chebyshev);
                            Path = astar.ShortestPath(Position, Target.Position);
                            PathStep = 0;

                            Target = null;
                            State = EntityState.Explore;
                        }
                        else
                        {
                            Patience--;
                            if (Patience <= 0)
                            {
                                // Get bored
                                Target = null;
                                State = EntityState.Idle;
                                Patience = 10;
                            }
                        }
                    }
                    break;
                case EntityState.Flee:
                    Patience--;
                    if (Patience <= 0)
                    {
                        // Get bored
                        Target = null;
                        State = EntityState.Idle;
                        Patience = 0;
                    }
                    break;
            }

            if (Path != null && (State == EntityState.Explore || State == EntityState.Hunt))
            {
                if (Path.Length <= PathStep)
                {
                    // Past end of path, get bored
                    Target = null;
                    State = EntityState.Idle;
                    Patience = 0;
                }
                else
                {
                    nextStep = Path.GetStep(PathStep);
                    if (Utils.GetStepDistance(Position, nextStep) > 1)
                    {
                        // Repath
                        Point endPoint = State == EntityState.Explore ? Destination ?? Point.None : Target!.Position;

                        walkabilityView = Map!.GetWalkabilityView(HasTrait("phasing"), IsPlayer());
                        astar = new AStar(walkabilityView, Distance.Chebyshev);
                        Path = astar.ShortestPath(Position, endPoint);
                        PathStep = 0;
                    }
                }
            }

            int distanceToTarget;
            List<Tile> availableTiles;
            Ability? ability = null;
            bool usedAbility = false;

            // Phase 2: Act based on state
            switch (State)
            {
                case EntityState.Idle:
                    if (Dice.Roll("1d100") < AbilityRate)
                    {
                        var friendlyAbilities = Abilities.Where(a => a.IsFriendly).ToList();
                        if (friendlyAbilities.Any())
                        {
                            ability = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(friendlyAbilities);
                        }
                    }

                    if (ability != null)
                    {
                        usedAbility = UseAbility(ability);
                    }

                    if (!usedAbility)
                    {
                        if (HasTrait("ambush") || HasTrait("immobile"))
                        {
                            Move(Position);
                        }
                        else
                        {
                            Wander();
                        }
                    }
                    break;
                case EntityState.Explore:
                    if (Path == null)
                    {
                        Wander();
                        State = EntityState.Idle;
                    }
                    else
                    {
                        if (Dice.Roll("1d100") < AbilityRate)
                        {
                            var friendlyAbilities = Abilities.Where(a => a.IsFriendly).ToList();
                            if (friendlyAbilities.Any())
                            {
                                ability = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(friendlyAbilities);
                            }
                        }

                        if (ability != null)
                        {
                            usedAbility = UseAbility(ability);
                        }

                        if (!usedAbility)
                        {
                            if (Path.Length == 0)
                            {
                                State = EntityState.Idle;
                            }
                            else
                            {
                                nextStep = Path!.GetStep(PathStep);
                                Moved = Move(nextStep);
                                Patience--;
                                if (nextStep == Destination || !Moved || Patience == 0)
                                {
                                    State = EntityState.Idle;
                                }
                                else
                                {
                                    PathStep++;
                                }
                            }
                        }
                    }
                    break;
                case EntityState.Hunt:
                    if (Path != null && Path!.Steps.Count() > 0)
                    {
                        ability = null;
                        if (Dice.Roll("1d100") < AbilityRate)
                        {
                            var rangedAbilities = Abilities.Where(a => a.Type != AbilityType.Melee).ToList();
                            if (rangedAbilities.Any())
                            {
                                ability = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(rangedAbilities);
                            }
                        }

                        if (ability != null)
                        {
                            if (ability.Name == "polyBreath")
                            {
                                var breaths = new List<Ability>();
                                if (!Target!.HasTrait("resistHeat"))
                                {
                                    breaths.Add(AbilityFactory.NewAbility("heatBreath"));
                                }
                                if (!Target!.HasTrait("resistCold"))
                                {
                                    breaths.Add(AbilityFactory.NewAbility("coldBreath"));
                                }
                                if (!Target!.HasTrait("resistSalt"))
                                {
                                    breaths.Add(AbilityFactory.NewAbility("saltBreath"));
                                }
                                if (!Target!.HasTrait("resistShock"))
                                {
                                    breaths.Add(AbilityFactory.NewAbility("shockBreath"));
                                }
                                if (!breaths.Any())
                                {
                                    breaths.Add(AbilityFactory.NewAbility("heatBreath"));
                                    breaths.Add(AbilityFactory.NewAbility("coldBreath"));
                                    breaths.Add(AbilityFactory.NewAbility("saltBreath"));
                                    breaths.Add(AbilityFactory.NewAbility("shockBreath"));
                                }
                                ability = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(breaths);
                            }

                            UseAbility(ability);
                        }
                        else
                        {
                            nextStep = Path!.GetStep(PathStep);
                            var nextTile = Map!.GetTile(nextStep);
                            if (nextTile!.Occupant() != null && nextTile.Occupant() != Target)
                            {
                                // Someone's in the way - look for a different spot
                                distanceToTarget = Utils.GetStepDistance(Position, Target!.Position);
                                availableTiles = Map.GetAdjacentTiles(Position).Values.Where(t => t.IsEmpty()).ToList();
                                if (availableTiles.Count > 0)
                                {
                                    var closestTile = availableTiles.MinBy(t => Utils.GetStepDistance(t.Position, Target.Position));
                                    var closestTileDistance = Utils.GetStepDistance(closestTile!.Position, Target.Position);
                                    if (closestTileDistance < distanceToTarget)
                                    {
                                        var options = availableTiles.Where(t => Utils.GetStepDistance(t.Position, Target.Position) == closestTileDistance).ToList();
                                        nextStep = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(options).Position;
                                    }
                                    else
                                    {
                                        // Wander randomly
                                        nextStep = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(availableTiles).Position;
                                    }
                                }
                                else
                                {
                                    nextStep = Position;
                                }
                            }
                            Moved = Move(nextStep);
                            if (Moved) PathStep++;
                        }
                    }
                    else
                    {
                        State = EntityState.Idle;
                    }
                    break;
                case EntityState.Flee:
                    if (Dice.Roll("1d100") < AbilityRate)
                    {
                        var friendlyAbilities = Abilities.Where(a => a.IsFriendly).ToList();
                        if (friendlyAbilities.Any())
                        {
                            ability = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(friendlyAbilities);
                        }
                    }

                    if (ability != null)
                    {
                        usedAbility = UseAbility(ability);
                    }

                    if (!usedAbility)
                    {
                        distanceToTarget = Utils.GetStepDistance(Position, Target!.Position);
                        availableTiles = Map!.GetAdjacentTiles(Position).Values.Where(t => t.IsEmpty()).ToList();
                        if (availableTiles.Count > 0)
                        {
                            var furthestTile = availableTiles.MaxBy(t => Utils.GetStepDistance(t.Position, Target.Position));
                            var furthestTileDistance = Utils.GetStepDistance(furthestTile!.Position, Target.Position);
                            if (furthestTileDistance > distanceToTarget)
                            {
                                var options = availableTiles.Where(t => Utils.GetStepDistance(t.Position, Target.Position) == furthestTileDistance).ToList();
                                nextStep = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(options).Position;
                                Move(nextStep);
                            }
                            else
                            {
                                Wander();
                            }
                        }
                        else
                        {
                            Wander();
                        }
                    }
                    break;
            }

            if (HasTrait("lightHater"))
            {

                WorldController.Player.FOV!.Calculate(Position, WorldController.Player.BrightLightRadius());

                var pearl = player.GetEquipment("pearl");
                if ((pearl != null && pearl.Activated) || player.HasCondition("Radiant"))
                {
                    var inLight = WorldController.Player.FOV!.BooleanResultView[Position];
                    if (inLight)
                    {
                        // Try to run away
                        WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} is repelled by the light!");
                        State = EntityState.Flee;
                        Target = WorldController.Player;
                        Patience = Dice.Roll("10d10");

                        // Remove Light Hater so it will only run away once
                        Traits.Remove("lightHater");
                        SaveFastTraits();
                    }
                }
            }

            PassTurn(NextWork);
        }

        public HashSet<GameObject> VisibleObjects()
        {
            if (FOV == null)
            {
                var visibilityView = Map!.GetVisibilityView(HasTrait("phasing"));
                FOV = new RecursiveShadowcastingFOV(visibilityView);
            }

            var sightRadius = IsPlayer() ? ((Player)this).DimLightRadius() : SightRadius();

            FOV!.Calculate(Position, sightRadius);

            var objects = Map!.GetObjectsInView(FOV.BooleanResultView);
            if (objects.Contains(this)) objects.Remove(this);

            var playerObject = objects.FirstOrDefault(o => o == WorldController.Player);
            if (playerObject != null)
            {
                var player = (Player)playerObject;
                if (player.HasCondition("Hidden"))
                {
                    objects.Remove(playerObject);
                }
            }

            return objects;
        }

        public HashSet<Point> VisiblePoints(int radius = 0)
        {
            var visibilityView = Map!.GetVisibilityView(HasTrait("phasing"));

            if (FOV == null)
            {
                FOV = new RecursiveShadowcastingFOV(visibilityView);
            }

            if (radius == 0)
                radius = (int)(IsPlayer() ? ((Player)this).DimLightRadius() : SightRadius());

            FOV!.Calculate(Position, radius);

            var positions = visibilityView.Positions()
                .Where(p => FOV.BooleanResultView[p])
                .Where(p => Utils.IsWithinDistance(Position, p, radius))
                .ToHashSet();

            return positions;
        }

        public bool CanSee(Entity target)
        {
            var visibilityView = Map!.GetVisibilityView(HasTrait("phasing"));

            FOV = new RecursiveShadowcastingFOV(visibilityView);

            var sightRadius = (int)(IsPlayer() ? ((Player)this).DimLightRadius() : SightRadius());
            FOV!.Calculate(Position, sightRadius);
            var canSee = FOV!.BooleanResultView[target.Position] || (target.HasTrait("phasing") && Utils.IsWithinDistance(Position, target.Position, sightRadius));
            if (target.HasCondition("Hidden")) canSee = false;
            if (target.HasTrait("stealthy") && !Utils.IsWithinDistance(Position, target.Position, 2.5f)) canSee = false;

            return canSee;
        }

        public bool CanSee(Point pos)
        {
            var visibilityView = Map!.GetVisibilityView(HasTrait("phasing"));

            if (FOV == null)
            {
                FOV = new RecursiveShadowcastingFOV(visibilityView);
            }

            var sightRadius = (int)(IsPlayer() ? ((Player)this).DimLightRadius() : SightRadius());
            FOV!.Calculate(Position, sightRadius);

            return FOV!.BooleanResultView[pos];
        }

        public virtual bool UseAbility(Ability ability, Direction? direction = null, Point? pos = null)
        {
            Point oldPos = Position;
            switch (ability.Name)
            {
                case "rangedAttack":
                    if (Utils.IsWithinDistance(Target!.Position, Position, 4.5f))
                    {
                        Map!.QueueLineEffect(Position, Target.Position, Color.White);
                        Attack(Target, ability);
                        return true;
                    }
                    break;
                case "heatBolt":
                    if (Utils.IsWithinDistance(Target!.Position, Position, 6f))
                    {
                        Map!.QueueLineEffect(Position, Target.Position, Color.Red);
                        Attack(Target, ability);
                        return true;
                    }
                    break;
                case "coldBolt":
                    if (Utils.IsWithinDistance(Target!.Position, Position, 6f))
                    {
                        Map!.QueueLineEffect(Position, Target.Position, Color.Blue);
                        Attack(Target, ability);
                        return true;
                    }
                    break;
                case "saltBolt":
                    if (Utils.IsWithinDistance(Target!.Position, Position, 6f))
                    {
                        Map!.QueueLineEffect(Position, Target.Position, Color.White);
                        Attack(Target, ability);
                        return true;
                    }
                    break;
                case "deathRay":
                    if (Utils.IsWithinDistance(Target!.Position, Position, 6f))
                    {
                        Map!.QueueLineEffect(Position, Target.Position, Color.Purple);
                        Attack(Target, ability);
                        return true;
                    }
                    break;
                case "heatBreath":
                case "coldBreath":
                case "shockBreath":
                case "saltBreath":
                    if (Utils.IsWithinDistance(Target!.Position, Position, 6f))
                    {
                        CastBreath(ability, Target.Position);
                        return true;
                    }
                    break;
                case "shock":
                    if (Utils.IsWithinDistance(Target!.Position, Position, 4.5f))
                    {
                        WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} emits a pulse of electricity!");
                        Map!.QueuePulseEffect(Position, 4.5f, Color.Yellow);
                        var entities = Map!.GetEntities();
                        var visibilityView = Map!.GetVisibilityView();
                        FOV = new RecursiveShadowcastingFOV(visibilityView);
                        FOV.Calculate(Position, 4.5f);
                        foreach (var entity in entities)
                        {
                            if (FOV.BooleanResultView[entity.Position.X, entity.Position.Y] && entity != this)
                            {
                                Attack(entity, ability);
                            }
                        }
                        return true;
                    }
                    break;
                case "blink":
                    Blink(Dice.Roll("1d2+1"));
                    Map!.QueueLineEffect(oldPos, Position, Color.White);
                    return true;
                case "blinkRandom":
                    BlinkRandom(10);
                    Map!.QueueLineEffect(oldPos, Position, Color.White);
                    WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} teleports!");
                    return true;
                case "blinkPlayer":
                    if (Target!.StatusCheck("Teleport", "mental", 10 + Adjust("willpower")))
                    {
                        Target.BlinkRandom(10);
                        Map!.QueueLineEffect(oldPos, Position, Color.White);
                        WorldController.Queue.SendMessage($"{Utils.Capitalize(GetName(NameStyle.The))} teleports you!");
                    } 
                    else
                    {
                        WorldController.Queue.SendMessage($"{Utils.Capitalize(GetName(NameStyle.The))} tries to teleport you, but you resist!");
                    }
                    Map!.QueueLineEffect(oldPos, Position, Color.White);
                    return true;
                case "pursue":
                    if (Target != null && !Utils.IsWithinDistance(Target.Position, Position, 6f))
                    {
                        BlinkPursue(Target.Position);
                        Map!.QueueLineEffect(oldPos, Position, Color.White);
                        WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} teleports!");
                        return true;
                    }
                    return false;
                case "confuse":
                    if (Utils.IsWithinDistance(Target!.Position, Position, 6f))
                    {
                        Map!.QueueLineEffect(Position, Target.Position, Color.Pink);
                        Attack(Target, ability);
                        return true;
                    }
                    break;
                case "paralyze":
                    if (Utils.IsWithinDistance(Target!.Position, Position, 6f) && !Target.HasCondition("Paralyzed"))
                    {
                        Attack(Target, ability);
                        return true;
                    }
                    break;
                case "chaosCloud":
                    if (Utils.IsWithinDistance(Target!.Position, Position, 6f))
                    {
                        Map!.QueueLinePulseEffect(Position, Target.Position, 3.5f, Color.Red, Color.Red);
                        WorldController.Queue.SendMessage($"{Utils.Capitalize(GetName(NameStyle.The))} conjures a cloud of pure chaos!");
                        EmitSubstance(Substance.Chaos, 3.5f, Target.Position);
                        return true;
                    }
                    break;
                case "slimeRay":
                    if (Utils.IsWithinDistance(Target!.Position, Position, 6f))
                    {
                        Map!.QueueLinePulseEffect(Position, Target.Position, 2.5f, Color.Green, Color.Green);
                        WorldController.Queue.SendMessage($"{Utils.Capitalize(GetName(NameStyle.The))} conjures a cloud of slime!");
                        EmitSubstance(Substance.Slime, 2.5f, Target.Position);
                        return true;
                    }
                    break;
                case "polyStatus":
                    if (Utils.IsWithinDistance(Target!.Position, Position, 6f))
                    {
                        Map!.QueueLineEffect(Position, Target.Position, Color.Red);
                        Attack(Target, ability);
                        return true;
                    }
                    break;
                case "heal":
                    foreach (var entity in Map!.GetEntities())
                    {
                        var healTargets = new List<Entity>();
                        if (entity != this && !entity.IsPlayer() && entity.GetAttr("health") < entity.GetAttr("maxHealth") * 0.9
                            && Utils.IsWithinDistance(Position, entity.Position, 6f)
                            && FOV!.BooleanResultView[entity.Position])
                        {
                            healTargets.Add(entity);
                        }
                        if (healTargets.Count > 0)
                        {
                            var healTarget = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(healTargets);
                            // Heal them
                            WorldController.Player.ReceiveMessage(healTarget.Position, BroadcastType.Bright, $"{Utils.Capitalize(healTarget.GetName(NameStyle.The))} is healed!");
                            var healing = (int)(healTarget.GetAttr("maxHealth") * 0.2);
                            Map!.QueueLineEffect(Position, healTarget.Position, Color.Green);
                            healTarget.RecoverHealth(healing, true);
                            return true;
                        }
                    }
                    break;
                case "clean":
                    var cleanTargets = new List<Entity>();
                    foreach (var tile in Map!.GetAdjacentTiles(Position))
                    {
                        var occupant = tile.Value.Occupant();
                        if (occupant != null && occupant.IsPlayer())
                        {

                        }
                        if (occupant != null && !occupant.Abilities.Any(a => a.Name == "clean") &&
                            (occupant.GetAttr("health") < occupant.GetAttr("maxHealth") ||
                            occupant.Conditions.Any(c => c.Name == "Poisoned") ||
                            occupant.Conditions.Any(c => c.Name == "Bleeding")))
                        {
                            cleanTargets.Add(occupant);
                        }
                    }
                    if (cleanTargets.Count > 0)
                    {
                        var entity = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(cleanTargets);
                        // Heal them
                        if (entity.IsPlayer())
                        {
                            WorldController.Player.ReceiveMessage(entity.Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} cleans you.");
                        }
                        else
                        {
                            WorldController.Player.ReceiveMessage(entity.Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} cleans {entity.GetName(NameStyle.The)}.");
                        }
                        entity.RecoverHealth(1, true);
                        var poisonCondition = entity.Conditions.FirstOrDefault(c => c.Name == "Poisoned");
                        var bleedCondition = entity.Conditions.FirstOrDefault(c => c.Name == "Bleeding");
                        if (poisonCondition != null)
                        {
                            poisonCondition.Duration--;
                        }
                        if (bleedCondition != null)
                        {
                            bleedCondition.Duration--;
                        }
                        return true;
                    }
                    break;
                case "magneticBlast":
                    if (Utils.IsWithinDistance(Target!.Position, Position, 6f))
                    {
                        var targetPlayer = (Player)Target;
                        var magneticGear = targetPlayer!.Equipment.Values.Where(e => e.Material == "iron" || e.Material == "coralium" || e.Material == "pelagium").ToList();
                        if (magneticGear.Count > 0)
                        {
                            var item = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(magneticGear);
                            WorldController.Queue.SendMessage($"{{{{orange}}}}The blast resonates powerfully with your {item.ShortName(NameStyle.Plain, NameDetail.Normal, false, false, true)}!{{{{end}}}}");
                        }
                        Map!.QueueLinePulseEffect(Position, Target.Position, 3, Color.Blue, Color.Red);
                        Attack(Target, ability);
                        return true;
                    }
                    break;
                case "summonShrimplings":
                    int shrimpCount = Dice.Roll("1d3+1");
                    int createdShrimp = 0;
                    for (int i = 0; i < shrimpCount; i++)
                    {
                        var availableTiles = WorldController.CurrentMap!.GetAdjacentTiles(Position).Values.Where(t => t.IsEmpty()).ToList();
                        if (availableTiles.Any())
                        {
                            var shrimpType = "shrimpling";
                            var shrimpRoll = Dice.Roll("1d20");
                            if (shrimpRoll <= 5)
                            {
                                shrimpType = "shrimpling raider";
                            }
                            else if (shrimpRoll <= 10)
                            {
                                shrimpType = "shrimpling spearfisher";
                            }
                            var spawnTile = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(availableTiles);
                            var shrimp = WorldController.CurrentMap!.SummonMonster(spawnTile.Position, shrimpType);
                            if (shrimp != null)
                            {
                                // Give the player a chance to react
                                shrimp.Work += 1000;
                                createdShrimp++;
                            }
                        }
                    }
                    if (createdShrimp == 0)
                    {
                        WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} tries to summon shrimplings, but fails.");
                    }
                    else
                    {
                        if (createdShrimp == 1)
                        {
                            WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} summons a shrimpling!");
                        }
                        else
                        {
                            WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} summons shrimplings!");
                        }
                    }
                    if (Dice.Roll("1d4") == 1)
                    {
                        // Summoning skills expend eventually
                        Abilities.Remove(ability);
                    }
                    return true;
                case "summonLobsters":
                    int lobsterCount = 0;
                    int createdLobsters = 0;
                    var lobsterRoll = Dice.Roll("1d20");
                    string lobsterType;
                    if (lobsterRoll <= 5)
                    {
                        lobsterType = "lobster";
                        lobsterCount = Dice.Roll("1d4+2");
                    }
                    else if (lobsterRoll <= 10)
                    {
                        lobsterType = "lobster knight";
                        lobsterCount = Dice.Roll("1d2+1");

                    }
                    else
                    {
                        lobsterType = "lobster shaman";
                        lobsterCount = 1;
                    }
                    for (int i = 0; i < lobsterCount; i++)
                    {
                        var availableTiles = WorldController.CurrentMap!.GetAdjacentTiles(Position).Values.Where(t => t.IsEmpty()).ToList();
                        if (availableTiles.Any())
                        {
                            var spawnTile = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(availableTiles);
                            var lobster = WorldController.CurrentMap!.SummonMonster(spawnTile.Position, lobsterType);
                            if (lobster != null)
                            {
                                // Give the player a chance to react
                                lobster.Work += 1000;
                                createdLobsters++;
                            }
                        }
                    }
                    if (createdLobsters == 0)
                    {
                        WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} tries to summon lobsters, but fails.");
                    }
                    else
                    {
                        if (createdLobsters == 1)
                        {
                            WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} summons a {lobsterType}!");
                        }
                        else
                        {
                            WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} summons lobsters!");
                        }
                    }
                    if (Dice.Roll("1d4") == 1)
                    {
                        // Summoning skills expend eventually
                        Abilities.Remove(ability);
                    }
                    return true;
                case "summonAcarcineans":
                    int acarcineanCount = 0;
                    int createdAcarcineans = 0;
                    var acarcineanRoll = Dice.Roll("1d20");
                    string acarcineanType;
                    if (acarcineanRoll <= 10)
                    {
                        acarcineanType = "Acarcinean soldier";
                        acarcineanCount = Dice.Roll("1d4+2");
                    }
                    else if (acarcineanRoll <= 13)
                    {
                        acarcineanType = "Acarcinean commander";
                        acarcineanCount = 1;
                    }
                    else if (acarcineanRoll <= 16)
                    {
                        acarcineanType = "Acarcinean magus";
                        acarcineanCount = 1;
                    }
                    else
                    {
                        acarcineanType = "Acarcinean priest";
                        acarcineanCount = 1;
                    }
                    for (int i = 0; i < acarcineanCount; i++)
                    {
                        var availableTiles = WorldController.CurrentMap!.GetAdjacentTiles(Position).Values.Where(t => t.IsEmpty()).ToList();
                        if (availableTiles.Any())
                        {
                            var spawnTile = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(availableTiles);
                            var acarcinean = WorldController.CurrentMap!.SummonMonster(spawnTile.Position, acarcineanType);
                            if (acarcinean != null)
                            {
                                // Give the player a chance to react
                                acarcinean.Work += 1000;
                                createdAcarcineans++;
                            }
                        }
                    }
                    if (createdAcarcineans == 0)
                    {
                        WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} tries to summon Acarcineans, but fails.");
                    }
                    else
                    {
                        if (createdAcarcineans == 1)
                        {
                            WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} summons an {acarcineanType}!");
                        }
                        else
                        {
                            WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} summons Acarcineans!");
                        }
                    }
                    if (Dice.Roll("1d6") == 1)
                    {
                        // Summoning skills expend eventually
                        Abilities.Remove(ability);
                    }
                    return true;
                case "summonUndead":
                    int undeadCount = Dice.Roll("1d3");
                    int createdUndead = 0;
                    for (int i = 0; i < undeadCount; i++)
                    {
                        var availableTiles = WorldController.CurrentMap!.GetAdjacentTiles(Position).Values.Where(t => t.IsEmpty()).ToList();
                        if (availableTiles.Any())
                        {
                            var spawnTile = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(availableTiles);
                            var undead = WorldController.CurrentMap!.SummonMonsterByTrait(spawnTile.Position, "undead");
                            if (undead != null)
                            {
                                // Give the player a chance to react
                                undead.Work += 1000;
                                createdUndead++;
                            }
                        }
                    }
                    if (createdUndead == 0)
                    {
                        WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} tries to summon undead minions, but fails.");
                    }
                    else
                    {
                        if (createdUndead == 1)
                        {
                            WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} summons an undead minion!");
                        }
                        else
                        {
                            WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} summons undead minions!");
                        }
                    }
                    if (Dice.Roll("1d6") == 1)
                    {
                        // Summoning skills expend eventually
                        Abilities.Remove(ability);
                    }
                    return true;
                case "summonQthonians":
                    var qTiles = WorldController.CurrentMap!.GetAdjacentTiles(Position).Values.Where(t => t.IsEmpty()).ToList();
                    if (qTiles.Any())
                    {
                        var spawnTile = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(qTiles);
                        var horror = WorldController.CurrentMap!.SummonMonster(spawnTile.Position, "Q'thonian horror");
                        if (horror != null)
                        {
                            // Give the player a chance to react
                            horror.Work += 1000;
                        }
                        qTiles.Remove(spawnTile);
                    }

                    if (qTiles.Any())
                    {
                        var spawnTile = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(qTiles);
                        var terror = WorldController.CurrentMap!.SummonMonster(spawnTile.Position, "Q'thonian terror");
                        if (terror != null)
                        {
                            // Give the player a chance to react
                            terror.Work += 1000;
                        }
                    }
                    WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} summons Q'thonians!");
                    if (Dice.Roll("1d6") == 1)
                    {
                        // Summoning skills expend eventually
                        Abilities.Remove(ability);
                    }
                    return true;
                case "shrimplingSong":
                    var nearbyShrimp = Map!.GetEntities().Where(e => e.Family == "shrimp" && Utils.IsWithinDistance(Position, e.Position, 3.5f));
                    if (!nearbyShrimp.Any())
                    {
                        return false;
                    }

                    WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} sings a haunting song.");
                    foreach (var shrimp in nearbyShrimp)
                    {
                        if (shrimp != this)
                        {
                            WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(shrimp.GetName(NameStyle.The))} is inspired!");
                            shrimp.AddCondition("shrimplingSong", Color.White, 3);
                        }
                    }
                    return true;
            }
            return false;
        }

        public void CastBreath(Ability ability, Point target)
        {
            var slope = target - Position;
            var end = target;
            while (Utils.IsWithinDistance(Position, end, 6f))
            {
                end += slope;
            }
            var line = Lines.GetBresenhamLine(Position, end);

            foreach (var point in line)
            {
                if (point == Position) continue;
                if (!Utils.IsWithinDistance(Position, point, 6f)) break;

                end = point;
                var tile = Map!.GetTile(point);
                if (tile != null)
                {
                    if (!tile.IsWalkable(false))
                        break;
                    var occupant = tile.Occupant();
                    if (occupant != null)
                    {
                        Attack(occupant, ability);
                    }
                }
            }
            Color color = Color.White;
            switch (ability.Name)
            {
                case "heatBreath":
                    color = Color.Orange;
                    break;
                case "coldBreath":
                    color = Color.LightBlue;
                    break;
                case "shockBreath":
                    color = Color.Yellow;
                    break;
                case "saltBreath":
                case "Salt Breath":
                    color = Color.White;
                    break;
            }
            Map!.QueueLineEffect(Position, end, color);
        }

        private void Blink(int distance)
        {
            // Find destination
            var pos = Position;
            for (int i = 0; i < distance; i++)
            {
                if (State == EntityState.Idle)
                {
                    var availableTiles = Map!.GetAdjacentTiles(pos).Values.Where(t => t.IsWalkable(IsPlayer()) && (t.Door() == null || !t.Door()!.IsClosed)).ToList();
                    if (availableTiles.Count == 0)
                    {
                        return;
                    }

                    pos = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(availableTiles).Position;
                }
                else if (State == EntityState.Explore ||
                    State == EntityState.Hunt)
                {
                    if (Path == null || Path.Length <= PathStep + i)
                    {
                        break;
                    }
                    else
                    {
                        var tile = Map!.GetTile(Path.GetStep(PathStep + i));
                        if (!tile!.IsEmpty())
                            break;
                        pos = Path.GetStep(PathStep + i);
                    }
                }
                else if (State == EntityState.Flee)
                {
                    var distanceToTarget = Utils.GetStepDistance(pos, Target!.Position);
                    var availableTiles = Map!.GetAdjacentTiles(pos).Values.Where(t => t.IsEmpty()).ToList();
                    if (availableTiles.Any())
                    {
                        var furthestTile = availableTiles.MaxBy(t => Utils.GetStepDistance(t.Position, Target.Position));
                        var furthestTileDistance = Utils.GetStepDistance(furthestTile!.Position, Target.Position);
                        if (furthestTileDistance > distanceToTarget)
                        {
                            var options = availableTiles.Where(t => Utils.GetStepDistance(t.Position, Target.Position) == furthestTileDistance).ToList();
                            pos = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(options).Position;
                        }
                        else
                        {
                            // Can't get any further away... end blink
                            break;
                        }
                    }
                }
            }

            // Is destination occupied?
            var destinationTile = Map!.GetTile(pos);
            if (destinationTile == null) return;

            if (destinationTile.Occupant() != null)
            {
                // Look for an adjacent tile
                var availableTiles = Map!.GetAdjacentTiles(Position).Values.Where(t => t.IsEmpty()).ToList();
                if (availableTiles.Count == 0)
                {
                    // Couldn't find anywhere to blink
                    return;
                }
                else
                {
                    destinationTile = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(availableTiles);
                }
            }

            Move(destinationTile.Position);
        }


        private void BlinkRandom(int maxDistance)
        {
            // Find destination
            if (FOV == null)
            {
                var visibilityView = Map!.GetVisibilityView(HasTrait("phasing"));
                FOV = new RecursiveShadowcastingFOV(visibilityView);
            }

            FOV!.Calculate(Position, maxDistance);
            var positions = FOV.BooleanResultView.Positions().Where(p => FOV.BooleanResultView[p.X, p.Y]);
            var tiles = positions.Select(p => Map!.GetTile(p)).Where(t => t != null);
            var availableTiles = tiles.Where(t => t != null && t.IsEmpty()).ToList();

            var destinationTile = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(availableTiles);
            if (destinationTile != null)
            {
                Move(destinationTile.Position);
            }
        }


        private void BlinkPursue(Point target)
        {
            // Find destination
            if (FOV == null)
            {
                var visibilityView = Map!.GetVisibilityView(HasTrait("phasing"));
                FOV = new RecursiveShadowcastingFOV(visibilityView);
            }

            FOV!.Calculate(target, 10);
            var positions = FOV.BooleanResultView.Positions().Where(p => FOV.BooleanResultView[p.X, p.Y]);
            positions = positions.Where(p => !Utils.IsWithinDistance(target, p, 3f));
            var tiles = positions.Select(p => Map!.GetTile(p)).Where(t => t != null);
            var availableTiles = tiles.Where(t => t != null && t.IsEmpty()).ToList();

            var destinationTile = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(availableTiles);
            if (destinationTile != null)
            {
                Move(destinationTile.Position);
            }
        }

        private void Wander()
        {
            var availableTiles = Map!.GetAdjacentTiles(Position);

            availableTiles = availableTiles.Where(t => t.Value.IsWalkable(IsPlayer())).ToDictionary(i => i.Key, i => i.Value);
            if (availableTiles.Count > 0)
            {
                var destinationTile = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(availableTiles.Values.ToList());
                if (destinationTile != null)
                {
                    Move(destinationTile.Position);
                }
            }
            else
            {
                Move(Position);
            }
        }

        public void GainExperience(float expGained)
        {
            int cursedBlood = PerkLevel("cursedBlood");
            if (cursedBlood > 0)
            {
                bool cursedEquipment = ((Player)this).Equipment.Values.Any(e => e.Cursed);
                if(cursedEquipment)
                {
                    expGained *= 1 + 0.05f * cursedBlood;
                }
            }

            SetAttr("experience", GetAttr("experience") + expGained);
            var levelCap = Math.Min((GetAttr("molt") + 1) * 6, 30);
            if (GetAttr("level") >= levelCap)
            {
                SetAttr("experience", 0);
            }

            if (((Player)this).LevelUp())
            {
                while (((Player)this).LevelUp())
                {
                    SetAttr("experience", GetAttr("experience") - ((Player)this).ToNextLevel());
                    SetAttr("level", GetAttr("level") + 1);
                }
                WorldController.Queue.SendMessage($"\nYou have reached level {GetAttr("level")}!");
                if (GetAttr("level") >= levelCap && GetAttr("level") < 30)
                {
                    SetAttr("experience", 0);
                    WorldController.Queue.SendMessage($"\nYou are ready to molt your shell.");
                }
            }
        }
        public void OnKill(Entity target, int damage, DamageType damageType, Ability? ability = null, Item? weapon = null)
        {
            target.TakeDamage(damage, damageType, this, $"was killed by {GetName(NameStyle.A)}");

            if (IsPlayer())
            {
                var player = (Player)this;
                if (weapon != null) {
                    if (weapon.HasAffix("drain") && Dice.Roll("1d20") < 11)
                    {
                        RecoverHealth(AffixRank("drain") * 2, true);
                        if (IsPlayer())
                            WorldController.Queue.SendMessage("You feel better!");
                    }

                    var flare = weapon.GetAffixes().FirstOrDefault(a => a.ID == "buffFlare");
                    if (flare != null && Dice.Roll("1d20") <= 5 + flare.Rank)
                    {
                        AddCondition(flare.Option!, Color.White, 10);
                    }
                }

                // Award EXP
                var expGained = target.GetAttr("experience");
                GainExperience(expGained);

                if (HasCondition("Fury"))
                {
                    var healing = (float)Math.Ceiling(GetAttr("maxHealth") * 0.1f);
                    RecoverHealth(healing, true);
                    WorldController.Queue.SendMessage($"You feel invigorated!");
                }

                if (HasTrait("guilt"))
                {
                    WorldController.Queue.SendMessage("Your conscience stings.");
                    TakeDamage(1 + AffixRank("guilt"), DamageType.True, null, "died of guilt");
                }

                if (ability != null && ability.Name == "Power Rush")
                {
                    var fury = Conditions.FirstOrDefault(c => c.Name == "Fury");
                    if (fury != null)
                    {
                        fury.Duration += 4;
                        WorldController.Queue.SendMessage("Your fury is rekindled!");
                    }
                }

                // Update kills
                if (player.ScoreTracker.ScoreState == ScoreState.Normal)
                {
                    if (player.Kills.ContainsKey(target.Name))
                    {
                        player.Kills[target.Name]++;
                    }
                    else
                    {
                        player.Kills[target.Name] = 1;
                    }
                }

                // Collect bounties
                if(target.HasTrait("bounty") && !player.ScoreTracker.Bounties.Contains(target.Name))
                {
                    WorldController.Player.ScoreTracker.Bounties.Add(target.Name);
                }

                // Collect achievements
                switch(target.Name)
                {
                    case "abyssal priest":
                        WorldController.UnlockAchievement("killShadowhook");
                        break;
                    case "Forsaken Automaton":
                        WorldController.UnlockAchievement("killAutomaton");
                        break;
                    case "Elder Thermal Wyrm":
                        WorldController.UnlockAchievement("killThermalWyrm");
                        break;
                    case "Elder Pelagic Wyrm":
                        WorldController.UnlockAchievement("killPelagicWyrm");
                        break;
                    case "Barracuda Warlock":
                        WorldController.UnlockAchievement("killBrineheart");
                        break;
                    case "Acarcinean high priest":
                        WorldController.UnlockAchievement("killThalasa");
                        break;
                    case "Megalodon":
                        WorldController.UnlockAchievement("killMegalodon");
                        break;
                    case "abyssal god":
                        WorldController.UnlockAchievement("trueEnding");
                        break;
                    case "crab merchant":
                    case "remora merchant":
                    case "snailfish merchant":
                        WorldController.UnlockAchievement("killMerchant");
                        break;
                }

                if(target.HasTrait("boss") && GetAttr("health") < GetAttr("maxHealth") / 20)
                {
                    WorldController.UnlockAchievement("clutch");
                }

                if(HasCondition("Stand Ground"))
                {
                    SetAttr("standGroundKills", GetAttr("standGroundKills") + 1);
                    if (GetAttr("standGroundKills") == 10)
                        WorldController.UnlockAchievement("masterStandGround");
                }

                var killEvent = WorldController.GetKillEvent(target);
                if (killEvent != null)
                {
                    if (target.Name == "Megalodon")
                    {
                        WorldController.Root!.ShowMessage("EVENT", killEvent.SuccessText);
                        WorldController.Root.DoShowMessage = false;
                        WorldController.CompleteEvent(killEvent);
                    }
                    if (target.Name == "Acarcinean emperor")
                    {
                        WorldController.Root!.ShowMessage("EVENT", killEvent.SuccessText);
                        WorldController.Root.DoShowMessage = false;
                        WorldController.CompleteEvent(killEvent);

                        // Freeze score
                        WorldController.Player.ScoreTracker.ScoreSnapshot = WorldController.Player.GetScore();

                        // Kill all Acarcineans
                        foreach (var entity in Map!.GetEntities().Where(e => e.Family == "acarcinean"))
                        {
                            if (!entity.IsDead() && entity != target)
                            {
                                entity.SetAttr("health", -1);
                                entity.SetAttr("experience", 0);
                                OnKill(entity, 0, DamageType.True);
                                Map!.RemoveMapObject(entity);
                            }
                        }

                        if(WorldController.Depth > 2) { 
                            // Open the gate
                            var positions = Map.GetVisibilityView().Positions();
                            foreach (var pos in positions)
                            {
                                var gateTile = Map.GetTile(pos, true);
                                if (gateTile != null && gateTile.Type == TerrainType.Gate)
                                {
                                    gateTile.Type = TerrainType.Floor;
                                    gateTile.Walkable = true;
                                    gateTile.Transparent = true;
                                    gateTile.Appearance = new ColoredGlyph(Color.Teal, Color.Black, '.');
                                    Map.SetTile(gateTile);
                                }
                            }
                        }
                    }
                    else if (target.Name == "abyssal god")
                    {
                        if (GetAttr("visitedSideDungeons") == 0)
                        {
                            WorldController.UnlockAchievement("beeline");
                        }
                        if (GetAttr("visitedTowns") == 0)
                        {
                            WorldController.UnlockAchievement("ironman");
                        }
                        if (GetAttr("usedAbility") == 0)
                        {
                            WorldController.UnlockAchievement("bruteForce");
                        }
                        if (GetAttr("visitedTowns") == 0 && GetAttr("visitedSideDungeons") == 0)
                        {
                            WorldController.UnlockAchievement("trueIronman");
                        }

                        WorldController.Root!.ShowBigMessage("END OF THE ABYSS", killEvent.SuccessText);
                        WorldController.Root.DoShowMessage = false;
                        WorldController.CompleteEvent(killEvent);
                        ((Player)this).ScoreTracker.EndingState = EndingState.True;
                    }
                }

                if (!HasTrait("backstab"))
                {
                    var hidden = Conditions.FirstOrDefault(c => c.Name == "Hidden");
                    if (hidden != null)
                    {
                        Conditions.Remove(hidden);
                        WorldController.Queue.SendMessage($"You are no longer hidden.");
                    }
                }

                // Reset duration on Focus
                var focus = GetConditions().FirstOrDefault(c => c.Name == "Focus");
                if (focus != null)
                {
                    focus.Duration = 10;
                }

                if (HasTrait("dynamic"))
                {
                    if (ability == null || ability.Type == AbilityType.Melee)
                    {
                        AddCondition("Focus", Color.White, 4);
                    }
                    else if (ability != null && ability.Type == AbilityType.Ranged)
                    {
                        AddCondition("Might", Color.White, 4);
                    }
                }

                if(target.HasTrait("sin") && Map!.Traits.Contains("peaceful"))
                {
                    // Sound the alarm!

                    WorldController.Queue.SendMessage("{{orange}}An alarm sounds!{{end}}");
                    int policeCount = Dice.Roll("20+1d10");
                    var species = Map.ID.Equals("crabvillage") ? "crab guard" : "remora soldier";
                    for(int i = 0; i < policeCount; i++)
                    {
                        var avoidPlayer = Dice.Roll("1d20") > 1;
                        var monsters = Map!.CreateMonster(species, avoidPlayer ? Position : null);
                        if(monsters != null && monsters.Any())
                        {
                            var monster = monsters.First();
                            monster.Target = this;
                            monster.State = EntityState.Hunt;
                        }
                    }
                }

                if(target.Family == "shark" && AffixRank("sharkslayer") > 0)
                {
                    AddCondition("Might", Color.White, 10, true, 3);
                    AddCondition("Knit", Color.White, 10, true, 3);
                }

                Map!.QueueTileEntityEffect(target, Color.Red);
            }
            else
            {
                if (HasTrait("predator") && Diet.Contains(target.Family))
                {
                    // Check for corpse
                    var tile = Map!.GetTile(target.Position);
                    var corpse = tile!.Items().FirstOrDefault(i => i.Type == ItemType.Food && Diet.Contains(i.MonsterFamily ?? string.Empty));
                    if (corpse != null)
                    {
                        // Path to the corpse to eat it
                        IGridView<bool> walkabilityView;
                        AStar astar;

                        Destination = tile.Position;
                        State = EntityState.Explore;
                        Patience = Dice.Roll("3d10");
                        walkabilityView = Map!.GetWalkabilityView(HasTrait("phasing"), IsPlayer());
                        astar = new AStar(walkabilityView, Distance.Chebyshev);
                        Path = astar.ShortestPath(Position, (Point)Destination);
                        PathStep = 0;
                    }
                }
            }


            // Alert friends
            var friends = Map!.GetEntities().Where(e => e.Friend == target).ToList();
            if (target.Friend != null && !target.Friend.IsDead())
            {
                friends.Add(target.Friend);
            }
            foreach (var friend in friends)
            {
                if (Utils.IsWithinDistance(target.Position, friend.Position, 20) && Dice.Roll("1d20") <= 10)
                {
                    if (friend.State != EntityState.Hunt)
                    {
                        // Aggro against attacker
                        friend.Target = this;
                        friend.State = EntityState.Hunt;
                        friend.Patience = Dice.Roll("3d10");
                        if (!friend.HasTrait("immobile"))
                            WorldController.Player.ReceiveMessage(friend.Position, BroadcastType.Dim, $"{Utils.Capitalize(friend.GetName(NameStyle.A))} comes to avenge {target.GetName(NameStyle.The)}!");
                    }
                }
            }

            if (target.HasTrait("school"))
            {
                // Alert school
                var school = new List<Entity>();
                Entity schoolHead;
                if (target.Friend != null)
                {
                    schoolHead = target.Friend;
                }
                else
                {
                    schoolHead = target;
                }
                school.Add(schoolHead);
                school.AddRange(Map!.GetEntities().Where(e => e.Friend == schoolHead));

                foreach (var entity in school)
                {
                    if (!entity.IsDead() && (entity.HasTrait("coward") || entity.HasTrait("superCoward")))
                        entity.Flee(this);
                }
            }
        }

        public void OnHurt(Entity target, Ability? ability, int damage, DamageType damageType, Item? weapon = null, bool critical = false)
        {
            var oldHealth = target.GetAttr("health");
            if (damage > 0)
            {
                target.TakeDamage(damage, damageType, this, $"was killed by {target.GetName(NameStyle.A)}");
            }

            var player = IsPlayer() ? (Player)this : null;

            int secured = target.PerkLevel("secured");
            int metalStacks = target.ConditionStacks("Metal");

            if (player != null)
            {
                if (ability == null || ability.Type != AbilityType.Magic)
                {
                    var armor = player.GetEquipment("shell");

                    var bleedChance = 0;
                    var viciousStrikeLevel = PerkLevel("viciousStrike");
                    if (viciousStrikeLevel > 0)
                    {
                        bleedChance += (viciousStrikeLevel + 2) * 5;
                    }
                    if (weapon != null && weapon.HasAffix("bleedChance") || (armor != null && armor.HasAffix("bleedChance")))
                    {
                        bleedChance += Math.Max(weapon?.AffixRank("bleedChance") ?? 0, armor?.AffixRank("bleedChance") ?? 0) * 5 + 10;
                    }
                    if (!target.HasTrait("ignoreBleed") && Dice.Roll("1d100") < bleedChance)
                    {
                        WorldController.Queue.SendMessage($"{Utils.Capitalize(target.GetName(NameStyle.The))} begins to bleed!");
                        target.AddCondition("Bleeding", Color.White, Dice.Roll("1d3+3"));
                    }

                    var poisonChance = 0;
                    var poisonStrikeLevel = PerkLevel("poisonStrike");
                    if (poisonStrikeLevel > 0)
                    {
                        poisonChance += (poisonStrikeLevel + 2) * 5;
                    }
                    if (weapon != null && weapon.HasAffix("poisonChance") || (armor != null && armor.HasAffix("bleedChance")))
                    {
                        bleedChance += Math.Max(weapon?.AffixRank("poisonChance") ?? 0, armor?.AffixRank("poisonChance") ?? 0) * 5 + 10;
                    }
                    if (!target.HasTrait("ignorePoison") && Dice.Roll("1d100") < poisonChance)
                    {
                        WorldController.Queue.SendMessage($"{Utils.Capitalize(target.GetName(NameStyle.The))} is poisoned!");
                        target.AddCondition("Poisoned", Color.White, Dice.Roll("1d15+15"));
                    }

                    var slowChance = 0;
                    var slowingStrikeLevel = PerkLevel("slowingStrike");
                    if (slowingStrikeLevel > 0)
                    {
                        slowChance += (slowingStrikeLevel + 2) * 5;
                    }
                    if (weapon != null && weapon.HasAffix("slowChance") || (armor != null && armor.HasAffix("slowChance")))
                    {
                        slowChance += Math.Max(weapon?.AffixRank("slowChance") ?? 0, armor?.AffixRank("slowChance") ?? 0) * 5 + 10;
                    }
                    if (Dice.Roll("1d100") < slowChance)
                    {
                        WorldController.Queue.SendMessage($"{Utils.Capitalize(target.GetName(NameStyle.The))} slows down!");
                        target.AddCondition("Slowed", Color.White, Dice.Roll("1d5+5"));
                    }

                    if (!target.HasTrait("ignoreBleed") && Dice.Roll("1d100") < 35 && AffixRank("eyestalker") > 0)
                    {
                        WorldController.Queue.SendMessage($"{Utils.Capitalize(target.GetName(NameStyle.The))} is blinded!");
                        target.AddCondition("Blind", Color.White, Dice.Roll("1d3+3"));
                    }

                    if (ability != null && ability.Name == "throw" && AffixRank("whiteWhale") > 0)
                    {
                        WorldController.Queue.SendMessage($"{Utils.Capitalize(target.GetName(NameStyle.The))} is pinned to the ground!");
                        target.AddCondition("Immobilized", Color.White, Dice.Roll("1d5+5"));
                    }
                }

                if (ability != null && ability.Name == "Power Rush")
                {
                    var fury = Conditions.FirstOrDefault(c => c.Name == "Fury");
                    if (fury != null)
                    {
                        fury.Duration += 4;
                        WorldController.Queue.SendMessage("Your fury is rekindled!");
                    }
                }
                var predatorLevel = PerkLevel("predator");
                if(predatorLevel > 0)
                {
                    if(oldHealth >= target.GetAttr("maxHealth") / 2 && target.GetAttr("health") < target.GetAttr("maxHealth") / 2)
                    {
                        // Activate Predator!
                        var chance = predatorLevel * 6;
                        if (predatorLevel == 3) chance = 20;
                        if (Dice.Roll("1d20") <= chance)
                        {
                            WorldController.Queue.SendMessage("Your predator instincts surge!");
                            AddCondition("Focus", Color.White, 20);
                        }

                    }
                }

                if (target.State == EntityState.Flee)
                {
                    // Reduce flee patience when damaged
                    target.Patience /= 2;
                }

                if ((target.HasTrait("coward") && target.GetAttr("health") < 0.5f * target.GetAttr("maxHealth") && Dice.Roll("1d20") <= 10) || target.HasTrait("superCoward"))
                {
                    target.Flee(this);
                }
                else if ((target.State != EntityState.Hunt || target.Target != this) && target.State != EntityState.Flee)
                {
                    // Aggro against attacker
                    target.Target = this;
                    target.State = EntityState.Hunt;
                    target.Patience = Dice.Roll("10d10");
                }

                if (weapon != null && weapon.HasAffix("drain") && Dice.Roll("1d20") < 6)
                {
                    RecoverHealth(AffixRank("drain") * 2, true);
                    if (IsPlayer())
                        WorldController.Queue.SendMessage("You feel better!");
                }

                var hidden = Conditions.FirstOrDefault(c => c.Name == "Hidden");
                if (hidden != null)
                {
                    Conditions.Remove(hidden);
                    WorldController.Queue.SendMessage($"You are no longer hidden.");
                }

                // Reset duration on Might
                var might = GetConditions().FirstOrDefault(c => c.Name == "Might");
                if (might != null)
                {
                    might.Duration = 10;
                }
            }

            var targetPlayer = target.IsPlayer() ? (Player)target : null;
            if (targetPlayer != null)
            {
                var armor = targetPlayer.GetEquipment("shell");
                if(armor != null)
                {
                    var veils = targetPlayer.GetAffixes("buffVeil");
                    foreach(var veil in veils)
                    {
                        if (Dice.Roll("1d40") <= 5 + veil.Rank)
                        {
                            target.AddCondition(veil.Option!, Color.White, 10);
                        }
                    }
                }

                var adrenaline = targetPlayer.PerkLevel("adrenaline");
                if (adrenaline > 0 && target.GetAttr("health") < target.GetAttr("maxHealth") / 2)
                {
                    int chance = adrenaline * 6;
                    if (adrenaline == 3) chance = 20;
                    if (Dice.Roll("1d20") <= chance)
                    {
                        target.AddCondition("Blur", Color.White, 10);
                    }
                }

                if (target.AffixRank("blindFaith") > 0 && oldHealth > target.GetAttr("maxHealth") / 4 && target.GetAttr("health") <= target.GetAttr("maxHealth") / 4)
                {
                    var buffs = new List<string>();
                    var buffOptions = new List<string> { "Might", "Metal", "Blur", "Focus", "Surge", "Knit" };
                    for(int i = 0; i < 3; i++)
                    {
                        var nextBuff = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(buffOptions);
                        buffs.Add(nextBuff);
                        buffOptions.Remove(nextBuff);
                    }
                    foreach (var buff in buffs)
                    {
                        target.AddCondition(buff, Color.White, 10);
                    }
                }

                if (targetPlayer.HasTrait("counter")
                    && targetPlayer.GetAttr("energy") == targetPlayer.GetAttr("maxEnergy")
                    && Utils.GetStepDistance(Position, targetPlayer.Position) == 1
                    && targetPlayer.GetEquipment("leftClaw") != null
                    && Dice.Roll("1d20") <= 10)
                {
                    var bashAbility = AbilityFactory.NewAbility("playerBash");
                    targetPlayer.Attack(this, bashAbility);

                    targetPlayer.SetAttr("energy", targetPlayer.GetAttr("energy") - 5);
                }

                if(targetPlayer.AffixRank("theGlacier") > 0 && Dice.Roll("1d20") <= 5)
                {
                    WorldController.Queue.SendMessage("Your armor pulses with frost!");
                    targetPlayer.CastBurst(AbilityFactory.NewAbility("Frost Nova"), 2.5f);
                }

                // Reset duration on Metal
                var metal = GetConditions().FirstOrDefault(c => c.Name == "Metal");
                if (metal != null)
                {
                    metal.Duration = 10;
                }

                if(ability != null && ability.Type == AbilityType.Magic && target.AffixRank("revenge") > 0)
                {
                    target.AddCondition("Surge", Color.White, 10, true, 3);
                }
            }

            // Pufferfish
            if (target.HasTrait("puff"))
            {
                if (oldHealth == target.GetAttr("maxHealth") && damage > 0 && Dice.Roll("1d20") <= 15 && Utils.IsWithinDistance(Position, target.Position, 1.5f))
                {
                    if (IsPlayer())
                    {
                        WorldController.Queue.SendMessage($"{Utils.Capitalize(target.GetName(NameStyle.The))} puffs up suddenly!");
                    }
                    if (Dice.Roll("1d20") + ReactionSave() <= 15 + target.Adjust("strength"))
                    {
                        var puffDice = Math.Ceiling(GetAttr("level") / 8);
                        int puffDamage = Dice.Roll($"{puffDice}d6");
                        WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"You are pierced by spines for {puffDamage} damage!");
                        TakeDamage(puffDamage, DamageType.True, target, $"was killed by {target.GetName(NameStyle.A)}");

                        if (target.StatusCheck("Poisoned", "physical", 10 + Adjust("vitality")))
                        {
                            target.AddCondition("Poisoned", Color.White, Dice.Roll("20+1d20"));
                            if (target.IsPlayer())
                                WorldController.Queue.SendMessage("You are poisoned!");
                        }
                        else if(target.AffixRank("seaAegis") > 0)
                        {
                            target.AddCondition("Metal", Color.White, 10, true, 2);
                        }
                        target.AddCondition("Puffed", Color.White, 100);
                    }
                    else
                    {
                        WorldController.Queue.SendMessage($"You avoid the spines!");
                    }
                    target.Traits.Remove("puff");
                    target.SaveFastTraits();
                }
            }

            // Check to split
            if (target.HasTrait("split") && !target.IsDead() && !target.HasCondition("Split"))
            {
                if (Dice.Roll("1d20") <= 8)
                {
                    // Spawn a copy
                    var spawn = target.Copy();
                    spawn.SetAttr("health", damage);
                    target.AddCondition("Split", Color.White, 3);
                    spawn.AddCondition("Split", Color.White, 3);
                    var availableTiles = Map!.GetAdjacentTiles(target.Position).Values.Where(t => t.IsEmpty()).ToList();
                    if (availableTiles.Count > 0)
                    {
                        var spawnTile = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(availableTiles.ToList());
                        spawn.Position = spawnTile.Position;
                        Map.AddObject(spawn);
                    }
                    if (IsPlayer())
                    {
                        WorldController.Queue.SendMessage($"{Utils.Capitalize(target.GetName(NameStyle.The))} splits in two!");
                    }
                }
            }

            // Chance to alert bloodsense monsters
            var bloodSensers = Map!.GetEntities().Where(e => e.HasTrait("bloodSense"));
            foreach (var bloodSenser in bloodSensers)
            {
                if (Utils.IsWithinDistance(target.Position, bloodSenser.Position, 20) && Dice.Roll("1d20") <= 10)
                {
                    if (bloodSenser != this && bloodSenser.State != EntityState.Hunt)
                    {
                        // Aggro against target
                        bloodSenser.Target = target;
                        bloodSenser.State = EntityState.Hunt;
                        bloodSenser.Patience = Dice.Roll("100");
                        if (!bloodSenser.IsPlayer())
                        {
                            WorldController.Player.ReceiveMessage(bloodSenser.Position, BroadcastType.Dim, $"{Utils.Capitalize(bloodSenser.GetName(NameStyle.A))} is drawn by the smell of blood!");
                        }
                    }
                }
            }

            // Alert friends
            var friends = Map!.GetEntities().Where(e => e.Friend == target).ToList();
            if (Friend != null)
            {
                friends.Add(Friend);
            }
            foreach (var friend in friends)
            {
                if (Utils.IsWithinDistance(target.Position, friend.Position, 20) && Dice.Roll("1d20") <= 10)
                {
                    if (friend.State != EntityState.Hunt)
                    {
                        // Aggro against attacker
                        friend.Target = this;
                        friend.State = EntityState.Hunt;
                        friend.Patience = Dice.Roll("3d10");
                        if (!friend.HasTrait("immobile"))
                            WorldController.Player.ReceiveMessage(friend.Position, BroadcastType.Dim, $"{Utils.Capitalize(friend.GetName(NameStyle.A))} comes to the {target.GetName()}'s aid!");
                    }
                }
            }

            if (target.HasTrait("school"))
            {
                // Alert school
                var school = new List<Entity>();
                Entity schoolHead;
                if (target.Friend != null)
                {
                    schoolHead = target.Friend;
                }
                else
                {
                    schoolHead = target;
                }
                school.Add(schoolHead);
                school.AddRange(Map!.GetEntities().Where(e => e.Friend == schoolHead));

                foreach (var entity in school)
                {
                    entity.Flee(this);
                }
            }

            // Abilities
            if (ability != null)
            {
                switch (ability.Name)
                {
                    case "sting":
                        if (target.StatusCheck("Stunned", "physical", 10 + Adjust("willpower")))
                        {
                            target.AddCondition("Stunned", Color.White, Dice.Roll("2d3"));
                            if (target.IsPlayer())
                                WorldController.Queue.SendMessage("You are stunned!");
                        }
                        else
                        {
                            if (target.IsPlayer())
                                WorldController.Queue.SendMessage("You withstand the pain!");
                            if (target.AffixRank("seaAegis") > 0)
                            {
                                target.AddCondition("Metal", Color.White, 10, true, 2);
                            }
                        }
                        break;
                    case "bash":
                        if (target.StatusCheck("Stunned", "physical", 10 + Adjust("strength")))
                        {
                            target.AddCondition("Stunned", Color.White, Dice.Roll("1d2"));
                            if (target.IsPlayer())
                                WorldController.Queue.SendMessage("You are stunned!");
                        }
                        else
                        {
                            if (target.IsPlayer())
                                WorldController.Queue.SendMessage("You withstand the pain!");
                            if (target.AffixRank("seaAegis") > 0)
                            {
                                target.AddCondition("Metal", Color.White, 10, true, 2);
                            }
                        }
                        break;
                    case "poisonAttack":
                        if (target.StatusCheck("Poisoned", "physical", 10 + Adjust("vitality")))
                        {
                            target.AddCondition("Poisoned", Color.White, Dice.Roll("20+1d20"));
                            if (target.IsPlayer())
                                WorldController.Queue.SendMessage("You are poisoned!");
                        }
                        else
                        {
                            if (target.IsPlayer())
                                WorldController.Queue.SendMessage("You resist the poison!");
                            if (target.AffixRank("seaAegis") > 0)
                            {
                                target.AddCondition("Metal", Color.White, 10, true, 2);
                            }
                        }
                        break;
                    case "bloodAttack":
                        if (target.StatusCheck("Bleeding", "physical", 10 + Adjust("strength")))
                        {
                            target.AddCondition("Bleeding", Color.White, Dice.Roll("1d8+2"));
                            if (target.IsPlayer())
                                WorldController.Queue.SendMessage("You start bleeding!");
                        } 
                        else if (target.AffixRank("seaAegis") > 0)
                        {
                            target.AddCondition("Metal", Color.White, 10, true, 2);
                        }
                        break;
                    case "drainStrength":
                        if (target.StatusCheck("Strength Drain", "mental", 10 + Adjust("intelligence")))
                        {
                            target.AddCondition("Strength Drain", Color.White, Dice.Roll("10+1d10"));
                            if (target.IsPlayer())
                                WorldController.Queue.SendMessage("Your strength wanes!");
                        }
                        else if (target.AffixRank("seaAegis") > 0)
                        {
                            target.AddCondition("Metal", Color.White, 10, true, 2);
                        }
                        break;
                    case "drainDexterity":
                        if (target.StatusCheck("Dexterity Drain", "mental", 10 + Adjust("intelligence")))
                        {
                            target.AddCondition("Dexterity Drain", Color.White, Dice.Roll("10+1d10"));
                            if (target.IsPlayer())
                                WorldController.Queue.SendMessage("Your dexterity wanes!");
                        }
                        else if (target.AffixRank("seaAegis") > 0)
                        {
                            target.AddCondition("Metal", Color.White, 10, true, 2);
                        }
                        break;
                    case "drainVitality":
                        if (target.StatusCheck("Vitality Drain", "mental", 10 + Adjust("intelligence")))
                        {
                            target.AddCondition("Vitality Drain", Color.White, Dice.Roll("10+1d10"));
                            if (target.IsPlayer())
                                WorldController.Queue.SendMessage("Your vitality wanes!");
                        }
                        else if (target.AffixRank("seaAegis") > 0)
                        {
                            target.AddCondition("Metal", Color.White, 10, true, 2);
                        }
                        break;
                    case "drainWillpower":
                        if (target.StatusCheck("Willpower Drain", "mental", 10 + Adjust("intelligence")))
                        {
                            target.AddCondition("Willpower Drain", Color.White, Dice.Roll("10+1d10"));
                            if (target.IsPlayer())
                                WorldController.Queue.SendMessage("Your willpower wanes!");
                        }
                        else if (target.AffixRank("seaAegis") > 0)
                        {
                            target.AddCondition("Metal", Color.White, 10, true, 2);
                        }
                        break;
                    case "drainPerception":
                        if (target.StatusCheck("Perception Drain", "mental", 10 + Adjust("intelligence")))
                        {
                            target.AddCondition("Perception Drain", Color.White, Dice.Roll("10+1d10"));
                            if (target.IsPlayer())
                                WorldController.Queue.SendMessage("Your perception wanes!");
                        }
                        else if (target.AffixRank("seaAegis") > 0)
                        {
                            target.AddCondition("Metal", Color.White, 10, true, 2);
                        }
                        break;
                    case "drainStats":
                        if (target.StatusCheck("Stat Drain", "mental", 10 + Adjust("intelligence")))
                        {
                            var stats = new List<string>(AttributeNames);
                            var stat1 = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(stats);
                            stats.Remove(stat1);
                            var stat2 = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(stats);
                            target.AddCondition($"{Utils.Capitalize(stat1)} Drain", Color.White, Dice.Roll("10+1d10"));
                            target.AddCondition($"{Utils.Capitalize(stat2)} Drain", Color.White, Dice.Roll("10+1d10"));
                            if (target.IsPlayer())
                                WorldController.Queue.SendMessage($"Your {stat1} and {stat2} wane!");
                        }
                        else if (target.AffixRank("seaAegis") > 0)
                        {
                            target.AddCondition("Metal", Color.White, 10, true, 2);
                        }
                        break;
                    case "drainLife":
                        RecoverHealth(damage / 2, true);
                        if (target.IsPlayer())
                            WorldController.Queue.SendMessage("Its health is restored!");
                        break;
                    case "hook":
                        if (target.StatusCheck("Grapple", "reaction", 15 + Adjust("dexterity")))
                        {
                            target.Hooked = this;
                            target.AddCondition("hook", Color.White, 100, false);
                            if (target.IsPlayer())
                                WorldController.Queue.SendMessage("It latches onto you!");
                        }
                        break;
                    case "grab":
                        if (target.StatusCheck("Grapple", "reaction", 15 + Adjust("strength")))
                        {
                            target.Hooked = this;
                            target.AddCondition("grab", Color.White, 100, false);
                            if (target.IsPlayer())
                                WorldController.Queue.SendMessage("It clutches onto you tightly!");
                        }
                        break;
                    case "pistol":
                        if (target.StatusCheck("Stunned", "physical", 15 + Adjust("dexterity")))
                        {
                            if (KnockBack(target, 1) && target.IsPlayer())
                                WorldController.Queue.SendMessage("The force sends you flying back!");

                            target.AddCondition("Stunned", Color.White, Dice.Roll("1d3"));
                            if (target.IsPlayer())
                            {
                                WorldController.Queue.SendMessage("You are stunned by the impact!");
                            }
                        }
                        else if (target.AffixRank("seaAegis") > 0)
                        {
                            target.AddCondition("Metal", Color.White, 10, true, 2);
                        }
                        break;
                    case "deathAttack":
                        if (target.StatusCheck("Death", "physical", 15 + Adjust("strength")))
                        {
                            if (!target.HasTrait("resistDeath"))
                            {
                                if (target.IsPlayer())
                                {
                                    WorldController.Queue.SendMessage($"{{{{red}}}}{Utils.Capitalize(GetName(NameStyle.The))} swallows you in a single bite!{{{{end}}}}");
                                    ((Player)target).Die("was eaten by the Megalodon");
                                }
                                else
                                {
                                    target.SetAttr("health", -1);
                                    OnKill(target, damage, damageType);
                                    Map!.RemoveMapObject(target);
                                    WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} swallows {target.GetName(NameStyle.The)} in a single bite!");
                                }
                            }
                            else
                            {
                                if (target.IsPlayer())
                                {
                                    WorldController.Queue.SendMessage("You somehow manage to escape the jaws of death!");
                                }
                            }
                        }
                        else
                        {
                            if (target.IsPlayer())
                            {
                                WorldController.Queue.SendMessage("You somehow manage to escape the jaws of death!");
                            }
                        }
                        break;
                    case "deathRay":
                        var resisted = false;
                        if (target.StatusCheck("Death", "mental", 15 + Adjust("willpower")))
                        {
                            if (!target.HasTrait("resistDeath"))
                            {
                                if (target.IsPlayer())
                                {
                                    WorldController.Queue.SendMessage("{{red}}Your soul is destroyed!{{end}}");
                                    ((Player)target).Die("was obliterated by a death ray");
                                }
                            }
                            else
                            {
                                resisted = true;
                            }
                        }
                        else
                        {
                            resisted = true;
                        }
                        if (resisted)
                        {
                            if (target.IsPlayer())
                            {
                                var deathDamage = (float)Math.Ceiling(target.GetAttr("maxHealth") * 0.1f);
                                target.TakeDamage(deathDamage, DamageType.True, this, "was obliterated by a death ray");
                                WorldController.Queue.SendMessage($"You take {deathDamage} damage!");
                            }
                        }
                        break;
                    case "playerBash":
                        if (HasTrait("shieldbash") && player!.GetEquipment("leftClaw") != null && player.GetEquipment("leftClaw")!.SubType == SubType.Shield)
                        {
                            if (target.StatusCheck("Stunned", "physical", 15 + Adjust("strength")))
                            {
                                target.AddCondition("Stunned", Color.White, Dice.Roll("1d3"));
                                WorldController.Queue.SendMessage($"{Utils.Capitalize(target.GetName(NameStyle.The))} is stunned by the impact!");
                            }
                        }
                        break;
                    case "Whirlwind":
                        if (target.StatusCheck("Knockback", "physical", 15 + Adjust("strength")))
                        {
                            if (KnockBack(target, 1))
                            {
                                WorldController.Queue.SendMessage($"{Utils.Capitalize(target.GetName(NameStyle.The))} is sent flying!");
                                target.AddCondition("Immobilized", Color.White, 1);
                            }
                        }
                        break;
                    case "confuse":
                        if (target.StatusCheck("Confused", "mental", 10 + Adjust("intelligence")))
                        {
                            target.AddCondition("Confused", Color.White, Dice.Roll("1d4+4"));
                            if (target.IsPlayer())
                                WorldController.Queue.SendMessage("You are confused!");
                        }
                        else
                        {
                            if (target.IsPlayer())
                                WorldController.Queue.SendMessage("You retain your sanity!");
                            if (target.AffixRank("seaAegis") > 0)
                            {
                                target.AddCondition("Metal", Color.White, 10, true, 2);
                            }
                        }
                        break;
                    case "paralyze":
                        if (target.StatusCheck("Paralyzed", "physical", 10 + Adjust("willpower")))
                        {
                            target.AddCondition("Paralyzed", Color.White, Dice.Roll("1d4+1"));
                            if (target.IsPlayer())
                                WorldController.Queue.SendMessage("You are paralyzed!");
                        }
                        else if (target.AffixRank("seaAegis") > 0)
                        {
                            target.AddCondition("Metal", Color.White, 10, true, 2);
                        }
                        break;
                    case "polyStatus":
                        var statuses = new List<string>();
                        if (!target.HasTrait("resistMind"))
                        {
                            statuses.Add("Confused");
                            statuses.Add("Stunned");
                        }
                        if (!target.HasTrait("resistBody"))
                        {
                            statuses.Add("Poisoned");
                            statuses.Add("Paralyzed");
                        }
                        if(!statuses.Any())
                        {
                            statuses.Add("Confused");
                            statuses.Add("Stunned");
                            statuses.Add("Poisoned");
                            statuses.Add("Paralyzed");
                        }

                        var status = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(statuses);
                        var statusSuccess = false;
                        switch(status)
                        {
                            case "Confused":
                                if(target.StatusCheck("Confused", "mental", 15 + Adjust("willpower")))
                                {
                                    statusSuccess = true;
                                    target.AddCondition("Confused", Color.White, Dice.Roll("1d6+3"));
                                    WorldController.Queue.SendMessage("You are confused!");
                                }
                                break;
                            case "Stunned":
                                if (target.StatusCheck("Stunned", "mental", 15 + Adjust("willpower")))
                                {
                                    statusSuccess = true;
                                    target.AddCondition("Stunned", Color.White, Dice.Roll("1d3+1"));
                                    WorldController.Queue.SendMessage("You are stunned!");
                                }
                                break;
                            case "Poisoned":
                                if (target.StatusCheck("Poisoned", "physical", 15 + Adjust("willpower")))
                                {
                                    statusSuccess = true;
                                    target.AddCondition("Poisoned", Color.White, Dice.Roll("1d10+10"));
                                    WorldController.Queue.SendMessage("You are poisoned!");
                                }
                                break;
                            case "Paralyzed":
                                if (target.StatusCheck("Paralyzed", "physical", 15 + Adjust("willpower")))
                                {
                                    statusSuccess = true;
                                    target.AddCondition("Paralyzed", Color.White, Dice.Roll("1d3+1"));
                                    WorldController.Queue.SendMessage("You are paralyzed!");
                                }
                                break;
                        }
                        if(!statusSuccess)
                        {
                            WorldController.Queue.SendMessage("You resist!");
                            if (target.AffixRank("seaAegis") > 0)
                            {
                                target.AddCondition("Metal", Color.White, 10, true, 2);
                            }
                        }
                        break;
                    case "magneticBlast":
                        var magneticGear = targetPlayer!.Equipment.Values.Where(e => e.Material == "iron" || e.Material == "coralium").ToList();
                        if (magneticGear.Count > 0)
                        {
                            if (target.StatusCheck("Stunned", "physical", 15 + Adjust("willpower")))
                            {
                                target.AddCondition("Stunned", Color.White, Dice.Roll("1d3") + magneticGear.Count * 2);
                                if (target.IsPlayer())
                                    WorldController.Queue.SendMessage("You are stunned!");
                            }
                            else if (target.AffixRank("seaAegis") > 0)
                            {
                                target.AddCondition("Metal", Color.White, 10, true, 2);
                            }
                        }
                        break;
                }
            }

            if (!target.IsPlayer())
            {
                float healthRatio = target.GetAttr("health") / target.GetAttr("maxHealth");
                Color color = new Color((1 - healthRatio) * 1, healthRatio * 1, 0);
                Map!.QueueTileEntityEffect(target, color);
            }
        }

        public bool KnockBack(Entity target, int distance = 1)
        {
            var vector = target.Position - Position;
            Point destination = target.Position;
            for (int i = 0; i < distance; i++)
            {
                var nextPoint = destination + vector;
                var tile = Map!.GetTile(nextPoint);
                if (tile == null || !tile.IsEmpty())
                {
                    break;
                }
                destination = nextPoint;
            }

            if (destination != target.Position)
            {
                target.Position = destination;
                return true;
            }

            return false;
        }

        public void OnMiss(Entity target)
        {
            if(target.IsPlayer())
            {
                if (target.Moved)
                {
                    int dancer = target.PerkLevel("dancer");
                    if(dancer > 0)
                    {
                        int chance = dancer * 6;
                        if (dancer == 3) chance = 20;

                        if(Dice.Roll("1d20") <= chance)
                        {
                            target.AddCondition("Blur", Color.White, 10);
                        }
                    }
                }
            }
        }

        public void OnHit(Entity target, Ability? ability, int damage)
        {
            var player = IsPlayer() ? (Player)this : null;
            Item? weapon = null;
            var isThrow = ability != null && ability.Type == AbilityType.Ranged;

            if (player != null)
            {
                target.Touched = true;

                if (isThrow)
                {
                    weapon = player.GetEquipment(player.GetNextQuiver());
                }
                else if (ability != null && ability.Name == "playerBash")
                {
                    weapon = player.GetEquipment("leftClaw");
                }
                else
                {
                    weapon = player.GetEquipment("rightClaw");
                }
            }

            if (weapon != null && IsPlayer())
            {
                if (weapon.BreakCheck(isThrow, player!.PlayerClass == PlayerClass.Spearfisher))
                {
                    WorldController.Queue.SendMessage($"Your {weapon.ShortName(NameStyle.Plain, NameDetail.Normal, false, false, true)} breaks!");
                    if (isThrow)
                    {
                        player.Equipment.Remove(player.GetNextQuiver());
                        SaveFastTraits();
                    }
                    else
                    {
                        player.Equipment.Remove("rightClaw");
                        SaveFastTraits();
                    }
                }

                if (weapon.HasAffix("energizing") && Dice.Roll("1d20") <= 10)
                {
                    SetAttr("energy", Math.Min(GetAttr("maxEnergy"), GetAttr("energy") + weapon.AffixRank("energizing")));
                }
            }

            var targetPlayer = target.IsPlayer() ? (Player)target : null;

            if (targetPlayer != null)
            {
                var offhand = targetPlayer.Equipment.FirstOrDefault(e => e.Value.Type == ItemType.Offhand);
                if (offhand.Value != null)
                {
                    if (offhand.Value.HasTrait("brittle"))
                    {
                        // Chance to break
                        if (offhand.Value.BreakCheck())
                        {
                            WorldController.Queue.SendMessage($"Your {offhand.Value.ShortName(NameStyle.Plain, NameDetail.Normal, false, false, true)} breaks!");
                            targetPlayer.Equipment.Remove(offhand.Key);
                            SaveFastTraits();
                        }
                    }
                }

                var targetHidden = target.Conditions.FirstOrDefault(c => c.Name == "Hidden");
                if (targetHidden != null)
                {
                    target.Conditions.Remove(targetHidden);
                    WorldController.Queue.SendMessage($"You are no longer hidden.");
                }
            }

            if ((target.HasTrait("feedback") || (target.PerkLevel("bristling") > 0 && target.ConditionStacks("Metal") > 0)) && 
                (ability == null || ability.Type == AbilityType.Melee) && Dice.Roll("1d20") <= 10)
            {
                var level = target.GetAttr("level");
                int feedbackDamage = 0;
                if(target.AffixRank("feedback") > 0)
                {
                    feedbackDamage = target.AffixRank("feedback") * 2;
                }
                if(target.PerkLevel("bristling") > 0)
                {
                    feedbackDamage += target.ConditionStacks("Metal") * target.PerkLevel("bristling");
                }
                feedbackDamage = Math.Min(damage, Math.Max(1, feedbackDamage));

                TakeDamage(feedbackDamage, DamageType.True, this, "died of feedback damage");
                if (IsPlayer())
                {
                    WorldController.Queue.SendMessage($"You take {feedbackDamage} damage in return!");
                }
                else
                {
                    if (target.IsDead())
                    {
                        WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} takes {feedbackDamage} damage in return, and dies!");
                        OnKill(target, feedbackDamage, DamageType.True);
                    }
                    else
                    {
                        WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} takes {feedbackDamage} damage in return!");
                    }
                }
            }

            if (target.AffixRank("brineplate") > 0 && (ability == null || ability.Type == AbilityType.Melee) && !HasTrait("ignoreStun") && Dice.Roll("1d20") <= 5)
            {
                WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} is stunned in return!");
                AddCondition("Stunned", Color.White, 2);
            }
            if (HasTrait("cleave"))
            {
                if (weapon != null && weapon.HasTrait("twoHanded") && ability == null)
                {
                    var adjacentTiles = Map!.GetAdjacentTiles(Position);
                    var newTargets = new List<Entity>();
                    foreach (var tile in adjacentTiles.Values)
                    {
                        var entity = tile.Occupant();
                        if (entity != null && entity != target)
                        {
                            if (IsHostile(entity))
                            {
                                newTargets.Add(entity);
                            }
                        }
                    }

                    if (newTargets.Any())
                    {
                        var newTarget = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(newTargets);

                        if (newTarget != null)
                        {
                            var cleave = AbilityFactory.NewAbility("cleave");
                            Attack(newTarget, cleave);
                        }
                    }
                }
            }

            if (PerkLevel("wrath") > 0 && ability == null)
            {
                int wrathChance = ConditionStacks("Might") * 4;
                if (Dice.Roll("1d20") <= wrathChance)
                {
                    var adjacentTiles = Map!.GetAdjacentTiles(Position);
                    var newTargets = new List<Entity>();
                    foreach (var tile in adjacentTiles.Values)
                    {
                        var entity = tile.Occupant();
                        if (entity != null && entity != target)
                        {
                            if (IsHostile(entity))
                            {
                                newTargets.Add(entity);
                            }
                        }
                    }

                    if (newTargets.Any())
                    {
                        var newTarget = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(newTargets);

                        if (newTarget != null)
                        {
                            var wrath = AbilityFactory.NewAbility("wrath");
                            Attack(newTarget, wrath);
                        }
                    }
                }
            }
        }

        public void Flee(Entity attacker)
        {
            // Try to run away
            WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} starts to panic!");
            State = EntityState.Flee;
            Target = attacker;
            Patience = Dice.Roll("4d10");

            // Remove Coward so it will only run away once
            Traits.Remove("coward");
            SaveFastTraits();

            if (HasTrait("selfEviscerate") && Dice.Roll("1d20") < 16)
            {
                // Jettison tail to escape
                WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} leaves part of its body behind to escape!");
                var corpse = Corpse;
                if (corpse != null)
                {
                    corpse.Position = Position;
                    Map!.AddObject(corpse);
                    Corpse = null;
                }
                Blink(Dice.Roll("1d2+1"));
            }

            if (HasTrait("ink") && Dice.Roll("1d20") < 14)
            {
                // Create ink cloud
                WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} emits a cloud of ink!");
                int radius = Name == "giant octopus" ? 5 : 3;
                EmitSubstance(Substance.Ink, radius);
                Blink(Dice.Roll("1d2+1"));
            }

            if (HasTrait("slime") && Dice.Roll("1d20") < 14)
            {
                // Create slime cloud
                WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"{Utils.Capitalize(GetName(NameStyle.The))} emits a cloud of slime!");
                int radius = Name == "great hagfish" ? 5 : 3;
                EmitSubstance(Substance.Slime, radius);
                Blink(Dice.Roll("1d2+1"));
            }
        }

        public virtual int GetMaxHealth()
        {
            float level = GetAttr("level");
            float toughness = GetAttr("toughness");
            float multiplier = Attributes.ContainsKey("healthMultiplier") ? GetAttr("healthMultiplier") : 1;

            if (HasTrait("elite"))
            {
                multiplier = Math.Max(multiplier, 4);
            }

            float maxHealth = (0.4f + 0.1f * toughness) * (level * 1.25f + 5) * multiplier;

            if (WorldController.Depth > 5)
                maxHealth *= 1.33f;

            if (WorldController.Depth > 7 && !IsPlayer())
            {
                maxHealth *= 1 + 0.1f * (WorldController.Depth - 7);
            }

            if (HasTrait("boss"))
            {
                maxHealth *= 1.25f;
            }

            if (HasTrait("elite"))
            {
                maxHealth *= 2.25f;
            }

            return Math.Max(1, (int)Math.Floor(maxHealth));
        }

        public virtual int GetMaxEnergy()
        {
            return 0;
        }

        public virtual int Guard()
        {
            float level = GetAttr("level");
            float toughness = GetAttr("toughness");
            float guard = toughness / 1.8f + (0.30f + 0.06f * toughness) * level - 2;

            var conditions = GetConditions();

            if (conditions.Any(c => c.Name.Equals("Puffed"))) guard += 1;

            if (HasTrait("elite")) guard++;

            if(HasTrait("guardUp"))
            {
                guard += level / 5;
            }

            return Math.Max(0, (int)Math.Floor(guard));
        }

        public virtual int MagicResistance()
        {
            return 0;
        }

        public int BasePhysicalDamage()
        {
            float level = GetAttr("level");
            float strength = GetAttr("strength");

            float damage = level * (0.30f + 0.06f * strength) * (1 + level / 120);

            if (WorldController.Depth > 7 && !IsPlayer())
            {
                damage *= 1 + 0.1f * (WorldController.Depth - 7);
            }

            if ((HasTrait("boss") || HasTrait("boss")) && level > 5)
            {
                damage += (level - 5) / 2;
            }

            if (level > 20)
            {
                damage *= 1 + 0.02f * level;
            }

            return (int)Math.Floor(damage);
        }

        public int BaseMagicDamage()
        {
            float level = GetAttr("level");
            float willpower = GetAttr("willpower");

            float damage = level * (0.30f + 0.06f * willpower) * (1 + level / 100);

            if (WorldController.Depth > 7 && !IsPlayer())
            {
                damage *= 1 + 0.1f * (WorldController.Depth - 7);
            }

            if((HasTrait("boss") || HasTrait("boss")) && level > 5)
            {
                damage += (level - 5) / 2;
            }

            if (level > 20)
            {
                damage *= 1 + 0.02f * level;
            }

            return (int)Math.Floor(damage);
        }

        public int DamageDiceCount(string attributeName)
        {
            float level = GetAttr("level");
            float attribute = GetAttr(attributeName);
            int diceCount = (int)Math.Ceiling(level / 10);

            return diceCount;
        }

        public int DamageDiceSides(string attributeName)
        {
            float level = GetAttr("level");
            float attribute = GetAttr(attributeName);

            var fauxMolt = Math.Floor(level / 6);
            bool evenMolt = fauxMolt % 2 == 0;

            int diceSides = 1;
            switch (attribute)
            {
                case 1:
                    diceSides = evenMolt ? 3 : 4;
                    break;

                case 2:
                    diceSides = evenMolt ? 4 : 5;
                    break;

                case 3:
                    diceSides = evenMolt ? 5 : 7;
                    break;

                case 4:
                    diceSides = evenMolt ? 6 : 8;
                    break;

                case 5:
                    diceSides = evenMolt ? 7 : 10;
                    break;

                case 6:
                    diceSides = evenMolt ? 8 : 11;
                    break;

                case 7:
                    diceSides = evenMolt ? 9 : 13;
                    break;
            }
            return diceSides;
        }

        public virtual int Deflect()
        {
            var level = GetAttr("level");
            var dexterity = GetAttr("dexterity");

            var deflect = dexterity + level / 2.5 + 5;

            var conditions = GetConditions();

            if (HasTrait("teamwork"))
            {
                var adjacentTiles = Map!.GetAdjacentTiles(Position);
                if (adjacentTiles.Values.Any(t => t.Occupant() != null && t.Occupant()!.Name == Name))
                {
                    deflect += 4;
                }
            }

            if (conditions.Any(c => c.Name == "shrimplingSong"))
            {
                deflect += 4;
            }

            if (WorldController.Depth > 7 && !IsPlayer())
            {
                deflect += 2 * (WorldController.Depth - 7);
            }

            if(HasTrait("deflectUp"))
            {
                deflect += 5;
            }

            return (int)Math.Floor(deflect);
        }

        public virtual int Adjust(string attrName)
        {
            var attr = GetAttr(attrName);
            var level = GetAttr("level");
            return (int)Math.Ceiling(attr + level / 6);
        }

        // Calculated damage formula, returns a dice expression
        public virtual string GetDamage(Ability? ability = null, Entity? target = null, bool info = false, Item? weapon = null)
        {
            bool magic = false;
            if (ability != null) magic = ability.Type == AbilityType.Magic;
            int baseDamage = magic ? BaseMagicDamage() : BasePhysicalDamage();

            int diceSides = DamageDiceSides(magic ? "willpower" : "strength");
            int diceCount = DamageDiceCount(magic ? "willpower" : "strength");

            if (ability != null)
            {
                switch (ability.Name)
                {
                    case "sting":
                        diceSides = 2;
                        break;
                    case "bash":
                    case "powerattack":
                    case "shock":
                        diceSides += 2;
                        diceCount++;
                        break;
                    case "heatBolt":
                    case "coldBolt":
                    case "saltBolt":
                        diceSides = 6;
                        diceCount++;
                        break;
                    case "heatBreath":
                    case "coldBreath":
                    case "saltBreath":
                    case "shockBreath":
                        diceSides += 2;
                        diceCount += 2;
                        break;
                    case "drainStrength":
                    case "drainVitality":
                    case "drainToughness":
                    case "drainDexterity":
                    case "drainWillpower":
                    case "drainIntelligence":
                    case "drainPerception":
                    case "drainStats":
                        diceSides = 1;
                        baseDamage = 0;
                        break;
                    case "confuse":
                    case "paralyze":
                    case "polyStatus":
                    case "deathAttack":
                    case "deathRay":
                        return "0";
                    case "magneticBlast":
                        diceSides += 4;
                        var targetPlayer = (Player)target!;
                        var magneticGear = targetPlayer.Equipment.Values.Where(e => e.Material == "iron" || e.Material == "coralium" || e.Material == "pelagium");
                        diceCount = 1 + magneticGear.Count() * 2;
                        break;
                }
            }

            if (HasCondition("Puffed")) baseDamage += 1;

            if (HasCondition("Poisoned"))
            {
                baseDamage = (int)Math.Floor(baseDamage * 0.8f);
            }

            baseDamage += ConditionStacks("hate") * 2;

            if (baseDamage > 0)
            {
                return $"{baseDamage}+{diceCount}d{diceSides}";
            }
            else if (baseDamage < 0)
            {
                return $"{diceCount}d{diceSides}{baseDamage}";
            }
            else
            {
                return $"{diceCount}d{diceSides}";
            }
        }

        public string GetHitString(Ability? ability, DamageType damageType, Entity target, bool critical = false)
        {
            string targetString = target.IsPlayer() ? "you" : $"{target.GetName(NameStyle.The)}";
            string hitString = string.Empty;

            var player = IsPlayer() ? (Player)this : null;

            if (ability != null)
            {
                switch (ability.Name)
                {
                    case "throw":
                    case "retrieve":
                    case "ricochet":
                        var spear = player!.GetEquipment(player.GetNextQuiver());
                        hitString = $"throw {spear!.ShortName(NameStyle.The)} at {targetString}";
                        break;
                    case "playerBash":
                        var offhand = player!.GetEquipment("leftClaw");
                        if (offhand == null || offhand.SubType != SubType.Shield)
                        {
                            hitString = $"bash {targetString} with your claw";
                        }
                        else
                        {
                            hitString = $"bash {targetString} with your {offhand.ShortName()}";
                        }
                        break;
                    case "rangedAttack":
                        hitString = $"shoots {targetString}";
                        break;
                    case "sting":
                        hitString = $"stings {targetString}";
                        break;
                    case "hook":
                        hitString = $"bites {targetString}";
                        break;
                    case "grab":
                        hitString = $"bites {targetString}";
                        break;
                    case "bash":
                        hitString = $"bashes {targetString} with great force";
                        break;
                    case "piercingAttack":
                        hitString = target.IsPlayer() ? $"pierces your armor and hits you" : $"pierces the {targetString}'s armor and hits it";
                        break;
                    case "shock":
                        hitString = $"shocks {targetString}";
                        break;
                    case "heatBolt":
                        hitString = $"shoots {targetString} with a bolt of boiling heat";
                        break;
                    case "coldBolt":
                        hitString = $"shoots {targetString} with a bolt of freezing cold";
                        break;
                    case "saltBolt":
                        hitString = $"shoots {targetString} with a saline bolt";
                        break;
                    case "heatBreath":
                        hitString = $"hits {targetString} with boiling breath";
                        break;
                    case "coldBreath":
                        hitString = $"hits {targetString} with freezing breath";
                        break;
                    case "saltBreath":
                        hitString = $"hits {targetString} with saline breath";
                        break;
                    case "shockBreath":
                        hitString = $"hits {targetString} with a storm of lightning";
                        break;
                    case "drainStrength":
                    case "drainVitality":
                    case "drainToughness":
                    case "drainDexterity":
                    case "drainWillpower":
                    case "drainIntelligence":
                    case "drainPerception":
                    case "drainStats":
                    case "paralyze":
                        hitString = $"touches {targetString}";
                        break;
                    case "drainLife":
                        hitString = $"bites {targetString}";
                        break;
                    case "pistol":
                        hitString = $"punches {targetString} with incredible speed";
                        break;
                    case "deathAttack":
                        hitString = $"opens its cavernous maw";
                        break;
                    case "deathRay":
                        hitString = $"fires a death ray at {targetString}";
                        break;
                    case "confuse":
                        hitString = $"mentally assaults {targetString}";
                        break;
                    case "polyStatus":
                        hitString = $"invokes ancient magic";
                        break;
                    case "magneticBlast":
                        hitString = $"fires a magnetic blast at {targetString}";
                        break;
                    default:
                        if (IsPlayer())
                        {
                            hitString = $"hit {targetString}";
                        }
                        else
                        {
                            hitString = $"hits {targetString}";
                        }
                        break;
                }
            }

            if (string.IsNullOrEmpty(hitString))
            {
                if (player != null)
                {
                    switch (damageType)
                    {
                        case DamageType.Heat:
                            hitString = $"sear {targetString}";
                            break;
                        case DamageType.Cold:
                            hitString = $"freeze {targetString}";
                            break;
                        case DamageType.Shock:
                            hitString = $"shock {targetString}";
                            break;
                        case DamageType.Salt:
                            hitString = $"wither {targetString}";
                            break;
                        default:
                            hitString = $"hit {targetString}";
                            break;
                    }

                    var weapon = player.GetEquipment("rightClaw");
                    if (weapon != null)
                    {
                        var slay = weapon.GetAffixes().FirstOrDefault(a => a.ID == "slay");
                        if(slay != null)
                        {
                            if (slay.Option == "shrimplings" && target.Family == "shrimp")
                            {
                                hitString = $"smite {targetString}";
                            }
                            else if (slay.Option == "lobsters" && target.Family == "lobster")
                            {
                                hitString = $"smite {targetString}";
                            }
                            else if (slay.Option == "crabs" && target.Family == "crab")
                            {
                                hitString = $"smite {targetString}";
                            }
                            else if (slay.Option == "sharks" && target.Family == "shark")
                            {
                                hitString = $"smite {targetString}";
                            }
                            else if (slay.Option == "fish" && (target.Family == "smallfish" || target.Family == "largefish"))
                            {
                                hitString = $"smite {targetString}";
                            }
                            else if (slay.Option == "dragons" && target.Family == "dragon")
                            {
                                hitString = $"smite {targetString}";
                            }
                            else if (slay.Option == "undead" && target.HasTrait("undead"))
                            {
                                hitString = $"smite {targetString}";
                            }
                        }
                    }
                    if (critical) hitString = "critically " + hitString;

                    float effectiveness = GetEffectiveness(damageType);
                    if (effectiveness > 1) hitString = "brutally " + hitString;

                }
                else if (!string.IsNullOrEmpty(AttackVerb))
                {
                    hitString = critical ? $"critically {AttackVerb} {targetString}" : $"{AttackVerb} {targetString}";
                }
                else
                {
                    hitString = critical ? $"critically hits {targetString}" : $"hits {targetString}";
                }
            }

            return hitString;
        }

        public float GetEffectiveness(DamageType damageType)
        {

            float effectiveness = 1;
            bool resistanceCapped = true;

            switch (damageType)
            {
                case DamageType.Heat:
                    if (HasTrait("weakHeat")) effectiveness += 0.5f;
                    if (HasCondition("Resist Elements")) effectiveness -= 0.5f;
                    if (HasTrait("resistHeat")) effectiveness -= 0.5f;
                    if (AffixRank("elementalResist", "heat") > 0) effectiveness -= AffixRank("elementalResist", "heat") * 0.1f + 0.2f;
                    if (HasTrait("immuneHeat"))
                    {
                        effectiveness = 0;
                        resistanceCapped = false;
                    }
                    break;
                case DamageType.Cold:
                    if (HasTrait("weakCold")) effectiveness += 0.5f;
                    if (HasCondition("Resist Elements")) effectiveness -= 0.5f;
                    if (HasTrait("resistCold")) effectiveness -= 0.5f;
                    if (AffixRank("elementalResist", "cold") > 0) effectiveness -= AffixRank("elementalResist", "cold") * 0.1f + 0.2f;
                    if (HasTrait("immuneCold"))
                    {
                        effectiveness = 0;
                        resistanceCapped = false;
                    }
                    break;
                case DamageType.Shock:
                    if (HasTrait("weakShock")) effectiveness += 0.5f;
                    if (HasTrait("resistShock")) effectiveness -= 0.5f;
                    if (AffixRank("elementalResist", "shock") > 0) effectiveness -= AffixRank("elementalResist", "shock") * 0.1f + 0.2f;
                    if (HasTrait("immuneShock"))
                    {
                        effectiveness = 0;
                        resistanceCapped = false;
                    }
                    break;
                case DamageType.Salt:
                    if (HasTrait("weakSalt")) effectiveness += 0.5f;
                    if (HasTrait("resistSalt")) effectiveness -= 0.5f;
                    if (AffixRank("elementalResist", "salt") > 0) effectiveness -= AffixRank("elementalResist", "salt") * 0.1f + 0.2f;
                    if (HasTrait("immuneSalt"))
                    {
                        effectiveness = 0;
                        resistanceCapped = false;
                    }
                    break;
                case DamageType.Physical:
                    if (HasTrait("resistPhysical")) effectiveness -= 0.6f;
                    if (HasTrait("hardShell")) effectiveness -= 1.0f;
                    break;
            }

            if (effectiveness < 0.2f && resistanceCapped)
            {
                effectiveness = 0.2f;
            }

            return effectiveness;
        }

        public DamageType GetDamageType(Ability? ability, Item? weapon = null)
        {
            var damageType = DamageType.Physical;
            var abilityName = ability == null ? string.Empty : ability.Name;
            switch (abilityName)
            {
                case "shock":
                case "shockBurst":
                case "Lightning Bolt":
                case "Thunder Spear":
                    damageType = DamageType.Shock;
                    break;
                case "heatBolt":
                case "heatBreath":
                case "Heat Ray":
                case "Heat Burst":
                case "Steam Blast":
                case "Power Rush 2":
                    damageType = DamageType.Heat;
                    break;
                case "coldBolt":
                case "coldBreath":
                case "Cold Ray":
                case "Ice Burst":
                case "Glacial Prison":
                case "Frost Nova":
                    damageType = DamageType.Cold;
                    break;
                case "saltBolt":
                case "saltBreath":
                case "Salt Ray":
                case "Saline Burst":
                case "Saline Shock":
                    damageType = DamageType.Salt;
                    break;
                case "magneticBlast":
                case "Abyssal Rift":
                    damageType = DamageType.True;
                    break;
                default:
                    var traits = new HashSet<string>(Traits);
                    if (IsPlayer())
                    {
                        var checkSlots = new List<string> { "shell", "face", "jewelry1", "jewelry2" };
                        foreach (var slot in checkSlots)
                        {
                            var item = ((Player)this).GetEquipment(slot);
                            if (item != null)
                            {
                                foreach (var affix in item.GetAffixes())
                                {
                                    traits.Add(affix.ID);
                                    if(affix.ID == "elementalDamage")
                                    {
                                        switch(affix.Option)
                                        {
                                            case "heat":
                                                damageType = DamageType.Heat;
                                                break;
                                            case "cold":
                                                damageType = DamageType.Cold;
                                                break;
                                            case "shock":
                                                damageType = DamageType.Shock;
                                                break;
                                            case "salt":
                                                damageType = DamageType.Salt;
                                                break;
                                        }
                                    }
                                }
                            }
                        }
                    }

                    if(damageType == DamageType.Physical)
                    {
                        if (traits.Contains("coldDamage"))
                            damageType = DamageType.Cold;
                        else if (traits.Contains("heatDamage"))
                            damageType = DamageType.Heat;
                        else if (traits.Contains("saltDamage"))
                            damageType = DamageType.Salt;
                        else if (traits.Contains("shockDamage"))
                            damageType = DamageType.Shock;
                    }
                    break;
            }

            return damageType;
        }

        // Calculated accuracy formula for basic melee attack
        public virtual int GetAccuracy(Ability? ability = null, Entity? target = null)
        {
            var level = GetAttr("level");
            var attribute = (ability != null && ability.Type == AbilityType.Magic) ? Adjust("intelligence") : Adjust("dexterity");

            var accuracyBonus = attribute - 1 + level / 1.8f;

            var conditions = GetConditions();

            if (HasTrait("teamwork"))
            {
                var adjacentTiles = Map!.GetAdjacentTiles(Position);
                if (adjacentTiles.Values.Any(t => t.Occupant() != null && t.Occupant()!.Name == Name))
                {
                    accuracyBonus += 2;
                }
            }

            if (conditions.Any(c => c.Name.Equals("Stunned")))
            {
                accuracyBonus -= 5;
            }

            if (conditions.Any(c => c.Name.Equals("Stand Ground")))
            {
                accuracyBonus += 4;
            }

            if (conditions.Any(c => c.Name.Equals("shrimplingSong")))
            {
                accuracyBonus += 4;
            }

            if (conditions.Any(c => c.Name.Equals("Poisoned")))
            {
                accuracyBonus -= 2;
            }

            if (conditions.Any(c => c.Name.Equals("Blind")))
            {
                accuracyBonus -= 5;
            }

            if (WorldController.Depth > 7 && !IsPlayer())
            {
                accuracyBonus += 2 * (WorldController.Depth - 7);
            }

            if (HasTrait("boss"))
            {
                accuracyBonus += 4;
            }

            if (HasTrait("elite"))
            {
                accuracyBonus += 2;
            }

            accuracyBonus += ConditionStacks("hate");

            return (int)Math.Floor(accuracyBonus);
        }

        public virtual int CriticalChance()
        {
            int perception = (int)GetAttr("perception");
            int critChance = 2 + perception;

            if(HasTrait("critUp"))
            {
                critChance += 7;
            }

            return critChance;
        }

        public virtual int SightRadius()
        {
            int perA = Adjust("perception");

            var sightRange = WorldController.CurrentDungeon!.Light + perA;

            if(Map!.Traits.Contains("dark"))
            {
                sightRange = Math.Min(sightRange - 2.5f, -1);
            }

            if(HasCondition("Blind"))
            {
                sightRange = Math.Min(sightRange, 2);
            }

            return (int)sightRange;
        }

        public virtual int Speed()
        {
            int speed = (int)GetAttr("baseSpeed");

            if (HasTrait("speedUp"))
                speed += 10;
            if (HasCondition("Slowed"))
                speed = (int)Math.Ceiling(speed * 0.7f);

            if (WorldController.Depth > 7 && !IsPlayer())
            {
                speed += 5 * (WorldController.Depth - 7);
            }

            return speed;
        }

        public HashSet<Condition> GetConditions()
        {
            var conditions = new HashSet<Condition>();

            foreach (var condition in Conditions)
            {
                conditions.Add(condition);
            }

            if (IsPlayer())
            {
                // Add hunger and weight
                var satiation = Attributes.ContainsKey("satiation") ? GetAttr("satiation") : 1000;
                if (satiation == 0)
                {
                    conditions.Add(new Condition("Starving", Color.Red));
                }
                else if (satiation <= 250)
                {
                    conditions.Add(new Condition("Hungry!", Color.Yellow));
                }
                else if (satiation <= 500)
                {
                    conditions.Add(new Condition("Hungry", Color.White));
                }
                else if (satiation > 2500)
                {
                    conditions.Add(new Condition("Full", Color.White));
                }
                else if (satiation > 1500)
                {
                    conditions.Add(new Condition("Satiated", Color.White));
                }

                var weightClass = ((Player)this).WeightClass();
                if (weightClass == WeightClass.Burdened)
                {
                    conditions.Add(new Condition("Burdened", Color.White));
                }
                else if (weightClass == WeightClass.Overburdened)
                {
                    conditions.Add(new Condition("Overburdened", Color.White));
                }
                else if (weightClass == WeightClass.Crushed)
                {
                    conditions.Add(new Condition("Overburdened!", Color.Yellow));
                }

                var levelCap = (GetAttr("molt") + 1) * 6;
                if (GetAttr("level") == levelCap && GetAttr("molt") < 4)
                {
                    conditions.Add(new Condition("Molt Ready", Color.White));
                }

                if (GetAttr("level") == levelCap - 6 && GetAttr("experience") <= ((Player)this).ToNextLevel() * (WorldController.Depth >= 5 ? 0.5 : 0.3)
                    && !conditions.Any(c => c.Name == "Paper Shell"))
                {
                    conditions.Add(new Condition("Paper Shell", Color.White));
                }
            }
            return conditions;
        }

        public bool HasCondition(string conditionName)
        {
            return GetConditions().Any(c => c.Name.ToLower() == conditionName.ToLower());
        }

        public int ConditionStacks(string conditionName)
        {
            var condition = GetConditions().FirstOrDefault(c => c.Name.ToLower() == conditionName.ToLower());
            if (condition == null) return 0;
            return condition.Stacks;
        }

        public static int GetEffectiveDamage(float baseDamage, DamageType damageType, Entity target, bool critical = false, Ability? ability = null, Entity? attacker = null)
        {
            var damage = baseDamage;

            var ignoreGuard = false;
            if (ability != null)
            {
                switch (ability.Name)
                {
                    case "piercingAttack":
                        ignoreGuard = true;
                        break;
                }
            }

            if (damageType == DamageType.True)
                ignoreGuard = true;

            if (attacker != null)
            {
                if (attacker.IsPlayer())
                {
                    int daggerExpert = attacker.PerkLevel("daggerExpert");
                    if(daggerExpert > 1 && Dice.Roll("1d20") <= (daggerExpert - 1) * 6)
                    {
                        ignoreGuard = true;
                    }

                    if(critical)
                    {
                        damage *= 2 + 0.3f * attacker.PerkLevel("lethalHunter");
                    }

                    if (attacker.AffixRank("light") > 0)
                    {
                        damage *= 0.8f;
                    }

                    if (attacker.AffixRank("heavy") > 0)
                    {
                        damage *= 1.3f;
                    }
                }
                else
                {
                    if (critical)
                    {
                        damage *= 1.5f;
                    }
                }
            }

            if (!ignoreGuard)
            {
                var guard = target.Guard();
                if (damageType != DamageType.Physical)
                {
                    // Guard is half-effective against non-physical damage
                    guard = (int)Math.Floor(guard * 0.5f);
                }
                damage = Math.Max(damage * 0.2f, damage - target.Guard());
            }

            var effectiveness = target.GetEffectiveness(damageType);
            damage *= effectiveness;

            if (ability != null && ability.Type == AbilityType.Magic)
            {
                damage = Math.Max(damage * 0.2f, damage - target.MagicResistance());
            }

            if(ability!= null && ability.Name.ToLower().Contains("breath") && target.AffixRank("wyrmgaze") > 0)
            {
                damage *= 0.5f;
            }
            if (target.HasCondition("Revived"))
            {
                damage = 0;
            }

            if (damage <= 0 && effectiveness > 0)
                damage = Dice.Roll("1d2-1");

            return (int)Math.Ceiling(damage);
        }

        public void TakeDamage(float damage, DamageType damageType, Entity? attacker, string deathSource)
        {
            if (damage <= 0) return;

            if (IsPlayer()) ((Player)this).Alerted = true;

            RestTime = 0;

            var oldHealth = GetAttr("health");
            SetAttr("health", GetAttr("health") - damage);

            if(!IsDead())
            {
                if (damageType == DamageType.Physical && HasTrait("resistPhysical"))
                {
                    if (attacker != null && attacker.IsPlayer()) WorldController.Queue.SendMessage($"{Utils.Capitalize(GetName(NameStyle.The))} resists the physical blow.");
                    else if (IsPlayer()) WorldController.Queue.SendMessage($"You resist the physical blow.");
                }

                if (damageType == DamageType.Shock)
                {
                    if (HasTrait("immuneShock"))
                    {
                        if (attacker != null && attacker.IsPlayer()) WorldController.Queue.SendMessage($"{Utils.Capitalize(GetName(NameStyle.The))} ignores the shock.");
                        else if (IsPlayer()) WorldController.Queue.SendMessage($"You ignore the shock.");
                    }
                    else if (HasTrait("resistShock"))
                    {
                        if (attacker != null && attacker.IsPlayer()) WorldController.Queue.SendMessage($"{Utils.Capitalize(GetName(NameStyle.The))} resists the painful shock.");
                        else if (IsPlayer()) WorldController.Queue.SendMessage($"You resist the painful shock.");
                    }
                }

                if (damageType == DamageType.Heat)
                {
                    if (HasTrait("immuneHeat"))
                    {
                        if (attacker != null && attacker.IsPlayer()) WorldController.Queue.SendMessage($"{Utils.Capitalize(GetName(NameStyle.The))} ignores the heat.");
                        else if (IsPlayer()) WorldController.Queue.SendMessage($"You ignore the heat.");
                    }
                    else if (HasTrait("resistHeat"))
                    {
                        if (attacker != null && attacker.IsPlayer()) WorldController.Queue.SendMessage($"{Utils.Capitalize(GetName(NameStyle.The))} resists the heat.");
                        else if (IsPlayer()) WorldController.Queue.SendMessage($"You resist the burning heat.");
                    }
                }

                if (damageType == DamageType.Cold)
                {
                    if (HasTrait("immuneCold"))
                    {
                        if (attacker != null && attacker.IsPlayer()) WorldController.Queue.SendMessage($"{Utils.Capitalize(GetName(NameStyle.The))} ignores the cold.");
                        else if (IsPlayer()) WorldController.Queue.SendMessage($"You ignore the cold.");
                    }
                    else if (HasTrait("resistCold"))
                    {
                        if (attacker != null && attacker.IsPlayer()) WorldController.Queue.SendMessage($"{Utils.Capitalize(GetName(NameStyle.The))} resists the cold.");
                        else if (IsPlayer()) WorldController.Queue.SendMessage($"You resist the freezing cold.");
                    }
                }
            }

            if (GetAttr("health") < 0 && DEBUG_MODE && IsPlayer())
            {
                // Player can't die in debug mode
                SetAttr("health", 1);
            }

            if(GetAttr("health") <= 0 && oldHealth > GetMaxHealth() * 0.05f && AffixRank("longLiveTheQueen") > 0)
            {
                SetAttr("health", 1);
            }

            if (IsDead())
            {
                // Die
                if (!IsPlayer())
                {
                    // Drop inventory
                    foreach (var item in Inventory)
                    {
                        DropItem(item, Position, item.Quantity, true, true);
                    }

                    int corpseRoll = Dice.Roll("1d1000");
                    var rollTarget = CORPSE_RATE * GetAttr("corpseRate");
                    if (attacker != null && attacker.IsPlayer())
                    {
                        int hunterLevel = attacker.PerkLevel("carefulHunter");
                        if (hunterLevel > 0)
                        {
                            rollTarget *= 1.1f + hunterLevel * 0.1f;
                        }
                    }
                    if (corpseRoll <= rollTarget)
                    {
                        // Also drop a corpse
                        if (Corpse != null)
                        {
                            var tile = Map!.GetTile(Position);
                            var oldCorpse = tile!.Items().FirstOrDefault(i => i.Name == Corpse.Name);
                            if (oldCorpse == null)
                            {
                                Corpse.Position = Position;
                                Map!.AddObject(Corpse);
                            }
                            else
                            {
                                oldCorpse.Quantity++;
                            }
                        }
                    }
                    
                    if(Map!.Guardian == this)
                    {
                        Map.Guardian = null;
                        Map.Traits.Remove("guardian");
                        WorldController.Queue.SendMessage("\n{{orange}}The energy field trapping you here disperses.{{end}}");
                    }

                    Map!.RemoveMapObject(this);
                }
                else
                {
                    var player = (Player)this;
                    // Check for a ring of survival
                    bool survivalItem = false;
                    string survivalName = string.Empty;
                    foreach (var e in player.Equipment)
                    {
                        if (e.Value.Affixes.Any(a => a.Name == "survival"))
                        {
                            player.Equipment.Remove(e.Key);
                            SaveFastTraits();
                            survivalName = e.Value.ShortName();
                            survivalItem = true;
                            break;
                        }
                    }

                    if (survivalItem)
                    {
                        WorldController.Queue.SendMessage($"{{{{orange}}}}Your {survivalName} glows and shatters!{{{{end}}}}");
                        RecoverHealth(GetAttr("maxHealth") / 2, true);
                    }
                    else
                    {
                        // Check for survival perk
                        if (PerkLevel("survivor") > 0)
                        {
                            float ratio = 0.25f - PerkLevel("survivor") * 0.05f;
                            if (oldHealth >= 2 && oldHealth >= GetAttr("maxHealth") * ratio)
                            {

                                WorldController.Queue.SendMessage($"You refuse to yield to death!");
                                SetAttr("health", 0.5f);
                                return;
                            }
                        }
                        player.Epitaph = deathSource;
                        WorldController.UnlockAchievement("die");
                        WorldController.Queue.SendMessage("You die...\n");
                    }
                }
            }
        }

        public virtual void RecoverHealth(float healing, bool boostable = false)
        {
            var maxHealth = GetAttr("maxHealth");
            var beforeHealth = GetAttr("health");
            var afterHealth = Math.Min(beforeHealth + healing, maxHealth);

            SetAttr("health", afterHealth);
        }

        public void RecoverEnergy(float energy)
        {
            SetAttr("energy", Math.Min(GetAttr("energy") + energy, GetAttr("maxEnergy")));
        }

        public virtual int MoveWork(Point from, Point to)
        {
            float work = 1000;
            if (HasTrait("slow")) work *= 2;
            if (HasTrait("fast")) work = work * 2 / 3;
            if (HasCondition("shrimplingSong")) work *= 0.9f;

            var fromTile = Map!.GetTile(from, true);
            var toTile = Map!.GetTile(to, true);
            if (fromTile != null && toTile != null)
            {
                bool floating = HasCondition("Float");
                if (!floating && fromTile.Substance == Substance.Slime && fromTile.SubstanceAmount > 0.5 && !HasTrait("slimewalk"))
                {
                    work *= 1.5f;
                }

                if (!floating && toTile.Type == TerrainType.Kelp || toTile.Type == TerrainType.Seaweed)
                {
                    work *= 1.25f;
                }

            }

            return (int)work;
        }

        public virtual int AttackWork()
        {
            float work = 1000;
            if (HasTrait("blitz")) work *= 0.7f;
            if (HasCondition("shrimplingSong")) work *= 0.9f;

            int fencer = PerkLevel("fencer");
            int blur = ConditionStacks("blur");
            if(fencer > 0 && blur > 0)
            {
                var player = (Player)this;
                var weapon = player.Equipment["rightClaw"];
                if(weapon != null && !weapon.HasTrait("twoHanded"))
                {
                    work *= 1.0f - blur * 0.1f;
                }
            }

            return (int)work;
        }

        public virtual int PhysicalSave()
        {
            int vitA = Adjust("vitality");
            return vitA;
        }

        public virtual int MentalSave()
        {
            int intA = Adjust("intelligence");
            return intA;
        }

        public virtual int ReactionSave()
        {
            int perA = Adjust("perception");
            return perA;
        }

        public bool StatusCheck(string status, string save, int difficulty)
        {
            int resist = 0;
            switch(save)
            {
                case "mental":
                    resist = MentalSave();
                    break;
                case "physical":
                    resist = PhysicalSave();
                    break;
                case "reaction":
                    resist = ReactionSave();
                    break;
            }

            int strongMind = PerkLevel("strongMind");
            int strongConstitution = PerkLevel("strongConstitution");

            if (strongMind > 0 && (status == "Confused" || status == "Stunned"))
            {
                resist += strongMind * 2 + 2;
            }

            if (strongConstitution > 0 && (status == "Poisoned" || status == "Paralyzed"))
            {
                resist += strongConstitution * 2 + 2;
            }

            if (HasTrait("resistMind") && save == "mental")
            {
                resist += 20;
            }

            if (HasTrait("resistBody") && save == "physical")
            {
                resist += 20;
            }

            int roll = Dice.Roll("1d20") + resist;
            return roll <= difficulty;
        }

        public void AddItem(Item item)
        {
            if(item.Name == "gold")
            {
                Gold += item.Quantity;
                return;
            }

            var existingItem = Inventory.FirstOrDefault(i => i.IsSameItem(item));
            if (existingItem != null)
            {
                existingItem.Quantity += item.Quantity;
            }
            else
            {
                Inventory.Add(item.Copy());
            }
        }

        public void AddCondition(string name, Color color, int duration, bool visible = true, int stacks = 1)
        {
            if (stacks < 1) return;

            var existingCondition = Conditions.FirstOrDefault(c => c.Name == name);
            if (existingCondition == null)
            {
                var newCondition = new Condition(name, color, duration, visible);
                newCondition.Stacks = stacks;

                if(AffixRank("glory") > 0 && StackableConditions.Contains(name) && !BadConditions.Contains(name))
                {
                    newCondition.Stacks++;
                }
                
                Conditions.Add(newCondition);
            }
            else
            {
                existingCondition.Duration = Math.Max(existingCondition.Duration, duration);
                if(StackableConditions.Contains(name))
                {
                    if (name == "fortress")
                    {
                        existingCondition.Stacks = existingCondition.Stacks + stacks;
                    }
                    else
                    {
                        int maxStacks = PerkLevel("limitBreak") > 0 ? 9 : 5;
                        existingCondition.Stacks = Math.Min(existingCondition.Stacks + stacks, maxStacks);
                    }
                }
            }

            if(name == "Knit" && HasTrait("doctor"))
            {
                Conditions.RemoveWhere(c => c.Name.Equals("Poisoned"));
                Conditions.RemoveWhere(c => c.Name.Equals("Bleeding"));
                Conditions.RemoveWhere(c => c.Name.Equals("Paralyzed"));
                Conditions.RemoveWhere(c => c.Name.Equals("Stunned"));
                Conditions.RemoveWhere(c => c.Name.Equals("Confused"));
                Conditions.RemoveWhere(c => c.Name.Equals("Slowed"));
            }
        }

        public float GetRange()
        {
            float range = 4.5f;

            if (IsPlayer())
            {
                var player = (Player)this;
                if (player.PlayerClass == PlayerClass.Spearfisher)
                    range++;
                if (PerkLevel("goodAim") > 0)
                    range += 1 + PerkLevel("goodAim");
            }

            return range;
        }

        public virtual float GetAttr(string attr)
        {
            if (!Attributes.ContainsKey(attr)) return 0;

            float attribute = Attributes[attr];

            return attribute;
        }

        public void SetAttr(string attrName, float value, bool recalculate = true)
        {
            Attributes[attrName] = value;

            if (recalculate)
            {
                switch (attrName)
                {
                    case "level":
                        SetAttr("maxHealth", GetMaxHealth());
                        SetAttr("maxEnergy", GetMaxEnergy());
                        break;
                    case "toughness":
                    case "healthMultiplier":
                        SetAttr("maxHealth", GetMaxHealth());
                        break;
                    case "willpower":
                        SetAttr("maxEnergy", GetMaxEnergy());
                        break;
                    case "maxHealth":
                        SetAttr("health", Math.Min(GetAttr("health"), GetAttr("maxHealth")));
                        break;
                    case "maxEnergy":
                        SetAttr("energy", Math.Min(GetAttr("energy"), GetAttr("maxEnergy")));
                        break;
                }
            }

            if (AttributeNames.Contains(attrName))
            {
                Attributes[attrName] = Math.Min(Math.Max(value, 1), 30);
            }
        }

        public override bool IsPlayer()
        {
            return false;
        }

        public void TargetPlayer()
        {
            Target = WorldController.Player;
            Destination = null;
            State = EntityState.Hunt;
            var walkabilityView = Map!.GetWalkabilityView(HasTrait("phasing"), false);
            var astar = new AStar(walkabilityView, Distance.Chebyshev);
            Path = astar.ShortestPath(Position, Target.Position);
            PathStep = 0;
            Patience = HasTrait("lazy") ? 5 : Dice.Roll("10d10");
        }

        public List<string> GetTraitsDescription()
        {
            var desc = new List<string>();

            var memory = WorldController.MonsterMemory.ContainsKey(Name) ? WorldController.MonsterMemory[Name] : null;

            if (memory == null && !DEBUG_MODE)
                return desc;

            foreach (var trait in Traits.Where(t => !IgnoredTraits.Contains(t) && (DEBUG_MODE || memory!.Memories.Contains($"trait.{t}"))))
            {
                var line = string.Empty;
                switch (trait)
                {
                    case "ambush":
                        line = "It only attacks once noticed.";
                        break;
                    case "blitz":
                        line = "It attacks faster than normal.";
                        break;
                    case "bloodSense":
                        line = "It follows the scent of blood.";
                        break;
                    case "coward":
                        line = "It tends to run away when injured.";
                        break;
                    case "superCoward":
                        line = "It tends to run away from all fights.";
                        break;
                    case "disguise":
                        line = "It disguises its form at a distance.";
                        break;
                    case "dropAragonite":
                        line = "It tends to drop aragonite items.";
                        break;
                    case "dropCalcite":
                        line = "It tends to drop calcite items.";
                        break;
                    case "dropCoralium":
                        line = "It tends to drop coralium items.";
                        break;
                    case "dropPelagium":
                        line = "It tends to drop pelagium items.";
                        break;
                    case "dropClams":
                        line = "It tends to drop clams.";
                        break;
                    case "dropPearl":
                        line = "It tends to drop pearls.";
                        break;
                    case "epicDrop":
                        line = "It tends to drop great treasures.";
                        break;
                    case "erratic":
                        line = "It moves erratically.";
                        break;
                    case "feedback":
                        line = "It does feedback damage when attacked.";
                        break;
                    case "fast":
                        line = "It moves very quickly.";
                        break;
                    case "friend":
                        line = "It travels with other creatures.";
                        break;
                    case "friendly":
                        line = "It is friendly towards adventurers.";
                        break;
                    case "greedy":
                        line = "It picks up treasures on the dungeon floor.";
                        break;
                    case "hardShell":
                        line = "It is protected by a hard shell.";
                        break;
                    case "heatDamage":
                        line = "It does heat damage with attacks.";
                        break;
                    case "coldDamage":
                        line = "It does cold damage with attacks.";
                        break;
                    case "saltDamage":
                        line = "It does salt damage with attacks.";
                        break;
                    case "ignorePoison":
                        line = "It can't be poisoned.";
                        break;
                    case "ignoreBleed":
                        line = "It can't bleed.";
                        break;
                    case "immobile":
                        line = "It can't move.";
                        break;
                    case "immuneCold":
                        line = "It is immune to cold damage.";
                        break;
                    case "immuneHeat":
                        line = "It is immune to heat damage.";
                        break;
                    case "immuneShock":
                        line = "It is immune to shock damage.";
                        break;
                    case "immuneSalt":
                        line = "It is immune to salt damage.";
                        break;
                    case "ink":
                        line = "It emits ink clouds when threatened.";
                        break;
                    case "lazy":
                        line = "It loses interest in prey easily.";
                        break;
                    case "lightHater":
                        line = "It is repelled by bright lights.";
                        break;
                    case "lightLover":
                        line = "It is drawn to bright lights.";
                        break;
                    case "luminous":
                        line = "It emits light in the darkness.";
                        break;
                    case "passive":
                        line = "It doesn't attack unprovoked.";
                        break;
                    case "patient":
                        line = "It only attacks creatures that draw close.";
                        break;
                    case "phasing":
                        line = "It can pass through walls.";
                        break;
                    case "predator":
                        line = "It preys on other creatures.";
                        break;
                    case "puff":
                        line = "It puffs up with spines when attacked.";
                        break;
                    case "regeneration":
                        line = "It rapidly recovers health.";
                        break;
                    case "reproduce":
                        line = "It rapidly reproduces.";
                        break;
                    case "resistCold":
                        line = "It resists cold damage.";
                        break;
                    case "resistHeat":
                        line = "It resists heat damage.";
                        break;
                    case "resistPhysical":
                        line = "It resists physical damage.";
                        break;
                    case "resistShock":
                        line = "It resists shock damage.";
                        break;
                    case "resistSalt":
                        line = "It resists salt damage.";
                        break;
                    case "resistStun":
                        line = "It can't be stunned.";
                        break;
                    case "scavenger":
                        line = "It eats food left on the dungeon floor.";
                        break;
                    case "selfEviscerate":
                        line = "It can cut off part of itself to escape.";
                        break;
                    case "shop":
                        line = "It can be traded with.";
                        break;
                    case "slime":
                        line = "It emits slime when threatened.";
                        break;
                    case "slow":
                        line = "It moves slowly.";
                        break;
                    case "split":
                        line = "It can split in two when attacked.";
                        break;
                    case "stealthy":
                        line = "It can't be seen from a distance.";
                        break;
                    case "teamwork":
                        line = "It protects nearby allies.";
                        break;
                    case "weakCold":
                        line = "It is weak to cold damage.";
                        break;
                    case "weakHeat":
                        line = "It is weak to heat damage.";
                        break;
                    case "weakShock":
                        line = "It is weak to shock damage.";
                        break;
                    case "weakSalt":
                        line = "It is weak to salt damage.";
                        break;
                    case "relentless":
                        line = "It will never stop hunting you.";
                        break;
                }
                if (!string.IsNullOrEmpty(line))
                {
                    var lines = Utils.WordWrapString(line, 48);
                    desc.AddRange(lines);
                }
            }
            if(HasTrait("elite"))
            {
                var line = "It is a powerful elite foe.";
                desc.Add(line);
            }

            return desc;
        }

        public List<string> GetAbilitiesDescription()
        {
            string desc = string.Empty;

            if (Abilities.Count == 0)
                return new List<string>();

            var abilities = new List<string>();

            var memory = WorldController.MonsterMemory.ContainsKey(Name) ? WorldController.MonsterMemory[Name] : null;

            if (!WorldController.MonsterMemory.ContainsKey(Name) && !DEBUG_MODE)
            {
                return abilities;
            }

            if (!HasTrait("noAttack") && Abilities.Count > 0)
            {
                abilities.Add("attack");
            }


            foreach (var ability in Abilities.Where(a => DEBUG_MODE || memory!.Memories.Contains($"ability.{a.Name}")))
            {
                string line = string.Empty;

                switch (ability.Name)
                {

                    case "bash":
                        line = "bash to stun";
                        break;
                    case "blink":
                        line = "warp short distances";
                        break;
                    case "blinkRandom":
                        line = "teleport";
                        break;
                    case "blinkPlayer":
                        line = "teleport others";
                        break;
                    case "bloodAttack":
                        line = "attack to draw blood";
                        break;
                    case "clean":
                        line = "clean others";
                        break;
                    case "confuse":
                        line = "confuse from a distance";
                        break;
                    case "deathAttack":
                        line = "bite to instantly kill";
                        break;
                    case "deathRay":
                        line = "shoot death rays";
                        break;
                    case "drainStrength":
                        line = "touch to drain strength";
                        break;
                    case "drainDexterity":
                        line = "touch to drain dexterity";
                        break;
                    case "drainToughness":
                        line = "touch to drain toughness";
                        break;
                    case "drainVitality":
                        line = "touch to drain vitality";
                        break;
                    case "drainWillpower":
                        line = "touch to drain willpower";
                        break;
                    case "drainIntelligence":
                        line = "touch to drain intelligence";
                        break;
                    case "drainPerception":
                        line = "touch to drain perception";
                        break;
                    case "drainStats":
                        line = "touch to drain attributes";
                        break;
                    case "drainLife":
                        line = "attack to drain life";
                        break;
                    case "grab":
                        line = "hold enemies in place";
                        break;
                    case "heal":
                        line = "heal allies";
                        break;
                    case "hook":
                        line = "latch onto enemies";
                        break;
                    case "magneticBlast":
                        line = "launch magnetic blasts";
                        break;
                    case "paralyze":
                        line = "touch to paralyze";
                        break;
                    case "piercingAttack":
                        line = "pierce armor to attack";
                        break;
                    case "pistol":
                        line = "punch with great force";
                        break;
                    case "poisonAttack":
                        line = "attack to poison";
                        break;
                    case "rangedAttack":
                        line = "attack from a distance";
                        break;
                    case "shock":
                        line = "emit an electric shock";
                        break;
                    case "sting":
                        line = "sting to stun";
                        break;
                    case "summonLobsters":
                        line = "summon lobsters";
                        break;
                    case "summonShrimplings":
                        line = "summon shrimplings";
                        break;
                    case "summonUndead":
                        line = "summon undead";
                        break;
                    case "summonQthonians":
                        line = "summon Q'thonians";
                        break;
                    case "saltBolt":
                        line = "launch bolts of salt";
                        break;
                    case "coldBolt":
                        line = "launch bolts of cold";
                        break;
                    case "heatBolt":
                        line = "launch bolts of heat";
                        break;
                    case "shockBolt":
                        line = "launch bolts of electricity";
                        break;
                    case "heatBreath":
                        line = "breathe heat";
                        break;
                    case "coldBreath":
                        line = "breathe cold";
                        break;
                    case "saltBreath":
                        line = "breathe salt";
                        break;
                    case "shockBreath":
                        line = "breathe lightning";
                        break;
                }
                if (!string.IsNullOrEmpty(line))
                {
                    abilities.Add(line);
                }
            }

            if (abilities.Any(a => a != "attack"))
            {
                if (abilities.Count > 1)
                {
                    abilities[abilities.Count - 1] = $"and {abilities.Last()}";
                }
                desc = $"It can {string.Join(", ", abilities)}.";

                return Utils.WordWrapString(desc, 48);
            }

            return new List<string>();
        }

        public virtual int PerkLevel(string id)
        {
            return 0;
        }

        public bool IsDead()
        {
            if (Conditions.Any(c => c.Name == "dead"))
                return true;

            if (DEBUG_MODE)
            {
                if (IsPlayer()) return false;
            }

            return GetAttr("health") <= 0;
        }

        public void RefreshVisibilityView(IGridView<bool> visibilityView)
        {
            FOV = new RecursiveShadowcastingFOV(visibilityView);
        }
    }
}
