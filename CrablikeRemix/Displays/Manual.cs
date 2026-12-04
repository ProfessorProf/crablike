using System.Security.Principal;
using CrablikeRemix.Factories;
using CrablikeRemix.GameObjects;
using GoRogue.DiceNotation.Terms;
using SadConsole.Input;

namespace CrablikeRemix.Displays
{
    public class Manual : Console
    {
        private ManualPage _page;
        int scroll;

        public Manual(string pageId)
            : base(1, 1)
        {
            _page = ManualFactory.NewManualPage(pageId);
            scroll = 0;
        }

        public void Initialize(string pageId)
        {
            this.Clear();

            _page = ManualFactory.NewManualPage(pageId);

            Resize(GameSettings.GAME_WIDTH, GameSettings.GAME_HEIGHT, true);
            Position = (0, 2);
            IsEnabled = true;
            IsVisible = true;
            scroll = 0;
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
                var count = Height - 6;
                var scrollDistance = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift) ? 18 : 1;

                if (key.Key == Keys.Up)
                {
                    scroll = Math.Max(Math.Min(scroll - scrollDistance, _page.Lines.Count - count), 0);
                }
                else if (key.Key == Keys.Down)
                {
                    scroll = Math.Max(Math.Min(scroll + scrollDistance, _page.Lines.Count - count), 0);
                }
                else if (key.Key == Keys.PageUp)
                {
                    scroll = Math.Max(Math.Min(scroll - 18, _page.Lines.Count - count), 0);
                }
                else if (key.Key == Keys.PageDown)
                {
                    scroll = Math.Max(Math.Min(scroll + 18, _page.Lines.Count - count), 0);
                }

                switch (key.Character)
                {
                    case '+':
                        scroll = Math.Max(Math.Min(scroll + scrollDistance, _page.Lines.Count - count), 0);
                        break;
                    case '-':
                        scroll = Math.Max(Math.Min(scroll - scrollDistance, _page.Lines.Count - count), 0);
                        break;
                    case 'z':
                    case 'Z':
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
            this.DrawBox(new Rectangle(0, 0, Width, Height),
                ShapeParameters.CreateFilled(new ColoredGlyph(Color.Black, Color.Black), new ColoredGlyph(Color.Black, Color.Black)));

            // Boxes
            this.DrawBox(new Rectangle(0, 0, Width, 3),
                ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(Color.Green, Color.Black)));

            this.DrawBox(new Rectangle(0, 2, Width, Height - 4),
                ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(Color.Green, Color.Black)));
            this.DrawBox(new Rectangle(0, Height - 3, Width, 3),
                ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(Color.Green, Color.Black)));

            this.ConnectLines(ICellSurface.ConnectedLineThin);

            // Content
            var header = $"MANUAL: {_page.Title.ToUpper()}";
            this.Print(45 - header.Length / 2, 1, header, Color.Green, Color.Black);
            this.Print(1, Height - 2, "[-/+] Scroll", Color.Green, Color.Black);
            this.Print(Width - 11, Height - 2, "[z] Close", Color.Green, Color.Black);

            var count = Height - 6;
            var nextColor = Color.LightGray;
            for (int i = 0; i < count; i++)
            {
                if (scroll + i < _page.Lines.Count)
                {
                    nextColor = Utils.PrintLine(this, (2, 3 + i), _page.Lines[scroll + i], nextColor, Color.LightGray);
                }
            }
        }

        public void CloseScreen()
        {
            IsFocused = false;
            IsEnabled = false;
            IsVisible = false;
            this.Clear();
            Parent!.IsFocused = true;
            if (Parent is RootScreen)
            {
                ((RootScreen)Parent)!._hud.RenderHud();
                ((RootScreen)Parent).OpenManual();
            }
        }
    }
}
