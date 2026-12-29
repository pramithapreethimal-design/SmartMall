using System;

namespace SmartMall.API.Models
{
    public class ParkingSession
    {
        public int Id { get; set; }

        public int VehicleId { get; set; }
        public Vehicle? Vehicle { get; set; }

        // Nullable because ANPR can identify a zone
        // without identifying an individual parking bay.
        public int? ParkingSlotId { get; set; }
        public ParkingSlot? ParkingSlot { get; set; }
        public DateTime EntryTime { get; set; }
        public DateTime? ExitTime { get; set; }

    }
        
        

        // Last known location.
        public int? ParkingZoneId { get; set; }
        public ParkingZone? ParkingZone { get; set; }

        public int? EntryCameraId { get; set; }
        public ParkingCamera? EntryCamera { get; set; }

        public int? ExitCameraId { get; set; }
        public ParkingCamera? ExitCamera { get; set; }

        public int? LastDetectedCameraId { get; set; }
        public ParkingCamera? LastDetectedCamera { get; set; }

        public DateTime EntryTime { get; set; }

        public DateTime? ExitTime { get; set; }

        public DateTime? LastDetectedAt { get; set; }

        [System.ComponentModel.DataAnnotations.Schema.NotMapped]
        public bool IsActive => ExitTime == null;

        [System.ComponentModel.DataAnnotations.Schema.NotMapped]
        public TimeSpan? Duration =>
            ExitTime.HasValue
                ? ExitTime.Value - EntryTime
                : null;
    }
}