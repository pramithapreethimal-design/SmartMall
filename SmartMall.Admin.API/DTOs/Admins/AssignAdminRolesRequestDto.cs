using System.ComponentModel.DataAnnotations;

namespace SmartMall.Admin.API.DTOs.Admins
{
    public class AssignAdminRolesRequestDto
    {
        [Required]
        [MinLength(1)]
        public List<string> Roles { get; set; } = new();
    }
}