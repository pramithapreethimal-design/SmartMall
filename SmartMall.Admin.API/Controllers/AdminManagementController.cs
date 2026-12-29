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


        [HttpPut("{id}")]
        [Authorize(Policy = "Permission:admins.edit")]
        public async Task<IActionResult> UpdateAdmin(
    string id,
    [FromBody] UpdateAdminRequestDto request)
        {
            var user = await _userManager.FindByIdAsync(id);

            if (user == null)
            {
                return NotFound(new { message = "Admin not found." });
            }

            // Prevent editing the primary Mall Owner through this endpoint.
            if (await _userManager.IsInRoleAsync(user, "MallOwner"))
            {
                return BadRequest(new
                {
                    message = "The Mall Owner account cannot be edited through this endpoint."
                });
            }

            var email = request.Email.Trim();

            var existingUser = await _userManager.FindByEmailAsync(email);

            if (existingUser != null && existingUser.Id != user.Id)
            {
                return Conflict(new
                {
                    message = "This email address is already registered."
                });
            }

            user.FullName = request.FullName.Trim();
            user.Email = email;
            user.UserName = email;

            var updateResult = await _userManager.UpdateAsync(user);

            if (!updateResult.Succeeded)
            {
                return BadRequest(new
                {
                    message = "Admin update failed.",
                    errors = updateResult.Errors.Select(e => e.Description)
                });
            }

            var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            _context.AdminAuditLogs.Add(new AdminAuditLog
            {
                AdminUserId = adminId,
                Action = "AdminUpdated",
                EntityType = "Admin",
                EntityId = user.Id,
                Details = "Updated admin profile information.",
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Admin updated successfully.",
                id = user.Id,
                fullName = user.FullName,
                email = user.Email
            });
        }


        [HttpPatch("{id}/deactivate")]
        [Authorize(Policy = "Permission:admins.deactivate")]
        public async Task<IActionResult> DeactivateAdmin(string id)
        {
            var user = await _userManager.FindByIdAsync(id);

            if (user == null)
            {
                return NotFound(new
                {
                    message = "Admin not found."
                });
            }

            var currentAdminId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            // Prevent an admin from deactivating their own account.
            if (user.Id == currentAdminId)
            {
                return BadRequest(new
                {
                    message = "You cannot deactivate your own account."
                });
            }

            // Protect the Mall Owner account.
            if (await _userManager.IsInRoleAsync(user, "MallOwner"))
            {
                return BadRequest(new
                {
                    message = "The Mall Owner account cannot be deactivated."
                });
            }

            if (!user.IsActive)
            {
                return BadRequest(new
                {
                    message = "This admin account is already deactivated."
                });
            }

            user.IsActive = false;

            var updateResult = await _userManager.UpdateAsync(user);

            if (!updateResult.Succeeded)
            {
                return BadRequest(new
                {
                    message = "Admin deactivation failed.",
                    errors = updateResult.Errors.Select(e => e.Description)
                });
            }

            _context.AdminAuditLogs.Add(new AdminAuditLog
            {
                AdminUserId = currentAdminId,
                Action = "AdminDeactivated",
                EntityType = "Admin",
                EntityId = user.Id,
                Details = "Admin account was deactivated.",
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Admin deactivated successfully."
            });
        }


        [HttpPut("{id}/roles")]
        [Authorize(Policy = "Permission:roles.manage")]
        public async Task<IActionResult> AssignAdminRoles(
    string id,
    [FromBody] AssignAdminRolesRequestDto request)
        {
            // Only Mall Owner can manage other admins' roles.
            if (!User.IsInRole("MallOwner"))
            {
                return Forbid();
            }

            var user = await _userManager.FindByIdAsync(id);

            if (user == null)
            {
                return NotFound(new
                {
                    message = "Admin not found."
                });
            }

            // Protect the Mall Owner account.
            if (await _userManager.IsInRoleAsync(user, "MallOwner"))
            {
                return BadRequest(new
                {
                    message = "Mall Owner roles cannot be changed through this endpoint."
                });
            }

            if (request.Roles == null || request.Roles.Count == 0)
            {
                return BadRequest(new
                {
                    message = "At least one role is required."
                });
            }

            var requestedRoles = request.Roles
                .Select(r => r.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (requestedRoles.Any(r =>
                string.Equals(r, "MallOwner", StringComparison.OrdinalIgnoreCase)))
            {
                return BadRequest(new
                {
                    message = "MallOwner cannot be assigned through this endpoint."
                });
            }

            foreach (var role in requestedRoles)
            {
                if (!await _roleManager.RoleExistsAsync(role))
                {
                    return BadRequest(new
                    {
                        message = $"Role '{role}' does not exist."
                    });
                }
            }

            var currentRoles = await _userManager.GetRolesAsync(user);

            var removeResult = await _userManager.RemoveFromRolesAsync(
                user,
                currentRoles);

            if (!removeResult.Succeeded)
            {
                return BadRequest(new
                {
                    message = "Could not remove existing roles.",
                    errors = removeResult.Errors.Select(e => e.Description)
                });
            }

            var addResult = await _userManager.AddToRolesAsync(
                user,
                requestedRoles);

            if (!addResult.Succeeded)
            {
                // Restore previous roles if the new assignment fails.
                await _userManager.AddToRolesAsync(user, currentRoles);

                return BadRequest(new
                {
                    message = "Role assignment failed. Previous roles were restored.",
                    errors = addResult.Errors.Select(e => e.Description)
                });
            }

            var adminId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            _context.AdminAuditLogs.Add(new AdminAuditLog
            {
                AdminUserId = adminId,
                Action = "AdminRolesUpdated",
                EntityType = "Admin",
                EntityId = user.Id,
                Details = $"Roles updated to: {string.Join(", ", requestedRoles)}",
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Admin roles updated successfully.",
                adminId = user.Id,
                roles = requestedRoles
            });
        }
    }
}