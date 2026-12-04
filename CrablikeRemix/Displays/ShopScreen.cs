using System.Security.Principal;
using CrablikeRemix.GameObjects;
using GoRogue.DiceNotation;
using GoRogue.DiceNotation.Terms;
using SadConsole.Input;

namespace CrablikeRemix.Displays
{
    public class ShopScreen : Console, IMessageHandler
    {
        private Player? _player;
        private Entity? _owner;
        private int _selectedSlot;
        private MessageWindow? _messageWindow;
        public bool BuyView { get; set; }

        public ShopScreen()
            : base(GameSettings.GAME_WIDTH, GameSettings.GAME_HEIGHT)
        {
        }

        public void Initialize(Entity owner)
        {
            this.Clear();
            _owner = owner;
            _player = WorldController.Player;
            _selectedSlot = 0;
            int itemCount = 0;
            BuyView = _owner.Inventory.Count > 0;
            var playerItems = _player.Inventory.Count;
            var shopItems = _owner.Inventory.Count();
            itemCount = Math.Max(playerItems, shopItems);

            int height = 22;
            int width = 80;
            int x = GameSettings.GAME_WIDTH / 2 - width / 2;
            int y = GameSettings.GAME_HEIGHT / 2 - height / 2;
            Resize(width, height, true);
            Position = (x, y);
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
                var otherViewItems = BuyView ? _player!.Inventory.ToList() : _owner!.Inventory.ToList();
                if (otherViewItems.Any())
                {
                    BuyView = !BuyView;
                    _selectedSlot = 0;
                }
            }
            else if (keyboard.IsKeyPressed(Keys.Up) || keyboard.IsKeyPressed(Keys.NumPad8))
            {
                int itemCount = BuyView ? _owner!.Inventory.Count : _player!.Inventory.Count;
                _selectedSlot--;
                if (_selectedSlot < 0)
                {
                    _selectedSlot += itemCount;
                }
            }
            else if (keyboard.IsKeyPressed(Keys.Down) || keyboard.IsKeyPressed(Keys.NumPad2))
            {
                int itemCount = BuyView ? _owner!.Inventory.Count : _player!.Inventory.Count;
                _selectedSlot++;
                if (_selectedSlot >= itemCount)
                {
                    _selectedSlot -= itemCount;
                }
            }
            else if (keyboard.IsKeyPressed(Keys.Enter))
            {
                if (BuyView)
                {
                    BuyItem();
                }
                else
                {
                    SellItem();
                }
                return true;
            }
            else
            {
                int itemCount = BuyView ? _owner!.Inventory.Count : _player!.Inventory.Count;
                var key = keyboard.KeysPressed.First();
                var scrollPoint = itemCount < 16 ? 0 : Math.Max(_selectedSlot - 5, 0);
                var slot = key.Character - 'a' + scrollPoint;
                if (slot >= 0 && slot < itemCount && slot < 16)
                {
                    if (_selectedSlot == slot)
                    {
                        if (BuyView)
                        {
                            BuyItem();
                        }
                        else
                        {
                            SellItem();
                        }
                        return true;
                    }
                    else
                    {
                        _selectedSlot = slot;
                    }
                }
                else if (key.Character == 'z')
                {
                    if(WorldController.Player.Gold >= 5000)
                    {
                        WorldController.UnlockAchievement("getGold");
                    }
                    CloseScreen();
                    return true;
                }
            }
            RenderScreen();

            return true;
        }

