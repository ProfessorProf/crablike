using System.Security.Principal;
using CrablikeRemix.Factories;
using CrablikeRemix.GameObjects;
using GoRogue.DiceNotation;
using GoRogue.DiceNotation.Terms;
using SadConsole.Input;

namespace CrablikeRemix.Displays
{
    public class MonsterMemoryScreen : Console
    {
        private Entity? Entity;
        private MonsterTemplate? Template;
        private MonsterMemory? Memory;

        public MonsterMemoryScreen()
            : base(GameSettings.GAME_WIDTH, GameSettings.GAME_HEIGHT)
        {
        }

        public void Initialize(Entity entity)
        {
            this.Clear();

            Entity = entity;
            Template = MonsterFactory.GetMonsterTemplate(entity.Name);
            Memory = WorldController.MonsterMemory.ContainsKey(entity.Name) ? WorldController.MonsterMemory[entity.Name] : null;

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
            else
            {
                foreach (var key in keyboard.KeysPressed)
                {
                    if (key.Character == '?' && Entity!.Wiki != null)
                    {
                        WorldController.OpenWiki(Entity.Wiki);
                        return true;
                    }
                }
                CloseScreen();
                return true;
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
            var title = Entity!.GetName(GameSettings.NameStyle.Plain).ToUpper();
            this.Print(Width / 2 - title.Length / 2, 1, title, Color.LightBlue, Color.Black);

            var lines = Utils.WordWrapString(Template!.description ?? string.Empty, 76);
            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                this.Print(2, 4 + i, line, Color.LightGray);
            }

            for (int i = 0; i < GameSettings.AttributeNames.Count; i++)
            {
                var attrLabel = $"{Utils.Capitalize(GameSettings.AttributeNames[i])}: ";
                this.Print(2, 8 + i, attrLabel, Color.Blue);

                string attr;
                if (KnowsAttribute(GameSettings.AttributeNames[i]) || GameSettings.DEBUG_MODE)
                {
                    switch (Entity.GetAttr(GameSettings.AttributeNames[i]))
                    {
                        case 1:
                            attr = "Very Low";
                            break;
                        case 2:
                            attr = "Low";
                            break;
                        case 3:
                            attr = "Average";
                            break;
                        case 4:
                            attr = "High";
                            break;
                        case 5:
                            attr = "Very High";
                            break;
                        case 6:
                            attr = "Very High+";
                            break;
                        case 7:
                            attr = "Very High++";
                            break;
                        default:
                            attr = "Unknown";
                            break;
                    }
                }
                else
                {
                    attr = "Unknown";
                }

                this.Print(2 + attrLabel.Length, 8 + i, attr, Color.LightBlue);
            }

            var description = Entity.GetTraitsDescription();
            var abilities = Entity.GetAbilitiesDescription();
            if (abilities.Any())
            {
                description.Add(string.Empty);
                description.AddRange(abilities);
            }

            if (HasUnknowns())
                description.Add("There may be more to learn about this creature.");

            for (int i = 0; i < description.Count; i++)
            {
                var line = description[i];
                this.Print(30, 8 + i, line, Color.LightGray);
            }

            this.Print(2, 16, "Native Depth:", Color.Blue);
            this.Print(16, 16, Template.threatLevel.ToString(), Color.LightBlue);

            if ((Memory != null && Memory.Complete) || GameSettings.DEBUG_MODE)
            {
                this.Print(2, 17, "Level:", Color.Blue);
                this.Print(9, 17, Entity.GetAttr("level").ToString(), Color.LightBlue);
                this.Print(2, 18, "Max Health:", Color.Blue);
                this.Print(14, 18, Entity.GetMaxHealth().ToString(), Color.LightBlue);
                this.Print(2, 19, "Deflect/Guard:", Color.Blue);
                this.Print(17, 19, $"{Entity.Deflect()}/{Entity.Guard()}", Color.LightBlue);
                this.Print(2, 20, "Damage:", Color.Blue);
                this.Print(10, 20, Entity.GetDamage(null, null, true).ToString(), Color.LightBlue);
            }

            if (Entity.Name == "abyssal god")
            {
                for (int i = 1; i < Width - 1; i++)
                {
                    for (int j = 3; j < Height - 3; j++)
                    {
                        if(Dice.Roll("1d20") <= 5)
                        {
                            char glyph = (char)(Dice.Roll("1d256") - 1);
                            this.Print(i, j, glyph.ToString(), Utils.RandomColor());
                        }
                    }
                }
            }

            if (!string.IsNullOrEmpty(Entity.Wiki))
            {
                this.Print(Width - 27, Height - 2, $"[?] Learn more [z] Cancel", Color.LightBlue);

            }
            else
            {
                this.Print(Width - 12, Height - 2, $"[z] Cancel", Color.LightBlue);
            }
        }

        private bool KnowsAttribute(string attr)
        {
            if (Memory == null) return false;
            return Memory.Memories.Contains($"attribute.{attr}");
        }

        private bool HasUnknowns()
        {
            if (GameSettings.DEBUG_MODE)
                return false;

            if (Memory == null) return Entity!.Traits.Count + Entity.Abilities.Count > 0;

            if (Entity!.Traits.Any(t => !Memory.Memories.Contains($"trait.{t}") && !GameSettings.IgnoredTraits.Contains(t)))
                return true;

            if (Entity!.Abilities.Any(a => !Memory.Memories.Contains($"ability.{a.Name}")))
                return true;

            return false;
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
