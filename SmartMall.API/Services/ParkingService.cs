
using Microsoft.EntityFrameworkCore;
using SmartMall.API.Data;
using SmartMall.API.Models;

namespace SmartMall.API.Services
{
    public class ParkingService
    {
        private readonly AppDbContext _db;

        public ParkingService(AppDbContext db)
        {
            _db = db;
        }

        // Normalize number plates before matching.
        public static string NormalizePlate(string plate)
        {
            return new string(
                plate
                    .Where(char.IsLetterOrDigit)
                    .Select(char.ToUpperInvariant)
                    .ToArray()
            );
        }

        // MANUAL CHECK-IN
        public async Task<ParkingSession> CheckInAsync(
            int vehicleId,
            int parkingSlotId)
        {
            var vehicle = await _db.Vehicles
                .FirstOrDefaultAsync(v => v.Id == vehicleId)
                ?? throw new InvalidOperationException(
                    "Vehicle not found.");

            var slot = await _db.ParkingSlots
                .Include(s => s.ParkingZone)
                .FirstOrDefaultAsync(s => s.Id == parkingSlotId)
                ?? throw new InvalidOperationException(
                    "Parking slot not found.");

            var vehicleAlreadyParked = await _db.ParkingSessions
                .AnyAsync(s =>
                    s.VehicleId == vehicleId &&
                    s.ExitTime == null);

            if (vehicleAlreadyParked)
                throw new InvalidOperationException(
                    "This vehicle already has an active parking session.");

            var slotOccupied = await _db.ParkingSessions
                .AnyAsync(s =>
                    s.ParkingSlotId == parkingSlotId &&
                    s.ExitTime == null);

            if (slotOccupied)
                throw new InvalidOperationException(
                    "This parking slot is already occupied.");

            var session = new ParkingSession
            {
                VehicleId = vehicleId,
                ParkingSlotId = parkingSlotId,
                ParkingZoneId = slot.ParkingZoneId,
                EntryTime = DateTime.UtcNow
            };

            _db.ParkingSessions.Add(session);

            await _db.SaveChangesAsync();

            return session;
        }

        // MANUAL CHECK-OUT
        public async Task<ParkingSession> CheckOutAsync(
            int sessionId)
        {
            var session = await _db.ParkingSessions
                .FirstOrDefaultAsync(s => s.Id == sessionId)
                ?? throw new InvalidOperationException(
                    "Parking session not found.");

            if (session.ExitTime != null)
                throw new InvalidOperationException(
                    "This session is already closed.");

            session.ExitTime = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            return session;
        }

        // PROCESS ANPR DETECTION
        public async Task<ParkingDetectionEvent> RecordDetectionAsync(
            ParkingDetectionRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.LicensePlate))
                throw new InvalidOperationException(
                    "Invalid vehicle number plate.");

            if (request.Confidence.HasValue &&
                (request.Confidence.Value < 0 ||
                 request.Confidence.Value > 1))
            {
                throw new InvalidOperationException(
                    "Confidence must be between 0 and 1.");
            }

            var camera = await _db.ParkingCameras
                .Include(c => c.ParkingZone)
                               .ThenInclude(z => z!.ParkingFloor)
                .FirstOrDefaultAsync(c =>
                    c.Id == request.ParkingCameraId)
                ?? throw new InvalidOperationException(
                    "Parking camera not found.");

            if (!camera.IsActive)
                throw new InvalidOperationException(
                    "This parking camera is inactive.");

            var normalizedPlate = NormalizePlate(
                request.LicensePlate);

            if (string.IsNullOrWhiteSpace(normalizedPlate))
                throw new InvalidOperationException(
                    "Invalid normalized vehicle number plate.");

            var vehicle = await _db.Vehicles
                .FirstOrDefaultAsync(v =>
                    v.NormalizedLicensePlate == normalizedPlate);

            var detectedAt = request.DetectedAt?.ToUniversalTime()
                ?? DateTime.UtcNow;

