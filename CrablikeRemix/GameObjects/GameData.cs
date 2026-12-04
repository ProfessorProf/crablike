using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using CrablikeRemix.Factories;
using Newtonsoft.Json;
using SadConsole.Entities;

namespace CrablikeRemix.GameObjects
{
    public class SaveMeta
    {
        public string ID = string.Empty;
        public string Summary = string.Empty;
        public string Checksum = string.Empty;
        public DateTime SaveDate = DateTime.MinValue;
        public string Profile = "default";
    }

    public class EquipmentData
    {
        public string Slot = string.Empty;
        public ItemData? Item;
    }

    public class AffixData
    {
        public string ID = string.Empty;
        public int rank;
        public bool header;
        public string? option;
    }

    public class ItemData
    {
        public string ID = string.Empty;
        public string Name = string.Empty;
        public string? MapID;
        public Dictionary<string, int> Attributes = new Dictionary<string, int>();
        public int Quantity;
        public bool Cursed;
        public bool Identified;
        public bool Activated;
        public int TimesUsed;
        public int X;
        public int Y;
        public List<AffixData> Affixes = new List<AffixData>();

        public ItemData()
        {

        }


        public ItemData(Item item)
        {
            ID = item.ID;
            Name = item.Name;
            Quantity = item.Quantity;
            Cursed = item.Cursed;
            Identified = item.Identified;
            Activated = item.Activated;
            TimesUsed = item.TimesUsed;
            X = item.Position.X;
            Y = item.Position.Y;

            switch (item.Type)
            {
                case GameSettings.ItemType.Weapon:
                    Attributes["DamageBonus"] = item.DamageBonus;
                    Attributes["AccuracyBonus"] = item.AccuracyBonus;
                    if (item.SubType == GameSettings.SubType.Spear)
                    {
                        Attributes["RangedDamage"] = item.RangedDamage;
                        Attributes["RangedAccuracy"] = item.RangedAccuracy;
                    }
                    if (item.MagicDamage != 0)
                        Attributes["MagicDamageBonus"] = item.MagicDamage;
                    if (item.MagicAccuracy != 0)
                        Attributes["MagicAccuracyBonus"] = item.MagicAccuracy;
                    if (item.MagicResistance != 0)
                        Attributes["MagicResistanceBonus"] = item.MagicResistance;
                    if (item.DeflectBonus != 0)
                        Attributes["DeflectBonus"] = item.DeflectBonus;
                    if (item.GuardBonus != 0)
                        Attributes["GuardBonus"] = item.GuardBonus;
                    break;
                case GameSettings.ItemType.Offhand:
                    Attributes["DamageBonus"] = item.DamageBonus;
                    Attributes["AccuracyBonus"] = item.AccuracyBonus;
                    Attributes["DeflectBonus"] = item.DeflectBonus;
                    Attributes["GuardBonus"] = item.GuardBonus;
                    break;
                case GameSettings.ItemType.Armor:
                case GameSettings.ItemType.Mask:
                    Attributes["DeflectBonus"] = item.DeflectBonus;
                    Attributes["GuardBonus"] = item.GuardBonus;
                    break;
                case GameSettings.ItemType.Food:
                    Attributes["Lifespan"] = item.Lifespan;
                    break;
                case GameSettings.ItemType.Charm:
                case GameSettings.ItemType.Lightpearl:
                    Attributes["Mana"] = (int)item.Mana;
                    break;
            }

            foreach (var affix in item.Affixes)
            {
                Affixes.Add(new AffixData()
                {
                    ID = affix.ID,
                    rank = affix.Rank,
                    option = string.IsNullOrEmpty(affix.Option) ? null : affix.Option,
                    header = affix.IsHeader 
                });
            }
        }
    }

    public class ColorData
    {
        public int R;
        public int G;
        public int B;

        public ColorData()
        {

        }

        public ColorData(Color color)
        {
            R = color.R;
            G = color.G;
            B = color.B;
        }

        public bool Equals(ColorData colorData)
        {
            return R == colorData.R &&
                G == colorData.G &&
                B == colorData.B;
        }
    }

    public class ConditionData
    {
        public string Name = string.Empty;
        public int Duration;
        public bool Visible;
    }

    public class PriceData
    {
        public string ID = string.Empty;
        public float PriceRate;
    }

    public class ShopData
    {
        public float SellRate;
        public List<PriceData> PriceIndex = new List<PriceData>();
    }

