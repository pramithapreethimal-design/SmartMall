
using Microsoft.AspNetCore.Identity;
using SmartMall.Admin.API.Models;

namespace SmartMall.Admin.API.Data
{
    public static class AdminUserSeeder
    {
        public static async Task SeedOwnerAsync(
            UserManager<ApplicationUser> userManager,
            IConfiguration configuration)
        {
            var email = configuration["BootstrapAdmin:Email"];
            var password = configuration["BootstrapAdmin:Password"];
            var fullName = configuration["BootstrapAdmin:FullName"];

            // Skip if bootstrap credentials are not configured
            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password) ||
                string.IsNullOrWhiteSpace(fullName))
            {
                Console.WriteLine(
                    "Initial Mall Owner bootstrap skipped: credentials not configured.");
                return;
            }

            // Check whether the owner account already exists
            var user = await userManager.FindByEmailAsync(email);

            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FullName = fullName,
                    EmailConfirmed = true,
                    IsActive = true
                };

                var createResult =
                    await userManager.CreateAsync(user, password);

                if (!createResult.Succeeded)
                {
                    var errors = string.Join(
                        ", ",
                        createResult.Errors.Select(e => e.Description));

                    throw new InvalidOperationException(
                        $"Mall Owner creation failed: {errors}");
                }

                Console.WriteLine("Initial Mall Owner account created.");
            }

            // Assign MallOwner role
            if (!await userManager.IsInRoleAsync(user, "MallOwner"))
            {
                var roleResult =
                    await userManager.AddToRoleAsync(user, "MallOwner");

                if (!roleResult.Succeeded)
                {
                    var errors = string.Join(
                        ", ",
                        roleResult.Errors.Select(e => e.Description));

                    throw new InvalidOperationException(
                        $"Mall Owner role assignment failed: {errors}");
                }
            }

            Console.WriteLine("Mall Owner role verified.");
        }
    }
}
