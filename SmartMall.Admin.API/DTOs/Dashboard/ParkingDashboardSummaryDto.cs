namespace SmartMall.Admin.API.DTOs.Dashboard
{
    public class ParkingDashboardSummaryDto
    {
        public int TotalParkingSpaces { get; set; }
        public int OccupiedSpaces { get; set; }
        public int AvailableSpaces { get; set; }
        public int TotalZones { get; set; }
        public int TotalFloors { get; set; }
        public int VehiclesCurrentlyInside { get; set; }
        public int ActiveCameras { get; set; }
    }
}