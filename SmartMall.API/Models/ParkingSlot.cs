using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartMall.API.Models
{
    public class ParkingSlot
    {
        public int Id { get; set; }

        public string SlotNumber { get; set; } = string.Empty;

        public int ParkingZoneId { get; set; }
        public ParkingZone? ParkingZone { get; set; }

        public ICollection<ParkingSession> ParkingSessions { get; set; }
            = new List<ParkingSession>();

        // Calculated by the API. Not stored in PostgreSQL.
        [NotMapped]
        public bool IsOccupied { get; set; }
    }
}