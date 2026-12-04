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
using SadConsole.Maps.Generators.World;

namespace CrablikeRemix.Displays
{
    public class MessageWindow : Console
    {
        public string Context { get; set; }
        public string Result { get; set; }
        public bool Cancelled { get; set; }
        private GameSettings.MessageWindowInputType InputType { get; set; }
        public string Title { get; set; }
        private string Message { get; set; }
        public int MaxLength { get; set; }

        public MessageWindow(int width, int height, string title, string message, GameSettings.MessageWindowInputType type, string context)
            : base(width, height)
        {
            Context = context;
            InputType = type;
            Message = message;
            Title = title;
            Result = string.Empty;
            MaxLength = Width - 7;
            if (type == GameSettings.MessageWindowInputType.Number)
                MaxLength = 7;
            Cancelled = false;
            Cursor.PrintAppearanceMatchesHost = false;
            Cursor.PrintAppearance = new ColoredGlyph(Color.White, Color.Black);
        }

        public MessageWindow(int width, int height, string title, string message, GameSettings.MessageWindowInputType type, string context, int maxLength)
            : base(width, height)
        {
            Context = context;
            InputType = type;
            Message = message;
            Title = title;
            Result = string.Empty;
            MaxLength = maxLength;
            Cancelled = false;
            Cursor.PrintAppearanceMatchesHost = false;
            Cursor.PrintAppearance = new ColoredGlyph(Color.White, Color.Black);
        }

        public void Initialize()
        {
            this.Clear();
            int parentWidth = Parent!.GetType().IsSubclassOf(typeof(Console)) ? ((Console)Parent).Width : GameSettings.GAME_WIDTH;
            int parentHeight = Parent!.GetType().IsSubclassOf(typeof(Console)) ? ((Console)Parent).Height : GameSettings.GAME_HEIGHT + GameSettings.CONSOLE_HEIGHT + GameSettings.MESSAGEQUEUE_HEIGHT;
            int x = parentWidth / 2 - Width / 2;
            int y = parentHeight / 2 - Height / 2;

            Position = (x, y);
            RenderScreen();

            if (InputType == GameSettings.MessageWindowInputType.Number ||
                InputType == GameSettings.MessageWindowInputType.String)
            {
                Cursor.IsEnabled = false;
                Cursor.IsVisible = true;
                Cursor.Position = (3, Height - 3);
                Cursor.CursorGlyph = '_';
                IsFocused = true;
            }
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
                if (key.Character != '\0')
                {
                    if (InputType == GameSettings.MessageWindowInputType.Multiple)
                    {
                        if (key.Character == 'z')
                        {
                            CloseScreen();
                        }
                        else
                        {
                            int selection = key.Character - 'a';
                            if (selection >= 0 && selection < MaxLength)
                            {
                                Result = key.Character.ToString();
                                CloseScreen();
                            }
                        }
                    }
                    else if (InputType == GameSettings.MessageWindowInputType.YesNo)
                    {
                        if (key.Character == 'y')
                        {
                            Result = "yes";
                            CloseScreen();
                        }
                        else if (key.Character == 'n' || key.Character == 'z')
                        {
                            Result = "no";
                            CloseScreen();
                        }
                    }
                    else
                    {
                        bool canWrite = false;
                        if (InputType == GameSettings.MessageWindowInputType.Number)
                            canWrite = "0123456789".ToArray().Contains(key.Character);
                        else if (InputType == GameSettings.MessageWindowInputType.String)
                            canWrite = key.Character != '\0';

                        if (Cursor.Position.X - 2 > MaxLength)
                            canWrite = false;
                        if (canWrite)
                        {
                            var glyph = new ColoredGlyph(Color.White, Color.Black);
                            Cursor.Print(key.Character.ToString(), glyph, null);
                        }
                    }
                }
                if (InputType == GameSettings.MessageWindowInputType.OK)
                {
                    CloseScreen();
                }
                else if (key == Keys.Back)
                {
                    if (Cursor.Position.X > 3)
                    {
                        Cursor.Left(1).Print(" ").Left(1);
                    }
                }
            }
            if (InputType == GameSettings.MessageWindowInputType.YesNo)
            {
                if (keyboard.IsKeyPressed(Keys.Enter))
                {
                    Result = "yes";
                    CloseScreen();
                    return true;
                }
                else if (keyboard.IsKeyPressed(Keys.Escape))
                {
                    Result = "no";
                    CloseScreen();
                    return true;
                }
            }
            else if (InputType == GameSettings.MessageWindowInputType.Multiple)
            {
                if (keyboard.IsKeyPressed(Keys.Escape))
                {
                    Result = string.Empty;
                    Cancelled = true;
                    CloseScreen();
                    return true;
                }
            }
            else if (InputType == GameSettings.MessageWindowInputType.String ||
                InputType == GameSettings.MessageWindowInputType.Number)
            {
                if (keyboard.IsKeyPressed(Keys.Enter))
                {
                    Result = this.GetString(3, Height - 3, Cursor.Position.X - 3);
                    CloseScreen();
                    return true;
                }
                else if (keyboard.IsKeyPressed(Keys.Escape))
                {
                    Result = string.Empty;
                    Cancelled = true;
                    CloseScreen();
                    return true;
                }
            }

