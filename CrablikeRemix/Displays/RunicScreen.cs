using System.Security.Principal;
using CrablikeRemix.Factories;
using CrablikeRemix.GameObjects;
using GoRogue.DiceNotation;
using GoRogue.DiceNotation.Terms;
using SadConsole.Input;

namespace CrablikeRemix.Displays
{
    public class RunicScreen : Console, IMessageHandler
    {
        private Player? _player;
        private int _selectedSlot;
        private MessageWindow? _messageWindow;
        public List<Rune> Runes { get; set; } = new List<Rune>();

        public RunicScreen()
            : base(GameSettings.GAME_WIDTH, GameSettings.GAME_HEIGHT)
        {
        }

        public void Initialize(int tier)
        {
            this.Clear();
            _player = WorldController.Player;
            _selectedSlot = 0;

            Runes = RuneFactory.GetRunesByTier(tier);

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

            if (keyboard.IsKeyPressed(Keys.Up) || keyboard.IsKeyPressed(Keys.NumPad8))
            {
                _selectedSlot--;
                if (_selectedSlot < 0) _selectedSlot += Runes.Count;
            }
            else if (keyboard.IsKeyPressed(Keys.Down) || keyboard.IsKeyPressed(Keys.NumPad2))
            {
                _selectedSlot++;
                if (_selectedSlot >= Runes.Count) _selectedSlot -= Runes.Count;
            }
            else if (keyboard.IsKeyPressed(Keys.Enter))
            {
                PickRune();
                return true;
            }
            else
            {
                var key = keyboard.KeysPressed.First();

                var slot = key.Character - 'a';
                if (slot >= 0 && slot < Runes.Count)
                {
                    if (slot == _selectedSlot)
                    {
                        PickRune();
                        return true;
                    }
                    else
                    {
                        _selectedSlot = slot;
                    }
                }
                else if (key.Character == 'z')
                {
                    CloseScreen();
                    return true;
                }
            }
            RenderScreen();

            return true;
        }

        private void PickRune()
        {
            var rune = Runes[_selectedSlot];
            if (WorldController.Player.Rune != null)
            {
                _messageWindow = new MessageWindow(42, 10, "INSCRIBE RUNE", "You already have a runic inscription. You can't change it until you molt.",
                    GameSettings.MessageWindowInputType.OK, "deny");
                Children.Add(_messageWindow);
                _messageWindow.Parent = this;
                _messageWindow.Initialize();
                _messageWindow.IsFocused = true;
            }
            else
            {
                _messageWindow = new MessageWindow(42, 10, "INSCRIBE RUNE", "Once you inscribe this rune, it will last until your next molt, and can't be changed until then. Proceed?",
                    GameSettings.MessageWindowInputType.YesNo, "inscribe");
                Children.Add(_messageWindow);
                _messageWindow.Parent = this;
                _messageWindow.Initialize();
                _messageWindow.IsFocused = true;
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
            this.Print(2, 1, $"{_player!.Gold,0:C0}", Color.LightBlue, Color.Black);
            this.Print(Width / 2 - 8, 1, "RUNE INSCRIPTION", Color.LightBlue, Color.Black);

            var playerRunic = WorldController.Player.Rune;

            this.Print(2, 4, "Current Rune: ", Color.Gray, Color.Black);

            if (playerRunic == null)
            {
                this.Print(16, 4, "None", Color.LightBlue, Color.Black);
            }
            else
            {
                this.Print(16, 4, playerRunic.Name, Color.LightBlue, Color.Black);
                this.Print(16, 5, playerRunic.Description, Color.LightBlue, Color.Black);
            }

            for (int i = 0; i < Runes.Count; i++)
            {
                char label = 'a';
                label += (char)i;
                Color foreground = Color.LightBlue;
                var runic = Runes[i];
                foreground = _selectedSlot == i ? Color.White : Color.Gray;
                var runicString = $"{label} - {runic.Name} Rune";
                this.Print(2, 7 + 2 * i, runicString, foreground);
                this.Print(6, 8 + 2 * i, runic.Description, foreground);
            }

            this.Print(2, Height - 2, $"[Enter/Letter] Inscribe Runic", Color.LightBlue);
            this.Print(Width - 12, Height - 2, $"[z] Cancel", Color.LightBlue);
        }

        public void HandleResult(MessageWindow window)
        {
            Children.Remove(window);
            switch (window.Context)
            {
                case "deny":
                    // do nothing
                    RenderScreen();
                    break;
                case "inscribe":
                    if (window.Result == "yes")
                    {
                        var runic = Runes[_selectedSlot];
                        WorldController.Player.Rune = runic;
                        WorldController.Player.SaveFastTraits();
                        WorldController.Queue.SendMessage($"You inscribe your shell with the {runic.Name} Rune.");
                        WorldController.Player.SetAttr("maxHealth", WorldController.Player.GetMaxHealth());
                        WorldController.Player.SetAttr("maxEnergy", WorldController.Player.GetMaxEnergy());
                        CloseScreen();
                    }
                    else
                    {
                        RenderScreen();
                    }
                    break;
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