        public void BuyItem()
        {
            var item = _owner!.Inventory.OrderBy(i => i.Type).ThenBy(i => !WorldController.Player.KnowsItem(i.Name)).ThenBy(i => i.Name).ToList()[_selectedSlot];

            if (item != null)
            {
                if (_player!.Gold >= GetItemPrice(item))
                {
                    // Buy the item!
                    _player.Gold -= GetItemPrice(item);

                    var newItem = item.Copy();
                    // Identify it if it's unknown
                    if (!_player.IdentifiedItems.Contains(newItem.Name))
                    {
                        _player.IdentifiedItems.Add(newItem.Name);
                    }
                    newItem.Identified = true;
                    newItem.Quantity = 1;
                    _player.AddItem(newItem);

                    item.Quantity--;
                    if (item.Quantity == 0)
                    {
                        _owner.Inventory.Remove(item);
                        if (_selectedSlot > 0)
                            _selectedSlot--;
                    }

                    if (_owner.Inventory.Count == 0)
                    {
                        // Nothing left to buy
                        BuyView = false;
                        _selectedSlot = 0;
                    }
                    WorldController.Root!._hud.RenderHud();
                    RenderScreen();
                }
                else
                {
                    _messageWindow = new MessageWindow(42, 10, "BUY ITEM", "You don't have enough gold.",
                        GameSettings.MessageWindowInputType.OK, "deny");
                    Children.Add(_messageWindow);
                    _messageWindow.Parent = this;
                    _messageWindow.Initialize();
                    _messageWindow.IsFocused = true;
                }
            }
        }
        public void SellItem()
        {
            var item = _player!.Inventory.OrderBy(i => i.Type).ThenBy(i => !WorldController.Player.KnowsItem(i.Name)).ThenBy(i => i.Name).ToList()[_selectedSlot];

            if (item != null)
            {
                var price = GetItemPrice(item);
                if (price == 0)
                {
                    _messageWindow = new MessageWindow(42, 10, "BUY ITEM", "I don't want that.",
                        GameSettings.MessageWindowInputType.OK, "deny");
                    Children.Add(_messageWindow);
                    _messageWindow.Parent = this;
                    _messageWindow.Initialize();
                    _messageWindow.IsFocused = true;
                    return;
                }

                // Sell the item!
                _player.Gold += GetItemPrice(item);

                Item? existingItem = _owner!.Inventory.FirstOrDefault(i => i.IsSameItem(item));
                if (existingItem == null)
                {
                    var newItem = item.Copy();
                    _owner.Inventory.Add(newItem);
                    var priceRate = Dice.Roll("80+1d40") / 100.0f;
                    _owner.Shop!.PriceIndex[newItem.ID] = priceRate;
                }
                else
                {
                    existingItem.Quantity++;
                }

                item.Quantity--;
                if (item.Quantity == 0)
                {
                    _player.Inventory.Remove(item);
                    if (_selectedSlot > 0)
                        _selectedSlot--;
                }

                if (_player.Inventory.Count == 0)
                {
                    // Nothing left to sell
                    BuyView = true;
                    _selectedSlot = 0;
                }
                WorldController.Root!._hud.RenderHud();
                RenderScreen();
            }
        }

        public int GetItemPrice(Item item)
        {
            float price = item.Value;
            if(item.Type == GameSettings.ItemType.Weapon || item.Type == GameSettings.ItemType.Offhand || 
                item.Type == GameSettings.ItemType.Armor || item.Type == GameSettings.ItemType.Mask)
            {
                float affixMultiplier = 1;
                foreach (var affix in item.Affixes)
                {
                    affixMultiplier += affix.Value;
                }
                affixMultiplier = Math.Max(0.1f, affixMultiplier);
                price *= affixMultiplier;
                if(affixMultiplier > 1)
                {
                    price = Math.Max(price, affixMultiplier * 50);
                }
            }

            if (BuyView)
            {
                price *= _owner!.Shop!.PriceIndex[item.ID];
                if (_player!.PerkLevel("persuasive") > 0)
                {
                    price *= 0.9f - _player.PerkLevel("persuasive") * 0.1f;
                }

                price *= GameSettings.PRICE_RATE;
            }
            else
            {
                if (!item.Identified && !_player!.IdentifiedItems.Contains(item.Name))
                {
                    price = 1;
                }
                else
                {
                    price *= _owner!.Shop!.SellRate;
                }
            }

            if (WorldController.Depth > 5)
            {
                price *= 1.4f;
            }

            return (int)Math.Ceiling(price);
        }

