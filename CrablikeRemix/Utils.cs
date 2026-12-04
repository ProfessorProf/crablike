using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Metadata;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using CrablikeRemix.Factories;
using CrablikeRemix.GameObjects;
using GoRogue.DiceNotation;
using SadConsole.UI;
using ShaiRandom.Generators;
using static System.Net.Mime.MediaTypeNames;
using static GameSettings;

namespace CrablikeRemix
{
    public static class Utils
    {
        public static string Capitalize(string str)
        {
            var regex = new Regex("^(?:\\{\\{\\w*\\}\\})?\\s?(\\w)");
            var match = regex.Match(str);
            if (match.Success && match.Groups.Count > 1)
            {
                int index = match.Groups[1].Index;
                var before = str.Substring(0, index);
                var middle = str.Substring(index, 1).ToUpperInvariant();
                var after = str.Substring(index + 1);
                return before + middle + after;
            }

            return str;
        }

        public static string IntToBonus(int val, bool displayZero = false)
        {
            if (val > 0)
            {
                return $"+{val}";
            }
            else if (val < 0)
            {
                return val.ToString();
            }
            else
            {
                return displayZero ? "+0" : string.Empty;
            }
        }

        public static List<string> WordWrapString(string input, int width)
        {
            var lines = new List<string>();
            if (input == null) return lines;

            string messageLine = input;
            while (messageLine.Length > width || (messageLine.IndexOf('\n') < width && messageLine.IndexOf('\n') != -1))
            {
                if ((messageLine.IndexOf('\n') < width && messageLine.IndexOf('\n') != -1))
                {
                    // Found a newline character, break off there
                    var cutoff = messageLine.IndexOf('\n');
                    var newMessage = messageLine.Substring(cutoff + 1);
                    messageLine = messageLine.Substring(0, cutoff);
                    lines.Add(messageLine);
                    messageLine = newMessage;
                }
                else
                {
                    // Message too long, overflow into next line
                    var lastWhitespace = messageLine.Substring(0, width).LastIndexOf(' ');
                    var cutoff = lastWhitespace == 0 ? width : lastWhitespace;
                    var newMessage = messageLine.Substring(cutoff + 1);
                    messageLine = messageLine.Substring(0, cutoff);
                    lines.Add(messageLine);
                    messageLine = newMessage;
                }
            }
            lines.Add(messageLine);
            return lines;
        }

        public static Color RandomColor()
        {
            var colors = new List<Color>()
            {
                Color.Blue, Color.Brown, Color.Cyan, Color.DarkGreen, Color.Gold, Color.Green, Color.LightBlue, Color.LightGreen,
                Color.Magenta, Color.Orange, Color.Pink, Color.Purple, Color.Red, Color.Teal, Color.Yellow, Color.DarkBlue, Color.Coral
            };
            var color = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(colors);
            return color;
        }

        public static char RandomGlyph()
        {
            var alphabet = "abcdefghijklmnopqrstuvwxyz";
            if (Dice.Roll("1d3") == 1)
            {
                alphabet = alphabet.ToUpper();
            }

            return alphabet[Dice.Roll("1d26") - 1];
        }

        public static Color StringToColor(string input)
        {
            switch (input)
            {
                case "blue":
                    return Color.Blue;
                case "brown":
                    return Color.Brown;
                case "cyan":
                    return Color.Cyan;
                case "darkgray":
                    return Color.DarkGray;
                case "dimgray":
                    return Color.DimGray;
                case "darkgreen":
                    return Color.DarkGreen;
                case "gold":
                    return Color.Gold;
                case "goldenrod":
                    return Color.Goldenrod;
                case "gray":
                    return Color.Gray;
                case "green":
                    return Color.Green;
                case "lightblue":
                    return Color.LightBlue;
                case "lightgreen":
                    return Color.LightGreen;
                case "lightgray":
                    return Color.LightGray;
                case "magenta":
                    return Color.Magenta;
                case "orange":
                    return Color.Orange;
                case "pink":
                    return Color.Pink;
                case "purple":
                    return Color.Purple;
                case "red":
                    return Color.Red;
                case "teal":
                    return Color.Teal;
                case "white":
                    return Color.White;
                case "yellow":
                    return Color.Yellow;
                case "darkblue":
                    return Color.DarkBlue;
                case "coral":
                    return Color.Coral;
                case "darkred":
                    return Color.DarkRed;
                default:
                    return Color.Black;
            }
        }

