using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartMall.API.Data;
using SmartMall.API.Models;
using SmartMall.API.Services;

namespace SmartMall.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ParkingController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly AnprService _anprService;
        private readonly ParkingService _parkingService;

        public ParkingController(
            AppDbContext context,
            AnprService anprService,
            ParkingService parkingService)
        {
            _context = context;
            _anprService = anprService;
            _parkingService = parkingService;
        }

        // GET: api/Parking/zones
        [HttpGet("zones")]
        public async Task<IActionResult> GetZones()
        {
            var zones = await _context.ParkingZones
                .AsNoTracking()
                .Select(z => new
                {
                    z.Id,
                    z.Name,
                    z.ParkingFloorId
                })
                .ToListAsync();

            return Ok(zones);
        }

        // GET: api/Parking/slots
        [HttpGet("slots")]
        public async Task<IActionResult> GetSlots()
        {
            var slots = await _context.ParkingSlots
                .AsNoTracking()
                .Select(s => new
                {
                    s.Id,
                    s.SlotNumber,
                    s.ParkingZoneId,

                    IsOccupied = _context.ParkingSessions.Any(session =>
                        session.ParkingSlotId == s.Id &&
                        session.ExitTime == null)
                })
                .ToListAsync();

            return Ok(slots);
        }

        // GET: api/Parking/floors
        [HttpGet("floors")]
        public async Task<IActionResult> GetFloors()
        {
            var floors = await _context.ParkingFloors
                .AsNoTracking()
                .Select(f => new
                {
                    f.Id,
                    f.Name,
                    f.FloorId,

                    TotalSpots = f.ParkingZones
                        .SelectMany(z => z.ParkingSlots)
                        .Count(),

                    AvailableSpots = f.ParkingZones
                        .SelectMany(z => z.ParkingSlots)
                        .Count(slot => !_context.ParkingSessions.Any(session =>
                            session.ParkingSlotId == slot.Id &&
                            session.ExitTime == null)),

                    OccupiedSpots = f.ParkingZones
                        .SelectMany(z => z.ParkingSlots)
                        .Count(slot => _context.ParkingSessions.Any(session =>
                            session.ParkingSlotId == slot.Id &&
                            session.ExitTime == null)),

                    ParkingZones = f.ParkingZones
                        .Select(z => new
                        {
                            z.Id,
                            z.Name,
                            z.ParkingFloorId
                        })
                        .ToList()
                })
                .ToListAsync();

            return Ok(floors);
        }

        // GET: api/Parking/floors/5/spots
        [HttpGet("floors/{parkingFloorId:int}/spots")]
        public async Task<IActionResult> GetFloorSpots(int parkingFloorId)
        {
            var (total, available) =
                await _parkingService.GetFloorSpotCountsAsync(parkingFloorId);

            return Ok(new
            {
                total,
                available,
                occupied = total - available
            });
        }

        // GET: api/Parking/rates
        [HttpGet("rates")]
        public async Task<IActionResult> GetRates()
        {
            var rates = await _context.ParkingRates
                .AsNoTracking()
                .Select(r => new
                {
                    r.Id,
                    r.RateName,
                    r.HourlyRate,
                    r.EffectiveFrom,
                    r.EffectiveTo,
                    r.IsActive
                })
                .ToListAsync();

            return Ok(rates);
        }

        // POST: api/Parking/check-in
        [HttpPost("check-in")]
        public async Task<IActionResult> CheckIn(
            [FromBody] CheckInRequest request)
        {
            try
            {
                var session = await _parkingService.CheckInAsync(
                    request.VehicleId,
                    request.ParkingSlotId);

                return Ok(session);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // POST: api/Parking/check-out/5
        [HttpPost("check-out/{sessionId:int}")]
        public async Task<IActionResult> CheckOut(int sessionId)
        {
            try
            {
                var session =
                    await _parkingService.CheckOutAsync(sessionId);

                return Ok(session);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // GET: api/Parking/find-car/ABC-1234
        [HttpGet("find-car/{licensePlate}")]
        public async Task<IActionResult> FindCar(string licensePlate)
        {
            if (string.IsNullOrWhiteSpace(licensePlate))
            {
                return BadRequest(new
                {
                    message = "Please provide a vehicle number plate."
                });
            }

            string plate = licensePlate.Trim();

            var vehicle = await _context.Vehicles
                .AsNoTracking()
                .FirstOrDefaultAsync(v =>
                    v.LicensePlate.ToLower() == plate.ToLower());

            if (vehicle == null)
            {
                return NotFound(new
                {
                    message = "Vehicle number plate not found."
                });
            }

            var session = await _context.ParkingSessions
                .AsNoTracking()
                .Where(s =>
                    s.VehicleId == vehicle.Id &&
                    s.ExitTime == null)
                .OrderByDescending(s => s.EntryTime)
                .FirstOrDefaultAsync();

            if (session == null)
            {
                return NotFound(new
                {
                    message = "This vehicle isn't currently parked (no active session)."
                });
            }

            var slot = await _context.ParkingSlots
                .AsNoTracking()
                .FirstOrDefaultAsync(s =>
                    s.Id == session.ParkingSlotId);

            if (slot == null)
            {
                return NotFound(new
                {
                    message = "Parking slot for this session was not found."
                });
            }

            var zone = await _context.ParkingZones
                .AsNoTracking()
                .FirstOrDefaultAsync(z =>
                    z.Id == slot.ParkingZoneId);

            return Ok(new
            {
                vehicleId = vehicle.Id,
                licensePlate = vehicle.LicensePlate,
                parkingSessionId = session.Id,
                zoneName = zone?.Name ?? "Unknown",
                slotNumber = slot.SlotNumber,
                entryTime = session.EntryTime,
                isOccupied = true
            });
        }


        [HttpPost("find-car-live")]
        public async Task<IActionResult> FindCarLive(
            [FromBody] FindCarLiveRequest request,
            CancellationToken cancellationToken)
        {
            if (request == null ||
                string.IsNullOrWhiteSpace(request.LicensePlate))
            {
                return BadRequest(new
                {
                    status = "invalid_plate",
                    message = "Please enter a valid vehicle number plate."
                });
            }

            // Find an active USB tracking camera.
            var camera = await _context.ParkingCameras
                .AsNoTracking()
                .Where(c =>
                    c.IsActive &&
                    c.SourceType == "USB" &&
                    c.CameraRole == ParkingCameraRole.Tracking)
                .OrderBy(c => c.Id)
                .Select(c => new
                {
                    c.CameraCode,
                    c.SourceReference,
                    ZoneName = c.ParkingZone == null
                        ? null
                        : c.ParkingZone.Name
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (camera == null)
            {
                return StatusCode(503, new
                {
                    status = "camera_unavailable",
                    message = "No active USB tracking camera is configured."
                });
            }

            // USB SourceReference must contain a numeric device index.
            if (!int.TryParse(camera.SourceReference, out int deviceIndex))
            {
                return BadRequest(new
                {
                    status = "invalid_camera",
                    message = "The USB camera source reference must contain a valid device index."
                });
            }

            if (string.IsNullOrWhiteSpace(camera.ZoneName))
            {
                return BadRequest(new
                {
                    status = "invalid_camera",
                    message = "The selected camera is not assigned to a parking zone."
                });
            }

            try
            {
                var result = await _anprService.FindCarAsync(
                    request.LicensePlate.Trim(),
                    camera.CameraCode,
                    deviceIndex,
                    camera.ZoneName,
                    cancellationToken
                );

                return new ContentResult
                {
                    StatusCode = (int)result.StatusCode,
                    Content = result.Content,
                    ContentType = "application/json"
                };
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                return StatusCode(499, new
                {
                    status = "cancelled",
                    message = "Vehicle search was cancelled."
                });
            }
            catch (OperationCanceledException)
            {
                return StatusCode(504, new
                {
                    status = "timeout",
                    message = "The vehicle search took too long. Please try again."
                });
            }
            catch (HttpRequestException)
            {
                return StatusCode(503, new
                {
                    status = "service_unavailable",
                    message = "The ANPR camera service is unavailable."
                });
            }
        }




        // GET: api/Parking/live-stream
        [HttpGet("live-stream")]
        public async Task<IActionResult> LiveStream(
            CancellationToken cancellationToken)
        {
            // Find the active USB tracking camera.
            var camera = await _context.ParkingCameras
                .AsNoTracking()
                .Where(c =>
                    c.IsActive &&
                    c.SourceType == "USB" &&
                    c.CameraRole == ParkingCameraRole.Tracking)
                .OrderBy(c => c.Id)
                .Select(c => new
                {
                    c.SourceReference,
                    ZoneName = c.ParkingZone == null
                        ? null
                        : c.ParkingZone.Name
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (camera == null)
            {
                return StatusCode(503, new
                {
                    status = "camera_unavailable",
                    message = "No active USB tracking camera is configured."
                });
            }

            // Validate USB camera device index.
            if (!int.TryParse(
                camera.SourceReference,
                out int deviceIndex))
            {
                return BadRequest(new
                {
                    status = "invalid_camera",
                    message = "Invalid USB camera device index."
                });
            }

            if (string.IsNullOrWhiteSpace(camera.ZoneName))
            {
                return BadRequest(new
                {
                    status = "invalid_camera",
                    message = "The camera is not assigned to a parking zone."
                });
            }

            try
            {
                using var upstream =
                    await _anprService.GetLiveStreamAsync(
                        deviceIndex,
                        cancellationToken
                    );

                if (!upstream.IsSuccessStatusCode)
                {
                    var errorContent =
                        await upstream.Content.ReadAsStringAsync(
                            cancellationToken
                        );

                    return new ContentResult
                    {
                        StatusCode = (int)upstream.StatusCode,
                        Content = errorContent,
                        ContentType = "application/json"
                    };
                }

                Response.StatusCode = 200;

                Response.ContentType =
                    upstream.Content.Headers.ContentType?.ToString()
                    ?? "multipart/x-mixed-replace; boundary=frame";

                Response.Headers.CacheControl = "no-cache";
                Response.Headers.Append(
                    "X-Accel-Buffering",
                    "no"
                );

                await using var stream =
                    await upstream.Content.ReadAsStreamAsync(
                        cancellationToken
                    );

                await stream.CopyToAsync(
                    Response.Body,
                    cancellationToken
                );

                return new EmptyResult();
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                // The mobile client disconnected or cancelled the stream.
                return new EmptyResult();
            }
            catch (HttpRequestException)
            {
                return StatusCode(503, new
                {
                    status = "service_unavailable",
                    message = "The ANPR camera streaming service is unavailable."
                });
            }
        }




        // GET: api/Parking/dashboard-summary  <-- MOVED HERE from Admin DashboardController
        [HttpGet("dashboard-summary")]
        public async Task<IActionResult> GetDashboardSummary()
        {
            var totalSpaces = await _context.ParkingSlots
                .AsNoTracking()
                .CountAsync();

            var occupiedSpaces = await _context.ParkingSessions
                .AsNoTracking()
                .Where(s => s.ExitTime == null && s.ParkingSlotId != null)
                .Select(s => s.ParkingSlotId)
                .Distinct()
                .CountAsync();

            var totalZones = await _context.ParkingZones
                .AsNoTracking()
                .CountAsync();

            var totalFloors = await _context.ParkingFloors
                .AsNoTracking()
                .CountAsync();

            var vehiclesCurrentlyInside = await _context.ParkingSessions
                .AsNoTracking()
                .Where(s => s.ExitTime == null)
                .Select(s => s.VehicleId)
                .Distinct()
                .CountAsync();

            var activeCameras = await _context.ParkingCameras
                .AsNoTracking()
                .CountAsync(c => c.IsActive);

            return Ok(new
            {
                totalParkingSpaces = totalSpaces,
                occupiedSpaces,
                availableSpaces = totalSpaces - occupiedSpaces,
                totalZones,
                totalFloors,
                vehiclesCurrentlyInside,
                activeCameras
            });
        }
    }

    public class CheckInRequest
    {
        public int VehicleId { get; set; }
        public int ParkingSlotId { get; set; }
    }

    public class FindCarLiveRequest
    {
        public string LicensePlate { get; set; } = string.Empty;
    }
}