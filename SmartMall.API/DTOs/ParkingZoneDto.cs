
namespace SmartMall.Kiosk.DTOs
{
    public class ParkingZoneDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public int ParkingFloorId { get; set; }
    }

    public class ParkingSlotDto
    {
        public int Id { get; set; }

        public string SlotNumber { get; set; } = string.Empty;

        public bool IsOccupied { get; set; }

        public int ParkingZoneId { get; set; }
    }
}
