using System.ComponentModel.DataAnnotations;

namespace SmartMall.Admin.API.DTOs.Admins
{
    public class UpdateAdminRequestDto
    {
        [Required]
        [StringLength(150)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
    }
}