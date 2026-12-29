
using Microsoft.EntityFrameworkCore;
using SmartMall.API.Data;
using SmartMall.API.DTOs;
using SmartMall.API.Models;

namespace SmartMall.API.Services;

public class SearchService
{
    private readonly AppDbContext _db;

    public SearchService(AppDbContext db)
    {
        _db = db;
    }

    // ============================================================
    // MAIN SEARCH
    // Searches all categories or one selected category
    // ============================================================

    public async Task<List<SearchResultDto>> SearchAsync(
        string query,
        string? category = null)
    {
        query = query.Trim();

        if (string.IsNullOrWhiteSpace(query))
            return new List<SearchResultDto>();

        var pattern = $"%{EscapeLike(query)}%";

        var floors = await _db.Floors
            .AsNoTracking()
            .ToDictionaryAsync(f => f.Id, f => f.Name);

        var categories = await _db.Categories
            .AsNoTracking()
            .ToDictionaryAsync(c => c.Id, c => c.Name);

        // Find category IDs matching the search query
        var matchedCategoryIds = categories
            .Where(c => c.Value.Contains(
                query,
                StringComparison.OrdinalIgnoreCase))
            .Select(c => c.Key)
            .ToList();

        var lookup = new Lookup(floors, categories);

        var results = new List<SearchResultDto>();

        // Search each category sequentially
        if (Wants(category, "Shop"))
        {
            results.AddRange(
                await SearchShopsAsync(pattern, matchedCategoryIds, lookup));
        }

        if (Wants(category, "Food"))
        {
            results.AddRange(
                await SearchFoodAsync(pattern, matchedCategoryIds, lookup));
        }

        if (Wants(category, "Entertainment"))
        {
            results.AddRange(
                await SearchEntertainmentAsync(pattern, matchedCategoryIds, lookup));
        }

        if (Wants(category, "Facility"))
        {
            results.AddRange(
                await SearchFacilitiesAsync(pattern, lookup));
        }

        if (Wants(category, "Parking"))
        {
            results.AddRange(
                await SearchParkingAsync(query, pattern));
        }

        // Starts-with matches appear first
        return results
            .OrderByDescending(r =>
                r.Name.StartsWith(query, StringComparison.OrdinalIgnoreCase))
            .ThenBy(r => r.Name)
            .Take(40)
            .ToList();
    }


    // ============================================================
    // AUTOCOMPLETE SUGGESTIONS
    // Called while the user is typing
    // ============================================================

