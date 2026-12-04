using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using GoRogue.DiceNotation;

namespace CrablikeRemix.GameObjects
{
    public class Tile
    {
        public GameSettings.TerrainType Type { get; set; }
        public bool Walkable { get; set; }
        public bool Transparent { get; set; }
        public HashSet<GameObject> Objects { get; set; }
        public ColoredGlyph Appearance { get; set; }
        public ColoredGlyph? RememberedAppearance { get; set; }
        public Point Position { get; set; }
        public GameSettings.Substance? Substance { get; set; }
        public float SubstanceAmount { get; set; }
        public Staircase? Staircase { get; set; }
        public string? Trait { get; set; }
        public bool BlockNPCs { get; set; }
        public bool IsVault { get; set; }

        public Tile(GameSettings.TerrainType type = GameSettings.TerrainType.Floor)
        {
            Type = type;

            if (type == GameSettings.TerrainType.Wall)
            {
                Appearance = new ColoredGlyph(Color.Blue, Color.Black, Utils.GetWall());
                Walkable = false;
                Transparent = false;
            }
            else if (type == GameSettings.TerrainType.Kelp)
            {
                Appearance = new ColoredGlyph(Color.Goldenrod, Color.Black, '"');
                Walkable = true;
                Transparent = false;
            }
            else if (type == GameSettings.TerrainType.Seaweed)
            {
                Appearance = new ColoredGlyph(Color.Olive, Color.Black, '"');
                Walkable = true;
                Transparent = false;
            }
            else if (type == GameSettings.TerrainType.Runic)
            {
                Appearance = new ColoredGlyph(Color.Blue, Color.Black, '0');
                Walkable = true;
                Transparent = true;
            }
            else if (type == GameSettings.TerrainType.StairsDown)
            {
                Appearance = new ColoredGlyph(Color.LightGray, Color.Black, '>');
                Walkable = true;
                Transparent = true;
            }
            else if (type == GameSettings.TerrainType.StairsUp)
            {
                Appearance = new ColoredGlyph(Color.LightGray, Color.Black, '<');
                Walkable = true;
                Transparent = true;
            }
            else if (type == GameSettings.TerrainType.PortalDown)
            {
                Appearance = new ColoredGlyph(Color.Purple, Color.Black, '>');
                Walkable = true;
                Transparent = true;
            }
            else if (type == GameSettings.TerrainType.PortalUp)
            {
                Appearance = new ColoredGlyph(Color.Purple, Color.Black, '<');
                Walkable = true;
                Transparent = true;
            }
            else if (type == GameSettings.TerrainType.Empty)
            {
                Appearance = new ColoredGlyph(Color.Black, Color.Black, ' ');
                Walkable = false;
                Transparent = true;
            }
            else if (type == GameSettings.TerrainType.Coral)
            {
                Appearance = new ColoredGlyph(Color.DarkRed, Color.Black, '&');
                Walkable = false;
                Transparent = false;
            }
            else if (type == GameSettings.TerrainType.Pedestal)
            {
                Appearance = new ColoredGlyph(Color.Gold, Color.Black, '8');
                Walkable = false;
                Transparent = true;
            }
            else if (type == GameSettings.TerrainType.Gate)
            {
                Appearance = new ColoredGlyph(Color.Teal, Color.Black, '+');
                Walkable = false;
                Transparent = false;
            }
            else
            {
                Appearance = new ColoredGlyph(Color.LightBlue, Color.Black, '.');
                Walkable = true;
                Transparent = true;
            }

            Objects = new HashSet<GameObject>();

            Substance = null;
            SubstanceAmount = 0;
        }

        public Tile(Point position, GameSettings.TerrainType type = GameSettings.TerrainType.Floor)
            : this(type)
        {
            Position = position;
        }

        public Color GetBackground()
        {
            if (!Walkable || Substance == null || SubstanceAmount <= 0) return Color.Black;

            switch (Substance)
            {
                case GameSettings.Substance.Ink:
                    return Color.Magenta * SubstanceAmount;
                case GameSettings.Substance.Slime:
                    return Color.AnsiGreen * SubstanceAmount;
                case GameSettings.Substance.Steam:
                    return Color.White * SubstanceAmount;
                case GameSettings.Substance.Chaos:
                    return Color.Red * SubstanceAmount;
                default:
                    return Color.Black;
            }
        }

        public bool IsEmpty()
        {
            return Walkable && (Occupant() == null) && (Door() == null || Door()!.IsClosed == false);
        }

        public bool IsWalkable(bool isPlayer)
        {
            if (isPlayer)
            {
                return Walkable;
            }
            else
            {
                return Walkable && !BlockNPCs;
            }
        }

        public Entity? Occupant()
        {
            return (Entity?)Objects.FirstOrDefault(o => o.GameObjectType() == typeof(Entity));
        }

        public Trap? Trap()
        {
            return (Trap?)Objects.FirstOrDefault(o => o.GameObjectType() == typeof(Trap));
        }

        public Door? Door()
        {
            return (Door?)Objects.FirstOrDefault(o => o.GameObjectType() == typeof(Door));
        }

        public ThermalVent? Vent()
        {
            return (ThermalVent?)Objects.FirstOrDefault(o => o.GameObjectType() == typeof(ThermalVent));
        }

        public List<Item> Items()
        {
            return Objects.Where(o => o.GameObjectType() == typeof(Item)).Select(o => (Item)o).OrderBy(i => i.Type).ThenBy(i => WorldController.Player.KnowsItem(i.Name)).ThenBy(i => i.Name).ToList();
        }

        public void AddObject(GameObject obj)
        {
            if (obj == null) return;

            if (obj.GameObjectType() == typeof(Entity))
            {
                if (Occupant() != null)
                {
                    Objects.Remove(Occupant()!);
                }
            }
            else if (obj.GameObjectType() == typeof(Trap))
            {
                if (Trap() != null)
                {
                    Objects.Remove(Trap()!);
                }
            }
            else if (obj.GameObjectType() == typeof(Door))
            {
                if (Door() != null)
                {
                    Objects.Remove(Door()!);
                }
            }
            else if (obj.GameObjectType() == typeof(ThermalVent))
            {
                if (Vent() != null)
                {
                    Objects.Remove(Vent()!);
                }
            }

            Objects.Add(obj);
        }
    }
}
