using System.Security.Principal;
using CrablikeRemix.Factories;
using CrablikeRemix.GameObjects;
using GoRogue.DiceNotation.Terms;
using SadConsole.Input;

namespace CrablikeRemix.Displays
{
    public class ConfigScreen : Console
    {
        int _selected;

        public ConfigScreen()
            : base(1, 1)
        {
            _selected = -1;
        }

        public void Initialize()
        {
            this.Clear();

            Resize(GameSettings.GAME_WIDTH, GameSettings.GAME_HEIGHT + 5, true);
            Position = (0, 0);
            IsEnabled = true;
            IsVisible = true;
            _selected = -1;
            GameConfig.Initialize();
            RenderScreen();
        }

        public override bool ProcessKeyboard(Keyboard keyboard)
        {
            if (!keyboard.HasKeysDown) return false;

            if (!keyboard.KeysPressed.Any(k => !GameSettings.IgnoreKeys.Contains(k.Key)))
            {
                return false;
            }

            int count = GameConfig.Items.Count;
            if (keyboard.IsKeyPressed(Keys.Down))
            {
                if (_selected == -1)
                {
                    _selected = 0;
                }
                else
                {
                    _selected++;
                    if (_selected >= count) _selected -= count;
                }
            }
            else if (keyboard.IsKeyPressed(Keys.Up))
            {
                if (_selected == -1)
                {
                    _selected = 0;
                }
                else
                {
                    _selected--;
                    if (_selected < 0) _selected += count;
                }
            }
            else if (keyboard.IsKeyPressed(Keys.Enter) || keyboard.IsKeyPressed(Keys.Right) || keyboard.IsKeyPressed(Keys.Left))
            {
                if (_selected != -1)
                {
                    var item = GameConfig.Items[_selected];
                    var value = item.Value + 1;
                    if (value >= item.Options.Count)
                    {
                        value = 0;
                    }
                    GameConfig.SetConfig(item.ID, value);
                }
            }

            foreach (var key in keyboard.KeysPressed)
            {
                if (key.Character != '\0')
                {
                    int slotId = key.Character - 'a';
                    if (slotId >= 0 && slotId < GameConfig.Items.Count)
                    {
                        if (_selected == slotId)
                        {
                            var item = GameConfig.Items[_selected];
                            var value = item.Value + 1;
                            if (value >= item.Options.Count)
                            {
                                value = 0;
                            }
                            GameConfig.SetConfig(item.ID, value);
                        }
                        else
                        {
                            _selected = slotId;
                        }
                    }
                    else
                    {
                        switch (key.Character)
                        {
                            case 'z':
                            case 'Z':
                                CloseScreen();
                                return true;
                        }
                    }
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
                ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(Color.Purple, Color.Black)));

            this.DrawBox(new Rectangle(0, 2, Width, Height - 4),
                ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(Color.Purple, Color.Black)));
            this.DrawBox(new Rectangle(0, 2, Width, 20),
                ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(Color.Purple, Color.Black)));
            this.DrawBox(new Rectangle(0, Height - 3, Width, 3),
                ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(Color.Purple, Color.Black)));

            this.ConnectLines(ICellSurface.ConnectedLineThin);

            // Content
            var header = $"GAME SETTINGS";
            this.Print(45 - header.Length / 2, 1, header, Color.Purple, Color.Black);
            this.Print(Width - 11, Height - 2, "[z] Close", Color.Purple, Color.Black);

            var count = GameConfig.Items.Count;
            for (int i = 0; i < count; i++)
            {
                var item = GameConfig.Items[i];

                var color = Color.LightGray;
                if (_selected != -1)
                    color = _selected == i ? Color.White : Color.Gray;

                char letter = 'a';
                letter += (char)i;

                var label = $"({letter}) {item.Name}: ";
                this.Print(2, 3 + i, label, color, Color.Black);
                this.Print(2 + label.Length, 3 + i, Utils.TranslateBlocks(GameConfig.GetConfig(item.ID)), _selected == i ? Color.Pink : Color.Purple, Color.Black);
            }

            if (_selected != -1)
            {
                var selectedItem = GameConfig.Items[_selected];
                var lines = Utils.WordWrapString(selectedItem.Description, Width - 4);

                for (int i = 0; i < lines.Count; i++)
                {
                    this.Print(2, 22 + i, Utils.TranslateBlocks(lines[i]), Color.LightGray, Color.Black);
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