    public async Task<List<SearchSuggestionDto>> GetSuggestionsAsync(
        string query)
    {
        query = query.Trim();

        // Wait until user types at least 2 characters
        if (query.Length < 2)
            return new List<SearchSuggestionDto>();

        var pattern = $"%{EscapeLike(query)}%";

        // Load category names
        var categories = await _db.Categories
            .AsNoTracking()
            .ToDictionaryAsync(c => c.Id, c => c.Name);

        // Find category IDs matching the query
        var matchedCategoryIds = categories
            .Where(c => c.Value.Contains(
                query,
                StringComparison.OrdinalIgnoreCase))
            .Select(c => c.Key)
            .ToList();

        var suggestions = new List<SearchSuggestionDto>();


        // --------------------------------------------------------
        // 1. SHOPS
        // --------------------------------------------------------

        var shops = await _db.Shops
            .AsNoTracking()
            .Where(s =>
                EF.Functions.ILike(s.Name, pattern) ||
                EF.Functions.ILike(s.Description ?? "", pattern) ||
                matchedCategoryIds.Contains(s.CategoryId))
            .Select(s => new
            {
                s.Name,
                s.CategoryId
            })
            .Take(10)
            .ToListAsync();

        suggestions.AddRange(shops.Select(s =>
            new SearchSuggestionDto
            {
                Text = s.Name,
                Category = "Shop",
                Detail = GetCategoryName(categories, s.CategoryId)
                          ?? "Shop"
            }));


        // --------------------------------------------------------
        // 2. FOOD & DINING
        // --------------------------------------------------------

        var food = await _db.FoodDining
            .AsNoTracking()
            .Where(f =>
                EF.Functions.ILike(f.Name, pattern) ||
                EF.Functions.ILike(f.Description ?? "", pattern) ||
                matchedCategoryIds.Contains(f.CategoryId))
            .Select(f => new
            {
                f.Name,
                f.CategoryId
            })
            .Take(10)
            .ToListAsync();

        suggestions.AddRange(food.Select(f =>
            new SearchSuggestionDto
            {
                Text = f.Name,
                Category = "Food",
                Detail = GetCategoryName(categories, f.CategoryId)
                          ?? "Food & Dining"
            }));


        // --------------------------------------------------------
        // 3. ENTERTAINMENT
        // --------------------------------------------------------

        var entertainment = await _db.Entertainment
            .AsNoTracking()
            .Where(e =>
                EF.Functions.ILike(e.Name, pattern) ||
                EF.Functions.ILike(e.Description ?? "", pattern) ||
                (e.CategoryId.HasValue &&
                matchedCategoryIds.Contains(e.CategoryId.Value)))
            .Select(e => new
            {
                e.Name,
                e.CategoryId
            })
            .Take(10)
            .ToListAsync();

        suggestions.AddRange(entertainment.Select(e =>
            new SearchSuggestionDto
            {
                Text = e.Name,
                Category = "Entertainment",
                Detail = GetCategoryName(categories, e.CategoryId)
                          ?? "Entertainment"
            }));


        // --------------------------------------------------------
        // 4. FACILITIES & SERVICES
        // --------------------------------------------------------

        var facilities = await _db.Facilities
            .AsNoTracking()
            .Where(f =>
                EF.Functions.ILike(f.Name, pattern) ||
                EF.Functions.ILike(f.Description ?? "", pattern) ||
                EF.Functions.ILike(f.LocationText ?? "", pattern))
            .Select(f => new
            {
                f.Name,
                f.LocationText
            })
            .Take(10)
            .ToListAsync();

        suggestions.AddRange(facilities.Select(f =>
            new SearchSuggestionDto
            {
                Text = f.Name,
                Category = "Facility",
                Detail = f.LocationText ?? "Facilities & Services"
            }));


        // --------------------------------------------------------
        // 5. PARKING
        // --------------------------------------------------------

        var parkingWords = new[]
        {
            "park",
            "parking",
            "car",
            "vehicle",
            "bike",
            "slot",
            "rate",
            "price"
        };

        bool isParkingQuery = parkingWords.Any(w =>
            w.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            query.Contains(w, StringComparison.OrdinalIgnoreCase));

        if (isParkingQuery)
        {
            suggestions.Add(new SearchSuggestionDto
            {
                Text = "Parking Information",
                Category = "Parking",
                Detail = "Parking floors and vehicle rates"
            });
        }


        // --------------------------------------------------------
        // REMOVE DUPLICATES AND SORT
        // --------------------------------------------------------

        return suggestions
            .GroupBy(s =>
                $"{s.Category}|{s.Text}".ToLowerInvariant())
            .Select(g => g.First())
            .OrderByDescending(s =>
                s.Text.StartsWith(
                    query,
                    StringComparison.OrdinalIgnoreCase))
            .ThenBy(s => s.Text)
            .Take(10)
            .ToList();
    }


    // ============================================================
    // SHOPS & STORES
    // ============================================================

    private async Task<List<SearchResultDto>> SearchShopsAsync(
        string pattern,
        List<int> categoryIds,
        Lookup lookup)
    {
        var rows = await _db.Shops
            .AsNoTracking()
            .Where(s =>
                EF.Functions.ILike(s.Name, pattern) ||
                EF.Functions.ILike(s.Description ?? "", pattern) ||
                EF.Functions.ILike(s.UnitNumber ?? "", pattern) ||
                categoryIds.Contains(s.CategoryId))
            .Take(20)
            .ToListAsync();

        return rows.Select(s => new SearchResultDto
        {
            Id = s.Id,
            Name = s.Name,
            Category = "Shop",
            Detail = lookup.CategoryName(s.CategoryId),
            FloorName = lookup.FloorName(s.FloorId),
            UnitNumber = s.UnitNumber,
            ImageUrl = s.ImageUrl,
            MapNodeId = s.MapNodeId
        }).ToList();
    }


    // ============================================================
    // FOOD & DINING
    // ============================================================

    private async Task<List<SearchResultDto>> SearchFoodAsync(
        string pattern,
        List<int> categoryIds,
        Lookup lookup)
    {
        var rows = await _db.FoodDining
            .AsNoTracking()
            .Where(f =>
                EF.Functions.ILike(f.Name, pattern) ||
                EF.Functions.ILike(f.Description ?? "", pattern) ||
                EF.Functions.ILike(f.UnitNumber ?? "", pattern) ||
                categoryIds.Contains(f.CategoryId))
            .Take(20)
            .ToListAsync();

        return rows.Select(f => new SearchResultDto
        {
            Id = f.Id,
            Name = f.Name,
            Category = "Food",
            Detail = lookup.CategoryName(f.CategoryId),
            FloorName = lookup.FloorName(f.FloorId),
            UnitNumber = f.UnitNumber,
            ImageUrl = f.ImageUrl,
            MapNodeId = f.MapNodeId
        }).ToList();
    }


    // ============================================================
    // ENTERTAINMENT & EVENTS
    // ============================================================