    public class EntityData
    {
        public string ID = string.Empty;
        public string Name = string.Empty;
        public string? MapID;
        public int Level;
        public float Speed;
        public float Health;
        public float Experience;
        public List<ConditionData> Conditions = new List<ConditionData>();
        public List<ItemData> Inventory = new List<ItemData>();
        public List<string> Abilities = new List<string>();
        public ShopData? Shop;
        public float Work;
        public int Gold;
        public string State = string.Empty;
        public int X;
        public int Y;
        public int? DestinationX;
        public int? DestinationY;
        public string? TargetID;
        public int Patience;

        public EntityData()
        {

        }

        public EntityData(Entity entity)
        {
            ID = entity.ID;
            Name = entity.Name;
            Work = entity.Work;
            Gold = entity.Gold;
            X = entity.Position.X;
            Y = entity.Position.Y;
            Patience = entity.Patience;

            if (entity.Destination != null)
            {
                DestinationX = entity.Destination.Value.X;
                DestinationY = entity.Destination.Value.Y;
            }

            if (entity.Target != null)
            {
                TargetID = entity.Target.ID;
            }

            if (entity.Shop != null)
            {
                var shopData = new ShopData()
                {
                    SellRate = entity.Shop.SellRate
                };

                foreach (var itemId in entity.Shop.PriceIndex.Keys)
                {
                    shopData.PriceIndex.Add(new PriceData()
                    {
                        ID = itemId,
                        PriceRate = entity.Shop.PriceIndex[itemId]
                    });
                }
                Shop = shopData;
            }

            Level = (int)entity.GetAttr("level");
            Speed = entity.GetAttr("baseSpeed");
            Health = entity.GetAttr("health");
            Experience = entity.GetAttr("experience");

            foreach (var condition in entity.Conditions)
            {
                Conditions.Add(new ConditionData()
                {
                    Name = condition.Name,
                    Duration = condition.Duration,
                    Visible = condition.Visible
                });
            }

            foreach (var item in entity.Inventory)
            {
                var itemData = new ItemData(item);
                Inventory.Add(itemData);
            }

            switch (entity.State)
            {
                case GameSettings.EntityState.Idle:
                    State = "idle";
                    break;
                case GameSettings.EntityState.Explore:
                    State = "explore";
                    break;
                case GameSettings.EntityState.Hunt:
                    State = "hunt";
                    break;
                case GameSettings.EntityState.Flee:
                    State = "flee";
                    break;
            }
        }
    }

    public class PerkData
    {
        public string ID = string.Empty;
        public int Level;
    }

    public class TraitData
    {
        public string Name = string.Empty;
        public int Level;
    }

    public class ScoreTrackerData
    {
        public string EndingState = string.Empty;
        public string ScoreState = string.Empty;
        public int ScoreSnapshot = -1;
        public List<string> ScoredFloors = new List<string>();
        public List<string> Bounties = new List<string>();

        public ScoreTrackerData()
        {
        }

        public ScoreTrackerData(ScoreTracker scoreTracker)
        {
            ScoreSnapshot = scoreTracker.ScoreSnapshot;

            switch (scoreTracker.ScoreState)
            {
                case GameSettings.ScoreState.Normal:
                    ScoreState = "normal";
                    break;
                case GameSettings.ScoreState.Reverted:
                    ScoreState = "reverted";
                    break;
                case GameSettings.ScoreState.Revived:
                    ScoreState = "revived";
                    break;
            }

            switch (scoreTracker.EndingState)
            {
                case GameSettings.EndingState.None:
                    EndingState = "none";
                    break;
                case GameSettings.EndingState.Normal:
					EndingState = "normal";
                    break;
                case GameSettings.EndingState.True:
					EndingState = "true";
                    break;
            }

            ScoreSnapshot = scoreTracker.ScoreSnapshot;
            ScoredFloors = scoreTracker.ScoredFloors.ToList();
            Bounties = scoreTracker.Bounties.ToList();
        }
    }

    public class PlayerData : EntityData
    {
        public List<string> IdentifiedItems = new List<string>();
        public string PlayerClass = string.Empty;
        public List<PerkData> Perks = new List<PerkData>();
        public List<string> Traits = new List<string>();
        public List<EquipmentData> Equipment = new List<EquipmentData>();
        public Dictionary<string, float> Attributes = new Dictionary<string, float>();
        public string Rune = string.Empty;
        public Dictionary<string, int> Kills = new Dictionary<string, int>();
        public ScoreTrackerData ScoreTracker = new ScoreTrackerData();

        public PlayerData()
        {
        }

