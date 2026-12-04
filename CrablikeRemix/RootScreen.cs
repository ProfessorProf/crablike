using CrablikeRemix;
using CrablikeRemix.Displays;
using CrablikeRemix.Factories;
using CrablikeRemix.GameObjects;
using GoRogue;
using Newtonsoft.Json;
using SadConsole.Input;
using SadConsole.UI.Controls;
using SadRogue.Primitives;
using TinkerWorX.AccidentalNoiseLibrary;
using static GameSettings;
using static SadConsole.Settings;

namespace CrablikeRemix
{
    public class RootScreen : ScreenObject, IMessageHandler
    {
        private MessageQueue _messageQueue;
        private MessageHistoryScreen _messageHistory;
        private MessageWindow? _messageWindow;
        public Hud _hud;
        private InventoryScreen InventoryScreen;
        private ShopScreen ShopScreen;
        private InfoScreen InfoScreen;
        private LookWindow LookWindow;
        public PerkScreen PerkScreen;
        public SpellScreen SpellScreen;
        public RunicScreen RunicScreen;
        public MonsterMemoryScreen MonsterMemoryScreen;
        public ItemDetailScreen ItemDetailScreen;
        public Manual Manual;
        public GameOverScreen GameOverScreen;
        private MainMenu MainMenu;
        public RootInputMode InputMode;
        public string InputContext;
        public List<string> DialogueQueue = new List<string>();
        public bool DoShowMessage;

        public RootScreen()
        {
            _messageQueue = new MessageQueue();
            _messageHistory = new MessageHistoryScreen(_messageQueue);
            WorldController.Queue = _messageQueue;
            WorldController.Root = this;
            _hud = new Hud();
            ItemDetailScreen = new ItemDetailScreen();
            ItemDetailScreen.IsEnabled = false;
            InventoryScreen = new InventoryScreen(ItemDetailScreen);
            InventoryScreen.IsEnabled = false;
            ShopScreen = new ShopScreen();
            ShopScreen.IsEnabled = false;
            InfoScreen = new InfoScreen();
            LookWindow = new LookWindow();
            PerkScreen = new PerkScreen();
            PerkScreen.IsEnabled = false;
            SpellScreen = new SpellScreen();
            SpellScreen.IsEnabled = false;
            RunicScreen = new RunicScreen();
            RunicScreen.IsEnabled = false;
            MonsterMemoryScreen = new MonsterMemoryScreen();
            MonsterMemoryScreen.IsEnabled = false;
            Manual = new Manual("basics");
            Manual.IsEnabled = false;
            GameOverScreen = new GameOverScreen(_messageHistory, InventoryScreen);
            GameOverScreen.IsEnabled = false;
            MainMenu = new MainMenu();
            Children.Add(WorldController.MapConsole);
            Children.Add(_messageQueue.MessageConsole);
            Children.Add(_messageHistory);
            Children.Add(_hud.HudConsole);
            Children.Add(InventoryScreen);
            Children.Add(ShopScreen);
            Children.Add(InfoScreen);
            Children.Add(LookWindow);
            Children.Add(PerkScreen);
            Children.Add(SpellScreen);
            Children.Add(RunicScreen);
            Children.Add(MonsterMemoryScreen);
            Children.Add(ItemDetailScreen);
            Children.Add(Manual);
            Children.Add(GameOverScreen);
            Children.Add(MainMenu);
            MainMenu.RenderScreen();
            MainMenu.IsFocused = true;
            MainMenu.UseKeyboard = true;

            InputMode = RootInputMode.Default;
            InputContext = string.Empty;
        }

