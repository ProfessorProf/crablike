using CrablikeRemix.Factories;
using CrablikeRemix.GameObjects;
using Newtonsoft.Json;
using RandomAccessPerlinNoise;
using static GameSettings;
using Keyboard = SadConsole.Input.Keyboard;
using Keys = SadConsole.Input.Keys;

namespace CrablikeRemix.Displays
{
    public class MainMenu : Console, IMessageHandler
    {
        private MainMenuState _menuState;
        private MessageWindow? _messageWindow;
        private ConfigScreen? _configScreen;
        private List<SaveMeta> _saves;
        private int _cursor;
        private int _lines;
        private PlayerClass _playerClass;
        private bool _newGame = true;
        private List<Profile> _profiles;

        public static List<PlayerClass> classes = new List<PlayerClass>()
                {
                    { PlayerClass.Guardian},
                    { PlayerClass.Berserker },
                    { PlayerClass.Spearfisher },
                    { PlayerClass.Aquamancer },
                    { PlayerClass.Lurker }
                };

        public MainMenu()
            : base(GAME_WIDTH, GAME_HEIGHT + CONSOLE_HEIGHT + MESSAGEQUEUE_HEIGHT)
        {
            _menuState = MainMenuState.Top;
            _saves = new List<SaveMeta>();
            _profiles = new List<Profile>();
            Position = (0, 0);
            _cursor = 0;
            _lines = 99;

            if(WorldController.Profile == null)
            {
                WorldController.Profile = Profile.Load();
            }

            Initialize();
        }

        public void Initialize()
        {
            this.Clear();
            _menuState = MainMenuState.Top;
            Position = (0, 0);
            IsEnabled = true;
            IsFocused = true;

            WorldController.Depth = WorldController.Profile!.LastDepth;

            RenderScreen();
        }

        public void LoadGame(string playerId)
        {
            _saves = WorldController.Profile!.Saves;

            var gameData = GameData.Load(playerId);

            if (gameData == null)
            {
                _messageWindow = new MessageWindow(40, 10, "ERROR", "Couldn't load save file.",
                    MessageWindowInputType.OK, "loadError", 15);
                Children.Add(_messageWindow);
                _messageWindow.Initialize();
                _messageWindow.IsFocused = true;
                return;
            }

            var save = _saves!.FirstOrDefault(s => s.ID == playerId);
            if (save == null)
            {
                throw new NullReferenceException("Couldn't find save metadata.");
            }

            if (gameData.Checksum != save.Checksum && !DEBUG_MODE)
            {
                _messageWindow = new MessageWindow(40, 10, "ERROR", "This save file has been tampered with.",
                    MessageWindowInputType.OK, "loadError", 15);
                Children.Add(_messageWindow);
                _messageWindow.Initialize();
                _messageWindow.IsFocused = true;
                return;
            }

            _newGame = false;
            WorldController.SoftInitialize();
            WorldController.ClearDungeons();
            WorldController.LoadGame(gameData);
            WorldController.Profile!.LastDepth = WorldController.Depth;
            WorldController.Profile.Save();

            CloseScreen();
        }

        public void AddLatest()
        {
            var record = new RunRecord(WorldController.Player);
            if (record.Score > 0)
            {
                WorldController.Profile!.Scores.Add(new RunRecord(WorldController.Player));
                WorldController.Profile!.Scores = WorldController.Profile!.Scores.OrderByDescending(r => r.Score).ToList();
                WorldController.Profile!.Scores = WorldController.Profile!.Scores.GetRange(0, Math.Min(20, WorldController.Profile!.Scores.Count));
            }
        }

