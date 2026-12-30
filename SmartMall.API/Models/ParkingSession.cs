
using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartMall.API.Models
{
    public class ParkingSession
    {
        public int Id { get; set; }

        public int VehicleId { get; set; }
        public Vehicle? Vehicle { get; set; }

        // Parking slot information
        public int? ParkingSlotId { get; set; }
        public ParkingSlot? ParkingSlot { get; set; }

        // Last known parking location
        public int? ParkingZoneId { get; set; }
        public ParkingZone? ParkingZone { get; set; }

        // Entry camera
        public int? EntryCameraId { get; set; }
        public ParkingCamera? EntryCamera { get; set; }

        // Exit camera
        public int? ExitCameraId { get; set; }
        public ParkingCamera? ExitCamera { get; set; }

        // Last detected camera
        public int? LastDetectedCameraId { get; set; }
        public ParkingCamera? LastDetectedCamera { get; set; }

        // Session timestamps
        public DateTime EntryTime { get; set; }
        public DateTime? ExitTime { get; set; }
        public DateTime? LastDetectedAt { get; set; }

        [NotMapped]
        public bool IsActive => ExitTime == null;

        [NotMapped]
        public TimeSpan? Duration =>
            ExitTime.HasValue
                ? ExitTime.Value - EntryTime
                : null;
    }
}