        public PlayerData(Player player)
            : base(player)
        {
            switch (WorldController.Player.PlayerClass)
            {
                case GameSettings.PlayerClass.Spearfisher:
                    PlayerClass = "spearfisher";
                    break;
                case GameSettings.PlayerClass.Guardian:
                    PlayerClass = "guardian";
                    break;
                case GameSettings.PlayerClass.Berserker:
                    PlayerClass = "berserker";
                    break;
                case GameSettings.PlayerClass.Aquamancer:
                    PlayerClass = "aquamancer";
                    break;
                case GameSettings.PlayerClass.Lurker:
                    PlayerClass = "lurker";
                    break;
            }

            foreach (var trait in player.Traits)
            {
                Traits.Add(trait);
            }

            foreach (var ability in player.Abilities)
            {
                Abilities.Add(ability.Name);
            }

            foreach (var ii in player.IdentifiedItems)
            {
                IdentifiedItems.Add(ii);
            }


            foreach (var attribute in player.Attributes)
            {
                Attributes[attribute.Key] = attribute.Value;
            }

            ScoreTracker = new ScoreTrackerData(player.ScoreTracker);

            if (player.Rune != null)
            {
                Rune = player.Rune.Name;
            }

            Kills = player.Kills;
        }
    }

    public class SubstanceData
    {
        public string Type = string.Empty;
        public float SubstanceAmount;
        public int X;
        public int Y;
    }

    public class DoorData
    {
        public int X;
        public int Y;
        public bool IsClosed;
        public bool IsLocked;
        public bool IsHidden;
        public string LockType = string.Empty;
        public string Trap = string.Empty;
    }

    public class TrapData
    {
        public string ID = string.Empty;
        public int X;
        public int Y;
        public string Type = string.Empty;
        public string? MapID;
        public int Level;
        public bool IsVisible;
        public bool HintGiven;
    }

    public class StaircaseData
    {
        public int X;
        public int Y;
        public string? TargetDungeon;
        public string TargetFloor = string.Empty;
        public string Direction = string.Empty;
        public string? Description;
    }

    public class MapTerrainData
    {
        public char Key;
        public string Type = string.Empty;
        public string? Glyph;
        public ColorData? Color;
        public bool BlockNPCs;
    }

    public class MapData
    {
        public string ID = string.Empty;
        public string GuardianID = string.Empty;
        public List<string> TerrainRows = new List<string>();
        public List<string> RememberedTerrainRows = new List<string>();
        public List<EntityData> Entities = new List<EntityData>();
        public List<ItemData> Items = new List<ItemData>();
        public List<TrapData> Traps = new List<TrapData>();
        public List<SubstanceData> Substances = new List<SubstanceData>();
        public List<StaircaseData> Staircases = new List<StaircaseData>();
        public List<DoorData> Doors = new List<DoorData>();
        public List<MapTerrainData> Terrain = new List<MapTerrainData>();

        public MapData()
        {

        }

        public MapData(Map map)
        {
            ID = map.ID;

            for (int i = 0; i < GameSettings.GAME_HEIGHT; i++)
            {
                var srTerrain = new StringBuilder();
                var srRemembered = new StringBuilder();
                for (int j = 0; j < GameSettings.GAME_WIDTH; j++)
                {
                    var tile = map.GetTile((j, i), true, true);
                    if (tile == null) continue;

                    var terrain = Terrain.FirstOrDefault(t => t.Type == tile.Type.ToString()
                        && t.Color!.Equals(new ColorData(tile.Appearance.Foreground))
                        && t.Glyph == tile.Appearance.GlyphCharacter.ToString()
                        && t.BlockNPCs == tile.BlockNPCs);
                    if (terrain == null)
                    {
                        terrain = new MapTerrainData()
                        {
                            Key = (char)('a' + Terrain.Count),
                            Type = tile.Type.ToString(),
                            Glyph = tile.Appearance.GlyphCharacter.ToString(),
                            Color = new ColorData(tile.Appearance.Foreground),
                            BlockNPCs = tile.BlockNPCs
                        };
                        Terrain.Add(terrain);
                    }
                    srTerrain.Append(terrain.Key);
                    if (tile.RememberedAppearance == null)
                    {
                        srRemembered.Append("0");
                    }
                    else
                    {
                        srRemembered.Append("1");
                    }

                    if (tile.Substance != null)
                    {
                        var substance = new SubstanceData()
                        {
                            SubstanceAmount = tile.SubstanceAmount,
                            Type = Utils.SubstanceTypeToString(tile.Substance.Value),
                            X = j,
                            Y = i
                        };
                        Substances.Add(substance);
                    }

                    if (tile.Staircase != null)
                    {
                        var staircase = new StaircaseData()
                        {
                            X = j,
                            Y = i,
                            TargetDungeon = tile.Staircase.TargetDungeon,
                            TargetFloor = tile.Staircase.TargetFloor,
                            Direction = tile.Staircase.Direction == GameSettings.StairDirections.Up ? "up" : "down",
                            Description = tile.Staircase.Description
                        };
                        Staircases.Add(staircase);
                    }
                }
                TerrainRows.Add(srTerrain.ToString());
                RememberedTerrainRows.Add(srRemembered.ToString());
            }

            if(map.Guardian != null)
            {
                GuardianID = map.Guardian.ID;
            }
        }
    }

