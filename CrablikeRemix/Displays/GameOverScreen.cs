using System.Security.Principal;
using CrablikeRemix.GameObjects;
using GoRogue.DiceNotation.Terms;
using Newtonsoft.Json;
using SadConsole.Input;

namespace CrablikeRemix.Displays
{
    public class GameOverScreen : Console, IMessageHandler
    {
        private MessageHistoryScreen MessageHistoryScreen { get; set; }
        private InventoryScreen InventoryScreen { get; set; }
        private SaveMeta? _save { get; set; }

        private MessageWindow? _messageWindow;

        public string Result { get; set; }
        public bool GaveUp { get; set; }

        public GameOverScreen(MessageHistoryScreen historyScreen, InventoryScreen inventoryScreen)
            : base(1, 1)
        {
            MessageHistoryScreen = historyScreen;
            InventoryScreen = inventoryScreen;
            Result = string.Empty;
        }

        public void Initialize()
        {
            this.Clear();
            Resize(GameSettings.GAME_WIDTH, GameSettings.GAME_HEIGHT, true);
            Position = (0, 2);
            IsEnabled = true;
            IsVisible = true;

            if (WorldController.Player.Epitaph == "gave up")
            {
                GaveUp = true;
            }
            else
            {
                GaveUp = false;
            }

            _save = LoadSave();
            RenderScreen();
        }

        public SaveMeta? LoadSave()
        {
            try
            {
                using (StreamReader r = new StreamReader("DataFiles/Save/save.json"))
                {
                    string json = r.ReadToEnd();
                    if (!string.IsNullOrEmpty(json))
                    {
                        var saves = JsonConvert.DeserializeObject<List<SaveMeta>>(json)!.OrderByDescending(r => r.SaveDate).ToList();
                        return saves.FirstOrDefault(s => s.ID == WorldController.Player.ID);
                    }
                    return null;
                }
            }
            catch (FileNotFoundException)
            {
                // No save file
                return null;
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
                    switch (key.Character)
                    {
                        case 'a':
                            Children.Add(MessageHistoryScreen);
                            MessageHistoryScreen.Parent = this;
                            MessageHistoryScreen.Initialize(true);
                            MessageHistoryScreen.IsFocused = true;
                            return true;
                        case 'b':
                            Children.Add(InventoryScreen);
                            InventoryScreen.Parent = this;
                            InventoryScreen.Initialize();
                            InventoryScreen.IsFocused = true;
                            InventoryScreen.RenderScreen();
                            return true;
                        case 'c':
                            if (_save != null && !GaveUp && WorldController.Player.ScoreTracker.EndingState == GameSettings.EndingState.None)
                            {
                                if (WorldController.Player.ScoreTracker.ScoreState == GameSettings.ScoreState.Normal)
                                {
                                    _messageWindow = new MessageWindow(42, 10, "REVERT TO SAVE", "This will let you load your previous save, but will permanently reduce your score by 90%. Are you sure?",
                                        GameSettings.MessageWindowInputType.YesNo, "revert");
                                    Children.Add(_messageWindow);
                                    _messageWindow.Parent = this;
                                    _messageWindow.Initialize();
                                    _messageWindow.IsFocused = true;
                                }
                                else
                                {
                                    Result = "revert";
                                    CloseScreen();
                                }
                                return true;
                            }
                            break;
                        case 'd':
                            if (!GaveUp && WorldController.Player.ScoreTracker.EndingState == GameSettings.EndingState.None)
                            {
                                if (WorldController.Player.ScoreTracker.ScoreState != GameSettings.ScoreState.Revived)
                                {
                                    _messageWindow = new MessageWindow(42, 10, "REVIVE", "This will revive you at full health and energy, but this run will not be scored. Are you sure?",
                                        GameSettings.MessageWindowInputType.YesNo, "revive");
                                    Children.Add(_messageWindow);
                                    _messageWindow.Parent = this;
                                    _messageWindow.Initialize();
                                    _messageWindow.IsFocused = true;
                                }
                                else
                                {
                                    Result = "revive";
                                    CloseScreen();
                                }
                            }
                            return true;
                        case 'z':
                            if (WorldController.Player.ScoreTracker.ScoreState == GameSettings.ScoreState.Revived && WorldController.Player.ScoreTracker.EndingState == GameSettings.EndingState.None)
                            {
                                _messageWindow = new MessageWindow(42, 10, "DIE", "This will erase your save file, and you will not be able to return to this adventure. Are you sure?",
                                GameSettings.MessageWindowInputType.YesNo, "die");
                                Children.Add(_messageWindow);
                                _messageWindow.Parent = this;
                                _messageWindow.Initialize();
                                _messageWindow.IsFocused = true;
                            }
                            else
                            {
                                Result = "die";
                                CloseScreen();
                            }
                            return true;
                    }
                }
                else if (keyboard.IsKeyPressed(Keys.Enter) || keyboard.IsKeyPressed(Keys.Escape))
                {
                    if ((WorldController.Player.ScoreTracker.ScoreState == GameSettings.ScoreState.Revived || WorldController.Player.ScoreTracker.ScoreState == GameSettings.ScoreState.Reverted)
                        && WorldController.Player.ScoreTracker.EndingState == GameSettings.EndingState.None)
                    {
                        _messageWindow = new MessageWindow(42, 10, "DIE", "This will erase your save file, and you will not be able to return to this adventure. Are you sure?",
                        GameSettings.MessageWindowInputType.YesNo, "die");
                        Children.Add(_messageWindow);
                        _messageWindow.Parent = this;
                        _messageWindow.Initialize();
                        _messageWindow.IsFocused = true;
                    }
                    else
                    {
                        Result = "die";
                        CloseScreen();
                    }
                    return true;
                }
            }

