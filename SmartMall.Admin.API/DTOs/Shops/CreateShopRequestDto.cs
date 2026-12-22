
using System.ComponentModel.DataAnnotations;

namespace SmartMall.Admin.API.DTOs.Shops
{
    public class CreateShopRequestDto
    {
        [Required]
        [StringLength(150)]
        public string Name { get; set; } = string.Empty;

        [StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        public string ImageUrl { get; set; } = string.Empty;

        [Required]
        public string UnitNumber { get; set; } = string.Empty;

        [Range(1, int.MaxValue)]
        public int FloorId { get; set; }

        [Range(1, int.MaxValue)]
        public int CategoryId { get; set; }

        public int? MapNodeId { get; set; }

        public string OpenTime { get; set; } = string.Empty;

        public string CloseTime { get; set; } = string.Empty;

        public string HotlineNumber { get; set; } = string.Empty;
    }
}
