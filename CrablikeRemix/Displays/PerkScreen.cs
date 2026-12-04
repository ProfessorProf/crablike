using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using CrablikeRemix.Factories;
using CrablikeRemix.GameObjects;
using GoRogue.DiceNotation.Terms;
using SadConsole;
using SadConsole.Input;
using SadConsole.UI.Controls;

namespace CrablikeRemix.Displays
{
    public class PerkScreen : Console
    {
        private List<Perk> Perks { get; set; }

        public PerkScreen()
            : base(54, 20)
        {
            Perks = new List<Perk>();
        }

        public void Initialize()
        {
            this.Clear();

            var player = WorldController.Player;
            int width = 74;

            Perks = PerkFactory.NewPerks(player);
            int totalLines = 3;
            foreach (var perk in Perks)
            {
                perk.Level = player.PerkLevel(perk.ID) + 1;
                var lines = Utils.WordWrapString(perk.GetDescription(), width - 4);
                totalLines += lines.Count;
            }

            int height = totalLines + 4;
            int x = GameSettings.GAME_WIDTH / 2 - width / 2;
            int y = GameSettings.GAME_HEIGHT / 2 - height / 2;

            Resize(width, height, true);
            Position = (x, y);
            IsFocused = true;
            IsEnabled = true;
            RenderScreen();
        }

        public override bool ProcessKeyboard(Keyboard keyboard)
        {
            if (!keyboard.HasKeysDown) return false;

            if (!keyboard.KeysPressed.Any(k => !GameSettings.IgnoreKeys.Contains(k.Key)))
            {
                return false;
            }

            var player = WorldController.Player;
            foreach (var key in keyboard.KeysPressed)
            {
                int selection = key.Character - 'a';
                if (selection >= 0 && selection < Perks.Count)
                {
                    // Gain the perk
                    var perk = Perks[selection];
                    player.Perks.RemoveWhere(p => p.ID == perk.ID);
                    player.Perks.Add(perk);
                    if (perk.Level == 1)
                    {
                        if (player.GetAttr("level") == 1)
                        {
                            WorldController.Queue.SendMessage("Press '?' to open the manual.");
                        }
                        else
                        {
                            WorldController.Queue.SendMessage($"Learned the perk \"{perk.Name}\".");
                        }
                    }
                    else
                    {
                        WorldController.Queue.SendMessage($"Perk \"{perk.Name}\" improved.");
                    }

                    var attrUp = string.Empty;

                    // Apply immediate bonuses
                    switch (perk.ID)
                    {
                        case "strong":
                            attrUp = "strength";
                            break;
                        case "dextrous":
                            attrUp = "dexterity";
                            break;
                        case "tough":
                            attrUp = "toughness";
                            break;
                        case "willful":
                            attrUp = "willpower";
                            break;
                        case "healthy":
                            attrUp = "vitality";
                            break;
                        case "intelligent":
                            attrUp = "intelligence";
                            break;
                        case "perceptive":
                            attrUp = "perception";
                            break;
                        case "bloodSense":
                            if (!player.HasTrait("bloodSense")) player.AddTrait("bloodSense");
                            player.SaveFastTraits();
                            break;
                    }

                    if (!string.IsNullOrEmpty(attrUp))
                    {
                        var attr = player.Attributes[attrUp];
                        attr += 3;
                        player.SetAttr(attrUp, attr);
                    }

                    if (player.NeedsNewPerk())
                    {
                        Initialize();
                    }
                    else
                    {
                        CloseScreen();
                        return true;
                    }
                }
            }
            RenderScreen();

            return true;
        }

        public void RenderScreen()
        {
            IsFocused = true;
            var listLength = Perks.Count;
            this.DrawBox(new Rectangle(0, 0, Width, Height),
                ShapeParameters.CreateFilled(new ColoredGlyph(Color.Black, Color.Black), new ColoredGlyph(Color.Black, Color.Black)));

            // Boxes
            this.DrawBox(new Rectangle(0, 0, Width, 3),
                ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(Color.Green, Color.Black)));

            this.DrawBox(new Rectangle(0, 2, Width, Height - 2),
                ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(Color.Green, Color.Black)));

            this.ConnectLines(ICellSurface.ConnectedLineThin);

            this.Print(Width / 2 - 8, 1, "SELECT A NEW PERK", Color.Green, Color.Black);

            int line = 3;
            for (int i = 0; i < Perks.Count; i++)
            {
                var perk = Perks[i];
                var label = (char)('a' + i);
                this.Print(2, line, $"{label} - ", Color.LightGray);
                var name = perk.Level == 1 ? perk.Name : $"{perk.Name} Level {perk.Level}";
                this.Print(6, line, name, Color.LightGray);
                line++;

                var lines = Utils.WordWrapString(perk.GetDescription(), Width - 4);
                for (int l = 0; l < lines.Count; l++)
                {
                    this.Print(2, line, lines[l], Color.Gray, Color.Black);
                    line++;
                }
            }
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
