using System.Data;
using System.Runtime.CompilerServices;
using System.Security.Principal;
using System.Text.RegularExpressions;
using CrablikeRemix.Factories;
using CrablikeRemix.GameObjects;
using GoRogue.DiceNotation;
using GoRogue.DiceNotation.Terms;
using SadConsole.Input;

namespace CrablikeRemix.Displays
{
    public class ItemDetailScreen : Console
    {
        private Item? Item;
        private ItemTemplate? Template;
        private InventoryScreen? Inventory;

        public ItemDetailScreen()
            : base(GameSettings.GAME_WIDTH, GameSettings.GAME_HEIGHT)
        {
        }

        public void Initialize(Item item, InventoryScreen inventoryScreen)
        {
            this.Clear();

            Item = item.Copy();
            Template = ItemFactory.GetItemTemplate(item.Name);

            Inventory = inventoryScreen;

            int height = 25;
            int width = 80;
            int x = GameSettings.GAME_WIDTH / 2 - width / 2;
            int y = 1;
            Resize(width, height, true);
            Position = (x, y);

            IsEnabled = true;
            IsFocused = true;
        }

        public override bool ProcessKeyboard(Keyboard keyboard)
        {
            if (!keyboard.HasKeysDown) return false;

            if (!keyboard.KeysPressed.Any(k => !GameSettings.IgnoreKeys.Contains(k.Key)))
            {
                return false;
            }
            else
            {
                CloseScreen();
                return true;
            }
        }

        public void RenderScreen()
        {
            List<Item> items = new();

            int shownItems = Math.Min(items.Count, GameSettings.INVENTORY_SCREEN);
            int listLength = Math.Max(shownItems, 14);

            IsFocused = true;
            this.DrawBox(new Rectangle(0, 0, Width, Height),
                ShapeParameters.CreateFilled(new ColoredGlyph(Color.Black, Color.Black), new ColoredGlyph(Color.Black, Color.Black)));

            // Boxes
            this.DrawBox(new Rectangle(0, 0, Width, 3),
            ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(Color.Blue, Color.Black)));

            this.DrawBox(new Rectangle(0, 2, Width, 26),
                ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(Color.Blue, Color.Black)));