        public override bool ProcessKeyboard(Keyboard keyboard)
        {
            if (!keyboard.HasKeysDown) return false;

            if (!keyboard.KeysPressed.Any(k => !IgnoreKeys.Contains(k.Key)))
            {
                return false;
            }

            try
            {
                if (_messageQueue.Waiting)
                {
                    _messageQueue.ShowMessage();
                    if (WorldController.Player.IsDead() && _messageQueue.IsEmpty())
                    {
                        _messageQueue.ClearMessages();
                        GameOverScreen.Initialize();
                    }
                    else if (WorldController.Player.NeedsNewPerk())
                    {
                        PerkScreen.Initialize();
                    }
                    else if (InputContext == "quit")
                    {
                        Environment.Exit(0);
                    }
                    return true;
                }

                WorldController.Queue.ClearMessages();
                bool move = false;
                var moveDirection = Direction.None;
                DoShowMessage = true;

                WorldController.Player.Alerted = false;

                var rotateClockwise = (keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift)) && GameConfig.GetConfig("shiftTurn") == "Enabled";

                if (keyboard.IsKeyPressed(Keys.NumPad1))
                {
                    move = true;
                    moveDirection = !rotateClockwise ? Direction.DownLeft : Direction.Left;
                }
                else if (keyboard.IsKeyPressed(Keys.NumPad2))
                {
                    move = true;
                    moveDirection = !rotateClockwise ? Direction.Down : Direction.DownLeft;
                }

                if (keyboard.IsKeyPressed(Keys.NumPad3))
                {
                    move = true;
                    moveDirection = !rotateClockwise ? Direction.DownRight : Direction.Down;
                }
                else if (keyboard.IsKeyPressed(Keys.NumPad4))
                {
                    move = true;
                    moveDirection = !rotateClockwise ? Direction.Left : Direction.UpLeft;
                }
                else if (keyboard.IsKeyPressed(Keys.NumPad5))
                {
                    move = true;
                    moveDirection = Direction.None;
                }
                else if (keyboard.IsKeyPressed(Keys.NumPad6))
                {
                    move = true;
                    moveDirection = !rotateClockwise ? Direction.Right : Direction.DownRight;
                }
                else if (keyboard.IsKeyPressed(Keys.NumPad7))
                {
                    move = true;
                    moveDirection = !rotateClockwise ? Direction.UpLeft : Direction.Up;
                }
                else if (keyboard.IsKeyPressed(Keys.NumPad8))
                {
                    move = true;
                    moveDirection = !rotateClockwise ? Direction.Up : Direction.UpRight;
                }
                else if (keyboard.IsKeyPressed(Keys.NumPad9))
                {
                    move = true;
                    moveDirection = !rotateClockwise ? Direction.UpRight : Direction.Right;
                }

                if (!move)
                {
                    // Check for arrow keys
                    if (keyboard.IsKeyPressed(Keys.Up))
                    {
                        move = true;
                        moveDirection = rotateClockwise ? Direction.UpRight : Direction.Up;
                    }
                    else if (keyboard.IsKeyPressed(Keys.Right))
                    {
                        move = true;
                        moveDirection = rotateClockwise ? Direction.DownRight : Direction.Right;
                    }
                    else if (keyboard.IsKeyPressed(Keys.Down))
                    {
                        move = true;
                        moveDirection = rotateClockwise ? Direction.DownLeft : Direction.Down;
                    }
                    else if (keyboard.IsKeyPressed(Keys.Left))
                    {
                        move = true;
                        moveDirection = rotateClockwise ? Direction.UpLeft : Direction.Left;
                    }
                }

                if (!move)
                {
                    char command = keyboard.KeysPressed.Where(k => k.Character != '\0').FirstOrDefault().Character;
                    if (InputMode == RootInputMode.Target)
                    {
                        if (command == 'z' || keyboard.IsKeyPressed(Keys.Escape))
                        {
                            InputMode = RootInputMode.Default;
                            WorldController.MapConsole.Cursor.IsVisible = false;
                            WorldController.MapConsole.Cursor.IsEnabled = false;
                            LookWindow.CloseScreen();
                        }
                        else if (keyboard.IsKeyPressed(Keys.Tab))
                        {
                            var targets = WorldController.Player.VisibleObjects()
                                .Where(o => o.GameObjectType() == typeof(Entity))
                                .Select(o => (Entity)o)
                                .Where(e => !e.IsPlayer() && WorldController.Player.CanSee(e))
                                .OrderBy(o => o.Position.Y)
                                .ThenBy(o => o.Position.X)
                                .ToList();

                            if (targets.Count > 0)
                            {
                                var currentTargetIndex = -1;
                                var currentTarget = targets.FirstOrDefault(t => t.Position == WorldController.MapConsole.Cursor.Position);
                                if (currentTarget != null)
                                {
                                    currentTargetIndex = targets.IndexOf(currentTarget);
                                }
                                currentTargetIndex++;
                                if (currentTargetIndex >= targets.Count)
                                    currentTargetIndex = 0;

                                var nextTarget = targets[currentTargetIndex];
                                WorldController.MapConsole.Cursor.Position = nextTarget.Position;
                            }
                        }
                        else if ((InputContext == "throw" || InputContext.StartsWith("ability.")) && (command == 't' || keyboard.IsKeyPressed(Keys.Enter)))
                        {
                            if (InputContext == "throw")
                            {
                                if (WorldController.Player.Throw(WorldController.MapConsole.Cursor.Position))
                                {
                                    InputMode = RootInputMode.Default;
                                    WorldController.MapConsole.Cursor.IsVisible = false;
                                    WorldController.MapConsole.Cursor.IsEnabled = false;
                                    LookWindow.CloseScreen();
                                }
                            }
                            else
                            {
                                var abilityName = InputContext.Substring(InputContext.IndexOf('.') + 1);
                                var ability = WorldController.Player.GetAbilities().FirstOrDefault(a => a.Name == abilityName);
                                if (ability != null)
                                {
                                    if (WorldController.Player.UseAbility(ability, null, WorldController.MapConsole.Cursor.Position))
                                    {
                                        InputMode = RootInputMode.Default;
                                        WorldController.MapConsole.Cursor.IsVisible = false;
                                        WorldController.MapConsole.Cursor.IsEnabled = false;
                                        LookWindow.CloseScreen();
                                    }
                                }
                            }

                        }
                        else if (command == 'm')
                        {
                            // Monster memory
                            var position = WorldController.MapConsole.Cursor.Position;
                            var tile = WorldController.CurrentMap!.GetTile(position);
                            if (tile != null)
                            {
                                var monster = tile.Occupant();
                                if (monster != null && !monster.IsPlayer())
                                {
                                    MonsterMemoryScreen.Initialize(monster);
                                    MonsterMemoryScreen.RenderScreen();
                                }
                            }
                        }
                    }
                    else if (InputMode == RootInputMode.Direction)
                    {
                        if (command == 'z' || keyboard.IsKeyPressed(Keys.Escape))
                        {
                            InputMode = RootInputMode.Default;
                            WorldController.MapConsole.Cursor.IsVisible = false;
                            WorldController.MapConsole.Cursor.IsEnabled = false;
                        }
                    }
                    else
                    {
						List<Tile> doorTiles;
                        var tile = WorldController.CurrentMap!.GetTile(WorldController.Player.Position);
                        switch (command)
                        {
                            case '.':
                                move = true;
                                moveDirection = Direction.None;
                                break;
                            case ',':
                            case 'g':
                                if (tile != null && tile.Items().Count > 1)
                                {
                                    InventoryScreen.Initialize(",");
                                    InventoryScreen.UseGroundItems = true;
                                    InventoryScreen.RenderScreen();
                                }
                                else
                                {
                                    WorldController.Player.PickUpItem();
                                }
                                break;
                            case '>':
                                if (WorldController.CurrentMap!.Guardian != null && tile != null && tile.Staircase != null)
                                {
                                    _messageWindow = new MessageWindow(42, 10, "THE BARRIER", $"A powerful barrier is blocking this passage. Forcing your way through it may be dangerous! Proceed?",
                                        MessageWindowInputType.YesNo, ">", 1);
                                    Children.Add(_messageWindow);
                                    _messageWindow.Initialize();
                                    _messageWindow.IsFocused = true;
                                }
                                else
								{
									WorldController.GoDown();
                                }
                                break;
                            case '<':
                                if (WorldController.CurrentMap!.Guardian != null && tile != null && tile.Staircase != null)
                                {
                                    _messageWindow = new MessageWindow(42, 10, "THE BARRIER", $"A powerful barrier is blocking this passage. Forcing your way through it may be dangerous! Proceed?",
                                        MessageWindowInputType.YesNo, "<", 1);
                                    Children.Add(_messageWindow);
                                    _messageWindow.Initialize();
                                    _messageWindow.IsFocused = true;
                                }
                                else
								{
									WorldController.GoUp();
                                }
                                break;
                            case '?':
                                OpenManual();
                                break;
                            case 'a':
                            case 'e':
                                if (command == 'a' && (keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl)))
                                {
                                    _messageQueue.SendMessage("Pick a direction:");
                                    InputMode = RootInputMode.Direction;
                                    InputContext = "attack";
                                    WorldController.MapConsole.Cursor.IsVisible = true;
                                    WorldController.MapConsole.Cursor.Position = WorldController.Player.Position;
                                }
                                else
                                {
                                    OpenInventory(command.ToString());
                                }
                                break;
                            case 'd':
                                if (keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl))
                                {
                                     // Toggle debug mode
                                }
                                else
                                {
                                    OpenInventory(command.ToString());
                                }
                                break;
                            case 'A':
                                InfoScreen.Initialize(2);
                                InfoScreen.RenderScreen();
                                break;
                            case 'b':
                                if (WorldController.CurrentMap!.Traits.Contains("overworld"))
                                {
                                    _messageQueue.SendMessage("Not here.");
                                }
                                else if (WorldController.Player.GetAttr("energy") < 5)
                                {
                                    _messageQueue.SendMessage("Not enough energy.");
                                }
                                else if (WorldController.Player.HasCondition("Confused"))
                                {
                                    _messageQueue.SendMessage("Not while confused.");
                                }
                                else
                                {
                                    _messageQueue.SendMessage("Pick a direction:");
                                    InputMode = RootInputMode.Direction;
                                    InputContext = "bash";
                                    WorldController.MapConsole.Cursor.IsVisible = true;
                                    WorldController.MapConsole.Cursor.Position = WorldController.Player.Position;
                                }
                                break;
                            case 'B':
                                var bashAbility = AbilityFactory.NewAbility("playerBash");
                                _messageQueue.SendMessage($"Bash attack: {WorldController.Player.GetDamage(bashAbility, null, true)}, " +
                                    $"{Utils.IntToBonus(WorldController.Player.GetAccuracy(bashAbility), true)} to hit");
                                break;
                            case 'c':
                                if (keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl))
                                {
                                    WorldController.GoUpOrDown();
                                }
                                else
                                {
                                    if (WorldController.CurrentMap!.Traits.Contains("overworld"))
                                    {
                                        _messageQueue.SendMessage("Not here.");
                                    }
                                    doorTiles = WorldController.CurrentMap!.GetAdjacentTiles(WorldController.Player.Position).Values
                                        .Where(o => o.Door() != null && !o.Door()!.IsClosed && !o.Door()!.IsHidden).ToList();
                                    if (doorTiles.Count() == 0)
                                    {
                                        _messageQueue.SendMessage("There aren't any open doors nearby.");
                                    }
                                    else if (doorTiles.Count() == 1)
                                    {
                                        var doorTile = doorTiles.First();
                                        if (doorTile.Items().Count > 0)
                                        {
                                            _messageQueue.SendMessage("There's something in the way.");
                                        }
                                        else
                                        {
                                            doorTile.Door()!.Close(WorldController.Player);
                                        }
                                    }
                                    else
                                    {
                                        _messageQueue.SendMessage("Pick a direction:");
                                        InputMode = RootInputMode.Direction;
                                        InputContext = "close";
                                        WorldController.MapConsole.Cursor.IsVisible = true;
                                        WorldController.MapConsole.Cursor.Position = WorldController.Player.Position;
                                    }
                                }
                                break;
                            case 'i':
                                InventoryScreen.Initialize();
                                InventoryScreen.RenderScreen();
                                break;
                            case 'I':
                            case 'E':
                                InventoryScreen.Initialize();
                                InventoryScreen.EquipmentView = true;
                                InventoryScreen.RenderScreen();
                                break;
                            case 'l':
                                if (keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl))
                                {
                                    WorldController.Player.TogglePearl();
                                }
                                else
                                {
                                    InputMode = RootInputMode.Target;
                                    InputContext = "look";
                                    WorldController.MapConsole.Cursor.IsVisible = true;
                                    WorldController.MapConsole.Cursor.IsEnabled = true;
                                    WorldController.MapConsole.Cursor.Position = WorldController.Player.Position;
                                    LookWindow.Initialize(WorldController.Player.Position, InputContext);
                                    LookWindow.Text = WorldController.CurrentMap!.DescribeTile(WorldController.Player.Position, InputContext);
                                    LookWindow.Footer = WorldController.CurrentMap!.DescribeTileFooter(WorldController.Player.Position, InputContext);
                                }
                                break;
                            case 'H':
                                _messageHistory.Initialize();
                                break;
                            case 'm':

