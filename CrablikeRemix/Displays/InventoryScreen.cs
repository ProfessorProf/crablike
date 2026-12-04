using System.Security.Principal;
using CrablikeRemix.GameObjects;
using GoRogue.DiceNotation.Terms;
using SadConsole.Input;

namespace CrablikeRemix.Displays
{
    public class InventoryScreen : Console, IMessageHandler
    {
        public static Dictionary<string, string> slots = new Dictionary<string, string>()
                {
                    { "rightClaw", "R.Claw" },
                    { "leftClaw", "L.Claw" },
                    { "face", "Face" },
                    { "shell", "Body" },
                    { "jewelry1", "Jewelry 1" },
                    { "jewelry2", "Jewelry 2" },
                    { "quiver1", "Quiver 1" },
                    { "quiver2", "Quiver 2" },
                    { "quiver3", "Quiver 3" },
                    { "quiver4", "Quiver 4" },
                    { "pearl", "Pearl" }
                };

        private Player _player;
        private Item? _selectedItem;
        private string? _command;
        private int _scroll;
        private MessageWindow? _messageWindow;
        private ItemDetailScreen? _itemDetailScreen;
        public bool EquipmentView { get; set; }
        public bool UseGroundItems { get; set; }
        public bool UnidentifiedItem { get; set; }
        public Dictionary<string, string> Slots { get; set; }

        public InventoryScreen(ItemDetailScreen itemDetailScreen)
            : base(GameSettings.GAME_WIDTH, GameSettings.GAME_HEIGHT)
        {
            _player = WorldController.Player;
            _itemDetailScreen = itemDetailScreen;
            Slots = new Dictionary<string, string>(slots);
            if (!_player.HasTrait("bigQuiver"))
                Slots.Remove("quiver4");
        }

        public void Initialize(string? command = null, bool unidentifiedItem = false)
        {
            this.Clear();
            _player = WorldController.Player;
            _command = command;
            _selectedItem = null;
            EquipmentView = false;
            UseGroundItems = false;
            UnidentifiedItem = unidentifiedItem;
            var items = _player.Inventory;
            int height = Math.Max(Math.Min(items.Count + 6, GameSettings.INVENTORY_SCREEN + 6), 20);
            int width = _command == null ? 80 : 50;
            int x = GameSettings.GAME_WIDTH / 2 - width / 2;
            int y = GameSettings.GAME_HEIGHT / 2 - height / 2;
            Resize(width, height, true);
            Position = (x, y);
            _scroll = 0;

            Slots = new Dictionary<string, string>(slots);
            if (!_player.HasTrait("bigQuiver"))
                Slots.Remove("quiver4");
        }

        private List<Item> FilterItems(List<Item> items)
        {

            if (!string.IsNullOrEmpty(_command))
            {
                if (_command == "a")
                {
                    return items.Where(i => i.CanApply()).ToList();
                }
                else if (_command == "e")
                {
                    return items.Where(i => i.CanEquip()).ToList();
                }
                else if (_command.StartsWith("e:"))
                {
                    var equipSlot = _command.Substring(2);
                    return items.Where(i => i.GetEquipSlots().Contains(equipSlot)).ToList();
                }
                else if (_command == "runeshell of identify")
                {
                    return items.Where(i => i.CanIdentify() && !_player.KnowsItem(i.Name)).ToList();
                }
                else if (_command == "runeshell of enchanting")
                {
                    return items.Where(i => i.CanEnchant()).ToList();
                }
                else if (_command == "runeshell of uncursing")
                {
                    return items.Where(i => i.CanUncurse()).ToList();
                }
                else if (_command == "runeshell of cursing")
                {
                    return items.Where(i => i.CanCurse()).ToList();
                }
            }

            return items;
        }

