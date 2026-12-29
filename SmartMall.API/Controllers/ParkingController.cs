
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

        public ParkingController(
            AppDbContext context,
            AnprService anprService)
        {
            _context = context;
            _anprService = anprService;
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
            // Calculate occupancy using active parking sessions.
            // Avoid reading the nonexistent ParkingSlots.IsOccupied column.
            var slots = await _context.ParkingSlots
                .Select(slot => new
                {
                    id = slot.Id,
                    slotNumber = slot.SlotNumber,
                    parkingZoneId = slot.ParkingZoneId,

                    isOccupied = _context.ParkingSessions.Any(session =>
                        session.ParkingSlotId == slot.Id &&
                        session.ExitTime == null)
                })
                .ToListAsync();

            return Ok(slots);
        }

        // GET: api/Parking/floors
        [HttpGet("floors")]
        public async Task<IActionResult> GetFloors()
        {
            var floors = await _context.ParkingFloors.ToListAsync();
            return Ok(floors);
        }

        // GET: api/Parking/rates
        [HttpGet("rates")]
        public async Task<IActionResult> GetRates()
        {
            var rates = await _context.ParkingRates.ToListAsync();
            return Ok(rates);
        }

        // GET: api/Parking/find-car/{licensePlate}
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

            var session = await _context.ParkingSessions
                .Where(s => s.VehicleId == vehicle.Id)
                .OrderByDescending(s => s.EntryTime)
                .FirstOrDefaultAsync();

            if (session == null)
            {
                return NotFound(new
                {
                    message = "No parking session found for this vehicle."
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

            var isOccupied = await _context.ParkingSessions.AnyAsync(s =>
                s.ParkingSlotId == slot.Id &&
                s.ExitTime == null);

            return Ok(new
            {
                vehicleId = vehicle.Id,
                licensePlate = vehicle.LicensePlate,
                parkingSessionId = session.Id,
                zoneName = zone?.Name ?? "Unknown",
                slotNumber = slot.SlotNumber,
                entryTime = session.EntryTime,
                isOccupied = isOccupied
            });
        }

        // POST: api/Parking/find-car-live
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

    public class FindCarLiveRequest
    {
        public string LicensePlate { get; set; } = string.Empty;
    }
}
