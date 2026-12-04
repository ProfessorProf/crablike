using System.Security.Principal;
using System.Text.RegularExpressions;
using CrablikeRemix.GameObjects;
using GoRogue.DiceNotation.Terms;
using SadConsole.Input;

namespace CrablikeRemix.Displays
{
    public class MessageHistoryScreen : Console
    {
        private MessageQueue _queue;
        int scroll;

        public MessageHistoryScreen(MessageQueue queue)
            : base(1, 1)
        {
            _queue = queue;
            scroll = 0;
        }

        public void Initialize(bool gameOver = false)
        {
            this.Clear();
            var width = GameSettings.GAME_WIDTH;
            var height = !gameOver ? GameSettings.GAME_HEIGHT : GameSettings.GAME_HEIGHT - 2;
            Resize(width, height, true);
            Position = !gameOver ? (0, 2) : (0, 1);
            IsEnabled = true;
            IsVisible = true;
            scroll = Math.Max(0, _queue.MessageHistory.Count - (gameOver ? 17 : 19));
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
                switch (key.Character)
                {
                    case '+':
                        scroll = Math.Max(Math.Min(scroll + 1, _queue.MessageHistory.Count - count), 0);
                        break;
                    case '-':
                        scroll = Math.Max(Math.Min(scroll - 1, _queue.MessageHistory.Count - count), 0);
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
            this.Print(34, 1, "MESSAGE HISTORY", Color.Green, Color.Black);
            this.Print(1, Height - 2, "[-/+] Scroll", Color.Green, Color.Black);
            this.Print(Width - 11, Height - 2, "[z] Close", Color.Green, Color.Black);

            var count = Height - 6;
            var nextColor = Color.LightGray;
            for (int i = 0; i < count; i++)
            {
                if (scroll + i < _queue.MessageHistory.Count)
                {
                    nextColor = Utils.PrintLine(this, (1, 3 + i), _queue.MessageHistory[scroll + i], nextColor, Color.LightGray);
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
            }
        }
    }
}