    public class DungeonData
    {
        public string ID = string.Empty;
        public string DungeonID = string.Empty;
        public List<MapData> Floors = new List<MapData>();
    }

    public class QuestData
    {
        public string ID = string.Empty;
        public int Progress;
    }

    public class GameData
    {
        [Newtonsoft.Json.JsonIgnore]
        public HashSet<DungeonData> Dungeons = new HashSet<DungeonData>();
        public Dictionary<string, string> DungeonIDs = new Dictionary<string, string>();
        public HashSet<QuestData> Quests = new HashSet<QuestData>();
        public PlayerData? Player;
        public string CurrentMapId = string.Empty;
        public string CurrentDungeonId = string.Empty;
        public HashSet<string> GeneratedArtifacts = new HashSet<string>();
        public HashSet<string> GeneratedUniques = new HashSet<string>();
        public int Ticks = 0;
        public int Depth = 0;
        public string Profile = string.Empty;
        public string Checksum = string.Empty;

        public GameData()
        {
        }

        public static GameData CreateSaveFile()
        {
            var gameData = new GameData();

            gameData.Player = new PlayerData(WorldController.Player);
            gameData.CurrentMapId = WorldController.CurrentMap!.ID;
            gameData.CurrentDungeonId = WorldController.CurrentDungeon!.DungeonID;
            gameData.Ticks = WorldController.Ticks;
            gameData.GeneratedArtifacts = WorldController.GeneratedArtifacts;
            gameData.GeneratedUniques = WorldController.GeneratedUniques;
            gameData.Depth = WorldController.Depth;

            foreach (var quest in WorldController.Quests)
            {
                var questData = new QuestData()
                {
                    ID = quest.ID,
                    Progress = quest.Progress
                };
                gameData.Quests.Add(questData);
            }

            foreach (var equip in WorldController.Player.Equipment)
            {
                var slot = equip.Key;
                var item = equip.Value;

                var itemData = new ItemData(item);

                gameData.Player.Equipment.Add(new EquipmentData()
                {
                    Item = itemData,
                    Slot = slot
                });
            }

            foreach (var perk in WorldController.Player.Perks)
            {
                var perkData = new PerkData()
                {
                    ID = perk.ID,
                    Level = perk.Level
                };
                gameData.Player.Perks.Add(perkData);
            }

            foreach (var dungeonId in WorldController.DungeonIDs.Keys)
            {
                var dungeon = WorldController.Dungeons.FirstOrDefault(d => d.DungeonID == dungeonId);
                if (dungeon != null)
                {
                    var dungeonData = new DungeonData()
                    {
                        DungeonID = dungeon.DungeonID,
                        ID = dungeon.ID
                    };

                    foreach (var map in dungeon.Floors)
                    {
                        var mapData = new MapData(map);


                        foreach (var obj in map.GetAllObjects())
                        {
                            if (obj == null) continue;

                            var type = obj.GameObjectType();
                            if (type == null) continue;

                            if (type == typeof(Entity))
                            {
                                var entity = obj as Entity;
                                if (entity == null) continue;
                                if (entity.IsPlayer()) continue;
                                var entityData = new EntityData(entity);
                                entityData.MapID = map.ID;

                                mapData.Entities.Add(entityData);
                            }
                            else if (type == typeof(Item))
                            {
                                var item = obj as Item;
                                if (item == null) continue;
                                var itemData = new ItemData(item);
                                itemData.MapID = map.ID;

                                mapData.Items.Add(new ItemData(item));
                            }
                            else if (type == typeof(Trap))
                            {
                                var trap = obj as Trap;
                                if (trap == null) continue;

                                var trapData = new TrapData()
                                {
                                    ID = trap.ID,
                                    Type = trap.Type.ToString(),
                                    Level = trap.Level,
                                    IsVisible = trap.IsVisible,
                                    HintGiven = trap.HintGiven,
                                    MapID = map.ID,
                                    X = trap.Position.X,
                                    Y = trap.Position.Y
                                };

                                mapData.Traps.Add(trapData);
                            }
                        }

                        foreach (var door in map.GetAllDoors())
                        {
                            var doorData = new DoorData()
                            {
                                IsHidden = door.IsHidden,
                                IsLocked = door.IsLocked,
                                IsClosed = door.IsClosed,
                                LockType = door.LockType.ToString(),
                                X = door.Position.X,
                                Y = door.Position.Y
                            };

                            if (door.Trap != null)
                            {
                                var trap = door.Trap;
                                var trapData = new TrapData()
                                {
                                    ID = trap.ID,
                                    Type = trap.Type.ToString(),
                                    Level = trap.Level,
                                    IsVisible = trap.IsVisible,
                                    HintGiven = trap.HintGiven
                                };
                                doorData.Trap = trap.ID;
                            }

                            mapData.Doors.Add(doorData);
                        }

                        dungeonData.Floors.Add(mapData);
                    }

                    gameData.Dungeons.Add(dungeonData);
                }

                gameData.DungeonIDs[dungeonId] = WorldController.DungeonIDs[dungeonId];
            }

            return gameData;
        }