        public static ItemType StringToItemType(string input)
        {

            switch (input)
            {
                case "weapon":
                    return ItemType.Weapon;
                case "armor":
                    return ItemType.Armor;
                case "offhand":
                    return ItemType.Offhand;
                case "mask":
                    return ItemType.Mask;
                case "gold":
                    return ItemType.Gold;
                case "food":
                    return ItemType.Food;
                case "runeshell":
                    return ItemType.Runeshell;
                case "charm":
                    return ItemType.Charm;
                case "potion":
                    return ItemType.Potion;
                case "jewelry":
                    return ItemType.Jewelry;
                case "key":
                    return ItemType.Key;
                case "pearl":
                    return ItemType.Lightpearl;
                case "runepearl":
                    return ItemType.Runepearl;
                default:
                    return ItemType.Other;
            }
        }

        public static string ItemTypeToString(ItemType input)
        {

            switch (input)
            {
                case ItemType.Weapon:
                    return "Weapon";
                case ItemType.Armor:
                    return "Armor";
                case ItemType.Offhand:
                    return "Offhand";
                case ItemType.Mask:
                    return "Mask";
                case ItemType.Gold:
                    return "Treasure";
                case ItemType.Food:
                    return "Food";
                case ItemType.Runeshell:
                    return "Runeshell";
                case ItemType.Charm:
                    return "Charm";
                case ItemType.Potion:
                    return "Potion";
                case ItemType.Jewelry:
                    return "Jewelry";
                case ItemType.Key:
                    return "Key";
                case ItemType.Lightpearl:
                    return "Lightpearl";
                case ItemType.Runepearl:
                    return "Runepearl";
                case ItemType.Other:
                    return "Special";
                default:
                    return "Unknown";
            }
        }

        public static SubType StringToSubType(string input)
        {

            switch (input)
            {
                case "dagger":
                    return SubType.Dagger;
                case "sword":
                    return SubType.Sword;
                case "spear":
                    return SubType.Spear;
                case "axe":
                    return SubType.Axe;
                case "staff":
                    return SubType.Staff;
                case "rod":
                    return SubType.Rod;
                case "shield":
                    return SubType.Shield;
                case "ward":
                    return SubType.Ward;
                case "focus":
                    return SubType.Focus;
                default:
                    return SubType.None;
            }
        }

        public static KeyType StringToKeyType(string input)
        {
            switch (input)
            {
                case "iron key":
                    return KeyType.Iron;
                case "calcite key":
                    return KeyType.Calcite;
                case "coralium key":
                    return KeyType.Coralium;
                case "old key":
                    return KeyType.Old;
                case "gold key":
                    return KeyType.Gold;
                case "silver key":
                    return KeyType.Silver;
                case "bronze key":
                    return KeyType.Bronze;
                case "round key":
                    return KeyType.Round;
                case "square key":
                    return KeyType.Square;
                default:
                    return KeyType.Iron;
            }
        }

        public static string PlayerClassToString(PlayerClass playerClass)
        {
            switch (playerClass)
            {
                case PlayerClass.Guardian:
                    return "Guardian";
                case PlayerClass.Berserker:
                    return "Berserker";
                case PlayerClass.Spearfisher:
                    return "Spearfisher";
                case PlayerClass.Aquamancer:
                    return "Aquamancer";
                case PlayerClass.Lurker:
                    return "Lurker";
                default:
                    return string.Empty;
            }
        }

        public static string KeyTypeToString(KeyType type)
        {
            switch (type)
            {
                case KeyType.Iron:
                    return "iron";
                case KeyType.Calcite:
                    return "calcite";
                case KeyType.Coralium:
                    return "coralium";
                case KeyType.Old:
                    return "old";
                case KeyType.Gold:
                    return "gold";
                case KeyType.Silver:
                    return "silver";
                case KeyType.Bronze:
                    return "bronze";
                case KeyType.Round:
                    return "round";
                case KeyType.Square:
                    return "square";
                case KeyType.Stone:
                    return "stone";
            }

            return string.Empty;
        }

