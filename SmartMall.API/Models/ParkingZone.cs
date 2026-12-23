using System.Collections.Generic;

namespace SmartMall.API.Models
{
    public class ParkingZone
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public int ParkingFloorId { get; set; }
        public ParkingFloor? ParkingFloor { get; set; }

        public ICollection<ParkingSlot> ParkingSlots { get; set; }
            = new List<ParkingSlot>();

        public ICollection<ParkingCamera> ParkingCameras { get; set; }
            = new List<ParkingCamera>();
    }
}