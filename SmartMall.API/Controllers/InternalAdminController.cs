
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartMall.API.Data;
using SmartMall.API.DTOs;
using SmartMall.API.Models;

namespace SmartMall.API.Controllers
{
    [ApiController]
    [Route("internal/admin")]
    public class InternalAdminController : ControllerBase
    {
        private readonly AppDbContext _context;

        public InternalAdminController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("ping")]
        public IActionResult Ping()
        {
            return Ok(new
            {
                success = true,
                message = "Admin API authenticated successfully!",
                service = "SmartMall.API"
            });
        }

        [HttpGet("shops")]
        public async Task<IActionResult> GetAllShops()
        {
            var shops = await _context.Shops
                .AsNoTracking()
                .Select(shop => new
                {
                    shop.Id,
                    shop.Name,
                    shop.Description,
                    shop.ImageUrl,
                    shop.UnitNumber,
                    shop.FloorId,
                    shop.CategoryId,
                    shop.MapNodeId,
                    shop.OpenTime,
                    shop.CloseTime,
                    shop.HotlineNumber
                })
                .ToListAsync();

            return Ok(shops);
        }


        [HttpPost("shops")]
        public async Task<IActionResult> CreateShop(ShopDTO shopDto)
        {
            // Validate required fields
            if (string.IsNullOrWhiteSpace(shopDto.Name) ||
                string.IsNullOrWhiteSpace(shopDto.UnitNumber))
            {
                return BadRequest(new
                {
                    message = "Shop name and unit number are required."
                });
            }

            if (shopDto.FloorId <= 0 || shopDto.CategoryId <= 0)
            {
                return BadRequest(new
                {
                    message = "Valid FloorId and CategoryId are required."
                });
            }

            // Check whether the floor exists
            var floorExists = await _context.Floors
                .AnyAsync(f => f.Id == shopDto.FloorId);

            if (!floorExists)
            {
                return BadRequest(new
                {
                    message = "The selected floor does not exist."
                });
            }

            // Check whether the category exists
            var categoryExists = await _context.Categories
                .AnyAsync(c => c.Id == shopDto.CategoryId);

            if (!categoryExists)
            {
                return BadRequest(new
                {
                    message = "The selected category does not exist."
                });
            }

            // Check optional map node
            if (shopDto.MapNodeId.HasValue)
            {
                var mapNodeExists = await _context.MapNodes
                    .AnyAsync(m => m.Id == shopDto.MapNodeId.Value);

                if (!mapNodeExists)
                {
                    return BadRequest(new
                    {
                        message = "The selected map node does not exist."
                    });
                }
            }

            // Create the Shop entity
            var shop = new Shop
            {
                Name = shopDto.Name,
                Description = shopDto.Description,
                ImageUrl = shopDto.ImageUrl,
                UnitNumber = shopDto.UnitNumber,
                FloorId = shopDto.FloorId,
                CategoryId = shopDto.CategoryId,
                MapNodeId = shopDto.MapNodeId,
                OpenTime = shopDto.OpenTime,
                CloseTime = shopDto.CloseTime,
                HotlineNumber = shopDto.HotlineNumber
            };

            _context.Shops.Add(shop);

            await _context.SaveChangesAsync();

            // Return the created shop ID
            return Ok(new
            {
                success = true,
                message = "Shop created successfully.",
                shopId = shop.Id
            });
        }


        [HttpPut("shops/{id:int}")]
        public async Task<IActionResult> UpdateShop(int id, ShopDTO shopDto)
        {
            if (string.IsNullOrWhiteSpace(shopDto.Name) ||
                string.IsNullOrWhiteSpace(shopDto.UnitNumber))
            {
                return BadRequest(new
                {
                    message = "Shop name and unit number are required."
                });
            }

            if (shopDto.FloorId <= 0 || shopDto.CategoryId <= 0)
            {
                return BadRequest(new
                {
                    message = "Valid FloorId and CategoryId are required."
                });
            }

            var shop = await _context.Shops.FindAsync(id);

            if (shop == null)
            {
                return NotFound(new
                {
                    message = "Shop not found."
                });
            }

            var floorExists = await _context.Floors
                .AnyAsync(f => f.Id == shopDto.FloorId);

            if (!floorExists)
            {
                return BadRequest(new
                {
                    message = "The selected floor does not exist."
                });
            }

            var categoryExists = await _context.Categories
                .AnyAsync(c => c.Id == shopDto.CategoryId);

            if (!categoryExists)
            {
                return BadRequest(new
                {
                    message = "The selected category does not exist."
                });
            }

            if (shopDto.MapNodeId.HasValue)
            {
                var mapNodeExists = await _context.MapNodes
                    .AnyAsync(m => m.Id == shopDto.MapNodeId.Value);

                if (!mapNodeExists)
                {
                    return BadRequest(new
                    {
                        message = "The selected map node does not exist."
                    });
                }
            }

            shop.Name = shopDto.Name;
            shop.Description = shopDto.Description;
            shop.ImageUrl = shopDto.ImageUrl;
            shop.UnitNumber = shopDto.UnitNumber;
            shop.FloorId = shopDto.FloorId;
            shop.CategoryId = shopDto.CategoryId;
            shop.MapNodeId = shopDto.MapNodeId;
            shop.OpenTime = shopDto.OpenTime;
            shop.CloseTime = shopDto.CloseTime;
            shop.HotlineNumber = shopDto.HotlineNumber;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                success = true,
                message = "Shop updated successfully.",
                shopId = shop.Id
            });
        }


    }
}