            RenderScreen();
            return true;
        }

        public void RenderScreen()
        {
            var victory = WorldController.Player.ScoreTracker.EndingState != GameSettings.EndingState.None;

            var borderColor = victory ? Color.Gold : Color.Red;
            IsFocused = true;
            this.DrawBox(new Rectangle(0, 0, Width, Height),
                ShapeParameters.CreateFilled(new ColoredGlyph(Color.Black, Color.Black), new ColoredGlyph(Color.Black, Color.Black)));

            // Boxes
            this.DrawBox(new Rectangle(0, 0, Width, 3),
                ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(borderColor, Color.Black)));

            this.DrawBox(new Rectangle(0, 2, Width, Height - 4),
                ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(borderColor, Color.Black)));
            this.DrawBox(new Rectangle(0, Height - 3, Width, 3),
                ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(borderColor, Color.Black)));

            this.ConnectLines(ICellSurface.ConnectedLineThin);

            // Content
            if (victory)
            {
                this.Print(28, 1, "C O N G R A T U L A T I O N S", Color.Gold, Color.Black);
            }
            else
            {
                this.Print(34, 1, "Y O U   D I E D", Color.Red, Color.Black);
            }

            var className = WorldController.Player.PlayerClass.ToString();
            this.Print(3, 4, $"{WorldController.Player.Name}, Level {WorldController.Player.GetAttr("level")} {className}, {WorldController.Player.Epitaph}.", Color.LightGray);

            var deathFloor = WorldController.CurrentDungeon!.GetFloorNumber(WorldController.CurrentMap!.ID);
            string deathLocation = string.Empty;
            if (WorldController.Player.ScoreTracker.EndingState == GameSettings.EndingState.Normal)
            {
                deathLocation = "They survived into old age.";
            }
            else if (WorldController.Player.ScoreTracker.EndingState == GameSettings.EndingState.True)
            {
                deathLocation = "They gave their life to seal the abyss forever.";
            }
            else if (deathFloor == -1)
            {
                deathLocation = $"They met their end in the {WorldController.CurrentDungeon.Name}";
            }
            else
            {
                deathLocation = $"They met their end on floor {deathFloor + 1} of the {WorldController.CurrentDungeon.Name}.";
            }
            this.Print(3, 5, deathLocation, Color.LightGray);
            this.Print(3, 6, $"They scored a total of {WorldController.Player.GetScore()} points.", Color.LightGray);

            this.Print(3, 16, "[a] View message history", Color.LightGray);
            this.Print(3, 17, "[b] Check inventory", Color.LightGray);
            this.Print(3, 18, "[c] Revert to last save", (_save == null || GaveUp || victory) ? Color.Gray : Color.LightGray);
            this.Print(3, 19, "[d] Revive", (GaveUp || victory) ? Color.Gray : Color.LightGray);
            if (victory)
            {
                this.Print(3, 20, "[z/enter] Retire", Color.LightGray);
            }
            else
            {
                this.Print(3, 20, "[z/enter] Accept your fate", Color.LightGray);
            }
        }

        public void CloseScreen()
        {
            IsFocused = false;
            IsEnabled = false;
            IsVisible = false;
            this.Clear();
            Parent!.IsFocused = true;
            MessageHistoryScreen.Parent = Parent;
            InventoryScreen.Parent = Parent;
            ((RootScreen)Parent).HandleGameOver(Result);
        }

        public void HandleResult(MessageWindow window)
        {

            switch (window.Context)
            {
                case "revert":
                    if (window.Result == "yes")
                    {
                        Result = "revert";
                        CloseScreen();
                    }
                    break;
                case "revive":
                    if (window.Result == "yes")
                    {
                        Result = "revive";
                        CloseScreen();
                    }
                    break;
                case "die":
                    if (window.Result == "yes")
                    {
                        Result = "die";
                        CloseScreen();
                    }
                    break;
            }
            Children.Remove(window);
        }
    }
}
