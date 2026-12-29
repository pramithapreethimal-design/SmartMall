using System.ComponentModel.DataAnnotations;

namespace SmartMall.Admin.API.DTOs.AuditLogs
{
    public class AuditLogQueryDto
    {
        public string? AdminUserId { get; set; }

        public string? Action { get; set; }

        public DateTime? FromDate { get; set; }

        public DateTime? ToDate { get; set; }

        [Range(1, int.MaxValue)]
        public int Page { get; set; } = 1;

        [Range(1, 100)]
        public int PageSize { get; set; } = 20;
    }
}