        public override bool ProcessKeyboard(Keyboard keyboard)
        {
            if (!keyboard.HasKeysDown) return false;

            if (!keyboard.KeysPressed.Any(k => !GameSettings.IgnoreKeys.Contains(k.Key)))
            {
                return false;
            }

            if (keyboard.IsKeyPressed(Keys.Tab))
            {
                // Swap view modes
                if (_command == null)
                {
                    EquipmentView = !EquipmentView;
                    _selectedItem = null;
                }
                else
                {
                    // Make sure the other view has items we can use
                    var otherViewItems = EquipmentView ? _player.Inventory.ToList() : _player.Equipment.Values.ToList();
                    otherViewItems = FilterItems(otherViewItems);
                    if (otherViewItems.Any())
                    {
                        EquipmentView = !EquipmentView;
                        _selectedItem = null;
                    }
                }
            }
            else
            {
                if (EquipmentView)
                {
                    if (_selectedItem == null)
                    {
                        List<Item> items = _player.Equipment.Values.ToList();

                        var key = keyboard.KeysPressed.First();
                        int slotId = key.Character - 'a';
                        if (slotId >= 0 && slotId < Slots.Count)
                        {
                            var slot = Slots.Keys.ToList()[slotId];
                            if (slot == "leftClaw")
                            {
                                var weapon = _player.GetEquipment("rightClaw");
                                if (weapon != null && weapon.HasTrait("twoHanded"))
                                {
                                    slot = "rightClaw";
                                }
                            }
                            if (_player.Equipment.ContainsKey(slot))
                            {
                                _selectedItem = _player.GetEquipment(slot);
                                if (!string.IsNullOrEmpty(_command))
                                {
                                    if (FilterItems(items).Contains(_player.GetEquipment(slot)!))
                                    {
                                        PerformAction(_command);
                                        return true;
                                    }
                                    else
                                    {
                                        _selectedItem = null;
                                        return false;
                                    }
                                }
                            }
                            else
                            {
                                var equippableItems = _player.Inventory.Where(i => i.GetEquipSlots().Contains(slot)).ToList();
                                if (equippableItems.Count > 0)
                                {
                                    EquipmentView = false;
                                    _command = $"e:{slot}";
                                }
                            }
                        }
                        else if (key.Character == 'z')
                        {
                            if (!UnidentifiedItem)
                            {
                                CloseScreen();
                                return true;
                            }
                        }
                    }
                    else
                    {
                        var key = keyboard.KeysPressed.First();
                        var actions = _selectedItem.EquipmentActions();

                        if (actions.ContainsKey(key.Character))
                        {
                            PerformAction(key.Character.ToString());
                            return true;
                        }
                        else if (key.Character == 'z')
                        {
                            // Cancel
                            _selectedItem = null;
                        }
                    }
                }
                else
                {
                    if (_selectedItem == null)
                    {
                        var items = new List<Item>();

                        if (UseGroundItems)
                        {
                            var tile = _player.Map!.GetTile(_player.Position);
                            if (tile != null)
                            {
                                items = tile.Items().OrderBy(i => i.Type).ThenBy(i => !WorldController.Player.KnowsItem(i.Name)).ThenBy(i => i.Name).ToList();
                            }
                        }
                        else
                        {
                            items = _player.Inventory.OrderBy(i => i.Type).ThenBy(i => !WorldController.Player.KnowsItem(i.Name)).ThenBy(i => i.Name).ToList();
                        }

                        items = FilterItems(items);

                        var key = keyboard.KeysPressed.First();
                        int itemId = key.Character - 'a' + _scroll;
                        if (itemId >= 0 && itemId < items.Count && itemId - _scroll < 16)
                        {
                            _selectedItem = items[itemId];
                            if (!string.IsNullOrEmpty(_command))
                            {
                                PerformAction(_command);
                                return true;
                            }
                        }
                        else if (key.Character == '-' || keyboard.IsKeyPressed(Keys.Up) || keyboard.IsKeyPressed(Keys.PageUp) || keyboard.IsKeyPressed(Keys.NumPad8))
                        {
                            _scroll = Math.Max(Math.Min(_scroll - 3, items.Count - 16), 0);
                        }
                        else if (key.Character == '+' || keyboard.IsKeyPressed(Keys.Down) || keyboard.IsKeyPressed(Keys.PageDown) || keyboard.IsKeyPressed(Keys.NumPad2))
                        {
                            _scroll = Math.Max(Math.Min(_scroll + 3, items.Count - 16), 0);
                        }
                        else if (key.Character == 'z')
                        {
                            if (!UnidentifiedItem)
                            {
                                CloseScreen();
                                return true;
                            }
                        }
                    }
                    else
                    {
                        var key = keyboard.KeysPressed.First();
                        var actions = _selectedItem.InventoryActions();

                        if (actions.ContainsKey(key.Character))
                        {
                            PerformAction(key.Character.ToString());
                            return true;
                        }
                        else if (key.Character == 'z')
                        {
                            // Cancel
                            _selectedItem = null;
                        }
                    }
                }
            }

            if (_player.Alerted && _command == null)
            {
                CloseScreen();
                return true;
            }
            RenderScreen();

            return true;
        }