        public static GameData? Load(string playerId)
        {
            var metaFile = $"DataFiles/Save/{playerId}.json";
            if (File.Exists(metaFile))
            {
                using (StreamReader r = new StreamReader(metaFile))
                {
                    string json = r.ReadToEnd();
                    if (json != null)
                    {
                        var gameData = JsonConvert.DeserializeObject<GameData>(json);
                        if (gameData != null)
                        {
                            gameData.Checksum = GetChecksum(json);
                        }
                        return gameData;
                    }
                }
            }
            return null;
        }

        public static DungeonData? LoadDungeon(string dungeonId)
        {
            var dungeonFile = $"DataFiles/Save/dungeons/{dungeonId}.json";
            if (File.Exists(dungeonFile))
            {
                using (StreamReader r = new StreamReader(dungeonFile))
                {
                    string json = r.ReadToEnd();
                    if (json != null)
                    {
                        var dungeonData = JsonConvert.DeserializeObject<DungeonData>(json);
                        return dungeonData;
                    }
                }
            }
            return null;
        }

        public void Save()
        {
            foreach (var dungeon in Dungeons)
            {
                var dungeonFile = $"DataFiles/Save/dungeons/{dungeon.ID}.json";

                using (var sw = new StreamWriter(dungeonFile))
                {
                    var json = JsonConvert.SerializeObject(dungeon, GameSettings.DEBUG_MODE ? Formatting.Indented : Formatting.None);
                    sw.Write(json);
                    sw.Close();
                }
            }

            var filename = $"DataFiles/Save/{Player!.ID}.json";
            using (var sw = new StreamWriter(filename))
            {
                var json = JsonConvert.SerializeObject(this, GameSettings.DEBUG_MODE ? Formatting.Indented : Formatting.None);
                sw.Write(json);
                sw.Close();
                UpdateSaveMeta(json);
            }

        }

        private static string GetChecksum(string json)
        {
            var sha1 = System.Security.Cryptography.SHA1.Create();
            byte[] buf = Encoding.UTF8.GetBytes(json);
            byte[] hash = sha1.ComputeHash(buf, 0, buf.Length);
            var hashstr = BitConverter.ToString(hash).Replace("-", "");

            return hashstr;
        }

        public void UpdateSaveMeta(string savejson)
        {
            var meta = new List<SaveMeta>();
            var metaFile = "DataFiles/Save/save.json";
            if (File.Exists(metaFile))
            {
                using (StreamReader r = new StreamReader(metaFile))
                {
                    string json = r.ReadToEnd();
                    if (json != null)
                    {
                        meta = JsonConvert.DeserializeObject<List<SaveMeta>>(json);
                        if (meta == null)
                        {
                            meta = new List<SaveMeta>();
                        }
                    }
                }
            }

            var level = Player!.Attributes["level"];
            var time = DateTime.Now;
            var summary = $"{Player.Name} (LV{level} {Player.PlayerClass}, last played on {time.ToShortDateString()})";
            var checksum = GetChecksum(savejson);

            var saveMeta = meta.FirstOrDefault(m => m.ID == Player.ID);
            if (saveMeta != null)
            {
                saveMeta.Summary = summary;
                saveMeta.SaveDate = time;
                saveMeta.Checksum = checksum;
            }
            else
            {
                meta.Add(new SaveMeta()
                {
                    ID = Player.ID,
                    SaveDate = time,
                    Checksum = checksum,
                    Summary = summary
                });
            }

            var sw = new StreamWriter(metaFile, false);
            var outjson = JsonConvert.SerializeObject(meta, GameSettings.DEBUG_MODE ? Formatting.Indented : Formatting.None);
            sw.Write(outjson);
            sw.Close();
        }
    }
}
