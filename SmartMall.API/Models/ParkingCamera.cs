
namespace SmartMall.API.Models
{
    public class ParkingCamera
    {
        public int Id { get; set; }

        public string CameraId { get; set; } = string.Empty;

        public string CameraName { get; set; } = string.Empty;

        public int ParkingZoneId { get; set; }

        public ParkingZone? ParkingZone { get; set; }

        public string CameraType { get; set; } = "USB";

        public int? DeviceIndex { get; set; }

        public string? StreamUrl { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
