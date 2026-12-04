using GoRogue.DiceNotation;
using ShaiRandom.Generators;
using static System.Net.Mime.MediaTypeNames;
using static GameSettings;

namespace CrablikeRemix.GameObjects
{
    public class Trap : GameObject
    {
        public TrapType Type { get; set; }
        public int Level { get; set; }
        public bool IsVisible { get; set; }
        public bool HintGiven { get; set; }

        public Trap(Point position, TrapType type, int level)
            : base(position)
        {
            Type = type;
            Level = Math.Max(level, 0);
            IsVisible = false;
            HintGiven = false;

            switch (Type)
            {
                case TrapType.Spike:
                    Appearance = new ColoredGlyph(Color.Gray, Color.Black, '^');
                    Name = "spike trap";
                    break;
                case TrapType.PoisonDart:
                    Appearance = new ColoredGlyph(Color.Green, Color.Black, '^');
                    Name = "poison dart trap";
                    break;
                case TrapType.BrinePit:
                    Appearance = new ColoredGlyph(Color.Blue, Color.Black, '^');
                    Name = "brine pit";
                    break;
                case TrapType.SteamVent:
                    Appearance = new ColoredGlyph(Color.White, Color.Black, '^');
                    Name = "steam trap";
                    break;
                case TrapType.Net:
                    Appearance = new ColoredGlyph(Color.Brown, Color.Black, '^');
                    Name = "net trap";
                    break;
                case TrapType.Ink:
                    Appearance = new ColoredGlyph(Color.Purple, Color.Black, '^');
                    Name = "ink trap";
                    break;
                case TrapType.Slime:
                    Appearance = new ColoredGlyph(Color.LightGreen, Color.Black, '^');
                    Name = "slime trap";
                    break;
                case TrapType.Confusion:
                    Appearance = new ColoredGlyph(Color.Magenta, Color.Black, '^');
                    Name = "confusion trap";
                    break;
                case TrapType.Flash:
                    Appearance = new ColoredGlyph(Color.Yellow, Color.Black, '^');
                    Name = "light trap";
                    break;
                case TrapType.DoorSalt:
                    Name = "salt rune trap";
                    break;
                case TrapType.DoorHeat:
                    Name = "heat rune trap";
                    break;
                case TrapType.DoorCold:
                    Name = "cold rune trap";
                    break;
                case TrapType.DoorShock:
                    Name = "shock rune trap";
                    break;
                default:
                    Appearance = new ColoredGlyph(Color.White, Color.Black, '^');
                    Name = "trap";
                    break;
            }
        }

        public Trap(TrapData trapData)
            : base((trapData.X, trapData.Y))
        {
            Type = Utils.StringToTrapType(trapData.Type);
            Level = trapData.Level;
            IsVisible = trapData.IsVisible;
            HintGiven = trapData.HintGiven;
            Position = (trapData.X, trapData.Y);

            switch (Type)
            {
                case TrapType.Spike:
                    Appearance = new ColoredGlyph(Color.Gray, Color.Black, '^');
                    Name = "spike trap";
                    break;
                case TrapType.PoisonDart:
                    Appearance = new ColoredGlyph(Color.Green, Color.Black, '^');
                    Name = "poison dart trap";
                    break;
                case TrapType.BrinePit:
                    Appearance = new ColoredGlyph(Color.Blue, Color.Black, '^');
                    Name = "brine pit";
                    break;
                case TrapType.SteamVent:
                    Appearance = new ColoredGlyph(Color.White, Color.Black, '^');
                    Name = "steam trap";
                    break;
                case TrapType.Net:
                    Appearance = new ColoredGlyph(Color.Brown, Color.Black, '^');
                    Name = "net trap";
                    break;
                case TrapType.Ink:
                    Appearance = new ColoredGlyph(Color.Purple, Color.Black, '^');
                    Name = "ink trap";
                    break;
                case TrapType.Slime:
                    Appearance = new ColoredGlyph(Color.LightGreen, Color.Black, '^');
                    Name = "slime trap";
                    break;
                case TrapType.Confusion:
                    Appearance = new ColoredGlyph(Color.Magenta, Color.Black, '^');
                    Name = "confusion trap";
                    break;
                case TrapType.Flash:
                    Appearance = new ColoredGlyph(Color.Yellow, Color.Black, '^');
                    Name = "light trap";
                    break;
                case TrapType.DoorSalt:
                    Name = "salt rune trap";
                    break;
                case TrapType.DoorHeat:
                    Name = "heat rune trap";
                    break;
                case TrapType.DoorCold:
                    Name = "cold rune trap";
                    break;
                case TrapType.DoorShock:
                    Name = "shock rune trap";
                    break;
                default:
                    Appearance = new ColoredGlyph(Color.White, Color.Black, '^');
                    Name = "trap";
                    break;
            }
        }

