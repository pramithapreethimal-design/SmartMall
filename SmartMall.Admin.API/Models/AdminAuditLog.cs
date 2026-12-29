
namespace SmartMall.Admin.API.Models
{
    public class AdminAuditLog
    {
        public long Id { get; set; }

        public string? AdminUserId { get; set; }

        public string Action { get; set; } = string.Empty;

        public string EntityType { get; set; } = string.Empty;

        public string? EntityId { get; set; }

        public string? Details { get; set; }

        public string? IpAddress { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
