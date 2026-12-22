namespace SmartMall.Admin.API.DTOs.Dashboard
{
    public class RecentActivityDto
    {
        public long Id { get; set; }

        public string? AdminName { get; set; }

        public string Action { get; set; } = string.Empty;

        public string EntityType { get; set; } = string.Empty;

        public string? Details { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}