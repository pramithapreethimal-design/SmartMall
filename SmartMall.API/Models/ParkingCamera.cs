using System;

namespace SmartMall.API.Models
{
    public enum ParkingCameraRole
    {
        Entry = 1,
        Exit = 2,
        Tracking = 3
    }

    public class ParkingCamera
    {
        public int Id { get; set; }

        public string CameraCode { get; set; } = string.Empty;

        public string CameraName { get; set; } = string.Empty;

        public int ParkingZoneId { get; set; }
        public ParkingZone? ParkingZone { get; set; }

        // Entry, Exit or Tracking.
        public ParkingCameraRole CameraRole { get; set; }

        // USB, IP or RTSP.
        public string SourceType { get; set; } = "IP";

        // Device index or a non-secret camera source reference.
        // Keep credentials and passwords outside the database.
        public string? SourceReference { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime? LastSeenAt { get; set; }
    }
}