        public void PerformAction(string action)
        {
            if (_selectedItem == null) return;

            // Perform an action
            if (action == ",")
            {
                var tile = _player.Map!.GetTile(_player.Position);

                _player.PickUpItem(tile!.Items().Count > 1, _selectedItem);
                tile = _player.Map!.GetTile(_player.Position);
                var count = tile!.Items().Count;
                if (count == 0)
                {
                    CloseScreen();
                }
                else
                {
                    _selectedItem = null;
                    _scroll = Math.Max(Math.Min(_scroll, count - 16), 0);
                    RenderScreen();
                }
            }
            else if (action == "a")
            {
                if (_selectedItem.HasTrait("verify"))
                {
                    _messageWindow = new MessageWindow(42, 10, "APPLY ITEM", $"Are you sure you want to use {_selectedItem.ShortName(GameSettings.NameStyle.The, GameSettings.NameDetail.SuppressWeight, true)}?",
                        GameSettings.MessageWindowInputType.YesNo, "apply");
                    Children.Add(_messageWindow);
                    _messageWindow.Parent = this;
                    _messageWindow.Initialize();
                    _messageWindow.IsFocused = true;
                }
                else
                {
                    if (_player.ApplyItem(_selectedItem))
                    {
                        CloseScreen();
                    }
                }
            }
            else if (action == "d")
            {
                if (_selectedItem.Quantity == 1)
                {
                    _player.DropItem(_selectedItem, _player.Position);
                    _selectedItem.Thrown = false;
                    CloseScreen();
                }
                else
                {
                    _messageWindow = new MessageWindow(42, 10, "DROP ITEM", $"How many do you want to drop? Max = {_selectedItem.Quantity}",
                        GameSettings.MessageWindowInputType.Number, "drop");
                    Children.Add(_messageWindow);
                    _messageWindow.Parent = this;
                    _messageWindow.Initialize();
                    _messageWindow.IsFocused = true;
                }
            }
            else if (action == "r")
            {
                if (_player.RemoveItem(_selectedItem))
                {
                    _selectedItem = null;
                    ((RootScreen)Parent!)._hud.RenderHud();
                    RenderScreen();
                }
                else
                {
                    CloseScreen();
                }
            }
            else if (action == "m")
            {
                _itemDetailScreen!.Initialize(_selectedItem, this);
                _itemDetailScreen.RenderScreen();
            }
            else if (action == "runeshell of identify")
            {
                if (!_player.KnowsItem(_selectedItem.Name))
                {
                    _player.IdentifiedItems.Add(_selectedItem.Name);
                }
                _selectedItem.Identified = true;
                WorldController.Queue.SendMessage($"You identify the item as {_selectedItem.DetailedName(GameSettings.NameStyle.A)}.");
                CloseScreen();
            }
            else if (action == "runeshell of enchanting")
            {
                var oldName = _selectedItem.ShortName(GameSettings.NameStyle.The);
                if (_selectedItem.Enchant())
                {
                    WorldController.Queue.SendMessage($"{Utils.Capitalize(oldName)} glows briefly in a pale light.");
                    _player.SetAttr("maxHealth", _player.GetMaxHealth());
                    _player.SetAttr("maxEnergy", _player.GetMaxEnergy());
                }
                else
                {
                    WorldController.Queue.SendMessage("The enchantment fails.");
                }
                CloseScreen();
            }
            else if (action == "runeshell of uncursing")
            {
                if (_selectedItem.Cursed)
                {
                    WorldController.Queue.SendMessage($"{Utils.Capitalize(_selectedItem.ShortName(GameSettings.NameStyle.The))} glows briefly in a blue light.");
                    _selectedItem.Cursed = false;
                }
                else
                {
                    WorldController.Queue.SendMessage("Nothing happens.");
                }
                CloseScreen();
            }
            else if (action == "runeshell of cursing")
            {
                if (!_selectedItem.Cursed)
                {
                    WorldController.Queue.SendMessage($"{Utils.Capitalize(_selectedItem.ShortName(GameSettings.NameStyle.The))} glows briefly in a sinister red light.");
                    _selectedItem.Cursed = true;
                }
                else
                {
                    WorldController.Queue.SendMessage("Nothing happens.");
                }
                CloseScreen();
            }
            else if (action == "e")
            {
                if (_selectedItem.Type == GameSettings.ItemType.Weapon && _selectedItem.SubType == GameSettings.SubType.Spear)
                {

                    _messageWindow = new MessageWindow(42, 10, "EQUIP ITEM", $"Where do you want to equip this in?\n(a) Right Claw\n(b) Quiver",
                        GameSettings.MessageWindowInputType.Multiple, "equipSpear");
                    _messageWindow.MaxLength = 2;
                    Children.Add(_messageWindow);
                    _messageWindow.Initialize();
                    _messageWindow.IsFocused = true;
                }
                else
                {
                    _player.EquipItem(_selectedItem);
                    CloseScreen();
                }
            }
            else if (action.StartsWith("e:"))
            {
                var slot = action.Substring(2);
                if (_player.EquipItem(_selectedItem, slot))
                {
                    _command = null;
                    _selectedItem = null;
                    EquipmentView = true;
                    ((RootScreen)Parent!)._hud.RenderHud();
                    RenderScreen();
                }
                else
                {
                    CloseScreen();
                }
            }
        }