        public override bool ProcessKeyboard(Keyboard keyboard)
        {
            if (!keyboard.HasKeysDown) return false;

            if (!keyboard.KeysPressed.Any(k => !GameSettings.IgnoreKeys.Contains(k.Key)))
            {
                return false;
            }

            if (_menuState == MainMenuState.Top)
            {
                foreach (var key in keyboard.KeysPressed)
                {
                    switch (key.Character)
                    {
                        case 'a':
                            _menuState = MainMenuState.PickClass;
                            break;
                        case 'b':
                            _menuState = MainMenuState.LoadGame;
                            _saves = WorldController.Profile!.Saves;
                            break;
                        case 'c':
                            _configScreen = new ConfigScreen();
                            Children.Add(_configScreen);
                            _configScreen.Initialize();
                            _configScreen.IsFocused = true;
                            return true;
                        case 'd':
                            _menuState = MainMenuState.HighScores;
                            break;
                        case 'e':
                            _menuState = MainMenuState.AchievementList;
                            break;
                        case 'f':
                            Environment.Exit(0);
                            break;
                    }
                }
            }
            else if (_menuState == MainMenuState.HighScores)
            {
                Initialize();
                _menuState = MainMenuState.Top;
            }
            else if (_menuState == MainMenuState.PickClass)
            {
                foreach (var key in keyboard.KeysPressed)
                {
                    switch (key.Character)
                    {
                        case 'a':
                            _playerClass = PlayerClass.Guardian;
                            _menuState = MainMenuState.PickDepth;
                            RenderScreen();
                            return true;
                        case 'b':
                            _playerClass = PlayerClass.Berserker;
                            _menuState = MainMenuState.PickDepth;
                            RenderScreen();
                            return true;
                        case 'c':
                            _playerClass = PlayerClass.Spearfisher;
                            _menuState = MainMenuState.PickDepth;
                            RenderScreen();
                            return true;
                        case 'd':
                            _playerClass = PlayerClass.Aquamancer;
                            _menuState = MainMenuState.PickDepth;
                            RenderScreen();
                            return true;
                        case 'e':
                            _playerClass = PlayerClass.Lurker;
                            _menuState = MainMenuState.PickDepth;
                            RenderScreen();
                            return true;
                        case 'z':
                            Initialize();
                            _menuState = MainMenuState.Top;
                            return true;
                    }
                }
            }
            else if (_menuState == MainMenuState.LoadGame)
            {
                foreach (var key in keyboard.KeysPressed)
                {
                    if (key == Keys.Up)
                    {
                        _cursor--;
                        if (_cursor < 0) _cursor += _saves.Count;
                    }
                    else if (key == Keys.Down)
                    {
                        _cursor++;
                        if (_cursor >= _saves.Count) _cursor -= _saves.Count;
                    }
                    else if (key == Keys.Escape || key.Character == 'z')
                    {
                        Initialize();
                        _menuState = MainMenuState.Top;
                    }
                    else if (key == Keys.Enter)
                    {
                        var id = _saves[_cursor].ID;
                        LoadGame(id);
                        return true;
                    }
                    else if (key.Character >= 'a' && key.Character <= 't')
                    {
                        var scrollPoint = Math.Max(_cursor - 5, 0);
                        _cursor = key.Character - 'a' + scrollPoint;
                        if (_cursor < _saves.Count)
                        {
                            var id = _saves[_cursor].ID;
                            LoadGame(id);
                            return true;
                        }
                    }
                }
            }
            else if (_menuState == MainMenuState.PickDepth)
            {
                foreach (var key in keyboard.KeysPressed)
                {
                    if (key == Keys.Up)
                    {
                        if (WorldController.Depth > 0)
                            WorldController.Depth--;
                    }
                    else if (key == Keys.Down)
                    {
                        int maxDepth = WorldController.Profile!.GetMaxDepth();
                        if (WorldController.Depth < maxDepth)
                            WorldController.Depth++;
                    }
                    else if (key.Character == 'z')
                    {
                        _menuState = MainMenuState.PickClass;
                    }
                    else if (key == Keys.Enter || key.Character == 'a')
                    {
                        WorldController.Player.Initialize(_playerClass, WorldController.Profile);

                        _messageWindow = new MessageWindow(40, 10, $"{Utils.PlayerClassToString(_playerClass).ToUpper()}, DEPTH {WorldController.Depth}", "What is your name?",
                            MessageWindowInputType.String, "name", 15);
                        Children.Add(_messageWindow);
                        _messageWindow.Initialize();
                        _messageWindow.IsFocused = true;
                        return true;
                    }
                }
            }
            else if (_menuState == MainMenuState.AchievementList)
            {
                foreach (var key in keyboard.KeysPressed)
                {
                    if (key == Keys.Up)
                    {
                        _cursor--;
                        if (_cursor < 0) _cursor = 0;
                    }
                    else if (key == Keys.Down)
                    {
                        _cursor++;
                        if (_cursor >= _lines - 24) _cursor = _lines - 24;
                    }
                    else if (key.Character == '-')
                    {
                        _cursor -= 3;
                        if (_cursor < 0) _cursor = 0;
                    }
                    else if (key.Character == '+')
                    {
                        _cursor += 3;
                        if (_cursor >= _lines - 24) _cursor = _lines - 24;
                    }
                    else if (key.Character == 'r' && DEBUG_MODE)
                    {
                        WorldController.Profile!.Achievements = new List<AchievementData>();
                    }
                    else if (key == Keys.Escape || key.Character == 'z')
                    {
                        Initialize();
                        _menuState = MainMenuState.Top;
                    }
                }
            }
            RenderScreen();

            return base.ProcessKeyboard(keyboard);
        }

