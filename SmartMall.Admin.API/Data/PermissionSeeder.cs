
using Microsoft.EntityFrameworkCore;
using SmartMall.Admin.API.Models;

namespace SmartMall.Admin.API.Data
{
    public static class PermissionSeeder
    {
        public static async Task SeedPermissionsAsync(
            AdminDbContext context)
        {
            var permissions = new List<Permission>
            {
                // Dashboard
                new() { Name = "dashboard.view", Description = "View admin dashboard", Module = "Dashboard" },

                // Admin management
                new() { Name = "admins.view", Description = "View admin accounts", Module = "Admins" },
                new() { Name = "admins.create", Description = "Create admin accounts", Module = "Admins" },
                new() { Name = "admins.edit", Description = "Edit admin accounts", Module = "Admins" },
                new() { Name = "admins.deactivate", Description = "Deactivate admin accounts", Module = "Admins" },

                // Role and permission management
                new() { Name = "roles.view", Description = "View roles", Module = "Roles" },
                new() { Name = "roles.manage", Description = "Manage roles and permissions", Module = "Roles" },

                // Shops and tenants
                new() { Name = "shops.view", Description = "View shops", Module = "Shops" },
                new() { Name = "shops.manage", Description = "Manage shops and tenants", Module = "Shops" },

                // Food and entertainment
                new() { Name = "dining.manage", Description = "Manage food and dining", Module = "Dining" },
                new() { Name = "entertainment.manage", Description = "Manage entertainment", Module = "Entertainment" },

                // Promotions
                new() { Name = "promotions.view", Description = "View promotions", Module = "Promotions" },
                new() { Name = "promotions.manage", Description = "Manage promotions and campaigns", Module = "Promotions" },

                // Parking
                new() { Name = "parking.view", Description = "View parking information", Module = "Parking" },
                new() { Name = "parking.manage", Description = "Manage parking operations and rates", Module = "Parking" },

                // Security
                new() { Name = "security.view", Description = "View security information", Module = "Security" },
                new() { Name = "security.manage", Description = "Manage security and ANPR operations", Module = "Security" },

                // Facilities and maps
                new() { Name = "facilities.manage", Description = "Manage mall facilities", Module = "Facilities" },
                new() { Name = "maps.manage", Description = "Manage mall maps and navigation", Module = "Maps" },

                // Technical administration
                new() { Name = "system.view", Description = "View system health and logs", Module = "System" },
                new() { Name = "system.manage", Description = "Manage technical configurations", Module = "System" },

                // Audit logs
                new() { Name = "audit.view", Description = "View administrative audit logs", Module = "Audit" }
            };

            foreach (var permission in permissions)
            {
                bool exists = await context.Permissions
                    .AnyAsync(p => p.Name == permission.Name);

                if (!exists)
                {
                    context.Permissions.Add(permission);
                }
            }

            await context.SaveChangesAsync();
        }
    }
}
