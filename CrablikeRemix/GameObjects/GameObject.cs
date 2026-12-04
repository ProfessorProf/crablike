using GoRogue.DiceNotation;
using GoRogue.FOV;
using static GameSettings;

namespace CrablikeRemix.GameObjects
{
    public class GameObject
    {
        public string ID { get; set; }
        public Point Position { get; set; }

        public ColoredGlyph Appearance { get; set; }
        public string Name { get; set; }
        public Map? Map { get; set; }
        public HashSet<string> Traits { get; set; } = new HashSet<string>();

        public GameObject(Point position)
        {
            ID = Guid.NewGuid().ToString();
            Name = string.Empty;
            Appearance = new ColoredGlyph();
            Position = position;
            Map = WorldController.CurrentMap ?? null;
        }

        public GameObject()
        {
            ID = Guid.NewGuid().ToString();
            Name = string.Empty;
            Appearance = new ColoredGlyph();
            Position = Point.None;
            Map = WorldController.CurrentMap ?? null;
        }

        public GameObject(string name, ColoredGlyph appearance, Point position)
        {
            ID = Guid.NewGuid().ToString();
            Name = name;
            Appearance = appearance;
            Position = position;
            Map = WorldController.CurrentMap ?? null;
        }

        internal bool DrawGameObject(Map map, LightLevel light = LightLevel.None)
        {
            var testEntity = GameObjectType() == typeof(Entity) ? (Entity)this : null;
            if(testEntity != null && testEntity.Name == "plankton plague")
            {

            }

            var tile = map.GetTile(Position, true);
            if (tile == null)
            {
                return false;
            }
            var background = tile.GetBackground();

            if(background == Color.Black)
            {
                background = Appearance.Background;
            }

            float lightLevel = 1;
            switch (light)
            {
                case LightLevel.None:
                    if (tile.RememberedAppearance != null)
                    {
                        lightLevel = tile.Walkable ? 0.55f : 0.75f;
                    }
                    else
                    {
                        lightLevel = 0.0f;
                    }
                    break;
                case LightLevel.Dim:
                    lightLevel = tile.Walkable ? 0.65f : 0.85f;
                    break;
                default:
                    lightLevel = 1.0f;
                    break;
            }

            var renderedAppearance = new ColoredGlyph(Appearance.Foreground, background * lightLevel, Appearance.Glyph);

            var entity = GameObjectType() == typeof(Entity) ? (Entity)this : null;

            if (entity != null)
            {
                if (entity.IsPlayer()
                    && background.R == 0
                    && background.G == 0
                    && background.B == 0)
                {
                    renderedAppearance.Background = entity.Appearance.Background;
                }

                var disguiseActive = false;

                if (!Utils.IsWithinDistance(WorldController.Player.Position, Position, 2.5f))
                {
                    if (entity.HasTrait("stealthy"))
                    {
                        // Stealthy creatures can only be seen at a close distance
                        return false;
                    }
                    else if (entity.HasTrait("disguise") && entity.Disguise != null)
                    {
                        renderedAppearance = new ColoredGlyph(entity.Disguise.Foreground, entity.Disguise.Background, entity.Disguise.Glyph);
                        disguiseActive = true;
                    }
                }
                if (entity.HasTrait("rainbow") && !disguiseActive)
                {
                    renderedAppearance.Foreground = Utils.RandomColor();
                }
            }

            if (entity != null && entity.HasTrait("luminous"))
            {
                if (light != LightLevel.None) light = LightLevel.Bright;
                if (lightLevel > 0) lightLevel = 1;
            }

            bool bloodSense = WorldController.Player.HasTrait("bloodSense") || WorldController.Player.PerkLevel("predator") > 0;
            switch (light)
            {
                case LightLevel.None:
                    if (entity != null && (!bloodSense || entity.GetAttr("health") == entity.GetAttr("maxHealth")))
                    {
                        // Don't render entities outside of light radius
                        return false;
                    }
                    else
                    {
                        if (tile.RememberedAppearance != null)
                        {
                            renderedAppearance.Foreground = tile.RememberedAppearance.Foreground * 0.5f;
                        }
                        else
                        {
                            renderedAppearance.Foreground = Color.Black;
                        }
                    }
                    break;
                case LightLevel.Dim:
                    renderedAppearance.Foreground = renderedAppearance.Foreground * 0.5f;
                    break;
                case LightLevel.Bright:
                    renderedAppearance.Foreground = renderedAppearance.Foreground;
                    break;
            }

            renderedAppearance.CopyAppearanceTo(map.MapConsole.Surface[Position]);
            map.MapConsole.IsDirty = true;

            return true;
        }

        public virtual bool Move(Point newPosition, bool instant = false, bool ignoreMinor = false)
        {
            if (WorldController.CurrentMap == null) return false;

            // Check new position is valid
            var tile = WorldController.CurrentMap!.GetTile(newPosition);

            if (tile == null || !tile.IsWalkable(IsPlayer())) return false;

            // Check if other object is there
            if (tile.Occupant() != null)
            {
                // We touched the other object, but they won't allow us to move into the space
                if (!Touch(tile.Occupant()!))
                    return false;
            }

            // Restore the old cell
            WorldController.CurrentMap!.DrawTile(Position);

            Position = newPosition;
            DrawGameObject(WorldController.CurrentMap);

            return true;
        }
        public virtual bool Touch(GameObject touched)
        {
            return false;
        }

        public void EmitSubstance(Substance substance, float radius, Point? target = null)
        {
            Point pos = target == null ? Position : (target ?? Point.None);
            var visibilityView = Map!.GetVisibilityView();
            var FOV = new RecursiveShadowcastingFOV(visibilityView);
            FOV.Calculate(pos, radius);
            for (int i = pos.X - (int)radius - 1; i < pos.X + radius + 1; i++)
            {
                for (int j = pos.Y - (int)radius - 1; j < pos.Y + radius + 1; j++)
                {
                    var tile = Map.GetTile((i, j));
                    if (tile == null) continue;

                    var visibility = (float)FOV.DoubleResultView[i, j];
                    if (visibility > 0)
                    {
                        // We're inside the zone
                        float substanceAmount = 0.5f + visibility / 2;
                        substanceAmount *= (float)Dice.Roll("90+1d20") / 100;
                        Map.UpdateSubstance((i, j), substance, substanceAmount);
                        tile.Substance = substance;
                        tile.SubstanceAmount = Math.Min(substanceAmount, 1);
                    }
                }
            }
        }

        public virtual bool HasTrait(string name)
        {
            return Traits.Contains(name);
        }

        public virtual void AddTrait(string trait)
        {
            if (!Traits.Contains(Name))
            {
                Traits.Add(trait);
            }
        }

        public virtual bool IsPlayer()
        {
            return false;
        }

        public Type GameObjectType()
        {
            if (GetType() == typeof(Entity) || GetType().IsSubclassOf(typeof(Entity)))
            {
                return typeof(Entity);
            }
            else if (GetType() == typeof(Item) || GetType().IsSubclassOf(typeof(Item)))
            {
                return typeof(Item);
            }
            else if (GetType() == typeof(Trap) || GetType().IsSubclassOf(typeof(Trap)))
            {
                return typeof(Trap);
            }
            else if (GetType() == typeof(Door) || GetType().IsSubclassOf(typeof(Door)))
            {
                return typeof(Door);
            }
            else if (GetType() == typeof(ThermalVent) || GetType().IsSubclassOf(typeof(ThermalVent)))
            {
                return typeof(ThermalVent);
            }
            else
            {
                return typeof(GameObject);
            }
        }
    }
}
