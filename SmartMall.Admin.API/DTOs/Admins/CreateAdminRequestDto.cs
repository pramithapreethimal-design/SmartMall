using System.ComponentModel.DataAnnotations;

namespace SmartMall.Admin.API.DTOs.Admins
{
    public class CreateAdminRequestDto
    {
        [Required]
        [StringLength(150)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MinLength(12)]
        public string Password { get; set; } = string.Empty;

        [Required]
        public List<string> Roles { get; set; } = new();
    }
}