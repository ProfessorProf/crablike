using System.Security.Principal;
using CrablikeRemix.Factories;
using CrablikeRemix.GameObjects;
using GoRogue.DiceNotation.Terms;
using SadConsole.Input;

namespace CrablikeRemix.Displays
{
    public class InfoScreen : Console
    {
        int _tab;
        int _scroll;
        int _perksHeight;
        int _abilitiesHeight;

        private readonly string[] tabTitles = new string[] { "STATS", "PERKS", "ABILITIES" };

        public InfoScreen()
            : base(1, 1)
        {
            _tab = 0;
            _scroll = 0;
        }

        public void Initialize(int tab)
        {
            this.Clear();
            _tab = tab;
            _scroll = 0;
            int height = 23;
            int width = 70;
            int x = GameSettings.GAME_WIDTH / 2 - width / 2;
            int y = GameSettings.GAME_HEIGHT / 2 - height / 2;
            Resize(width, height, true);
            Position = (x, y);

            // Get perk list height
            var player = WorldController.Player;
            var perks = player.Perks.OrderBy(p => p.Name).ToList();
            int perksHeight = 0;
            for (int i = 0; i < perks.Count; i++)
            {
                var perk = perks[i];
                var perkLines = Utils.WordWrapString(perk.GetDescription(), Width - 4);
                perksHeight += 1 + perkLines.Count;
            }
            int abilitiesHeight = (player.Abilities.Count + 1) * 3;
            _perksHeight = perksHeight;
            _abilitiesHeight = abilitiesHeight;
        }

        public override bool ProcessKeyboard(Keyboard keyboard)
        {
            if (!keyboard.HasKeysDown) return false;

            if (!keyboard.KeysPressed.Any(k => !GameSettings.IgnoreKeys.Contains(k.Key)))
            {
                return false;
            }

            if (keyboard.IsKeyPressed(Keys.Tab))
            {
                _tab = (_tab + 1) % 3;
                _scroll = 0;
            }
            else if (keyboard.IsKeyPressed(Keys.Up) || keyboard.IsKeyPressed(Keys.OemMinus))
            {
                if (_scroll > 0) _scroll--;
            }
            else if (keyboard.IsKeyPressed(Keys.Down) || keyboard.IsKeyPressed(Keys.OemPlus))
            {
                int maxHeight = _tab == 1 ? _perksHeight : _abilitiesHeight;
                if (_scroll < maxHeight - 19) _scroll++;
            }
            else if (keyboard.IsKeyPressed(Keys.PageUp))
            {
                _scroll = Math.Max(_scroll - 18, 0);
            }
            else if (keyboard.IsKeyPressed(Keys.PageDown))
            {
                int maxHeight = _tab == 1 ? _perksHeight : _abilitiesHeight;
                _scroll = Math.Min(_scroll + 18, maxHeight - 19);
            }
            else
            {
                CloseScreen();
                return true;
            }
            RenderScreen();

            return true;
        }

        public void RenderScreen()
        {
            IsFocused = true;
            var player = WorldController.Player;
            this.DrawBox(new Rectangle(0, 0, Width, Height),
                ShapeParameters.CreateFilled(new ColoredGlyph(Color.Black, Color.Black), new ColoredGlyph(Color.Black, Color.Black)));

            // Boxes
            this.DrawBox(new Rectangle(0, 0, Width, 3),
                ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(Color.Green, Color.Black)));

            this.DrawBox(new Rectangle(0, 2, Width, Height - 2),
                ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(Color.Green, Color.Black)));

            this.ConnectLines(ICellSurface.ConnectedLineThin);

            // Content
            var startX = Width / 2 - ((tabTitles.Sum(t => t.Length + 3) + 3) / 2);
            for (int i = 0; i < 3; i++)
            {
                var tabTitle = tabTitles[i];
                if (i > 0)
                {
                    this.Print(startX, 1, " / ", Color.Green, Color.Black);
                    startX += 3;
                }
                if (i == _tab)
                {
                    this.Print(startX, 1, tabTitle, Color.Green, Color.Black);
                }
                else
                {
                    this.Print(startX, 1, tabTitle, Color.Gray, Color.Black);
                }
                startX += tabTitle.Length;
            }
            this.Print(startX, 1, " [tab]", Color.Green, Color.Black);

