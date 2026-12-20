
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SmartMall.Admin.API.Models;

namespace SmartMall.Admin.API.Data
{
    public class AdminDbContext : IdentityDbContext<ApplicationUser>
    {
        public AdminDbContext(
            DbContextOptions<AdminDbContext> options)
            : base(options)
        {
        }

        // Custom Admin tables
        public DbSet<Permission> Permissions { get; set; } = null!;

        public DbSet<RolePermission> RolePermissions { get; set; } = null!;

        public DbSet<AdminAuditLog> AdminAuditLogs { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // RolePermission configuration
            builder.Entity<RolePermission>(entity =>
            {
                entity.HasKey(rp => rp.Id);

                entity.HasOne(rp => rp.Permission)
                    .WithMany(p => p.RolePermissions)
                    .HasForeignKey(rp => rp.PermissionId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne<IdentityRole>()
                    .WithMany()
                    .HasForeignKey(rp => rp.RoleId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(rp => new
                {
                    rp.RoleId,
                    rp.PermissionId
                }).IsUnique();
            });

            // Permission configuration
            builder.Entity<Permission>(entity =>
            {
                entity.HasKey(p => p.Id);

                entity.Property(p => p.Name)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(p => p.Description)
                    .HasMaxLength(250);

                entity.Property(p => p.Module)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.HasIndex(p => p.Name)
                    .IsUnique();
            });

            // Admin audit log configuration
            builder.Entity<AdminAuditLog>(entity =>
            {
                entity.HasKey(a => a.Id);

                entity.Property(a => a.Action)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(a => a.EntityType)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(a => a.Details)
                    .HasMaxLength(2000);

                entity.Property(a => a.IpAddress)
                    .HasMaxLength(50);

                entity.HasOne<ApplicationUser>()
                    .WithMany()
                    .HasForeignKey(a => a.AdminUserId)
                    .OnDelete(DeleteBehavior.SetNull);
            });
        }
    }
}