        public static TrapType StringToTrapType(string str)
        {
            switch (str)
            {
                case "Spike":
                    return TrapType.Spike;
                case "PoisonDart":
                    return TrapType.PoisonDart;
                case "BrinePit":
                    return TrapType.BrinePit;
                case "SteamVent":
                    return TrapType.SteamVent;
                case "Net":
                    return TrapType.Net;
                case "Ink":
                    return TrapType.Ink;
                case "Slime":
                    return TrapType.Slime;
                case "Flash":
                    return TrapType.Flash;
                case "Confusion":
                    return TrapType.Confusion;
                case "DoorShock":
                    return TrapType.DoorShock;
                case "DoorSalt":
                    return TrapType.DoorSalt;
                case "DoorHeat":
                    return TrapType.DoorHeat;
                case "DoorCold":
                    return TrapType.DoorCold;
                default:
                    return TrapType.Spike;
            }
        }

        public static string SubstanceTypeToString(Substance substance)
        {
            switch (substance)
            {
                case Substance.Slime:
                    return "slime";
                case Substance.Steam:
                    return "steam";
                case Substance.Ink:
                    return "ink";
                default:
                    return string.Empty;
            }
        }

        public static Substance StringToSubstanceType(string str)
        {
            switch (str)
            {
                case "slime":
                    return Substance.Slime;
                case "steam":
                    return Substance.Steam;
                case "ink":
                    return Substance.Ink;
                default:
                    return Substance.Slime;
            }
        }

        public static TerrainType StringToTerrain(string str)
        {

            switch (str.ToLower())
            {
                case "wall":
                    return TerrainType.Wall;
                case "empty":
                    return TerrainType.Empty;
                case "kelp":
                    return TerrainType.Kelp;
                case "seaweed":
                    return TerrainType.Seaweed;
                case "runic":
                    return TerrainType.Runic;
                case "stairsdown":
                    return TerrainType.StairsDown;
                case "stairsup":
                    return TerrainType.StairsUp;
                case "coral":
                    return TerrainType.Coral;
                case "pedestal":
                    return TerrainType.Pedestal;
                case "gate":
                    return TerrainType.Gate;
                case "portaldown":
                    return TerrainType.PortalDown;
                case "portalup":
                    return TerrainType.PortalUp;
                default:
                    return TerrainType.Floor;
            }
        }

        public static string MapNameToDungeonName(string str)
        {
            switch (str)
            {
                case "crabvillage":
                    return "crabtown";
                case "remoravillage":
                    return "remoratown";
                case "ocean":
                    return "overworld";
                case "forest1":
                case "forest2":
                case "forest3":
                case "forest4":
                case "forest5":
                case "forest6":
                    return "forest";
                case "coraltower1":
                case "coraltower2":
                case "coraltower3":
                case "coraltower4":
                case "coraltower5":
                case "coraltower6":
                case "coraltower7":
                case "coraltower8":
                    return "coraltower";
                case "barracuda1":
                case "barracuda2":
                case "barracuda3":
                    return "barracudaden";
                case "vents1":
                case "vents2":
                case "vents3":
                case "vents4":
                case "vents5":
                case "vents6":
                case "vents7":
                case "vents8":
                case "vents9":
                    return "vents";
                case "acarcinea0":
                case "acarcinea1":
                case "acarcinea2":
                case "acarcinea3":
                case "acarcinea4":
                case "acarcinea5":
                case "acarcinea6":
                case "acarcinea7":
                case "acarcinea8":
                case "acarcinea9":
                case "acarcinea10":
                    return "acarcinea";
                case "abyss1":
                case "abyss2":
                case "abyss3":
                case "abyss4":
                case "abyss5":
                case "abyss6":
                case "abyss7":
                case "abyss8":
                case "abyss9":
                case "abyss10":
                    return "abyss";
                default:
                    return string.Empty;
            }
        }
        
        public static Ability RunepearlToAbility(string pearlName)
        {
            var abilityName = pearlName.Substring(13);
            var ability = AbilityFactory.NewAbility(abilityName);
            return ability;
        }

