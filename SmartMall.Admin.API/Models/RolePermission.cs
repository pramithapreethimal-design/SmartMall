
namespace SmartMall.Admin.API.Models
{
    public class RolePermission
    {
        public int Id { get; set; }

        public string RoleId { get; set; } = string.Empty;

        public int PermissionId { get; set; }

        // Navigation properties
        public Permission Permission { get; set; } = null!;
    }
}