            // Always record the detection, even if the plate
            // does not match a registered vehicle.
            var detection = new ParkingDetectionEvent
            {
                ParkingCameraId = camera.Id,
                RawLicensePlate = request.LicensePlate.Trim(),
                NormalizedLicensePlate = normalizedPlate,
                Confidence = request.Confidence,
                DetectedAt = detectedAt,
                ImageReference = request.ImageReference,
                IsMatched = vehicle != null,
                VehicleId = vehicle?.Id
            };

            if (vehicle == null)
            {
                detection.ProcessingMessage =
                    "No registered vehicle matches this plate.";

                camera.LastSeenAt = detectedAt;

                _db.ParkingDetectionEvents.Add(detection);

                await _db.SaveChangesAsync();

                return detection;
            }

            // Find current active session.
            var session = await _db.ParkingSessions
                .FirstOrDefaultAsync(s =>
                    s.VehicleId == vehicle.Id &&
                    s.ExitTime == null);

            if (camera.CameraRole == ParkingCameraRole.Exit)
            {
                if (session != null)
                {
                    session.ExitTime = detectedAt;
                    session.ExitCameraId = camera.Id;
                    session.LastDetectedCameraId = camera.Id;
                    session.LastDetectedAt = detectedAt;
                    session.ParkingZoneId = camera.ParkingZoneId;

                    detection.ParkingSessionId = session.Id;

                    detection.ProcessingMessage =
                        "Vehicle exit recorded successfully.";
                }
                else
                {
                    detection.ProcessingMessage =
                        "Vehicle detected at exit, but no active session exists.";
                }
            }
            else if (camera.CameraRole == ParkingCameraRole.Entry)
            {
                if (session == null)
                {
                    session = new ParkingSession
                    {
                        VehicleId = vehicle.Id,
                        EntryTime = detectedAt,
                        EntryCameraId = camera.Id,
                        ParkingZoneId = camera.ParkingZoneId,
                        LastDetectedCameraId = camera.Id,
                        LastDetectedAt = detectedAt
                    };

                    _db.ParkingSessions.Add(session);
                }
                else
                {
                    // Already active: update location instead
                    // of creating a duplicate session.
                    session.ParkingZoneId = camera.ParkingZoneId;
                    session.LastDetectedCameraId = camera.Id;
                    session.LastDetectedAt = detectedAt;
                }

                detection.ProcessingMessage =
                    "Vehicle entry/location recorded successfully.";
            }
            else if (camera.CameraRole == ParkingCameraRole.Tracking)
            {
                if (session != null)
                {
                    session.ParkingZoneId = camera.ParkingZoneId;
                    session.LastDetectedCameraId = camera.Id;
                    session.LastDetectedAt = detectedAt;

                    detection.ParkingSessionId = session.Id;

                    detection.ProcessingMessage =
                        "Vehicle's last known location updated.";
                }
                else
                {
                    detection.ProcessingMessage =
                        "Vehicle recognized, but it has no active parking session.";
                }
            }

            if (session != null)
                detection.ParkingSessionId = session.Id;

            camera.LastSeenAt = detectedAt;

            _db.ParkingDetectionEvents.Add(detection);

            await _db.SaveChangesAsync();

            return detection;
        }

        // GET TOTAL AND AVAILABLE PARKING SLOTS
        public async Task<(int total, int available)>
            GetFloorSpotCountsAsync(int parkingFloorId)
        {
            var total = await _db.ParkingSlots
                .CountAsync(s =>
                    s.ParkingZone!.ParkingFloorId ==
                    parkingFloorId);

            var occupied = await _db.ParkingSessions
                .CountAsync(s =>
                    s.ExitTime == null &&
                    s.ParkingSlotId != null &&
                    s.ParkingSlot!.ParkingZone!.ParkingFloorId ==
                    parkingFloorId);

            return (total, total - occupied);
        }
    }
}