        public void RenderScreen()
        {
            List<Item> items = new();
            List<Item> otherItems = new();

            if (BuyView)
            {
                items = _owner!.Inventory.OrderBy(i => i.Type).ThenBy(i => !WorldController.Player.KnowsItem(i.Name)).ThenBy(i => i.Name).ToList();
                otherItems = _player!.Inventory.ToList();
            }
            else
            {
                items = _player!.Inventory.OrderBy(i => i.Type).ThenBy(i => !WorldController.Player.KnowsItem(i.Name)).ThenBy(i => i.Name).ToList();
                otherItems = _owner!.Inventory.ToList();
            }

            int shownItems = Math.Min(items.Count, GameSettings.INVENTORY_SCREEN);
            int listLength = 16;
            int footerStart = 3 + listLength;

            IsFocused = true;
            this.DrawBox(new Rectangle(0, 0, Width, Height),
                ShapeParameters.CreateFilled(new ColoredGlyph(Color.Black, Color.Black), new ColoredGlyph(Color.Black, Color.Black)));

            // Boxes
            this.DrawBox(new Rectangle(0, 0, Width, 3),
            ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(Color.Gold, Color.Black)));

            this.DrawBox(new Rectangle(0, 2, Width - 30, 2 + listLength),
                ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(Color.Gold, Color.Black)));

            this.DrawBox(new Rectangle(0, footerStart, Width - 30, 3),
                ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(Color.Gold, Color.Black)));

            // Content
            this.Print(2, 1, $"{_player!.Gold,0:C0}", Color.Gold, Color.Black);
            if (BuyView)
            {
                this.Print(Width / 2 - 6, 1, "BUY /", Color.Gold, Color.Black);
                this.Print(Width / 2, 1, "SELL", Color.Gray, Color.Black);
            }
            else
            {
                this.Print(Width / 2 - 6, 1, "BUY", Color.Gray, Color.Black);
                this.Print(Width / 2 - 2, 1, "/ SELL", Color.Gold, Color.Black);
            }
            this.Print(Width / 2 + 6, 1, "[tab]", Color.Gold, Color.Black);

            var scrollPoint = items.Count < 16 ? 0 : Math.Max(_selectedSlot - 5, 0);

            for (int i = 0; i < Math.Min(items.Count - scrollPoint, 16); i++)
            {
                char label = 'a';
                label += (char)i;
                Color foreground = Color.LightGray;
                int itemId = i + scrollPoint;
                var item = items[itemId];
                var price = GetItemPrice(item);
                var itemString = $"{label} - {Utils.Capitalize(item.DetailedName(GameSettings.NameStyle.Plain, false, BuyView ? GameSettings.NameDetail.ShopBuy : GameSettings.NameDetail.ShopSell, true))}";
                int itemLength = Utils.LengthWithoutColor(itemString);

                var priceString = $"{{{{gold}}}}[{price,0:C0}] ";
                int xpos = Math.Min(itemLength + 3, 49 - Utils.LengthWithoutColor(priceString));

                Utils.PrintLine(this, (2, 3 + i), itemString, foreground, foreground, _selectedSlot == itemId ? 1 : 0.8f);
                Utils.PrintLine(this, (xpos, 3 + i), priceString, foreground, foreground);
            }

            // Details box
            this.DrawBox(new Rectangle(49, 2, 31, 4 + listLength),
                ShapeParameters.CreateFilled(new ColoredGlyph(Color.Black, Color.Black), new ColoredGlyph(Color.Black, Color.Black)));

            this.DrawBox(new Rectangle(49, 2, 31, 4 + listLength),
                ShapeParameters.CreateStyledBox(ICellSurface.ConnectedLineThin, new ColoredGlyph(Color.Gold, Color.Black)));

            this.ConnectLines(ICellSurface.ConnectedLineThin);

            var selectedItem = items[_selectedSlot];

            var nameDetail = BuyView ? GameSettings.NameDetail.ShopBuy : GameSettings.NameDetail.ShopSell;
            var descriptionLines = Utils.WordWrapString(Utils.Capitalize(selectedItem.ShortName(GameSettings.NameStyle.Plain, nameDetail, true)) + '\n' + selectedItem.Description(false, BuyView), 28);
            for (int i = 0; i < Math.Min(descriptionLines.Count, 6); i++)
            {
                this.Print(51, 3 + i, descriptionLines[i], Color.LightGray);
            }

            if (BuyView)
            {
                this.Print(2, Height - 2, $"[Enter/Letter] Buy Item", Color.Gold);
            }
            else
            {
                this.Print(2, Height - 2, $"[Enter/Letter] Sell Item", Color.Gold);
            }
            this.Print(Width - 42, Height - 2, $"[z] Cancel", Color.Gold);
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
                case "empty":
                    CloseScreen();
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
