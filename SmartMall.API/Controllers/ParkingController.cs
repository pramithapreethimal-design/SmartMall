using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartMall.API.Data;
using SmartMall.API.Services;
using System.Net;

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
            var zones = await _context.ParkingZones.ToListAsync();
            return Ok(zones);
        }

        // GET: api/Parking/slots
        [HttpGet("slots")]
        public async Task<IActionResult> GetSlots()
        {
            var slots = await _context.ParkingSlots.ToListAsync();
            return Ok(slots);
        }

        // GET: api/Parking/floors
        [HttpGet("floors")]
        public async Task<IActionResult> GetFloors()
        {
            // Include is required here: TotalSpots/AvailableSpots are
            // [NotMapped] computed properties, so without the related
            // zones/slots loaded they'd come back as 0.
            var floors = await _context.ParkingFloors
                .Include(f => f.ParkingZones)
                    .ThenInclude(z => z.ParkingSlots)
                .ToListAsync();

            return Ok(floors);
        }

        // GET: api/Parking/floors/5/spots
        // Lightweight version of the above when you just need the counts,
        // without pulling every zone/slot back.
        [HttpGet("floors/{parkingFloorId:int}/spots")]
        public async Task<IActionResult> GetFloorSpots(int parkingFloorId)
        {
            var (total, available) = await _parkingService.GetFloorSpotCountsAsync(parkingFloorId);
            return Ok(new { total, available });
        }

        // GET: api/Parking/rates
        [HttpGet("rates")]
        public async Task<IActionResult> GetRates()
        {
            var rates = await _context.ParkingRates.ToListAsync();
            return Ok(rates);
        }

        // POST: api/Parking/check-in
        [HttpPost("check-in")]
        public async Task<IActionResult> CheckIn([FromBody] CheckInRequest request)
        {
            try
            {
                var session = await _parkingService.CheckInAsync(request.VehicleId, request.ParkingSlotId);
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
                var session = await _parkingService.CheckOutAsync(sessionId);
                return Ok(session);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // Existing database-based Find My Car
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
                .FirstOrDefaultAsync(v =>
                    v.LicensePlate.ToLower() == plate.ToLower());

            if (vehicle == null)
            {
                return NotFound(new
                {
                    message = "Vehicle number plate not found."
                });
            }

            // Only the vehicle's ACTIVE session counts for "where is it now" -
            // a closed session (ExitTime set) means the car has already left.
            var session = await _context.ParkingSessions
                .Where(s => s.VehicleId == vehicle.Id && s.ExitTime == null)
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
                isOccupied = slot.IsOccupied
            });
        }

        // POST: api/Parking/find-car-live
        // Live vehicle recognition using ANPR camera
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

            try
            {
                var result = await _anprService.FindCarAsync(
                    request.LicensePlate.Trim(),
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