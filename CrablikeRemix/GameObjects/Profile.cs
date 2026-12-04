using CrablikeRemix.Factories;
using GoRogue.DiceNotation;
using Newtonsoft.Json;
using ShaiRandom.Generators;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CrablikeRemix.GameObjects
{
    public class AchievementData
    {
        public string? ID { get; set; }
        public string? PlayerID { get; set; }
        public DateTime? UnlockTime { get; set; }
        public string? PlayerName { get; set; }
    }

    public class Profile
    {
        public Dictionary<GameSettings.PlayerClass, int> NormalMaxDepth { get; set; }
        public Dictionary<GameSettings.PlayerClass, int> TrueMaxDepth { get; set; }
        public int LastDepth {  get; set; }
        public List<RunRecord> Scores { get; set; }
        public List<SaveMeta> Saves { get; set; }
        public List<AchievementData>? Achievements { get; set; }

        public Profile()
        {
            NormalMaxDepth = new Dictionary<GameSettings.PlayerClass, int>();
            NormalMaxDepth[GameSettings.PlayerClass.Guardian] = -1;
            NormalMaxDepth[GameSettings.PlayerClass.Berserker] = -1;
            NormalMaxDepth[GameSettings.PlayerClass.Spearfisher] = -1;
            NormalMaxDepth[GameSettings.PlayerClass.Aquamancer] = -1;
            NormalMaxDepth[GameSettings.PlayerClass.Lurker] = -1;

            TrueMaxDepth = new Dictionary<GameSettings.PlayerClass, int>();
            TrueMaxDepth[GameSettings.PlayerClass.Guardian] = -1;
            TrueMaxDepth[GameSettings.PlayerClass.Berserker] = -1;
            TrueMaxDepth[GameSettings.PlayerClass.Spearfisher] = -1;
            TrueMaxDepth[GameSettings.PlayerClass.Aquamancer] = -1;
            TrueMaxDepth[GameSettings.PlayerClass.Lurker] = -1;

            LastDepth = 0;
            Scores = new List<RunRecord>();
            Saves = new List<SaveMeta>();
            Achievements = new List<AchievementData>();
        }

        public static Profile Load()
        {
            var filePath = $"DataFiles/profile.json";
            Profile? profile = null;

            if (File.Exists(filePath))
            {
                using (StreamReader r = new StreamReader(filePath))
                {
                    string json = r.ReadToEnd();
                    if (json != null)
                    {
                        profile = JsonConvert.DeserializeObject<Profile>(json);
                    }
                }
            }

            if (profile == null)
            {
                profile = new Profile();
            }

            try
            {
                using (StreamReader r = new StreamReader("DataFiles/Save/save.json"))
                {
                    string json = r.ReadToEnd();
                    if (!string.IsNullOrEmpty(json))
                    {
                        profile!.Saves = JsonConvert.DeserializeObject<List<SaveMeta>>(json)!.OrderByDescending(r => r.SaveDate).ToList();
                    }
                    else
                    {
                        
                    }
                }
            }
            catch (FileNotFoundException)
            {
                // No save file
                profile!.Saves = new List<SaveMeta>();
            }
            
            if(profile != null)
            {
                if (profile.Achievements == null)
                    profile.Achievements = new List<AchievementData>();
            }
            return profile!;
        }

        public void Save()
        {
            var filePath = $"DataFiles/profile.json";

            using (StreamWriter w = new StreamWriter(filePath))
            {
                string json = JsonConvert.SerializeObject(this);
                w.Write(json);
            }
        }

        public int GetMaxDepth()
        {
            int normalDepth = Math.Min(7, NormalMaxDepth.Values.ToList().Max() + 1);
            int trueDepth = TrueMaxDepth.Values.ToList().Max() + 1;

            if (GameConfig.GetConfig("unlockDepth") == "Enabled")
            {
                normalDepth = Math.Max(normalDepth, 7);
                trueDepth = Math.Max(trueDepth, 7);
            }

            return Math.Max(normalDepth, trueDepth);
        }

        public static List<Profile> GetProfiles()
        {
            var list = new List<Profile>();
            var files = Directory.GetFiles("DataFiles/Profiles/");
            for(int i = 0; i < files.Length; i++)
            {
                using (StreamReader r = new StreamReader(files[i]))
                {
                    string json = r.ReadToEnd();
                    if (json != null)
                    {
                        var profile = JsonConvert.DeserializeObject<Profile>(json);
                        if (profile != null)
                        {
                            list.Add(profile);
                        }
                    }
                }
            }

            return list;
        }
    }
}
