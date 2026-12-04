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
using TinkerWorX.AccidentalNoiseLibrary;

namespace CrablikeRemix.Displays
{
    public class SpellScreen : Console
    {
        private List<Ability> Spells { get; set; }

        public SpellScreen()
            : base(54, 20)
        {
            Spells = new List<Ability>();
        }

        public void Initialize()
        {
            this.Clear();

            var player = WorldController.Player;
            int height = 10;
            int width = 54;
            int x = GameSettings.GAME_WIDTH / 2 - width / 2;
            int y = GameSettings.GAME_HEIGHT / 2 - height / 2;

            Spells = AbilityFactory.DraftAbilities(player);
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

            foreach (var key in keyboard.KeysPressed)
            {
                int selection = key.Character - 'a';
                if (selection >= 0 && selection < Spells.Count)
                {
                    // Gain the spell
                    var spell = Spells[selection];
                    WorldController.Player.Abilities.Add(spell);
                    WorldController.Queue.SendMessage($"Learned the spell \"{spell.Name}\".");
                    
                    if (WorldController.Player.Abilities.Any(a => a.Name == "Heat Ray") &&
                        WorldController.Player.Abilities.Any(a => a.Name == "Cold Ray") &&
                        WorldController.Player.Abilities.Any(a => a.Name == "Salt Ray") &&
                        WorldController.Player.Abilities.Any(a => a.Name == "Lightning Bolt"))
                    {
                        WorldController.UnlockAchievement("masterBolt");
                    }


                    CloseScreen();
                    return true;
                }
            }
            RenderScreen();

            return true;
        }

        public void RenderScreen()
        {
            IsFocused = true;
            var listLength = Spells.Count;
            this.DrawBox(new Rectangle(0, 0, Width, Height),
                ShapeParameters.CreateFilled(new ColoredGlyph(Color.Black, Color.Black), new ColoredGlyph(Color.Black, Color.Black)));

            // Boxes
            this.DrawBox(new Rectangle(0, 0, Width, 3),
                ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(Color.Purple, Color.Black)));

            this.DrawBox(new Rectangle(0, 2, Width, Height - 2),
                ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(Color.Purple, Color.Black)));

            this.ConnectLines(ICellSurface.ConnectedLineThin);

            this.Print(Width / 2 - 8, 1, "SELECT A NEW SPELL", Color.Magenta, Color.Black);

            for (int i = 0; i < Spells.Count; i++)
            {
                var spell = Spells[i];
                var label = (char)('a' + i);
                this.Print(2, 3 + 2 * i, $"{label} - ", Color.LightGray);
                var name = spell.Name;
                this.Print(6, 3 + 2 * i, name, Color.LightGray);
                this.Print(6, 4 + 2 * i, spell.Description!, Color.Gray);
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
