
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SmartMall.Admin.API.Data;

namespace SmartMall.Admin.API.Controllers
{
    [ApiController]
    [Route("api/roles")]
    [Authorize]
    public class RolesController : ControllerBase
    {
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly AdminDbContext _context;

        public RolesController(
            RoleManager<IdentityRole> roleManager,
            AdminDbContext context)
        {
            _roleManager = roleManager;
            _context = context;
        }

        // GET: api/roles
        [HttpGet]
        [Authorize(Policy = "Permission:roles.view")]
        public async Task<IActionResult> GetRoles()
        {
            var roles = _roleManager.Roles
                .Select(role => new
                {
                    role.Id,
                    role.Name
                })
                .ToList();

            var rolePermissions = _context.RolePermissions
                .Select(rp => new
                {
                    rp.RoleId,
                    Permission = rp.Permission.Name
                })
                .ToList();

            var result = roles.Select(role => new
            {
                role.Id,
                Name = role.Name,
                Permissions = rolePermissions
                    .Where(rp => rp.RoleId == role.Id)
                    .Select(rp => rp.Permission)
                    .Distinct()
                    .ToList()
            });

            return Ok(result);
        }
    }
}