    private async Task<List<SearchResultDto>> SearchEntertainmentAsync(
        string pattern,
        List<int> categoryIds,
        Lookup lookup)
    {
        var rows = await _db.Entertainment
            .AsNoTracking()
            .Where(e =>
                EF.Functions.ILike(e.Name, pattern) ||
                EF.Functions.ILike(e.Description ?? "", pattern) ||
                EF.Functions.ILike(e.UnitNumber ?? "", pattern) ||
                (e.CategoryId.HasValue &&
                categoryIds.Contains(e.CategoryId.Value)))
            .Take(20)
            .ToListAsync();

        return rows.Select(e => new SearchResultDto
        {
            Id = e.Id,
            Name = e.Name,
            Category = "Entertainment",
            Detail = lookup.CategoryName(e.CategoryId),
            FloorName = lookup.FloorName(e.FloorId),
            UnitNumber = e.UnitNumber,
            ImageUrl = e.ImageUrl,
            MapNodeId = e.MapNodeId
        }).ToList();
    }


    // ============================================================
    // FACILITIES & SERVICES
    // ============================================================

    private async Task<List<SearchResultDto>> SearchFacilitiesAsync(
        string pattern,
        Lookup lookup)
    {
        var rows = await _db.Facilities
            .AsNoTracking()
            .Where(f =>
                EF.Functions.ILike(f.Name, pattern) ||
                EF.Functions.ILike(f.Description ?? "", pattern) ||
                EF.Functions.ILike(f.LocationText ?? "", pattern))
            .Take(20)
            .ToListAsync();

        return rows.Select(f => new SearchResultDto
        {
            Id = f.Id,
            Name = f.Name,
            Category = "Facility",
            Detail = f.LocationText,
            FloorName = lookup.FloorName(f.FloorId),
            ImageUrl = f.IconUrl,
            MapNodeId = f.MapNodeId
        }).ToList();
    }


    // ============================================================
    // PARKING INFORMATION
    // ============================================================

    private async Task<List<SearchResultDto>> SearchParkingAsync(
        string query,
        string pattern)
    {
        var parkingWords = new[]
        {
            "park",
            "parking",
            "car",
            "vehicle",
            "bike",
            "slot",
            "rate",
            "price"
        };

        bool isParkingQuery = parkingWords.Any(w =>
            w.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            query.Contains(w, StringComparison.OrdinalIgnoreCase));

        var results = new List<SearchResultDto>();

        var floors = await _db.ParkingFloors
            .AsNoTracking()
            .Where(p =>
                isParkingQuery ||
                EF.Functions.ILike(p.Name, pattern))
            .ToListAsync();

        results.AddRange(floors.Select(p =>
            new SearchResultDto
            {
                Id = p.Id,
                Name = p.Name,
                Category = "Parking",
                Detail = "Parking floor"
            }));

        if (isParkingQuery)
        {
            var rates = await _db.ParkingRates
                .AsNoTracking()
                .ToListAsync();

            results.AddRange(rates.Select(r =>
                new SearchResultDto
                {
                    Id = (int)r.Id,
                    Name = $"Parking rate - {r.RateName}",
                    Category = "Parking",
                    Detail = $"{r.HourlyRate:0.00} per hour"
                }));
            results.AddRange(rates
    .Where(r => r.IsActive)
    .Select(r =>
        new SearchResultDto
        {
            Id = (int)r.Id,
            Name = $"Parking rate - {r.RateName}",
            Category = "Parking",
            Detail = $"{r.HourlyRate:0.00} per hour"
        }));
        }

        return results;
    }


    // ============================================================
    // HELPER METHODS
    // ============================================================

    private static bool Wants(string? selected, string category)
    {
        return string.IsNullOrWhiteSpace(selected) ||
               string.Equals(
                   selected,
                   category,
                   StringComparison.OrdinalIgnoreCase);
    }

    private static string EscapeLike(string value)
    {
        return value.Replace("\\", "\\\\")
                    .Replace("%", "\\%")
                    .Replace("_", "\\_");
    }

    // Safely get category name using int CategoryId

    private static string? GetCategoryName(
        Dictionary<int, string> categories,
        int? categoryId)
    {
        if (categoryId.HasValue &&
            categories.TryGetValue(categoryId.Value, out var categoryName))
        {
            return categoryName;
        }

        return null;
    }



    // ============================================================
    // LOOKUP CLASS
    // ============================================================

    private sealed class Lookup
    {
        private readonly Dictionary<int, string> _floors;
        private readonly Dictionary<int, string> _categories;

        public Lookup(
            Dictionary<int, string> floors,
            Dictionary<int, string> categories)
        {
            _floors = floors;
            _categories = categories;
        }

        public string? FloorName(int? floorId)
        {
            if (floorId.HasValue &&
                _floors.TryGetValue(floorId.Value, out var floorName))
            {
                return floorName;
            }

            return null;
        }


        public string? CategoryName(int? categoryId)
        {
            if (categoryId.HasValue &&
                _categories.TryGetValue(categoryId.Value, out var categoryName))
            {
                return categoryName;
            }

            return null;
        }

    }
}