        public void RenderScreen()
        {
            List<Item> items = new();
            if (UseGroundItems)
            {
                var tile = _player.Map!.GetTile(_player.Position);
                if (tile != null)
                {
                    items = tile.Items().OrderBy(i => i.Type).ThenBy(i => !WorldController.Player.KnowsItem(i.Name)).ThenBy(i => i.Name).ToList();
                }
            }
            else
            {
                if (EquipmentView)
                {
                    items = _player.Equipment.Values.OrderBy(i => i.Type).ThenBy(i => i.Name).ToList();
                }
                else
                {
                    items = _player.Inventory.OrderBy(i => i.Type).ThenBy(i => !WorldController.Player.KnowsItem(i.Name)).ThenBy(i => i.Name).ToList();
                }
            }

            items = FilterItems(items);

            int shownItems = Math.Min(items.Count, GameSettings.INVENTORY_SCREEN);
            int listLength = Math.Max(shownItems, 14);
            int footerStart = EquipmentView ? 17 : 3 + listLength;

            IsFocused = true;
            this.DrawBox(new Rectangle(0, 0, Width, Height),
                ShapeParameters.CreateFilled(new ColoredGlyph(Color.Black, Color.Black), new ColoredGlyph(Color.Black, Color.Black)));

            // Boxes
            this.DrawBox(new Rectangle(0, 0, Width, 3),
            ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(Color.Orange, Color.Black)));

            this.DrawBox(new Rectangle(0, 2, Width, 2 + listLength),
                ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(Color.Orange, Color.Black)));