        public static int GetStepDistance(Point a, Point b)
        {
            return Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
        }

        public static float GetActualDistance(Point a, Point b)
        {
            return (float)Math.Pow(Math.Pow(Math.Abs(a.X - b.X), 2) + Math.Pow(Math.Abs(a.Y - b.Y), 2), 0.5f);
        }

        public static bool IsWithinDistance(Point a, Point b, float distance)
        {
            var distanceSquared = Math.Pow(Math.Abs(a.X - b.X), 2) + Math.Pow(Math.Abs(a.Y - b.Y), 2);
            return distanceSquared < Math.Pow(distance, 2);
        }

        public static string AddDice(string expression, int dice)
        {
            if (string.IsNullOrEmpty(expression)) return string.Empty;
            if (dice == 0) return expression;

            int indexOfD = expression.IndexOf('d');
            if (indexOfD == -1) return expression;

            if (int.TryParse(expression.Substring(0, indexOfD), out int diceCount))
            {
                diceCount += dice;
                return diceCount.ToString() + expression.Substring(indexOfD);
            }
            return expression;
        }

        public static string TranslateBlocks(string str)
        {
            var output = string.Empty;
            foreach (char c in str)
            {
                if (c == '█')
                {
                    char alt = (char)219;
                    output += alt;
                }
                else
                {
                    output += c;
                }
            }
            return output;
        }

        public static char GetWall()
        {
            if (GameConfig.GetConfig("wallDisplay") == "#")
            {
                return '#';
            }
            else
            {
                return (char)219;
            }
        }

        public static int LengthWithoutColor(string str)
        {
            var remainingString = str;
            var regex = new Regex("{{.*?}}");
            var matches = regex.Matches(remainingString);
            while (matches.Count > 0)
            {
                var match = matches[0];
                var snippet = remainingString.Substring(0, match.Index);

                remainingString = snippet + remainingString.Substring(match.Index + match.Length);
                matches = regex.Matches(remainingString);
            }

            return remainingString.Length;
        }
        public static Color PrintLine(Console console, Point pos, string line, Color firstColor, Color defaultColor, float brightness = 1)
        {
            if (string.IsNullOrEmpty(line)) return defaultColor;

            int margin = console.Width - 2;
            if (console.Width == GAME_WIDTH - 2) margin = GAME_WIDTH - 2;

            var snippets = new List<string>();
            var colors = new List<Color> { firstColor };
            var remainingString = line;
            var regex = new Regex("{{.*?}}");
            var matches = regex.Matches(remainingString);
            while (matches.Count > 0)
            {
                var match = matches[0];
                var snippet = remainingString.Substring(0, match.Index);
                var colorName = remainingString.Substring(match.Index + 2, match.Length - 4);

                snippets.Add(snippet);
                colors.Add(colorName == "end" ? defaultColor : StringToColor(colorName));
                remainingString = remainingString.Substring(match.Index + match.Length);
                matches = regex.Matches(remainingString);
            }
            snippets.Add(remainingString);

            int cursor = pos.X;
            for (int i = 0; i < snippets.Count; i++)
            {
                var snippet = snippets[i];
                var color = colors[i];

                if(cursor + snippet.Length > margin)
                {
                    snippet = snippet.Substring(0, margin - cursor);
                }

                console.Print(cursor, pos.Y, snippet, color * brightness);
                cursor += snippet.Length;

                if (cursor >= margin)
                    break;
            }

            return colors.Last();
        }

        public static string GetWoundString(int damage, float hpRate)
        {
            var woundString = string.Empty;
            if (damage == 0)
            {
                woundString = "but fail to harm";
            }
            else if (hpRate >= 0.75)
            {
                woundString = "slightly wounding";
            }
            else if (hpRate >= 0.5)
            {
                woundString = "moderately wounding";
            }
            else if (hpRate >= 0.25)
            {
                woundString = "severely wounding";
            }
            else
            {
                woundString = "critically wounding";
            }

            return damage == 0 ? $", {woundString} it"
                : $" for {damage} damage, {woundString} it";
        }
    }
}
