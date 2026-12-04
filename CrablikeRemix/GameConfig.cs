using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CrablikeRemix.Factories;

namespace CrablikeRemix
{
    public struct ConfigItem
    {
        public string ID;
        public string Name;
        public List<string> Options;
        public int Value;
        public string Description;
    }

    public static class GameConfig
    {
        public static List<ConfigItem> Items = new List<ConfigItem>();

        public static void Initialize()
        {
            Items = ConfigFactory.LoadConfig();
        }

        public static void SetConfig(string id, int value)
        {
            if (!Items.Any())
                Initialize();

            var index = Items.FindIndex(i => i.ID == id);
            var item = Items[index];
            item.Value = value;
            Items[index] = item;

            ConfigFactory.SaveConfig(Items);
        }

        public static string GetConfig(string id)
        {
            if (!Items.Any())
                Initialize();

            var item = Items.First(i => i.ID == id);

            return item.Options[item.Value];
        }
    }
}
