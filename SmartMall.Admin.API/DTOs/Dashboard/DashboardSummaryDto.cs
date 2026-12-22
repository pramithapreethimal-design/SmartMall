namespace SmartMall.Admin.API.DTOs.Dashboard
{
    public class DashboardSummaryDto
    {
        public int TotalAdmins { get; set; }

        public int ActiveAdmins { get; set; }

        public int DeactivatedAdmins { get; set; }

        public int TotalRoles { get; set; }

        public int TotalAuditLogs { get; set; }
    }
}