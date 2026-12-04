using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using CrablikeRemix.GameObjects;
using GoRogue.DiceNotation.Terms;
using SadConsole;
using SadConsole.Input;

namespace CrablikeRemix.Displays
{
    public class LookWindow : Console
    {
        public string Text { get; set; }
        public string Footer { get; set; }
        public string Context { get; set; }

        public LookWindow()
            : base(40, 9)
        {
            Text = string.Empty;
            Footer = string.Empty;
            Context = string.Empty;
        }

        public Point PlaceWindow(Point cursorPos)
        {
            int x = Math.Max(1, Math.Min(GameSettings.GAME_WIDTH - 41, cursorPos.X));
            int y = cursorPos.Y < GameSettings.GAME_HEIGHT - 7 ? cursorPos.Y + 4 : cursorPos.Y - 8;

            return (x, y);
        }
        public void Initialize(Point cursorPos, string context)
        {
            this.Clear();
            Context = context;
            IsEnabled = true;
            IsVisible = true;

            Position = PlaceWindow(cursorPos);
            RenderScreen();
        }

        public void RenderScreen()
        {
            var color1 = Color.Blue;
            var color2 = Color.LightBlue;
            string title = string.Empty;

            if (Context == "look")
            {
                color1 = Color.Blue;
                color2 = Color.LightBlue;
                title = "LOOKING";
            }
            else if (Context == "throw" || Context.StartsWith("ability."))
            {
                color1 = Color.Yellow;
                color2 = Color.Yellow;
                title = "SELECT TARGET";
            }

            this.DrawBox(new Rectangle(0, 0, Width, Height),
                ShapeParameters.CreateFilled(new ColoredGlyph(Color.Black, Color.Black), new ColoredGlyph(Color.Black, Color.Black)));

            // Boxes
            this.DrawBox(new Rectangle(0, 0, Width, 3),
                ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(color1, Color.Black)));
            this.DrawBox(new Rectangle(0, 2, Width, Height - 4),
                            ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(color1, Color.Black)));
            this.DrawBox(new Rectangle(0, Height - 3, Width, 3),
                            ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(color1, Color.Black)));

            this.ConnectLines(ICellSurface.ConnectedLineThin);

            // Content
            this.Print(Width / 2 - (title.Length / 2) - 1, 1, title, color2, Color.Black);

            var messageContent = Utils.WordWrapString(Text, Width - 4);
            for (int i = 0; i < Math.Min(messageContent.Count, 3); i++)
            {
                this.Print(2, 3 + i, messageContent[i], color2, Color.Black);
            }
            this.Print(Width - Footer.Length - 2, Height - 2, Footer, color2, Color.Black);
        }

        public void CloseScreen()
        {
            this.Clear();
            IsEnabled = false;
        }
    }
}
