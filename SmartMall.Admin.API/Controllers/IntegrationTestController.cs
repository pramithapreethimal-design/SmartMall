
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SmartMall.Admin.API.Controllers
{
    [ApiController]
    [Route("api/integration-test")]
    public class IntegrationTestController : ControllerBase
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public IntegrationTestController(
            IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        // Test HMAC connection with Main API
        [HttpGet("main-api")]
        [Authorize(Policy = "Permission:system.view")]
        public async Task<IActionResult> TestMainApi()
        {
            var client = _httpClientFactory.CreateClient("MainApi");

            try
            {
                var response = await client.GetAsync(
                    "internal/admin/ping");

                var responseBody =
                    await response.Content.ReadAsStringAsync();

                return StatusCode(
                    (int)response.StatusCode,
                    new
                    {
                        mainApiStatus = response.StatusCode.ToString(),
                        response = responseBody
                    });
            }
            catch (HttpRequestException)
            {
                return StatusCode(502, new
                {
                    message = "Could not connect to Main API."
                });
            }
        }

        // Get all shops from Main API
        [HttpGet("shops")]
        [Authorize(Policy = "Permission:shops.view")]
        public async Task<IActionResult> GetShops()
        {
            var client = _httpClientFactory.CreateClient("MainApi");

            try
            {
                var response = await client.GetAsync(
                    "internal/admin/shops");

                var responseBody =
                    await response.Content.ReadAsStringAsync();

                return StatusCode(
                    (int)response.StatusCode,
                    new
                    {
                        mainApiStatus = response.StatusCode.ToString(),
                        shops = responseBody
                    });
            }
            catch (HttpRequestException)
            {
                return StatusCode(502, new
                {
                    message = "Could not connect to Main API."
                });
            }
        }
    }
}