            this.DrawBox(new Rectangle(0, Height - 3, Width, 3),
                ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(Color.Blue, Color.Black)));

            this.ConnectLines(ICellSurface.ConnectedLineThin);

            // Content
            var title = Item!.ShortName(GameSettings.NameStyle.Plain).ToUpper();
            this.Print(Width / 2 - title.Length / 2, 1, title, Color.LightBlue, Color.Black);

            int p = 3;
            var lines = Utils.WordWrapString(Template!.longDescription ?? string.Empty, 76);
            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                this.Print(2, p, line, Color.LightGray);
                p++;
            }

            p++;

            this.Print(2, p, "Type:", Color.Blue);
            this.Print(12, p, Utils.ItemTypeToString(Item.Type), Color.LightBlue);
            this.Print(2, p + 1, "Quantity:", Color.Blue);
            this.Print(12, p + 1, Item.Quantity.ToString(), Color.LightBlue);
            this.Print(2, p + 2, "Weight:", Color.Blue);
            this.Print(12, p + 2, Item.Weight.ToString(), Color.LightBlue);

            p += 3;
            
            if(!string.IsNullOrEmpty(Template.material))
            {
                this.Print(2, p, "Made Of:", Color.Blue);
                this.Print(12, p, Utils.Capitalize(Template.material), Color.LightBlue);
                p++;
            }

            p++;

            if(Item.Type == GameSettings.ItemType.Weapon || Item.Type == GameSettings.ItemType.Offhand)
            {

                if (Item.HasTrait("twoHanded"))
                {
                    this.Print(2, p, $"It takes both claws to use.", Color.LightGray);
                    p++;
                }

                if (Item.IsIdentified())
                {
                    this.Print(2, p, $"If used as a weapon, it deals {Item.DamageDice}{Utils.IntToBonus(Item.DamageBonus)} damage, and grants {Utils.IntToBonus(Item.AccuracyBonus, true)} accuracy.", Color.LightGray);
                    p++;

                    if (Item.SubType == GameSettings.SubType.Spear)
                    {
                        this.Print(2, p, $"If thrown, it deals {Utils.AddDice(Item.DamageDice, 1)}{Utils.IntToBonus(Item.RangedDamage)} damage, and grants {Utils.IntToBonus(Item.RangedAccuracy, true)} accuracy.", Color.LightGray);
                        p++;
                    }
                }
            }

            if(Item.DeflectBonus > 0 || Item.GuardBonus > 0)
            {
                if (Item.IsIdentified())
                {
                    if (Item.DeflectBonus == 0)
                    {
                        this.Print(2, p, $"While equipped, it grants {Utils.IntToBonus(Item.GuardBonus, true)} to Guard.", Color.LightGray);
                    }
                    else if (Item.GuardBonus == 0)
                    {
                        this.Print(2, p, $"While equipped, it grants {Utils.IntToBonus(Item.DeflectBonus, true)} to Deflect.", Color.LightGray);
                    }
                    else
                    {
                        this.Print(2, p, $"While equipped, it grants {Utils.IntToBonus(Item.DeflectBonus)} to Deflect and {Utils.IntToBonus(Item.GuardBonus, true)} to Guard.", Color.LightGray);
                    }
                    p++;
                }
            }

            if (Item.MagicDamage != 0 || Item.MagicAccuracy != 0 || Item.MagicResistance != 0)
            {
                if (Item.IsIdentified())
                {
                    if (Item.MagicDamage != 0)
                    {
                        this.Print(2, p, $"While equipped, it grants {Utils.IntToBonus(Item.MagicDamage, true)} to all magic damage.", Color.LightGray);
                        p++;
                    }
                    if (Item.MagicAccuracy != 0)
                    {
                        this.Print(2, p, $"While equipped, it grants {Utils.IntToBonus(Item.MagicAccuracy, true)} to magic accuracy.", Color.LightGray);
                        p++;
                    }
                    if (Item.MagicResistance != 0)
                    {
                        this.Print(2, p, $"While equipped, it grants {Utils.IntToBonus(Item.MagicResistance, true)} to magic resistance.", Color.LightGray);
                        p++;
                    }
                }
            }

            if (Item.SubType == GameSettings.SubType.Staff || Item.SubType == GameSettings.SubType.Rod)
            {
                this.Print(2, p, $"While equipped, spells deal an extra die of damage.", Color.LightGray);
            }

            if (Item.Type == GameSettings.ItemType.Gold)
            {
                this.Print(2, p, $"It can be sold for considerable value.", Color.LightGray);
                p++;
            }

            if (Item.Type == GameSettings.ItemType.Lightpearl)
            {
                int mana = (int)Item.Mana;
                int maxMana = Item.GetMaxMana();

                if (maxMana == 0)
                {
                    this.Print(2, p, $"It generates light, expanding your vision by {Item.GetBrightness()} tiles.", Color.LightGray);
                    p++;
                }
                else
                {
                    this.Print(2, p, $"It generates light, expanding your vision by {Item.GetBrightness()} tiles. It will burn out after", Color.LightGray);
                    this.Print(2, p + 1, $"being lit for about {mana} more turns.", Color.LightGray);
                    p += 2;
                }
            }

            if (Item.HasTrait("artifact"))
            {
                this.Print(2, p, $"It can't be destroyed or sold.", Color.LightGray);
                p++;
            }

            if (Template.material == "iron" || Template.material == "coralium" || Template.material == "pelagium")
            {
                this.Print(2, p, $"It is magnetic.", Color.LightGray);
                p++;
            }

            if (Item.HasTrait("brittle") && Item.IsIdentified())
            {
                this.Print(2, p, $"It breaks easily.", Color.LightGray);
                p++;
            }

            if(!string.IsNullOrEmpty(Template.effectDescription) && Item.IsIdentified())
            {
                this.Print(2, p, Template.effectDescription, Color.LightGray);
                p++;
            }

            if (Item.Type == GameSettings.ItemType.Potion)
            {
                this.Print(2, p, $"Provides 10 satiation.", Color.LightGray);
                p++;
            }

            if (Template.satiation > 0 && !Item.Name.Contains("corpse"))
            {
                this.Print(2, p, $"Provides {Template.satiation} satiation.", Color.LightGray);
                p++;
            }

            if(Item.IsIdentified())
            {
                var sortedAffixes = Item.Affixes.OrderByDescending(a => a.IsHeader)
                    .OrderByDescending(a => a.Priority);
                foreach(var affix in sortedAffixes)
                {
                    var affixTemplate = AffixFactory.GetAffixTemplate(affix.ID);
                    if(affixTemplate != null && !string.IsNullOrEmpty(affixTemplate.longDescription))
                    {
                        string affixDesc = affixTemplate.longDescription
                            .Replace("{r}", affix.Rank.ToString())
                            .Replace("{l}", WorldController.Player.GetAttr("level").ToString())
                            .Replace("{o}", affix.Option);
                        var regex = new Regex("\\[.+]");
                        var match = regex.Match(affixDesc);
                        if (match.Success)
                        {
                            var equation = match.Value.Substring(1, match.Value.Length - 2);
                            var answer = Convert.ToDouble(new DataTable().Compute(equation, null));
                            affixDesc = affixDesc.Replace(match.Value, answer.ToString());
                        }
                        var affixLines = affixDesc.Split('\n');
                        foreach (var affixLine in affixLines)
                        {
                            this.Print(2, p, affixLine, Color.LightGray);
                            p++;
                        }
                    }
                }
            }

            if (!Item.IsIdentified())
            {
                this.Print(2, p, $"You haven't identified this item.", Color.LightGray);
                p++;
            }
        }


        public void CloseScreen()
        {
            IsFocused = false;
            IsEnabled = false;
            this.Clear();
            if (Inventory != null)
            {
                Inventory.IsFocused = true;
            }
            else
            {
                Parent!.IsFocused = true;
                WorldController.Queue.ShowMessage();
                WorldController.CurrentMap!.RenderMap();
                ((RootScreen)Parent)!._hud.RenderHud();
            }
        }
    }
}
