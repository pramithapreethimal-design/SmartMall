using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SmartMall.Admin.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TestAuthorizationController : ControllerBase
    {
        [HttpGet("shops")]
        [Authorize(Policy = "Permission:shops.manage")]
        public IActionResult ManageShops()
        {
            return Ok(new
            {
                message = "You have permission to manage shops!"
            });
        }
    }
}