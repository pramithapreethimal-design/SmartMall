using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;

namespace SmartMall.API.Models
{
    public class ParkingFloor
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public int FloorId { get; set; }
        public Floor? Floor { get; set; }

        public ICollection<ParkingZone> ParkingZones { get; set; }
            = new List<ParkingZone>();

        [NotMapped]
        public int TotalSpots =>
            ParkingZones.Sum(z => z.ParkingSlots.Count);

        [NotMapped]
        public int AvailableSpots =>
            ParkingZones.Sum(z =>
                z.ParkingSlots.Count(s => !s.IsOccupied));
    }
}