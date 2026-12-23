namespace SmartMall.API.Models
{
    public class CheckInRequest
    {
        public int VehicleId { get; set; }
        public int ParkingSlotId { get; set; }
    }

    public class ParkingDetectionRequest
    {
        public int ParkingCameraId { get; set; }
        public string LicensePlate { get; set; } = string.Empty;
        public decimal? Confidence { get; set; }
        public DateTime? DetectedAt { get; set; }
        public string? ImageReference { get; set; }
    }

    public class FindCarLiveRequest
    {
        public string LicensePlate { get; set; } = string.Empty;
    }
}