using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using GoRogue.DiceNotation;
using ShaiRandom.Generators;
using static GameSettings;

namespace CrablikeRemix.GameObjects
{
    public class Door : GameObject
    {
        private readonly TrapType[] _doorTrapTypes = new TrapType[] { TrapType.DoorSalt, TrapType.DoorHeat, TrapType.DoorCold, TrapType.DoorHeat, TrapType.DoorShock };

        public KeyType LockType { get; set; }
        public Trap? Trap { get; set; }
        public bool IsLocked { get; set; }
        public bool IsClosed { get; set; }
        public bool IsHidden { get; set; }

        public Door(Point position, Map map, bool isClosed, bool isLocked, bool isHidden, KeyType type, int trapLevel = 0)
            : base(position)
        {
            Map = map;
            LockType = type;
            IsClosed = isClosed;
            IsLocked = isLocked;
            IsHidden = isHidden;

            if (IsHidden)
            {
                IsClosed = true;
            }
            if (IsClosed)
            {
                Appearance = new ColoredGlyph(Color.Brown, Color.Black, '+');
            }
            else
            {
                Appearance = new ColoredGlyph(Color.Brown, Color.Black, '-');
            }

            if (trapLevel > 0)
            {
                var trapType = GoRogue.Random.GlobalRandom.DefaultRNG.RandomElement(_doorTrapTypes);
                Trap = new Trap(position, trapType, trapLevel)
                {
                    Map = Map
                };
            }
        }

        public Door(DoorData doorData)
        {
            Position = (doorData.X, doorData.Y);
            IsClosed = doorData.IsClosed;
            IsLocked = doorData.IsLocked;
            IsHidden = doorData.IsHidden;
            LockType = Utils.StringToKeyType(doorData.LockType);

            if (IsClosed)
            {
                Appearance = new ColoredGlyph(Color.Brown, Color.Black, '+');
            }
            else
            {
                Appearance = new ColoredGlyph(Color.Brown, Color.Black, '-');
            }
        }

        public void Open(Entity? opener)
        {
            if (opener != null)
            {
                if (IsLocked)
                {
                    if (opener.HasTrait("bashDoors"))
                    {
                        if (!WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"The door is bashed open!"))
                        {
                            WorldController.Player.ReceiveMessage(Position, BroadcastType.Sound, $"You hear a distant crash.");
                        }
                        Map!.DestroyDoor(Position);
                    }
                    else
                    {
                        // Check inventory for key
                        var keys = WorldController.Player.Inventory.Where(i => i.Type == ItemType.Key).ToList();
                        var matchingKey = keys.FirstOrDefault(k => Utils.StringToKeyType(k.Name) == LockType);
                        if (matchingKey != null)
                        {
                            if (opener.IsPlayer())
                            {
                                WorldController.Queue.SendMessage($"You unlock the door with your {matchingKey.ShortName(NameStyle.Plain, NameDetail.Normal, true)} and open it.");
                                opener.PassTurn(1000);
                            }
                            else
                            {
                                WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"A door opens.");
                            }
                            IsClosed = false;
                            Appearance = new ColoredGlyph(Color.Brown, Color.Black, '-');
                        }
                        else
                        {
                            if (keys.Count > 0)
                            {
                                if (opener.IsPlayer())
                                {
                                    WorldController.Queue.SendMessage("The door is locked. None of your keys fit it.");
                                }
                            }
                            else
                            {
                                if (opener.IsPlayer())
                                {
                                    WorldController.Queue.SendMessage("The door is locked.");
                                }
                            }
                        }
                    }
                }
                else
                {
                    if (opener.IsPlayer())
                    {
                        WorldController.Queue.SendMessage("You open the door.");
                        opener.PassTurn(1000);
                        IsClosed = false;
                        Appearance = new ColoredGlyph(Color.Brown, Color.Black, '-');
                    }
                    else
                    {
                        if (opener!.HasTrait("openDoors"))
                        {
                            WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"A door opens.");
                            IsClosed = false;
                            Appearance = new ColoredGlyph(Color.Brown, Color.Black, '-');
                        }
                        else if (opener.HasTrait("bashDoors"))
                        {
                            if (!WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"The door is bashed open!"))
                            {
                                WorldController.Player.ReceiveMessage(Position, BroadcastType.Sound, $"You hear a distant crash.");
                            }
                            Map!.DestroyDoor(Position);
                        }
                    }
                }
            }
            else
            {
                WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"A door opens.");
                IsClosed = false;
                Appearance = new ColoredGlyph(Color.Brown, Color.Black, '-');
            }
        }

        public void Close(Entity? opener)
        {
            if (opener != null)
            {
                IsClosed = true;
                Appearance = new ColoredGlyph(Color.Brown, Color.Black, '+');
                if (opener.IsPlayer())
                {
                    WorldController.Queue.SendMessage("You close the door.");
                    opener.PassTurn(1000);
                }
                else
                {
                    WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"A door closes.");
                }
            }
            else
            {
                IsClosed = true;
                Appearance = new ColoredGlyph(Color.Brown, Color.Black, '+');
                WorldController.Player.ReceiveMessage(Position, BroadcastType.Bright, $"A door closes.");
            }
        }

        public void SpringTrap(Entity? opener)
        {
            if (Trap == null || opener == null) return;

            Trap.Activate(opener);
            Trap = null;
        }
    }
}
