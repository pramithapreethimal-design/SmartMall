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

        public DashboardController(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            AdminDbContext context)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
        }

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
    }
}