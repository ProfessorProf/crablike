using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CrablikeRemix.Factories;

namespace CrablikeRemix.GameObjects
{
    public class Dungeon
    {
        public string ID { get; set; }
        public string DungeonID { get; set; }
        public string Name { get; set; }
        public int Pressure { get; set; }
        public string? Intro { get; set; }
        public float Light { get; set; }
        public List<MapTemplate> FloorConfig { get; set; }
        public List<Map> Floors { get; set; }

        public Dungeon(DungeonTemplate template)
        {
            ID = Guid.NewGuid().ToString();
            DungeonID = template.id!;
            Name = template.name!;
            Pressure = template.pressure;
            Light = template.light;
            Intro = template.intro;

            FloorConfig = template.floors!.ToList();
            Floors = new List<Map>();
        }

        public void GenerateFloor(string floorId)
        {
            var config = FloorConfig.FirstOrDefault(f => f.id == floorId);
            if (config == null)
                throw new NullReferenceException($"Couldn't find floor \"{floorId}\".");

            var map = new Map(this, config);
            Floors.Add(map);
        }

        public int GetFloorNumber(string floorId)
        {
            return Floors.FindIndex(f => f.ID == floorId);
        }
    }
}