        public void RenderScreen()
        {
            IsFocused = true;

            if (_menuState == MainMenuState.Top)
            {
                var noiseGen = new NoiseGenerator(0, 0.9, 3, new[] { Width, Height }, true, Interpolations.Linear);
                for (int i = 0; i < Height; i++)
                {
                    for (int j = 0; j < Width; j++)
                    {
                        var noise = (float)(noiseGen.GetValue(new[] { (double)j / (Width * 30), (double)i / (Height * 30) }) * 0.4);
                        var color = new Color(0, 0, noise);
                        this.SetBackground(j, i, color);
                    }
                }

                this.Print(18, 7, "Crablike");
                this.Print(18, 8, "v2.2.0");
                this.Print(61, 16, "(a) New Game");
                this.Print(60, 18, "(b) Load Game");
                this.Print(59, 20, "(c) Options");
                this.Print(58, 22, "(d) View Scores");
                this.Print(57, 24, "(e) Achievements");
                this.Print(56, 26, "(f) Quit");
            }
            else if (_menuState == MainMenuState.PickClass)
            {
                this.Fill(Color.LightGray, Color.Black, ' ');
                this.Print(40, 2, "SELECT CLASS", Color.LightBlue);
                for (int i = 0; i < 5; i++)
                {
                    Color color = Color.Gray;
                    char label = (char)('a' + i);
                    this.Print(3 + i, 5 + i * 4, $"({label}) - {classes[i]}", Color.LightGray);
                    if (classes[i] == PlayerClass.Guardian)
                    {
                        this.Print(3 + i, 6 + i * 4, "Tough warrior specializing in defense.", color);
                        this.Print(3 + i, 7 + i * 4, "Special Ability: Stand Ground", color);
                    }
                    else if (classes[i] == PlayerClass.Berserker)
                    {
                        this.Print(3 + i, 6 + i * 4, "Aggressive fighter specializing in melee damage.", color);
                        this.Print(3 + i, 7 + i * 4, "Special Ability: Fury", color);
                    }
                    else if (classes[i] == PlayerClass.Spearfisher)
                    {
                        this.Print(3 + i, 6 + i * 4, "Long-range hunter specializing in ranged combat.", color);
                        this.Print(3 + i, 7 + i * 4, "Special Ability: Retrieve Spear", color);
                    }
                    else if (classes[i] == PlayerClass.Aquamancer)
                    {
                        this.Print(3 + i, 6 + i * 4, "Physically weak but skilled in the arcane arts.", color);
                        this.Print(3 + i, 7 + i * 4, "Special Ability: Magic", color);
                    }
                    else if (classes[i] == PlayerClass.Lurker)
                    {
                        this.Print(3 + i, 6 + i * 4, "Master of stealth, ends fights decisively.", color);
                        this.Print(3 + i, 7 + i * 4, "Special Ability: Lurk", color);
                    }

                    this.Print(3, 27, "[z] Cancel", Color.Gold);
                }
            }
            else if (_menuState == MainMenuState.PickDepth)
            {
                this.Fill(Color.LightGray, Color.Black, ' ');
                this.Print(32, 2, "SELECT DESCENSION", Color.LightBlue);
                this.Print(2, 4, "The deeper your descension, the more difficult the game becomes.", Color.Gray);
                this.Print(2, 5, "To unlock deeper depths, complete the game at the lowest descension you can.", Color.Gray);

                int maxDepth = WorldController.Profile!.GetMaxDepth();
                int maxDepthByClass = WorldController.Profile.NormalMaxDepth[_playerClass];
                if (maxDepthByClass == -1)
                {
                    this.Print(2, 6, $"You have never cleared the game as a {Utils.PlayerClassToString(_playerClass)}.", Color.Gray);
                }
                else
                {
                    this.Print(2, 6, $"You have cleared the game as a {Utils.PlayerClassToString(_playerClass)} at Depth {maxDepthByClass}.", Color.Gray);
                }

                if (WorldController.Depth > 0)
                {
                    this.Print(41, 8, "^", Color.DarkBlue);
                }
                this.Print(38, 9, $"DEPTH {WorldController.Depth}", Color.Blue);
                if (WorldController.Depth < maxDepth)
                {
                    this.Print(41, 10, "v", Color.DarkBlue);
                }

                this.Print(2, 10, "Effects:", Color.LightGray);

                if (WorldController.Depth == 0)
                {

                    this.Print(2, 11, "None", Color.Gray);
                }
                else
                {
                    int effectCount = Math.Min(WorldController.Depth * 2, 14);
                    for(int i = 0; i < effectCount; i++)
                    {
                        this.Print(2, 11 + i, DescensionEffects[i], Color.Gray);
                    }
                    if(WorldController.Depth > 7)
                    {
                        this.Print(2, 25, $"Everything in the ocean is {(WorldController.Depth - 7) * 10}% deadlier.", Color.Gray);
                    }
                }
                this.Print(3, 27, "[z] Cancel  [Enter] Accept", Color.Gold);
            }
            else if (_menuState == MainMenuState.RunSummary)
            {
                this.Fill(Color.LightGray, Color.Black, ' ');
                var victory = string.IsNullOrEmpty(WorldController.Player.Epitaph);
                if (victory)
                {
                    this.Print(38, 2, "V I C T O R Y", Color.Gold);
                    var className = WorldController.Player.PlayerClass.ToString();
                    this.Print(3, 4, $"{WorldController.Player.Name}, Level {WorldController.Player.GetAttr("level")} {className}, survived.", Color.LightGray);
                    this.Print(3, 6, $"They scored a total of {WorldController.Player.GetScore()} points.", Color.LightGray);
                }
                else
                {
                    this.Print(38, 2, "Y O U   D I E D", Color.Red);
                    var className = WorldController.Player.PlayerClass.ToString();
                    this.Print(3, 4, $"{WorldController.Player.Name}, Level {WorldController.Player.GetAttr("level")} {className}, {WorldController.Player.Epitaph}.", Color.LightGray);

                    var deathFloor = WorldController.CurrentDungeon!.GetFloorNumber(WorldController.CurrentMap!.ID);
                    string deathLocation = string.Empty;
                    if (deathFloor == -1)
                    {
                        deathLocation = $"They met their end in the {WorldController.CurrentDungeon.Name}";
                    }
                    else
                    {
                        deathLocation = $"They met their end on floor {deathFloor + 1} of the {WorldController.CurrentDungeon.Name}.";
                    }
                    this.Print(3, 5, deathLocation, Color.LightGray);
                    this.Print(3, 6, $"They scored a total of {WorldController.Player.GetScore()} points.", Color.LightGray);
                }
            }
            else if (_menuState == MainMenuState.HighScores)
            {
                this.Fill(Color.LightGray, Color.Black, ' ');
                this.Print(40, 2, "HIGH SCORES", Color.Gold);

                for (int i = 0; i < Math.Min(WorldController.Profile!.Scores.Count, 20); i++)
                {
                    var record = WorldController.Profile!.Scores[i];
                    var color = Color.Gray;
                    if (record.IsLatest)
                    {
                        color = Color.Gold;
                    }
                    this.Print(3, 4 + i, $"{i + 1,2:F0}. {record.Score,5:F0} - {record.PlayerName}, {record.Epitaph}.", color);
                }
            }
            else if (_menuState == MainMenuState.LoadGame)
            {
                this.Fill(Color.LightGray, Color.Black, ' ');
                this.Print(40, 2, "LOAD SAVED GAME", Color.Gold);

                if (_saves.Count > 0)
                {
                    var scrollPoint = Math.Max(_cursor - 5, 0);
                    for (int i = 0; i < Math.Min(_saves.Count - scrollPoint, 20); i++)
                    {
                        var recordId = i + scrollPoint;
                        var record = _saves[recordId];
                        var color = recordId == _cursor ? Color.LightGray : Color.Gray;
                        this.Print(3, 4 + i, $"({(char)('a' + i)}) {record.Summary,5:F0}", color);
                    }
                }
                else
                {
                    this.Print(3, 4, "No saved games found.", Color.Gray);
                }
                this.Print(3, 27, "[z] Cancel  [Enter/letter] Load game", Color.Gold);
            }
            else if (_menuState == MainMenuState.AchievementList)
            {
                this.Fill(Color.LightGray, Color.Black, ' ');
                this.Print(36, 2, "ACHIEVEMENTS", Color.Gold);

                var achievements = AchievementFactory.GetAchievements();
                this.Print(29, 3, $"Achievements Unlocked: {WorldController.Profile!.Achievements!.Count}/{achievements.Count}  ", Color.Gold);

                var lines = new List<string>();

                for (int i = 0; i < achievements.Count; i++)
                {
                    var scrollPoint = _cursor;
                    var recordId = i;
                    var record = achievements[recordId];
                    var unlock = WorldController.Profile!.Achievements!.FirstOrDefault(a => a.ID == record.id);
                    bool isVisible = recordId < 3 || unlock != null;

                    if(!isVisible)
                    {
                        for(int j = Math.Max(0, i - 2); j < Math.Min(achievements.Count, i + 2); j++)
                        {
                            if( j != i && WorldController.Profile!.Achievements!.Any(a => a.ID == achievements[j].id))
                            {
                                isVisible = true;
                            }
                        }
                    }

                    if (isVisible)
                    {
                        if (unlock == null)
                        {
                            lines.Add($"{{{{gray}}}}Achievement #{recordId + 1}: {record.name}{{{{end}}}}");
                            lines.Add($"{{{{gray}}}}{record.description}{{{{end}}}}");
                            lines.Add($"{{{{gray}}}}Not yet accomplished{{{{end}}}}");
                        }
                        else
                        {
                            lines.Add($"{{{{gold}}}}Achievement #{recordId + 1}: {record.name}{{{{end}}}}");
                            lines.Add($"{{{{lightgray}}}}{record.description}{{{{end}}}}");
                            lines.Add($"{{{{lightgray}}}}Achieved by {unlock.PlayerName} on {unlock.UnlockTime!.Value.ToString("d")}{{{{end}}}}");
                        }
                    } 
                    else
                    {
                        lines.Add($"{{{{gray}}}}Achievement #{recordId + 1}: ???{{{{end}}}}");
                    }

                    lines.Add(string.Empty);
                }

                for (int i = _cursor; i < Math.Min(lines.Count, _cursor + 24); i++)
                {
                    Utils.PrintLine(this, (3, 5 + i - _cursor), lines[i], Color.Gray, Color.Gray);
                }
                _lines = lines.Count;
            }
        }

