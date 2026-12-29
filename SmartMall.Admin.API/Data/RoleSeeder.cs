
using Microsoft.AspNetCore.Identity;

namespace SmartMall.Admin.API.Data
{
    public static class RoleSeeder
    {
        public static async Task SeedRolesAsync(
            RoleManager<IdentityRole> roleManager)
        {
            string[] roles =
            {
                "MallOwner",
                "MallManager",
                "TechnicalOfficer",
                "MarketingManager",
                "ParkingManager",
                "SecurityOfficer",
               
            };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(
                        new IdentityRole(role));
                }
            }
        }
    }
}
