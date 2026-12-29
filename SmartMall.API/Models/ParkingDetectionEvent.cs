using System;

namespace SmartMall.API.Models
{
    public class ParkingDetectionEvent
    {
        public long Id { get; set; }

        public int ParkingCameraId { get; set; }
        public ParkingCamera? ParkingCamera { get; set; }

        public int? VehicleId { get; set; }
        public Vehicle? Vehicle { get; set; }

        public int? ParkingSessionId { get; set; }
        public ParkingSession? ParkingSession { get; set; }

        // Plate exactly as recognized by the ANPR model.
        public string RawLicensePlate { get; set; } = string.Empty;

        // Normalized plate used for matching.
        public string NormalizedLicensePlate { get; set; }
            = string.Empty;

        // Recognition confidence: 0.0 to 1.0.
        public decimal? Confidence { get; set; }

        public DateTime DetectedAt { get; set; }

        // Optional image storage reference, not the image binary.
        public string? ImageReference { get; set; }

        public bool IsMatched { get; set; }

        public string? ProcessingMessage { get; set; }
    }
}