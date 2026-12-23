
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartMall.Admin.API.Data;
using SmartMall.Admin.API.DTOs.Dashboard;
using SmartMall.Admin.API.Models;

namespace SmartMall.Admin.API.Controllers
{
    [ApiController]
    [Route("api/dashboard")]
    [Authorize(Policy = "Permission:dashboard.view")]
    public class DashboardController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly AdminDbContext _context;
        private readonly IHttpClientFactory _httpClientFactory;

        public DashboardController(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            AdminDbContext context,
            IHttpClientFactory httpClientFactory)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
            _httpClientFactory = httpClientFactory;
        }

        // OWNER DASHBOARD - EXISTING
        [HttpGet("summary")]
        public async Task<IActionResult> GetSummary()
        {
            var totalAdmins = await _userManager.Users.CountAsync();

            var activeAdmins = await _userManager.Users
                .CountAsync(u => u.IsActive);

            var deactivatedAdmins = await _userManager.Users
                .CountAsync(u => !u.IsActive);

            var totalRoles = await _roleManager.Roles.CountAsync();

            var totalAuditLogs = await _context.AdminAuditLogs
                .CountAsync();

            var response = new DashboardSummaryDto
            {
                TotalAdmins = totalAdmins,
                ActiveAdmins = activeAdmins,
                DeactivatedAdmins = deactivatedAdmins,
                TotalRoles = totalRoles,
                TotalAuditLogs = totalAuditLogs
            };

            return Ok(response);
        }

        // OWNER DASHBOARD - EXISTING
        [HttpGet("recent-activities")]
        public async Task<IActionResult> GetRecentActivities()
        {
            var activities = await _context.AdminAuditLogs
                .AsNoTracking()
                .OrderByDescending(log => log.CreatedAt)
                .ThenByDescending(log => log.Id)
                .Take(10)
                .GroupJoin(
                    _context.Users,
                    log => log.AdminUserId,
                    user => user.Id,
                    (log, users) => new { log, users })
                .SelectMany(
                    x => x.users.DefaultIfEmpty(),
                    (x, user) => new RecentActivityDto
                    {
                        Id = x.log.Id,
                        AdminName = user != null
                            ? user.FullName
                            : "Unknown Admin",
                        Action = x.log.Action,
                        EntityType = x.log.EntityType,
                        Details = x.log.Details,
                        CreatedAt = x.log.CreatedAt
                    })
                .ToListAsync();

            return Ok(activities);
        }

        // PARKING MANAGER DASHBOARD - NEW
        [HttpGet("parking-summary")]
        public async Task<IActionResult> GetParkingSummary(
            CancellationToken cancellationToken)
        {
            try
            {
                var mainApi = _httpClientFactory
                    .CreateClient("MainApi");

                var slotsTask =
                    mainApi.GetFromJsonAsync<List<ParkingSlotResponse>>(
                        "api/Parking/slots", cancellationToken);

                var zonesTask =
                    mainApi.GetFromJsonAsync<List<ParkingZoneResponse>>(
                        "api/Parking/zones", cancellationToken);

                var floorsTask =
                    mainApi.GetFromJsonAsync<List<ParkingFloorResponse>>(
                        "api/Parking/floors", cancellationToken);

                await Task.WhenAll(
                    slotsTask, zonesTask, floorsTask);

                var slots = await slotsTask ?? new();
                var zones = await zonesTask ?? new();
                var floors = await floorsTask ?? new();

                var totalSpaces = slots.Count;
                var occupiedSpaces = slots.Count(s => s.IsOccupied);

                var response = new ParkingDashboardSummaryDto
                {
                    TotalParkingSpaces = totalSpaces,
                    OccupiedSpaces = occupiedSpaces,
                    AvailableSpaces = totalSpaces - occupiedSpaces,
                    TotalZones = zones.Count,
                    TotalFloors = floors.Count,
                    ActiveCameras = null
                };

                return Ok(response);
            }
            catch (HttpRequestException)
            {
                return StatusCode(
                    StatusCodes.Status503ServiceUnavailable,
                    new
                    {
                        message = "Unable to retrieve parking data from Main API."
                    });
            }
            catch (TaskCanceledException)
                when (!cancellationToken.IsCancellationRequested)
            {
                return StatusCode(
                    StatusCodes.Status504GatewayTimeout,
                    new
                    {
                        message = "Main API parking data request timed out."
                    });
            }
        }

        // Main API response models
        private class ParkingSlotResponse
        {
            public int Id { get; set; }
            public string SlotNumber { get; set; } = string.Empty;
            public bool IsOccupied { get; set; }
            public int ParkingZoneId { get; set; }
        }

        private class ParkingZoneResponse
        {
            public int Id { get; set; }
            public string Name { get; set; } = string.Empty;
            public int ParkingFloorId { get; set; }
        }

        private class ParkingFloorResponse
        {
            public int Id { get; set; }
            public string Name { get; set; } = string.Empty;
        }
    }
}