        public void EndGame()
        {
            Position = (0, 0);
            IsEnabled = true;
            IsFocused = true;

            _menuState = MainMenuState.HighScores;
            if (WorldController.Player.ScoreTracker.EndingState == EndingState.Normal)
            {
                WorldController.Profile!.NormalMaxDepth[WorldController.Player.PlayerClass] = Math.Max(WorldController.Profile!.NormalMaxDepth[WorldController.Player.PlayerClass], WorldController.Depth);
            }
            else if (WorldController.Player.ScoreTracker.EndingState == EndingState.True)
            {
                WorldController.Profile!.TrueMaxDepth[WorldController.Player.PlayerClass] = Math.Max(WorldController.Profile!.TrueMaxDepth[WorldController.Player.PlayerClass], WorldController.Depth);
            }

            AddLatest();
            WorldController.Profile!.Save();
            WorldController.Initialize();

            RenderScreen();
        }

        public void CloseScreen()
        {
            IsFocused = false;
            this.Clear();
            IsEnabled = false;
            Parent!.IsFocused = true;

            ((RootScreen)Parent)!._hud.RenderHud();
            WorldController.CurrentMap!.RenderMap();
            if (_newGame)
            {
                var intro = new List<string>()
                {
                    "The ocean has become a hostile place.\n\nAll across the world, tribes and settlements that have been at peace for generations " +
                    "have begun to lash out at their neighbors. Once tame creatures are filled with a mysterious bloodlust.\n\nYour investigations have " +
                    "pointed to this realm as the cause of this sinister curse. The journey was long, but hopefully you can find the source of the corruption.\n\n" +
                    "For starters, maybe you should seek out some fellow crabs."
                };
                WorldController.Root!.ShowBigMessage("A NEW JOURNEY", intro);
                WorldController.Profile!.LastDepth = WorldController.Depth;
                WorldController.Profile.Save();
            }
        }

        public void HandleResult(MessageWindow window)
        {
            switch (window.Context)
            {
                case "name":
                    if (!window.Cancelled)
                    {
                        _newGame = true;
                        WorldController.Player.Name = window.Result;
                        if (string.IsNullOrWhiteSpace(WorldController.Player.Name))
                            WorldController.Player.Name = "Crab";

                        WorldController.Initialize(WorldController.Profile);
                        CloseScreen();
                    }
                    break;
                case "loadError":
                    // do nothing
                    break;
            }
        }
    }
}
