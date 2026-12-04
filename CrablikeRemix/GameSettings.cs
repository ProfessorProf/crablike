using SadConsole.Input;

public static class GameSettings
{
    public const int GAME_WIDTH = 90;
    public const int GAME_HEIGHT = 25;
    public const int INVENTORY_SCREEN = 16;
    public const int CONSOLE_HEIGHT = 3;
    public const int MESSAGEQUEUE_HEIGHT = 2;
    public const float HUNGER_RATE = 1.1f;
    public const float PRICE_RATE = 1.1f;
    public const float HP_REGEN_RATE = 1.0f;
    public const float EN_REGEN_RATE = 1.0f;
    public const int ARTIFACT_RATE = 12;
    public const int UNIQUE_RATE = 60;
    public const int ELITE_RATE = 8;
    public const int CORPSE_RATE = 110;
    public const int EXTRA_ITEM_RATE = 100;
    public const int MAPTRAIT_RATE = 125;
    public const float LIGHT_RATE = 0.8f;
    public const float EXPERIENCE_RATE = 1.1f;
    public const float EXPERIENCE_POWER = 1.38f;

    public static bool DEBUG_MODE = false;

    public static readonly List<Keys> IgnoreKeys = new List<Keys> {
        Keys.LeftShift, Keys.RightShift, Keys.LeftAlt, Keys.RightAlt, Keys.LeftControl, Keys.RightControl
    };

    public static readonly List<Direction> Directions = new List<Direction>
    {
        Direction.Up, Direction.UpRight, Direction.Right, Direction.DownRight, Direction.Down, Direction.DownLeft, Direction.Left, Direction.UpLeft
    };

    public static readonly List<string> AttributeNames = new List<string>
    {
        "strength", "toughness", "dexterity", "willpower", "vitality", "intelligence", "perception"
    };

    public static readonly List<string> SavedAttributes = new List<string>
    {
        "level", "baseSpeed", "health", "experience"
    };

    public static readonly List<string> IgnoredTraits = new List<string>
    {
        "boss", "inedible", "mindless", "openDoors", "bashDoors", "rainbow", "school", "sin", "slimewalk", "superCoward", "undead", "wander", "vigil", "elite", "elitePotential"
    };

    public static readonly List<string> StackableConditions = new List<string>
    {
        "Might", "Focus", "Blur", "Metal", "Knit", "Surge", "fortress", "Chaos", "hate"
    };

    public static readonly List<string> BadConditions = new List<string>
    {
        "Poisoned", "Bleeding", "Stunned", "Slowed", "Paralyzed", "Strength Drain", "Toughness Drain", "Dexterity Drain", "Wisdom Drain", "Intelligence Drain", "Perception Drain", "Chaos"
    };

    public static readonly List<string> RandomMapTraits = new List<string>
    {
        "coral", "seaweed", "vents", "salty", "runic", "dark", "hot", "cold", "currents", "treasure", "traps", "salmon", "guardian"
    };

    public static readonly List<string> DescensionEffects = new List<string>
    {
        "Hunger rate increased.",
        "Dungeon effects are deadlier.",
        "Elite enemies may appear in the ocean.",
        "Unique enemies may appear in the ocean.",
        "Death Incarnate may appear in the ocean.",
        "The Abyss is waiting.",
        "Cursed equipment is more common.",
        "Traps are more common and more dangerous.",
        "Moving between floors is harder.",
        "Your health is reduced.",
        "Shops are more expensive.",
        "Monster health is increased.",
        "Out-of-depth monsters are more common.",
        "Healing effectiveness is reduced.",
    };

    public enum EntityState
    {
        Idle, Explore, Hunt, Flee, Vigil
    };
    public enum LightLevel
    {
        None, Dim, Bright
    };
    public enum ItemType
    {
        Weapon, Offhand, Armor, Mask, Jewelry, Runeshell, Potion, Charm, Lightpearl, Food, Key, Gold, Runepearl, Other
    };
    public enum SubType
    {
        None, Dagger, Sword, Spear, Axe, Staff, Rod, Shield, Ward, Focus
    };
    public enum WeightClass
    {
        Unencumbered, Burdened, Overburdened, Crushed
    };
    public enum TerrainType
    {
        Floor, Wall, Kelp, Seaweed, StairsUp, StairsDown, Empty, Coral, Runic, Pedestal, Gate, PortalDown, PortalUp
    };
    public enum MessageWindowInputType
    {
        Number, String, Multiple, YesNo, OK
    };
    public enum NameStyle
    {
        Plain, A, The
    };
    public enum NameDetail
    {
        Normal, SuppressWeight, ShopBuy, ShopSell
    };
    public enum MainMenuState
    {
        Top, PickClass, PickDepth, RunSummary, HighScores, LoadGame, AchievementList, NewAchievements
    };
    public enum PlayerClass
    {
        Guardian = 0,
        Berserker = 1,
        Spearfisher = 2,
        Aquamancer = 3,
        Lurker = 4
    };
    public enum BroadcastType
    {
        Dim, Bright, Sound, True
    };
    public enum DamageType
    {
        True, Physical, Heat, Cold, Salt, Shock
    };
    public enum Substance
    {
        Ink, Slime, Steam, Chaos
    };
    public enum TrapType
    {
        Spike, PoisonDart, BrinePit, SteamVent, Net, Ink, Slime, Flash, Confusion, DoorShock, DoorSalt, DoorHeat, DoorCold
    };
    public enum KeyType
    {
        Iron, Calcite, Square, Round, Old, Coralium, Bronze, Silver, Gold, Stone
    };
    public enum RootInputMode
    {
        Default, Target, Direction
    };
    public enum DungeonFeature
    {
        Room, Hall, Vault
    };
    public enum StairDirections
    {
        Up, Down, Outside
    };
    public enum AbilityTarget
    {
        None, Direction, Ranged
    }
    public enum AbilityType
    {
        None, Melee, Ranged, Magic
    }
    public enum ScoreState
    {
        Normal, Reverted, Revived
    }
    public enum EndingState
    {
        None, Normal, True
    }
    public enum MapType
    {
        Normal, Cavern, Maze, Template
    }

    public enum SpawnType
    {
        None, Normal, Great
    }
    public enum QuestEventType
    {
        Talk, Touch, Kill
    }
    public enum MapEffect
    {
        Tile, EntityTile, Line, Pulse, LinePulse, MultiLine, MultiPulse
    }
}