        /// <summary>
        /// Set off the trap.
        /// </summary>
        /// <param name="victim">The entity that triggered the trap</param>
        /// <returns>True if the trap activated</returns>
        public bool Activate(Entity victim)
        {
            if (victim == null) return false;
            if (!victim.IsPlayer()) return false;

            var player = (Player)victim;

            // Try to dodge the trap
            int dodgeChance = IsVisible ? 80 : 0;
            dodgeChance += player.Adjust("perception");
            if (player.PerkLevel("trapSense") > 0) dodgeChance += (player.PerkLevel("trapSense") + 1) * 5;

            if (victim.AffixRank("vigil") > 0)
            {
                dodgeChance += 10 + victim.AffixRank("vigil") * 10;
            }
            if (player.Rune != null && player.Rune.Name == "Vigil")
            {
                dodgeChance += 50;
            }

            if (player.HasCondition("Float"))
            {
                dodgeChance += 100;
            }

            if (Type == TrapType.DoorSalt || Type == TrapType.DoorShock || Type == TrapType.DoorCold || Type == TrapType.DoorHeat)
                dodgeChance = 0;

            if (Dice.Roll("1d100") < dodgeChance)
            {
                if (IsVisible)
                {
                    WorldController.Queue.SendMessage("You sidestep the trap.");
                    return false;
                }
                else
                {
                    WorldController.Queue.SendMessage("You discover a hidden trap!");
                    IsVisible = true;
                    return false;
                }
            }
            else
            {
                int lightDamage = Dice.Roll($"{2 + Math.Floor(Level / 4f)}d4+{Level / 2}");
                int heavyDamage = Dice.Roll($"{2 + Math.Floor(Level / 4f)}d6+{Level}");
                if(WorldController.Depth >= 4)
                {
                    lightDamage += Level / 4;
                    heavyDamage += Level / 2;
                }
                int damage;
                switch (Type)
                {
                    case TrapType.Spike:
                        damage = Entity.GetEffectiveDamage(heavyDamage, DamageType.Physical, victim);
                        if (damage == 0)
                        {
                            WorldController.Queue.SendMessage($"Suddenly, spikes shoot out of the ground, bouncing off your armor!");
                        }
                        else
                        {
                            WorldController.Queue.SendMessage($"Suddenly, spikes shoot out of the ground, hitting you for {damage} damage!");
                        }
                        victim.TakeDamage(damage, DamageType.Physical, null, "was killed by a spike trap");
                        if (Dice.Roll("1d20") + victim.PhysicalSave() <= 8)
                        {
                            WorldController.Queue.SendMessage("You are bleeding!");
                            victim.AddCondition("Bleeding", Color.White, Dice.Roll("3+1d3"));
                        }
                        break;
                    case TrapType.PoisonDart:
                        damage = Entity.GetEffectiveDamage(lightDamage, DamageType.Physical, victim);
                        if (damage == 0)
                        {
                            WorldController.Queue.SendMessage($"A hidden dart gun shoots you, pricking you slightly!");
                        }
                        else
                        {
                            WorldController.Queue.SendMessage($"A hidden dart gun shoots you for {damage} damage!");
                        }
                        victim.TakeDamage(damage, DamageType.Physical, null, "was killed by a poison dart");

                        if (victim.StatusCheck("Poisoned", "physical", 15 + Level / 5))
                        {
                            WorldController.Queue.SendMessage("You are poisoned!");
                            int duration = Dice.Roll("20+1d20");    
                            victim.AddCondition("Poisoned", Color.White, duration);
                        }
                        break;
                    case TrapType.BrinePit:
                        WorldController.Queue.SendMessage("You fall into a briny pit!");
                        victim.AddCondition("Brine Pit", Color.White, 6);
                        break;
                    case TrapType.Confusion:
                        WorldController.Queue.SendMessage("You trigger a strange psychic pulse!");
                        WorldController.CurrentMap!.QueuePulseEffect(Position, 4, Color.Magenta);

                        if (victim.StatusCheck("Confused", "mental", 15 + Level / 5))
                        {
                            WorldController.Queue.SendMessage("You are confused!");
                            int duration = Dice.Roll("8+1d8");
                            if (WorldController.Depth >= 4)
                            {
                                duration += 4;
                            }
                            victim.AddCondition("Confused", Color.White, duration);
                        }
                        else
                        {
                            WorldController.Queue.SendMessage($"You calm your mind.");
                        }
                        break;
                    case TrapType.SteamVent:
                        WorldController.Queue.SendMessage($"A burst of scalding steam shoots from the ground!");
                        EmitSubstance(Substance.Steam, WorldController.Depth <= 4 ? 3 : 4);
                        break;
                    case TrapType.Ink:
                        WorldController.Queue.SendMessage($"Suddenly the water fills with ink!");
                        EmitSubstance(Substance.Ink, WorldController.Depth <= 4 ? 3 : 4);
                        break;
                    case TrapType.Flash:
                        WorldController.Queue.SendMessage($"You set off a bright flash of light!");
                        WorldController.CurrentMap!.QueuePulseEffect(Position, 4, Color.White);
                        if (victim.StatusCheck("Blind", "reaction", 18))
                        {
                            WorldController.Queue.SendMessage("You are blinded!");
                            victim.AddCondition("Blind", Color.White, Dice.Roll("15+1d15"));
                        }
                        else
                        {
                            WorldController.Queue.SendMessage($"You protect your eyes!");
                        }

                        if (victim.StatusCheck("Stunned", "physical", 10))
                        {
                            WorldController.Queue.SendMessage("You are stunned!");
                            victim.AddCondition("Stunned", Color.White, Dice.Roll("3+1d3"));
                        }
                        break;
                    case TrapType.Slime:
                        WorldController.Queue.SendMessage($"A blob of slime emerges from a hidden vent!");
                        EmitSubstance(Substance.Slime, WorldController.Depth <= 4 ? 3 : 4);
                        break;
                    case TrapType.Net:
                        WorldController.Queue.SendMessage($"You are caught in a net!");
                        victim.AddCondition("Ensnared", Color.White, 10);
                        if (!IsVisible)
                        {
                            WorldController.Queue.SendMessage("Shrimplings emerge to capture you!");
                            int shrimpCount = WorldController.Depth <= 4 ? 2 : 3;
                            var shrimpType = Level > 6 ? "shrimpling raider" : "shrimpling";
                            for (int i = 0; i < shrimpCount; i++)
                            {
                                var availableTiles = WorldController.CurrentMap!.GetAdjacentTiles(Position).Values.Where(t => t.IsEmpty()).ToList();
                                if (availableTiles.Any())
                                {
                                    var spawnTile = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(availableTiles);
                                    var shrimp = WorldController.CurrentMap!.SummonMonster(spawnTile.Position, shrimpType);
                                    if (shrimp != null)
                                    {
                                        // Give the player a chance to react
                                        shrimp.Work += 1000;
                                    }
                                }
                            }
                        }
                        break;
                    case TrapType.DoorShock:
                        damage = Entity.GetEffectiveDamage(lightDamage, DamageType.Shock, victim);
                        if (damage == 0)
                        {
                            WorldController.Queue.SendMessage($"You resist an electrical shock.");
                        }
                        else
                        {
                            WorldController.Queue.SendMessage($"An electric rune trap shocks you for {damage} damage!");
                        }
                        victim.TakeDamage(damage, DamageType.Shock, null, "was killed by a shock rune trap");
                        break;
                    case TrapType.DoorSalt:
                        WorldController.Queue.SendMessage($"A hidden rune fires a blast of salt from the door!");
                        LaunchBolt(victim, DamageType.Salt, 8);
                        break;
                    case TrapType.DoorHeat:
                        WorldController.Queue.SendMessage($"A hidden rune fires a blast of heat from the door!");
                        LaunchBolt(victim, DamageType.Heat, 8);
                        break;
                    case TrapType.DoorCold:
                        WorldController.Queue.SendMessage($"A hidden rune fires a blast of cold from the door!");
                        LaunchBolt(victim, DamageType.Cold, 8);
                        break;
                }

                var hidden = victim.Conditions.FirstOrDefault(c => c.Name == "Hidden");
                if (hidden != null)
                {
                    victim.Conditions.Remove(hidden);
                    WorldController.Queue.SendMessage($"You are no longer hidden.");
                }
            }

            IsVisible = true;
            return true;
        }

