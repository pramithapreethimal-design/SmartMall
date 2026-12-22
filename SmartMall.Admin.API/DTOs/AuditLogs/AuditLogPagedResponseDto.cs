namespace SmartMall.Admin.API.DTOs.AuditLogs
{
    public class AuditLogPagedResponseDto
    {
        public int Page { get; set; }

        public int PageSize { get; set; }

        public int TotalRecords { get; set; }

        public int TotalPages { get; set; }

        public List<AuditLogResponseDto> Logs { get; set; } = new();
    }
}