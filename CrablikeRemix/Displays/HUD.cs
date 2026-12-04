using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CrablikeRemix.GameObjects;

namespace CrablikeRemix.Displays
{
    public class Hud
    {
        private Console _hudConsole;
        public Console HudConsole => _hudConsole;
        public Hud()
        {
            _hudConsole = new Console(GameSettings.GAME_WIDTH, GameSettings.CONSOLE_HEIGHT);
            _hudConsole.Position = (0, GameSettings.GAME_HEIGHT + GameSettings.MESSAGEQUEUE_HEIGHT);
        }

        private void AmmoDisplay()
        {
            var quiverSize = WorldController.Player.HasTrait("bigQuiver") ? 4 : 3;
            var player = WorldController.Player;
            _hudConsole.Print(62, 0, "[");
            var quiver1 = WorldController.Player.GetEquipment("quiver1");
            if (quiver1 != null) _hudConsole.Print(63, 0, "|", quiver1.Cursed ? Color.Red : Color.White);
            var quiver2 = WorldController.Player.GetEquipment("quiver2");
            if (quiver2 != null) _hudConsole.Print(64, 0, "|", quiver2.Cursed ? Color.Red : Color.White);
            var quiver3 = WorldController.Player.GetEquipment("quiver3");
            if (quiver3 != null) _hudConsole.Print(65, 0, "|", quiver3.Cursed ? Color.Red : Color.White);
            if (quiverSize == 4)
            {
                var quiver4 = WorldController.Player.GetEquipment("quiver4");
                if (quiver4 != null) _hudConsole.Print(66, 0, "|", quiver4.Cursed ? Color.Red : Color.White);
            }
            _hudConsole.Print(63 + quiverSize, 0, "]");
        }

        private void PearlDisplay()
        {
            var player = WorldController.Player;
            var pearl = player.GetEquipment("pearl");
            var color = Color.Black;
            if (pearl != null)
            {
                color = pearl.Activated ? Color.White : Color.Gray;
            }
            _hudConsole.Print(58, 0, "< >");
            _hudConsole.Print(59, 0, "*", color);
        }

        public void RenderHud()
        {
            var player = WorldController.Player;
            _hudConsole.Clear();
            _hudConsole.Print(1, 0, player.Name);
            _hudConsole.Print(1, 1, WorldController.CurrentMap!.Name);
            int displayedHealth = player.GetAttr("health") < 1 ? (int)Math.Ceiling(player.GetAttr("health")) : (int)Math.Floor(player.GetAttr("health"));
            _hudConsole.Print(17, 0, $"H:{displayedHealth,3:F0}/{player.GetAttr("maxHealth"),3:F0}");
            _hudConsole.Print(17, 1, $"E:{Math.Floor(player.GetAttr("energy")),3:F0}/{player.GetAttr("maxEnergy"),3:F0}");
            var expRate = Math.Min(100, Math.Floor(player.GetAttr("experience") * 100 / player.ToNextLevel()));
            var levelCap = (player.GetAttr("molt") + 1) * 6;
            if (player.GetAttr("level") == levelCap)
            {
                _hudConsole.Print(48, 0, $"Lv{player.GetAttr("level")}(Max)");
            }
            else
            {
                _hudConsole.Print(48, 0, $"Lv{player.GetAttr("level")}({expRate}%)");
            }
            PearlDisplay();
            AmmoDisplay();
            _hudConsole.Print(69, 0, $"D/G:{player.Deflect()}/{player.Guard()}");
            _hudConsole.Print(82, 0, $"{player.Gold,7:C0}");
            _hudConsole.Print(48, 1, $"St:{player.GetAttr("strength"),2:F0}");
            _hudConsole.Print(54, 1, $"To:{player.GetAttr("toughness"),2:F0}");
            _hudConsole.Print(60, 1, $"Dx:{player.GetAttr("dexterity"),2:F0}");
            _hudConsole.Print(66, 1, $"Wi:{player.GetAttr("willpower"),2:F0}");
            _hudConsole.Print(72, 1, $"In:{player.GetAttr("intelligence"),2:F0}");
            _hudConsole.Print(78, 1, $"Vi:{player.GetAttr("vitality"),2:F0}");
            _hudConsole.Print(84, 1, $"Pe:{player.GetAttr("perception"),2:F0}");

            //Render the health bar
            for (int i = 0; i < 20; i++)
            {
                float floorHealth = player.GetAttr("maxHealth") * i / 20;
                float ceilingHealth = player.GetAttr("maxHealth") * (i + 1) / 20;
                Color color1 = GameConfig.GetConfig("barColor") == "Colorblind" ? new Color(0.5f, 0.5f, 0) : new Color(0, 0.5f, 0);
                Color color2 = GameConfig.GetConfig("barColor") == "Colorblind" ? new Color(0.3f, 0, 0.3f) : new Color(0.5f, 0, 0);
                Color color;
                if (player.GetAttr("health") > ceilingHealth)
                {
                    color = color1;
                }
                else if (player.GetAttr("health") < floorHealth)
                {
                    color = color2;
                }
                else
                {
                    float fade = (player.GetAttr("health") - floorHealth) / (ceilingHealth - floorHealth);
                    float r = (color1.R * fade + color2.R * (1 - fade)) / 256;
                    float g = (color1.G * fade + color2.G * (1 - fade)) / 256;
                    float b = (color1.B * fade + color2.B * (1 - fade)) / 256;
                    color = new Color(r, g, b);
                }
                _hudConsole.SetBackground(27 + i, 0, color);
            }

            //Render the energy bar
            for (int i = 0; i < 20; i++)
            {
                float floorEnergy = player.GetAttr("maxEnergy") * i / 20;
                float ceilingEnergy = player.GetAttr("maxEnergy") * (i + 1) / 20;
                Color color1 = GameConfig.GetConfig("barColor") == "Colorblind" ? new Color(0.5f, 0.25f, 0) : new Color(0, 0, 0.5f);
                Color color2 = GameConfig.GetConfig("barColor") == "Colorblind" ? new Color(0.0f, 0, 0.3f) : new Color(0.5f, 0, 0);
                Color color;
                if (player.GetAttr("energy") > ceilingEnergy)
                {
                    color = color1;
                }
                else if (player.GetAttr("energy") < floorEnergy)
                {
                    color = color2;
                }
                else
                {
                    float fade = (player.GetAttr("energy") - floorEnergy) / (ceilingEnergy - floorEnergy);
                    float r = (color1.R * fade + color2.R * (1 - fade)) / 256;
                    float g = (color1.G * fade + color2.G * (1 - fade)) / 256;
                    float b = (color1.B * fade + color2.B * (1 - fade)) / 256;
                    color = new Color(r, g, b);
                }
                _hudConsole.SetBackground(27 + i, 1, color);
            }

            //Render conditions
            var conditions = player.GetConditions();

            int cursorLocation = 1;
            foreach (var condition in conditions)
            {
                if (condition.Visible)
                {
                    var conditionLabel = condition.Name;
                    if(GameSettings.StackableConditions.Contains(condition.Name))
                    {
                        conditionLabel += $" {condition.Stacks}";
                    }

                    _hudConsole.Print(cursorLocation, 2, conditionLabel, condition.Color);
                    cursorLocation += conditionLabel.Length + 1;
                }
            }
        }
    }
}