        private void LaunchBolt(Entity target, DamageType damageType, int length)
        {

            // Find cardinal direction closest to player
            Direction dirX, dirY;
            Direction targetDirection = Direction.None;
            if (target.Position.X == Position.X)
            {
                dirX = Direction.None;
            }
            else
            {
                dirX = (target.Position.X < Position.X) ? Direction.Left : Direction.Right;
            }
            if (target.Position.Y == Position.Y)
            {
                dirY = Direction.None;
            }
            else
            {
                dirY = (target.Position.Y < Position.Y) ? Direction.Up : Direction.Down;
            }
            if (dirX == Direction.None)
            {
                targetDirection = dirY;
            }
            else if (dirY == Direction.None)
            {
                targetDirection = dirX;
            }
            else
            {
                var tileX = Map!.GetTile(Position + dirX, true);
                targetDirection = tileX!.Walkable ? dirX : dirY;
            }

            var nextPoint = Position;
            if (targetDirection != Direction.None)
            {
                for (int i = 0; i < length; i++)
                {
                    nextPoint += targetDirection;
                    var targetTile = Map!.GetTile(nextPoint);
                    if (targetTile == null || !targetTile.Walkable)
                    {
                        break;
                    }

                    var occupant = targetTile.Occupant();

                    if (occupant != null)
                    {
                        int baseDamage = Dice.Roll($"{2 + Math.Floor(Level / 4f)}d6+{Level}");
                        if(WorldController.Depth >= 4)
                        {
                            baseDamage += Level / 2;
                        }

                        var damage = Entity.GetEffectiveDamage(baseDamage, damageType, occupant);
                        if (occupant.IsPlayer())
                        {
                            if (damage == 0)
                            {
                                WorldController.Queue.SendMessage($"You resist the bolt.");
                            }
                            else
                            {
                                WorldController.Queue.SendMessage($"The bolt hits you for {damage} damage!");
                            }
                        }
                        else
                        {
                            if (damage == 0)
                            {
                                WorldController.Player.ReceiveMessage(nextPoint, BroadcastType.Dim, $"{occupant!.GetName(NameStyle.The)} resists the bolt.");
                            }
                            else
                            {
                                WorldController.Player.ReceiveMessage(nextPoint, BroadcastType.Dim, $"{occupant!.GetName(NameStyle.The)} is hit by the bolt for {damage} damage.");
                            }
                        }
                        occupant!.TakeDamage(damage, DamageType.Salt, null, "was killed by a bolt rune trap");
                    }
                }
                var color = Color.White;
                if (damageType == DamageType.Heat)
                {
                    color = Color.Orange;
                }
                else if (damageType == DamageType.Cold)
                {
                    color = Color.Blue;
                }
                Map!.QueueLineEffect(Position, nextPoint, color);
            }
        }
    }
}