            int cursorX;
            switch (_tab)
            {
                case 0:
                    // Stats
                    this.Print(3, 3, player.Name, Color.Green, Color.Black);
                    this.Print(3, 4, "Level ", Color.Green, Color.Black);
                    var levelString = player.GetAttr("level").ToString();
                    this.Print(9, 4, levelString, Color.LightGreen, Color.Black);
                    this.Print(10 + levelString.Length, 4, Utils.PlayerClassToString(player.PlayerClass), Color.Green, Color.Black);

                    var exp = (int)player.GetAttr("experience");
                    var next = player.ToNextLevel();
                    this.Print(3, 5, "Experience:", Color.Green, Color.Black);
                    this.Print(15, 5, $"{exp}/{next}", Color.LightGreen, Color.Black);

                    this.Print(3, 6, "----------Attributes-----------", Color.Green);
                    this.Print(3, 7, "Attribute     Value Adjust", Color.Green);
                    this.Print(3, 8, "Strength", Color.Green);
                    this.Print(3, 9, "Dexterity", Color.Green);
                    this.Print(3, 10, "Toughness", Color.Green);
                    this.Print(3, 11, "Willpower", Color.Green);
                    this.Print(3, 12, "Intelligence", Color.Green);
                    this.Print(3, 13, "Vitality", Color.Green);
                    this.Print(3, 14, "Perception", Color.Green);

                    this.Print(17, 8, $"{player.GetAttr("strength")}", Color.LightGreen);
                    this.Print(17, 9, $"{player.GetAttr("dexterity")}", Color.LightGreen);
                    this.Print(17, 10, $"{player.GetAttr("toughness")}", Color.LightGreen);
                    this.Print(17, 11, $"{player.GetAttr("willpower")}", Color.LightGreen);
                    this.Print(17, 12, $"{player.GetAttr("intelligence")}", Color.LightGreen);
                    this.Print(17, 13, $"{player.GetAttr("vitality")}", Color.LightGreen);
                    this.Print(17, 14, $"{player.GetAttr("perception")}", Color.LightGreen);

                    this.Print(23, 8, $"{Utils.IntToBonus(player.Adjust("strength"))}", Color.LightGreen);
                    this.Print(23, 9, $"{Utils.IntToBonus(player.Adjust("dexterity"))}", Color.LightGreen);
                    this.Print(23, 10, $"{Utils.IntToBonus(player.Adjust("toughness"))}", Color.LightGreen);
                    this.Print(23, 11, $"{Utils.IntToBonus(player.Adjust("willpower"))}", Color.LightGreen);
                    this.Print(23, 12, $"{Utils.IntToBonus(player.Adjust("intelligence"))}", Color.LightGreen);
                    this.Print(23, 13, $"{Utils.IntToBonus(player.Adjust("vitality"))}", Color.LightGreen);
                    this.Print(23, 14, $"{Utils.IntToBonus(player.Adjust("perception"))}", Color.LightGreen);

                    this.Print(36, 6, "---Statistics---", Color.Green);
                    this.Print(36, 7, "Health", Color.Green);
                    this.Print(36, 8, "Energy", Color.Green);
                    this.Print(36, 9, "Deflect", Color.Green);
                    this.Print(36, 10, "Guard", Color.Green);
                    this.Print(36, 11, "Speed", Color.Green);
                    this.Print(36, 12, "Crit", Color.Green);

                    int displayedHealth = player.GetAttr("health") < 1 ? (int)Math.Ceiling(player.GetAttr("health")) : (int)Math.Floor(player.GetAttr("health"));
                    this.Print(44, 7, $"{displayedHealth}/{player.GetAttr("maxHealth")}", Color.LightGreen);
                    int displayedEnergy = (int)Math.Floor(player.GetAttr("energy"));
                    this.Print(44, 8, $"{displayedEnergy}/{player.GetAttr("maxEnergy")}", Color.LightGreen);
                    this.Print(44, 9, player.Deflect().ToString(), Color.LightGreen);
                    this.Print(44, 10, player.Guard().ToString(), Color.LightGreen);
                    this.Print(44, 11, player.Speed().ToString(), Color.LightGreen);
                    this.Print(44, 12, $"{player.CriticalChance().ToString()}%", Color.LightGreen);

                    this.Print(3, 16, "------------Attacks------------", Color.Green);
                    this.Print(3, 17, "Melee: ", Color.Green);
                    cursorX = 10;
                    var accuracyBonus = Utils.IntToBonus(player.GetAccuracy());
                    this.Print(cursorX, 17, accuracyBonus, Color.LightGreen);
                    cursorX += accuracyBonus.Length;
                    this.Print(cursorX, 17, " to hit, ", Color.Green);
                    cursorX += 9;
                    var damageString = player.GetDamage(null, null, true);
                    this.Print(cursorX, 17, damageString, Color.LightGreen);
                    cursorX += damageString.Length;
                    this.Print(cursorX, 17, " damage", Color.Green);

                    this.Print(3, 18, "Ranged: ", Color.Green);

                    if (WorldController.Player.HasAmmo())
                    {
                        var throwAbility = AbilityFactory.NewAbility("throw");
                        var rangedDamageString = WorldController.Player.GetDamage(throwAbility, null, true);
                        var rangedAccuracyString = Utils.IntToBonus(WorldController.Player.GetAccuracy(throwAbility), true);
                        var rangeString = WorldController.Player.GetRange().ToString();

                        cursorX = 11;
                        this.Print(cursorX, 18, rangedAccuracyString, Color.LightGreen);
                        cursorX += rangedAccuracyString.Length;
                        this.Print(cursorX, 18, " to hit, ", Color.Green);
                        cursorX += 9;
                        this.Print(cursorX, 18, rangeString, Color.LightGreen);
                        cursorX += rangeString.Length;
                        this.Print(cursorX, 18, " range, ", Color.Green);
                        cursorX += 8;
                        this.Print(cursorX, 18, rangedDamageString, Color.LightGreen);
                        cursorX += rangedDamageString.Length;
                        this.Print(cursorX, 18, " damage", Color.Green);
                    }
                    else
                    {
                        this.Print(10, 18, " None", Color.Green);
                    }

                    this.Print(3, 20, "---------Encumbrance-----------", Color.Green);
                    cursorX = 3;
                    var weight = player.TotalWeight().ToString() + "w";
                    this.Print(cursorX, 21, $"{weight}", Color.LightGreen);
                    cursorX += weight.Length;
                    this.Print(cursorX, 21, " (burdened at ", Color.Green);
                    cursorX += 14;
                    var weightClass = (Math.Ceiling(player.CarryingCapacity() * 0.6f)).ToString() + "w";
                    this.Print(cursorX, 21, $"{weightClass}", Color.LightGreen);
                    cursorX += weightClass.Length;
                    this.Print(cursorX, 21, ", overburdened at ", Color.Green);
                    cursorX += 18;
                    weightClass = Math.Ceiling(player.CarryingCapacity() * 0.8f).ToString() + "w";
                    this.Print(cursorX, 21, $"{weightClass}", Color.LightGreen);
                    cursorX += weightClass.Length;
                    this.Print(cursorX, 21, ", crushed at ", Color.Green);
                    cursorX += 13;
                    weightClass = Math.Ceiling((float)player.CarryingCapacity()).ToString() + "w";
                    this.Print(cursorX, 21, $"{weightClass}", Color.LightGreen);
                    cursorX += weightClass.Length;
                    this.Print(cursorX, 21, ")", Color.Green);

                    break;
                case 1:
                    // Perks
                    var perks = player.Perks.OrderBy(p => p.Name).ToList();
                    int cursor = 0;

                    int moltRank = (int)player.GetAttr("molt");
                    if(moltRank > 0)
                    {
                        PrintLine(cursor, "Molt Perks:", Color.LightGreen);
                        cursor++;

                        for(int i = 0; i < moltRank; i++)
                        {
                            var molt = MoltFactory.NewMolt(Utils.PlayerClassToString(player.PlayerClass), i + 1);
                            if(molt != null)
                            {
                                PrintLine(cursor, $"{molt.Name}:", Color.LightGreen);
                                var description = string.IsNullOrEmpty(molt.Description) ? $"Learned the ability '{molt.Ability!}'." : molt.Description;
                                int offset = molt.Name!.Length + 2;
                                int lengthLimit = 66 - offset;
                                if (description.Length > lengthLimit)
                                {
                                    var lastWhitespace = description.Substring(0, Math.Min(description.Length, lengthLimit)).LastIndexOf(' ');
                                    var description1 = description.Substring(0, lastWhitespace);
                                    var description2 = description.Substring(lastWhitespace + 1);
                                    PrintLine(cursor, description1, Color.Green, offset);
                                    cursor++;
                                    PrintLine(cursor, description2, Color.Green);
                                }
                                else
                                {
                                    PrintLine(cursor, description, Color.Green, molt.Name!.Length + 2);
                                }
                            }
                            cursor++;
                        }
                        cursor++;
                    }
                    for (int i = 0; i < perks.Count; i++)
                    {
                        var perk = perks[i];
                        var perkLines = Utils.WordWrapString(perk.GetDescription(), Width - 4);

                        PrintLine(cursor, perk.Name, Color.LightGreen);
                        cursor++;

                        foreach (var line in perkLines)
                        {
                            PrintLine(cursor, line, Color.Green);
                            cursor++;
                        }
                    }
                    break;
                case 2:
                    // Abilities
                    int aCursor = 0;

                    var playerRune = WorldController.Player.Rune;

                    PrintLine(aCursor, "Current Rune: ", Color.Green);

                    if (playerRune == null)
                    {
                        PrintLine(aCursor, "None", Color.Green, 14);
                    }
                    else
                    {
                        PrintLine(aCursor, playerRune.Name, Color.LightGreen, 14);
                        PrintLine(aCursor + 1, playerRune.Description, Color.LightGreen, 14);
                        aCursor++;
                    }
                    aCursor++;

                    var abilities = player.Abilities;
                    int spellSlots = player.PlayerClass == GameSettings.PlayerClass.Aquamancer ? 12 : 4;
                    int spellCount = abilities.Where(a => a.Type == GameSettings.AbilityType.Magic).Count();
                    PrintLine(aCursor, "Spell Capacity: ", Color.Green);
                    PrintLine(aCursor, $"{spellCount}/{spellSlots}", Color.LightGreen, 16);
                    aCursor += 2;

                    for (int i = 0; i < abilities.Count; i++)
                    {
                        var ability = abilities[i];

                        var label = ability.Name;

                        if (ability.EnergyCost > 0)
                        {
                            label += $" ({ability.EnergyCost} EN)";
                        }
                        if (ability.ShowDamage)
                        {
                            var accuracy = WorldController.Player.GetAccuracy(ability);
                            var damage = WorldController.Player.GetDamage(ability, null, true);
                            label += $" ({damage}, {Utils.IntToBonus(accuracy)})";
                        }

                        PrintLine(aCursor, label, Color.LightGreen);
                        PrintLine(aCursor + 1, ability.Description!, Color.Green);
                        aCursor += 3;
                    }
                    break;
            }
        }

        private void PrintLine(int height, string line, Color color, int indent = 0)
        {
            int renderHeight = height - _scroll;
            if (renderHeight < 0 || renderHeight > 18)
            {
                return;
            }

            this.Print(2 + indent, 3 + renderHeight, line, color);
        }

        public void CloseScreen()
        {
            IsFocused = false;
            IsEnabled = false;
            this.Clear();
            Parent!.IsFocused = true;
            WorldController.Queue.ShowMessage();
            WorldController.CurrentMap!.RenderMap();
            ((RootScreen)Parent)!._hud.RenderHud();
        }
    }
}