            this.DrawBox(new Rectangle(0, footerStart, Width, 3),
                ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(Color.Orange, Color.Black)));

            // Header
            if (string.IsNullOrEmpty(_command))
            {

                if (EquipmentView)
                {
                    this.Print(Width / 2 - 12, 1, "EQUIPMENT /", Color.Orange, Color.Black);
                    this.Print(Width / 2, 1, "INVENTORY", Color.Gray, Color.Black);
                }
                else
                {
                    this.Print(Width / 2 - 12, 1, "EQUIPMENT", Color.Gray, Color.Black);
                    this.Print(Width / 2 - 2, 1, "/ INVENTORY", Color.Orange, Color.Black);
                }
                this.Print(Width / 2 + 10, 1, "[tab]", Color.Orange, Color.Black);
            }
            else
            {
                var title = string.Empty; ;
                if (_command == ",")
                {
                    title = "PICK UP ITEM?";
                }
                else if (_command == "a")
                {
                    title = "APPLY ITEM?";
                }
                else if (_command == "d")
                {
                    title = "DROP ITEM?";
                }
                else if (_command.StartsWith("e"))
                {
                    title = "EQUIP ITEM?";
                }
                else
                {
                    title = "SELECT ITEM";
                }

                var otherViewItems = EquipmentView ? _player.Inventory.ToList() : _player.Equipment.Values.ToList();
                otherViewItems = FilterItems(otherViewItems);
                if (otherViewItems.Any())
                {
                    title += " [tab]";
                }

                this.Print(Width / 2 - title.Length / 2, 1, title, Color.Orange, Color.Black);
            }

            // Content
            if (EquipmentView)
            {
                for (int i = 0; i < Slots.Count; i++)
                {
                    var slot = Slots.Keys.ToList()[i];
                    if (_player.Equipment.ContainsKey(slot) && _player.GetEquipment(slot) != null)
                    {
                        var equippedItem = _player.GetEquipment(slot);
                        // There's an item
                        char label = 'a';
                        label += (char)i;

                        var knownCurse = equippedItem!.Cursed && equippedItem.Identified;
                        float brightness = 1;
                        if (_selectedItem != null && equippedItem != _selectedItem)
                        {
                            brightness = 0.8f;
                        }

                        this.Print(2, 3 + i, $"{label} - {Slots[slot]}", Color.Orange);
                        this.Print(16, 3 + i, ": ", Color.Orange);
                        var itemName = Utils.Capitalize(equippedItem.DetailedName(GameSettings.NameStyle.Plain, slot.StartsWith("quiver"), GameSettings.NameDetail.Normal, true));
                        Utils.PrintLine(this, (18, 3 + i), itemName, Color.LightGray, Color.LightGray, brightness);
                    }
                    else
                    {
                        bool twoHanded = false;
                        if (slot == "leftClaw")
                        {
                            var weapon = _player.GetEquipment("rightClaw");
                            if (weapon != null && weapon.HasTrait("twoHanded"))
                            {
                                twoHanded = true;
                            }
                        }

                        if (twoHanded)
                        {
                            this.Print(16, 3 + i, ": (two-clawed)", Color.Gray);
                        }
                        else
                        {
                            var equippableItems = _player.Inventory.Where(i => i.GetEquipSlots().Contains(slot)).ToList();
                            if (equippableItems.Count > 0)
                            {
                                char label = 'a';
                                label += (char)i;
                                this.Print(2, 3 + i, $"{label} - {Slots[slot]}", Color.Orange);
                                this.Print(16, 3 + i, ": ", Color.Orange);
                            }
                            else
                            {
                                this.Print(2, 3 + i, $"    {Slots[slot]}", Color.Gray);
                                this.Print(16, 3 + i, ": ", Color.Gray);

                            }
                        }
                    }
                }
            }
            else
            {
                for (int i = 0; i < shownItems; i++)
                {
                    char label = 'a';
                    label += (char)i;
                    int itemId = i + _scroll;
                    Color foreground = Color.LightGray;

                    var knownCurse = items[itemId]!.Cursed && items[itemId].Identified;

                    if (_selectedItem != null)
                    {
                        if (knownCurse)
                        {
                            foreground = items[itemId] == _selectedItem ? Color.Red : Color.DarkRed;
                        }
                        else
                        {
                            foreground = items[itemId] == _selectedItem ? Color.White : Color.Gray;
                        }
                    }
                    else
                    {
                        foreground = knownCurse ? Color.Red : Color.LightGray;
                    }
                    var displayName = items[itemId].DetailedName(GameSettings.NameStyle.Plain, false, GameSettings.NameDetail.Normal, true);
                    Utils.PrintLine(this, (2, 3 + i), $"{label} - {Utils.Capitalize(displayName)}", foreground, foreground);
                }
            }

            string weightLabel = $"Weight: {_player.TotalWeight()}/{_player.CarryingCapacity()}";
            this.Print(2, footerStart + 1, weightLabel, Color.LightGray);
            var weightClass = _player.WeightClass();
            if (weightClass == GameSettings.WeightClass.Unencumbered)
            {
                this.Print(3 + weightLabel.Length, footerStart + 1, "Unencumbered", Color.Green);
            }
            else if (weightClass == GameSettings.WeightClass.Burdened)
            {
                this.Print(3 + weightLabel.Length, footerStart + 1, "Burdened", Color.Gray);
            }
            else if (weightClass == GameSettings.WeightClass.Overburdened)
            {
                this.Print(3 + weightLabel.Length, footerStart + 1, "Overburdened", Color.Yellow);
            }
            else if (weightClass == GameSettings.WeightClass.Crushed)
            {
                this.Print(3 + weightLabel.Length, footerStart + 1, "Overburdened!", Color.Red);
            }

            if (_selectedItem == null)
            {
                if (EquipmentView)
                {
                    this.Print(Width - 10, footerStart + 1, "[z] Exit", Color.Orange);
                }
                else
                {
                    this.Print(_command == null && !EquipmentView ? Width - 40 : Width - 10, footerStart + 1, "[z] Exit", Color.Orange);
                }
            }
            else
            {
                // Details box
                this.Fill(new Rectangle(49, 2, 31, 4 + listLength), Color.Black, Color.Black, ' ');
                this.DrawBox(new Rectangle(49, 2, 31, 4 + listLength),
                    ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(Color.Orange, Color.Black)));

                var showRanged = false;
                if (EquipmentView)
                {
                    if (_player.GetEquipment("quiver1") == _selectedItem ||
                        _player.GetEquipment("quiver2") == _selectedItem ||
                        _player.GetEquipment("quiver3") == _selectedItem ||
                        (_player.HasTrait("bigQuiver") && _player.GetEquipment("quiver4") == _selectedItem))
                    {
                        showRanged = true;
                    }
                }
                var descriptionLines = Utils.WordWrapString(Utils.Capitalize(_selectedItem.ShortName(GameSettings.NameStyle.Plain, GameSettings.NameDetail.Normal, true)) + '\n' + _selectedItem.Description(showRanged, false), 28);

                for (int i = 0; i < Math.Min(descriptionLines.Count, 8); i++)
                {
                    this.Print(51, 3 + i, descriptionLines[i], Color.LightGray);
                }

                var actions = EquipmentView ? _selectedItem.EquipmentActions() : _selectedItem.InventoryActions();
                var hotKeys = actions.Keys.ToList();
                for (int i = 0; i < actions.Count; i++)
                {
                    this.Print(51, footerStart - actions.Count + i + 1, $"[{hotKeys[i]}] {actions[hotKeys[i]]}", Color.Orange);
                }
                this.Print(51, footerStart + 1, $"[z] Cancel", Color.Orange);
            }
            this.ConnectLines(ICellSurface.ConnectedLineThin);
        }

        public void HandleResult(MessageWindow window)
        {
            switch (window.Context)
            {
                case "drop":
                    if (_selectedItem != null && !window.Cancelled)
                    {
                        var quantity = string.IsNullOrEmpty(window.Result) ? _selectedItem.Quantity : Math.Min(int.Parse(window.Result), _selectedItem.Quantity);
                        _player.DropItem(_selectedItem, _player.Position, quantity);
                        _selectedItem.Thrown = false;
                        CloseScreen();
                    }
                    else
                    {
                        _selectedItem = null;
                    }
                    break;
                case "equipSpear":
                    if (!string.IsNullOrEmpty(window.Result) && _selectedItem != null && !window.Cancelled)
                    {
                        if (window.Result == "a")
                        {
                            _player.EquipItem(_selectedItem, "rightClaw");
                        }
                        else
                        {
                            var nextQuiver = _player.GetNextEmptyQuiver();
                            if (string.IsNullOrEmpty(nextQuiver))
                            {
                                _player.EquipItem(_selectedItem, _player.HasTrait("bigQuiver") ? "quiver4" : "quiver3");
                            }
                            else
                            {
                                _player.EquipItem(_selectedItem, nextQuiver);
                            }
                        }
                        _selectedItem = null;
                        CloseScreen();
                    }
                    else
                    {
                        _selectedItem = null;
                        RenderScreen();
                    }
                    break;
                case "apply":
                    if (window!.Result == "yes")
                    {
                        if (_player.ApplyItem(_selectedItem!))
                        {
                            CloseScreen();
                        }
                    }
                    else
                    {
                        _selectedItem = null;
                        RenderScreen();
                    }
                    break;
            }
            Children.Remove(window);
        }

        public void CloseScreen()
        {
            IsFocused = false;
            IsEnabled = false;
            this.Clear();
            Parent!.IsFocused = true;
            WorldController.Queue.ShowMessage();
            WorldController.CurrentMap!.RenderMap();
            if (Parent is RootScreen)
            {
                ((RootScreen)Parent)!._hud.RenderHud();
            }
        }
    }
}
