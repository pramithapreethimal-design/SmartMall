using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartMall.Admin.API.DTOs.Admins;
using SmartMall.Admin.API.Models;
using System.Security.Claims;
using SmartMall.Admin.API.Data;


namespace SmartMall.Admin.API.Controllers
{
    [ApiController]
    [Route("api/admins")]
    [Authorize(Policy = "Permission:admins.view")]
    public class AdminManagementController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly AdminDbContext _context;

            public AdminManagementController(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        AdminDbContext context)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAdmins()
        {
            var users = await _userManager.Users
                .AsNoTracking()
                .OrderBy(u => u.FullName)
                .ToListAsync();

            var result = new List<AdminListResponseDto>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);

                result.Add(new AdminListResponseDto
                {
                    Id = user.Id,
                    Email = user.Email ?? string.Empty,
                    FullName = user.FullName,
                    IsActive = user.IsActive,
                    Roles = roles.ToList(),
                    CreatedAt = user.CreatedAt,
                    LastLoginAt = user.LastLoginAt
                });
            }

            return Ok(result);
        }


        [HttpPost]
        [Authorize(Policy = "Permission:admins.create")]
        public async Task<IActionResult> CreateAdmin(
    [FromBody] CreateAdminRequestDto request)
        {
            if (request.Roles == null || request.Roles.Count == 0)
            {
                return BadRequest(new { message = "At least one role is required." });
            }

            // Prevent creating another Mall Owner through this endpoint.
            if (request.Roles.Any(r =>
                string.Equals(r, "MallOwner", StringComparison.OrdinalIgnoreCase)))
            {
                return BadRequest(new
                {
                    message = "MallOwner accounts must be provisioned separately."
                });
            }

            var existingUser = await _userManager.FindByEmailAsync(request.Email);

            if (existingUser != null)
            {
                return Conflict(new { message = "An account with this email already exists." });
            }

            var distinctRoles = request.Roles
                .Select(r => r.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            foreach (var role in distinctRoles)
            {
                if (!await _roleManager.RoleExistsAsync(role))
                {
                    return BadRequest(new { message = $"Role '{role}' does not exist." });
                }
            }

            var user = new ApplicationUser
            {
                UserName = request.Email.Trim(),
                Email = request.Email.Trim(),
                FullName = request.FullName.Trim(),
                IsActive = true,
                EmailConfirmed = false,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await _userManager.CreateAsync(user, request.Password);

            if (!createResult.Succeeded)
            {
                return BadRequest(new
                {
                    message = "Admin account creation failed.",
                    errors = createResult.Errors.Select(e => e.Description)
                });
            }

            var roleResult = await _userManager.AddToRolesAsync(user, distinctRoles);

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                return BadRequest(new
                {
                    message = "Role assignment failed. The account was not created.",
                    errors = roleResult.Errors.Select(e => e.Description)
                });
            }

            var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            _context.AdminAuditLogs.Add(new AdminAuditLog
            {
                AdminUserId = adminId,
                Action = "AdminCreated",
                EntityType = "Admin",
                EntityId = user.Id,
                Details = $"Created admin account with roles: {string.Join(", ", distinctRoles)}",
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            var response = new AdminListResponseDto
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                FullName = user.FullName,
                IsActive = user.IsActive,
                Roles = distinctRoles,
                CreatedAt = user.CreatedAt,
                LastLoginAt = user.LastLoginAt
            };

            return CreatedAtAction(
                nameof(GetAdmins),
                response);
        }
    }
}