            return base.ProcessKeyboard(keyboard);
        }
        public void RenderScreen()
        {
            IsFocused = true;
            this.DrawBox(new Rectangle(0, 0, Width, Height),
                ShapeParameters.CreateFilled(new ColoredGlyph(Color.Black, Color.Black), new ColoredGlyph(Color.Black, Color.Black)));

            // Boxes
            this.DrawBox(new Rectangle(0, 0, Width, 3),
                ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(Color.Blue, Color.Black)));
            if (InputType == GameSettings.MessageWindowInputType.Number ||
                InputType == GameSettings.MessageWindowInputType.String)
            {
                this.DrawBox(new Rectangle(0, 2, Width, Height - 5),
                            ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(Color.Blue, Color.Black)));
                this.DrawBox(new Rectangle(0, Height - 4, Width, 4),
                                ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(Color.Blue, Color.Black)));
            }
            else
            {
                this.DrawBox(new Rectangle(0, 2, Width, Height - 4),
                            ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(Color.Blue, Color.Black)));
                this.DrawBox(new Rectangle(0, Height - 3, Width, 3),
                                ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(Color.Blue, Color.Black)));
            }
            this.ConnectLines(ICellSurface.ConnectedLineThin);

            // Content
            this.Print(Width / 2 - (Title.Length / 2), 1, Title, Color.LightBlue, Color.Black);

            var messageContent = Utils.WordWrapString(Message, Width - 4);
            for (int i = 0; i < Math.Min(messageContent.Count, Height - 7); i++)
            {
                this.Print(2, 3 + i, messageContent[i], Color.LightGray, Color.Black);
            }

            if (InputType == GameSettings.MessageWindowInputType.Number ||
                InputType == GameSettings.MessageWindowInputType.String)
            {
                this.Print(2, Height - 3, ">", Color.LightGray, Color.Black);
                this.Print(2, Height - 2, "[Enter] Accept, [Esc] Cancel", Color.LightBlue, Color.Black);
            }
            else if (InputType == GameSettings.MessageWindowInputType.Multiple)
            {
                this.Print(Width - 16, Height - 2, "[z/Esc] Cancel", Color.LightBlue, Color.Black);
            }
            else if (InputType == GameSettings.MessageWindowInputType.YesNo)
            {
                this.Print(2, Height - 2, "[y/Enter] Yes, [n/Esc] No", Color.LightBlue, Color.Black);
            }
            else if (InputType == GameSettings.MessageWindowInputType.OK)
            {
                this.Print(2, Height - 2, "Press any key to continue", Color.LightBlue, Color.Black);
            }
        }

        public void CloseScreen()
        {
            IsFocused = false;
            Cursor.IsVisible = false;
            Cursor.IsEnabled = false;
            this.Clear();
            Parent!.IsFocused = true;
            ((IMessageHandler)Parent).HandleResult(this);
        }
    }
}
