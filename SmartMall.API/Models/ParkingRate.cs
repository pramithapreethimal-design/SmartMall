
namespace SmartMall.API.Models
{
    public class ParkingRate
    {
        public long Id { get; set; }

        public string RateName { get; set; } = string.Empty;

        public decimal RatePerHour { get; set; }
    }
}

