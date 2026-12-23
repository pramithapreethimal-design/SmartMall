using System.Collections.Generic;

namespace SmartMall.API.Models
{
    public class Vehicle
    {
        public int Id { get; set; }

        // Original display format.
        public string LicensePlate { get; set; } = string.Empty;

        // Example: WP ABC-1234 becomes WPABC1234.
        // Used for reliable ANPR matching.
        public string NormalizedLicensePlate { get; set; }
            = string.Empty;

        public ICollection<ParkingSession> ParkingSessions { get; set; }
            = new List<ParkingSession>();

        public ICollection<ParkingDetectionEvent> DetectionEvents { get; set; }
            = new List<ParkingDetectionEvent>();
    }
}