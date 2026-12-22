
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartMall.Admin.API.DTOs.Shops;
using System.Net.Http.Json;

namespace SmartMall.Admin.API.Controllers
{
    [ApiController]
    [Route("api/shops")]
    public class ShopsController : ControllerBase
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public ShopsController(
            IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        // GET: api/shops
        [HttpGet]
        [Authorize(Policy = "Permission:shops.view")]
        public async Task<IActionResult> GetAllShops()
        {
            var client = _httpClientFactory.CreateClient("MainApi");

            try
            {
                var response = await client.GetAsync(
                    "internal/admin/shops");

                var responseBody =
                    await response.Content.ReadAsStringAsync();

                return new ContentResult
                {
                    StatusCode = (int)response.StatusCode,
                    Content = responseBody,
                    ContentType = response.Content.Headers.ContentType?.ToString()
                        ?? "application/json"
                };
            }
            catch (HttpRequestException)
            {
                return StatusCode(502, new
                {
                    message = "Could not connect to Main API."
                });
            }
        }

        // POST: api/shops
        [HttpPost]
        [Authorize(Policy = "Permission:shops.manage")]
        public async Task<IActionResult> CreateShop(
            [FromBody] CreateShopRequestDto shopDto)
        {
            var client = _httpClientFactory.CreateClient("MainApi");

            try
            {
                var response = await client.PostAsJsonAsync(
                    "internal/admin/shops",
                    shopDto);

                var responseBody =
                    await response.Content.ReadAsStringAsync();

                return new ContentResult
                {
                    StatusCode = (int)response.StatusCode,
                    Content = responseBody,
                    ContentType = response.Content.Headers.ContentType?.ToString()
                        ?? "application/json"
                };
            }
            catch (HttpRequestException)
            {
                return StatusCode(502, new
                {
                    message = "Could not connect to Main API."
                });
            }
        }

        [HttpPut("{id:int}")]
        [Authorize(Policy = "Permission:shops.manage")]
        public async Task<IActionResult> UpdateShop(int id, [FromBody] CreateShopRequestDto shopDto)
        {
            var client = _httpClientFactory.CreateClient("MainApi");

            try
            {
                var response = await client.PutAsJsonAsync(
                    $"internal/admin/shops/{id}",
                    shopDto
                );

                var responseBody = await response.Content.ReadAsStringAsync();

                return new ContentResult
                {
                    StatusCode = (int)response.StatusCode,
                    Content = responseBody,
                    ContentType = response.Content.Headers.ContentType?.ToString() ?? "application/json"
                };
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