                                if (keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl))
                                {
                                    OpenManual();
                                }
                                else
                                {
                                    if (WorldController.CurrentMap!.Traits.Contains("overworld"))
                                    {
                                        _messageQueue.SendMessage("Not here.");
                                    }
                                    else if (WorldController.Player.HasCondition("Molt Ready"))
                                    {
                                        _messageWindow = new MessageWindow(42, 10, "MOLT SHELL", $"Are you sure you want to molt your shell?",
                                            MessageWindowInputType.YesNo, "molt", WorldController.Player.Abilities.Count);
                                        Children.Add(_messageWindow);
                                        _messageWindow.Initialize();
                                        _messageWindow.IsFocused = true;
                                    }
                                    else
                                    {
                                        _messageQueue.SendMessage("You aren't ready to molt.");
                                    }
                                }
                                break;
                            case 'M':
                                if (WorldController.Player.HasAmmo())
                                {
                                    var throwAbility = AbilityFactory.NewAbility("throw");
                                    _messageQueue.SendMessage($"Ranged attack: {WorldController.Player.GetDamage(throwAbility, null, true)}, " +
                                        $"{Utils.IntToBonus(WorldController.Player.GetAccuracy(throwAbility), true)} to hit");
                                }
                                else
                                {
                                    _messageQueue.SendMessage("Your quiver is empty.");
                                }
                                break;
                            case 'o':
                                if (WorldController.CurrentMap!.Traits.Contains("overworld"))
                                {
                                    _messageQueue.SendMessage("Not here.");
                                }
                                else
                                {
                                    doorTiles = WorldController.CurrentMap!.GetAdjacentTiles(WorldController.Player.Position).Values
                                        .Where(o => o.Door() != null && o.Door()!.IsClosed && !o.Door()!.IsHidden).ToList();
                                    if (doorTiles.Count() == 0)
                                    {
                                        _messageQueue.SendMessage("There aren't any closed doors nearby.");
                                    }
                                    else if (doorTiles.Count() == 1)
                                    {
                                        var doorTile = doorTiles.First();
                                        var door = doorTile.Door()!;
                                        door.Open(WorldController.Player);
                                        doorTile.Transparent = !door.IsClosed;
                                        WorldController.CurrentMap.SetTile(doorTile);
                                    }
                                    else
                                    {
                                        _messageQueue.SendMessage("Pick a direction:");
                                        InputMode = RootInputMode.Direction;
                                        InputContext = "open";
                                        WorldController.MapConsole.Cursor.IsVisible = true;
                                        WorldController.MapConsole.Cursor.Position = WorldController.Player.Position;
                                    }
                                }
                                break;
                            case 'P':
                                InfoScreen.Initialize(1);
                                InfoScreen.RenderScreen();
                                break;
                            case 'r':
                                if ((keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl)) && GameSettings.DEBUG_MODE)
                                {
                                    for (int i = 0; i < GameSettings.GAME_WIDTH; i++)
                                    {
                                        for (int j = 0; j < GameSettings.GAME_HEIGHT; j++)
                                        {
                                            WorldController.CurrentMap!.MemorizeTile((i, j));
                                        }
                                    }
                                    var traps = WorldController.CurrentMap!.GetTraps();
                                    foreach (var trap in traps)
                                    {
                                        WorldController.CurrentMap.QueueTileEffect(trap.Position, Color.White, true);
                                    }
                                }
                                break;
                            case 's':
                                if (keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl))
                                {
                                    WorldController.SaveGame();
                                    _messageWindow = new MessageWindow(42, 10, "GAME SAVED", "Game saved. Do you want to keep playing?",
                                        MessageWindowInputType.YesNo, "save");
                                    Children.Add(_messageWindow);
                                    _messageWindow.Initialize();
                                    _messageWindow.IsFocused = true;
                                }
                                else
                                {
                                    if (WorldController.CurrentMap!.Traits.Contains("overworld"))
                                    {
                                        _messageQueue.SendMessage("Not here.");
                                    }
                                    else
                                    {
                                        WorldController.Player.Search();
                                    }
                                }
                                break;
                            case 'S':
                                InfoScreen.Initialize(0);
                                InfoScreen.RenderScreen();
                                break;
                            case 't':
                                if (keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl))
                                {
                                    _messageQueue.SendMessage($"Time passed since game began: {WorldController.Ticks} Ticks");
                                }
                                else
                                {
                                    if (WorldController.CurrentMap!.Traits.Contains("overworld"))
                                    {
                                        _messageQueue.SendMessage("Not here.");
                                    }
                                    else if (WorldController.Player.HasAmmo())
                                    {
                                        InputMode = RootInputMode.Target;
                                        InputContext = "throw";
                                        WorldController.MapConsole.Cursor.IsVisible = true;
                                        WorldController.MapConsole.Cursor.IsEnabled = true;
                                        WorldController.MapConsole.Cursor.Position = WorldController.CurrentMap!.NearestTarget();
                                        LookWindow.Initialize(WorldController.Player.Position, InputContext);
                                        LookWindow.Position = LookWindow.PlaceWindow(WorldController.CurrentMap!.MapConsole.Cursor.Position);
                                        LookWindow.Text = WorldController.CurrentMap!.DescribeTile(WorldController.MapConsole.Cursor.Position, InputContext);
                                        LookWindow.Footer = WorldController.CurrentMap!.DescribeTileFooter(WorldController.MapConsole.Cursor.Position, InputContext);
                                    }
                                    else
                                    {
                                        _messageQueue.SendMessage("Your quiver is empty.");
                                    }
                                }
                                break;
                            case 'T':
                                if (WorldController.CurrentMap!.Traits.Contains("overworld"))
                                {
                                    _messageQueue.SendMessage("Not here.");
                                }
                                else
                                {
                                    _messageQueue.SendMessage("Pick a direction:");
                                    InputMode = RootInputMode.Direction;
                                    InputContext = "talk";
                                    WorldController.MapConsole.Cursor.IsVisible = true;
                                    WorldController.MapConsole.Cursor.Position = WorldController.Player.Position;
                                }
                                break;
                            case 'w':
                                if (WorldController.Player.LastWork > 0)
                                {
                                    _messageQueue.SendMessage($"Your last action took {WorldController.Player.LastWork} work.");
                                }
                                else
                                {
                                    _messageQueue.SendMessage($"Your last action took no work.");
                                }
                                break;
                            case 'W':
                                if ((keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl)) && GameSettings.DEBUG_MODE)
                                {
                                    var item = ItemFactory.NewItem("sword of debug", WorldController.Player.Position);
                                    WorldController.Player.Inventory.Add(item!);
                                    item = ItemFactory.NewItem("void pearl", WorldController.Player.Position);
                                    WorldController.Player.Inventory.Add(item!);
                                    item = ItemFactory.NewItem("pelagic pearl", WorldController.Player.Position);
                                    WorldController.Player.Inventory.Add(item!);
                                    item = ItemFactory.NewItem("caloric pearl", WorldController.Player.Position);
                                    WorldController.Player.Inventory.Add(item!);
                                    _messageQueue.SendMessage("Yeah.");
                                }
                                else
                                {
                                    _messageQueue.SendMessage($"Melee attack: {WorldController.Player.GetDamage(null, null, true)}, {Utils.IntToBonus(WorldController.Player.GetAccuracy(), true)} to hit");
                                }
                                break;
                            case 'x':
                                var exp = (int)WorldController.Player.GetAttr("experience");
                                var next = WorldController.Player.ToNextLevel();
                                var level = WorldController.Player.GetAttr("level");
                                if (level == 30)
                                {
                                    _messageQueue.SendMessage("Further experience won't increase your level.");
                                }
                                else
                                {
                                    _messageQueue.SendMessage($"Experience: {exp}/{next}, {next - exp} until level up");
                                }
                                break;
                            case 'z':
                                // Use an ability
                                _messageWindow = new MessageWindow(52, Math.Max(WorldController.Player.GetAbilities().Count() + 8, 10), "USE ABILITY", $"Select an ability:\n{WorldController.Player.GetAbilityList()}",
                                    MessageWindowInputType.Multiple, "ability", WorldController.Player.GetAbilities().Count);
                                Children.Add(_messageWindow);
                                _messageWindow.Initialize();
                                _messageWindow.IsFocused = true;
                                break;
                            case '`':
                                WorldController.Player.TogglePearl();
                                break;
                            case 'Q':

                                WorldController.SaveGame();
                                _messageWindow = new MessageWindow(42, 10, "QUIT", "Are you sure you want to end your journey? Your game won't be scored.",
                                    MessageWindowInputType.YesNo, "quit");
                                Children.Add(_messageWindow);
                                _messageWindow.Initialize();
                                _messageWindow.IsFocused = true;
                                break;
                        }
                    }
                }

                if (move)
                {
                    if (InputMode == RootInputMode.Target)
                    {
                        WorldController.CurrentMap!.MoveCursor(moveDirection);
                        LookWindow.Text = WorldController.CurrentMap!.DescribeTile(WorldController.CurrentMap!.MapConsole.Cursor.Position, InputContext);
                        LookWindow.Footer = WorldController.CurrentMap!.DescribeTileFooter(WorldController.CurrentMap!.MapConsole.Cursor.Position, InputContext);
                        LookWindow.Position = LookWindow.PlaceWindow(WorldController.CurrentMap!.MapConsole.Cursor.Position);
                    }
                    else if (InputMode == RootInputMode.Direction)
                    {
                        var targetTile = WorldController.CurrentMap!.GetTile(WorldController.Player.Position + moveDirection);
                        if (targetTile != null)
                        {
                            switch (InputContext)
                            {
                                case "open":
                                    if (targetTile.Door() == null)
                                    {
                                        _messageQueue.SendMessage("There's no door there.");
                                    }
                                    else if (targetTile.Door()!.IsClosed == false)
                                    {
                                        _messageQueue.SendMessage("That door is already open.");
                                    }
                                    else
                                    {
                                        var door = targetTile.Door()!;
                                        door.Open(WorldController.Player);
                                        targetTile.Transparent = !door.IsClosed;
                                        WorldController.CurrentMap.SetTile(targetTile);
                                    }
                                    break;
                                case "close":
                                    if (targetTile.Door() == null)
                                    {
                                        _messageQueue.SendMessage("There's no door there.");
                                    }
                                    else if (targetTile.Door()!.IsClosed == true)
                                    {
                                        _messageQueue.SendMessage("That door is already closed.");
                                    }
                                    else if (targetTile.Items().Count > 0)
                                    {
                                        _messageQueue.SendMessage("There's something in the way.");
                                    }
                                    else
                                    {
                                        targetTile.Door()!.Close(WorldController.Player);
                                    }
                                    break;
                                case "bash":
                                    WorldController.Player.Bash(moveDirection);
                                    break;
                                case "attack":
                                    WorldController.Player.ForceAttack(moveDirection);
                                    break;
                                case "talk":
                                    var shop = WorldController.MerchantInDirection(moveDirection);
                                    if (shop != null && (shop.Inventory.Count > 0 || WorldController.Player.Inventory.Count > 0))
                                    {
                                        ShopScreen.Initialize(shop);
                                        ShopScreen.RenderScreen();
                                    }
                                    else
                                    {
                                        WorldController.Player.Talk(moveDirection);
                                    }
                                    break;
                                default:
                                    if (InputContext.StartsWith("ability"))
                                    {
                                        var abilityName = InputContext.Substring(InputContext.IndexOf('.') + 1);
                                        var ability = WorldController.Player.GetAbilities().FirstOrDefault(a => a.Name == abilityName);
                                        if (ability != null)
                                        {
                                            if (InputMode == RootInputMode.Direction)
                                            {
                                                WorldController.Player.UseAbility(ability, moveDirection);
                                            }
                                            else
                                            {
                                                WorldController.Player.UseAbility(ability, null, WorldController.MapConsole.Cursor.Position);
                                            }
                                        }
                                        else
                                        {
                                            throw new Exception($"Player used nonexistent ability {abilityName}.");
                                        }
                                    }
                                    break;
                            }
                        }
                        InputMode = RootInputMode.Default;
                        WorldController.MapConsole.Cursor.IsVisible = false;
                    }
                    else
                    {
                        if (keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl))
                        {

                            if (WorldController.CurrentMap!.Traits.Contains("overworld")
                                && moveDirection == Direction.None)
                            {
                                _messageQueue.SendMessage("Not here.");
                            }
                            else
                            {
                                WorldController.Player.Run(moveDirection);
                            }
                        }
                        else
                        {
                            WorldController.Player.Move(WorldController.Player.Position + moveDirection);
                        }
                    }
                }

                if (DoShowMessage)
                    _messageQueue.ShowMessage();
                _hud.RenderHud();

                if (!InventoryScreen.IsEnabled && !PerkScreen.IsEnabled && !SpellScreen.IsEnabled)
                {
                    WorldController.Player.PrepareFOV();
                    WorldController.CurrentMap!.RenderMap();
                    if (InputMode == RootInputMode.Target) LookWindow.RenderScreen();
                }

                if (WorldController.Player.IsDead() && !_messageQueue.Waiting)
                {
                    _messageQueue.ClearMessages();
                    GameOverScreen.Initialize();
                }
            }
            catch (Exception e)
            {
                // Record error

                var logFile = "DataFiles/log.txt";
                using (var sw = new StreamWriter(logFile, true))
                {
                    sw.WriteLine($"Error logged at {DateTime.Now}");

                    sw.WriteLine(e.Message);
                    sw.Write(e.StackTrace);
                    sw.WriteLine();
                }

                throw;
            }

            return true;
        }

        public void OpenInventory(string command, bool equipmentView = false)
        {
            InventoryScreen.Initialize(command, WorldController.Player.IdentifiedItems.Contains(command));
            InventoryScreen.EquipmentView = equipmentView;
            InventoryScreen.RenderScreen();
            InventoryScreen.IsEnabled = true;
        }

        public void ShowMessage(string title, List<string> lines, MessageWindowInputType type = MessageWindowInputType.OK, string context = "dialogue")
        {
            DialogueQueue.AddRange(lines);
            var line = lines.First();
            DialogueQueue.Remove(line);
            _messageWindow = new MessageWindow(42, Utils.WordWrapString(line, 38).Count + 7, title, line,
                type, context);
            Children.Add(_messageWindow);
            _messageWindow.Initialize();
            _messageWindow.IsFocused = true;
        }

        public void ShowBigMessage(string title, List<string> lines)
        {
            DialogueQueue.AddRange(lines);
            var line = lines.First();
            DialogueQueue.Remove(line);
            _messageWindow = new MessageWindow(80, 23, title, line,
                MessageWindowInputType.OK, "dialogue");
            Children.Add(_messageWindow);
            _messageWindow.Initialize();
            _messageWindow.IsFocused = true;
        }

        public void OpenManual()
        {
            _messageWindow = new MessageWindow(42, 19, "MANUAL", "What do you want to know more about?\n\n(a) Game Basics\n(b) Attributes & the HUD\n(c) Visual Key\n(d) Combat (basic)\n" +
                "(e) Combat (advanced)\n(f) Classes\n(g) Perks\n(h) Items and Equipment\n(i) Controls\n(j) Miscellaneous",
                MessageWindowInputType.Multiple, "manual");
            Children.Add(_messageWindow);
            _messageWindow.Initialize();
            _messageWindow.IsFocused = true;
        }

        public void HandleResult(MessageWindow window)
        {
            try
            {
                if (window.Context == "ability")
                {
                    if (!string.IsNullOrEmpty(window.Result))
                    {
                        int abilityId = window.Result[0] - 'a';
                        var ability = WorldController.Player.GetAbilities()[abilityId];
                        if (ability.Target == AbilityTarget.Direction)
                        {
                            _messageQueue.SendMessage("Pick a direction:");
                            _messageQueue.ShowMessage();
                            InputMode = RootInputMode.Direction;
                            InputContext = $"ability.{ability.Name}";
                            WorldController.MapConsole.Cursor.IsVisible = true;
                            WorldController.MapConsole.Cursor.Position = WorldController.Player.Position;
                        }
                        else if (ability.Target == AbilityTarget.Ranged)
                        {
                            if (WorldController.Player.HasAmmo() || ability.Type == AbilityType.Magic)
                            {
                                InputMode = RootInputMode.Target;
                                InputContext = $"ability.{ability.Name}";
                                WorldController.MapConsole.Cursor.IsVisible = true;
                                WorldController.MapConsole.Cursor.IsEnabled = true;
                                WorldController.MapConsole.Cursor.Position = WorldController.CurrentMap!.NearestTarget();
                                LookWindow.Initialize(WorldController.Player.Position, InputContext);
                                LookWindow.Position = LookWindow.PlaceWindow(WorldController.CurrentMap!.MapConsole.Cursor.Position);
                                LookWindow.Text = WorldController.CurrentMap!.DescribeTile(WorldController.MapConsole.Cursor.Position, InputContext);
                                LookWindow.Footer = WorldController.CurrentMap!.DescribeTileFooter(WorldController.MapConsole.Cursor.Position, InputContext);
                                LookWindow.RenderScreen();
                            }
                            else
                            {
                                _messageQueue.SendMessage("Your quiver is empty.");
                                _messageQueue.ShowMessage();
                            }
                        }
                        else
                        {
                            WorldController.Player.UseAbility(ability);
                            _messageQueue.ShowMessage();
                        }
                    }
                    _hud.RenderHud();
                    WorldController.CurrentMap!.RenderMap();
                }
                else if (window.Context == "molt")
                {
                    var molted = false;
                    if (window.Result == "yes")
                    {
                        molted = WorldController.Player.Molt();
                        _messageQueue.ShowMessage();
                    }
                    _hud.RenderHud();
                    WorldController.CurrentMap!.RenderMap();

                    if (molted && WorldController.Player.PlayerClass == PlayerClass.Aquamancer && !WorldController.Player.IsDead())
                    {
                        int spellCap = WorldController.Player.PlayerClass == PlayerClass.Aquamancer ? 12 : 6;
                        if (WorldController.Player.Abilities.Where(a => a.Type == AbilityType.Magic).Count() < spellCap)
                            SpellScreen.Initialize();
                    }
                }
                else if (window.Context == "save")
                {
                    if (window.Result == "yes")
                    {
                        _messageQueue.ShowMessage();
                    }
                    else
                    {
                        Environment.Exit(0);
                    }
                    _hud.RenderHud();
                }
                else if (window.Context == "quit")
                {
                    if (window.Result == "yes")
                    {
                        WorldController.Player.Die();
                        _messageQueue.ShowMessage();
                        _hud.RenderHud();
                    }
                }
                else if (window.Context == "dialogue")
                {
                    if (DialogueQueue.Count > 0)
                    {
                        var line = DialogueQueue.First();
                        DialogueQueue.Remove(line);
                        _messageWindow = new MessageWindow(42, Utils.WordWrapString(line, 38).Count + 7, window.Title, line,
                            MessageWindowInputType.OK, "dialogue");
                        Children.Add(_messageWindow);
                        _messageWindow.Initialize();
                        _messageWindow.IsFocused = true;
                    }
                    else
                    {
                        if (WorldController.Player.ScoreTracker.EndingState == GameSettings.EndingState.Normal)
                        {
                            _messageQueue.ClearMessages();
                            WorldController.Player.Epitaph = "returned alive";
                            GameOverScreen.Initialize();
                        }
                        else if (WorldController.Player.ScoreTracker.EndingState == GameSettings.EndingState.True)
                        {
                            _messageQueue.ClearMessages();
                            WorldController.Player.Epitaph = "saved the world";
                            GameOverScreen.Initialize();
                        }
                        else
                        {
                            _messageQueue.ShowMessage();

                            if (WorldController.Player.NeedsNewPerk())
                            {
                                PerkScreen.Initialize();
                            }
                        }
                    }
                }
                else if (window.Context == "manual")
                {
                    string pageId = string.Empty;

                    switch (window.Result)
                    {
                        case "a":
                            pageId = "basics";
                            break;
                        case "b":
                            pageId = "stats";
                            break;
                        case "c":
                            pageId = "key";
                            break;
                        case "d":
                            pageId = "combat1";
                            break;
                        case "e":
                            pageId = "combat2";
                            break;
                        case "f":
                            pageId = "classes";
                            break;
                        case "g":
                            pageId = "perks";
                            break;
                        case "h":
                            pageId = "items";
                            break;
                        case "i":
                            pageId = "controls";
                            break;
                        case "j":
                            pageId = "misc";
                            break;
                    }

                    if (!string.IsNullOrWhiteSpace(pageId))
                    {
                        Manual.Initialize(pageId);
                    }
                }
                else if (window.Context == "abyss")
                {
                    if (window.Result == "yes")
                    {
                        WorldController.EnterAbyss();
                        _messageQueue.ShowMessage();
                        _hud.RenderHud();
                    }
                }
                else if (window.Context == ">")
                {
                    if (window.Result == "yes")
                    {
                        WorldController.GoDown();
                        _messageQueue.ShowMessage();
                        _hud.RenderHud();
                    }
                }
                else if (window.Context == "<")
                {
                    if (window.Result == "yes")
                    {
                        WorldController.GoUp();
                        _messageQueue.ShowMessage();
                        _hud.RenderHud();
                    }
                }
            }
            catch (Exception e)
            {
                // Record error

                var logFile = "DataFiles/log.txt";
                using (var sw = new StreamWriter(logFile, true))
                {
                    sw.WriteLine($"Error logged at {DateTime.Now}");

                    sw.WriteLine(e.Message);
                    sw.Write(e.StackTrace);
                    sw.WriteLine();
                }

                throw;
            }
        }

        public void HandleGameOver(string result)
        {
            try
            {
                switch (result)
                {
                    case "revert":
                        MainMenu.LoadGame(WorldController.Player.ID);
                        WorldController.Player.ScoreTracker.ScoreState = GameSettings.ScoreState.Reverted;
                        WorldController.SaveGame();
                        break;
                    case "revive":
                        WorldController.Player.Revive();
                        WorldController.Player.ScoreTracker.ScoreState = GameSettings.ScoreState.Revived;
                        WorldController.SaveGame();
                        WorldController.Queue.SendMessage("You are healed by a mysterious power.");
                        WorldController.Queue.ShowMessage();
                        _hud.RenderHud();
                        break;
                    case "die":
                        WorldController.DeleteSave(WorldController.Player.ID);
                        WorldController.Queue.ShowMessage();
                        WorldController.RecordKills();
                        MainMenu.EndGame();
                        break;
                }
            }
            catch (Exception e)
            {
                // Record error

                var logFile = "DataFiles/log.txt";
                using (var sw = new StreamWriter(logFile, true))
                {
                    sw.WriteLine($"Error logged at {DateTime.Now}");

                    sw.WriteLine(e.Message);
                    sw.Write(e.StackTrace);
                    sw.WriteLine();
                }

                throw;
            }
        }
    }
}