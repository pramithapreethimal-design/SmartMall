using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartMall.Admin.API.Data;
using SmartMall.Admin.API.DTOs.AuditLogs;

namespace SmartMall.Admin.API.Controllers
{
    [ApiController]
    [Route("api/audit-logs")]
    [Authorize(Policy = "Permission:audit.view")]
    public class AuditLogsController : ControllerBase
    {
        private readonly AdminDbContext _context;

        public AuditLogsController(AdminDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAuditLogs(
    [FromQuery] AuditLogQueryDto query)
        {
            if (query.FromDate.HasValue &&
                query.ToDate.HasValue &&
                query.FromDate > query.ToDate)
            {
                return BadRequest(new
                {
                    message = "FromDate cannot be later than ToDate."
                });
            }

            var logsQuery = _context.AdminAuditLogs
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(query.AdminUserId))
            {
                logsQuery = logsQuery.Where(
                    log => log.AdminUserId == query.AdminUserId);
            }

            if (!string.IsNullOrWhiteSpace(query.Action))
            {
                logsQuery = logsQuery.Where(
                    log => log.Action == query.Action);
            }

            if (query.FromDate.HasValue)
            {
                logsQuery = logsQuery.Where(
                    log => log.CreatedAt >= query.FromDate.Value);
            }

            if (query.ToDate.HasValue)
            {
                logsQuery = logsQuery.Where(
                    log => log.CreatedAt <= query.ToDate.Value);
            }

            var totalRecords = await logsQuery.CountAsync();

            var logs = await logsQuery
                .OrderByDescending(log => log.CreatedAt)
                .ThenByDescending(log => log.Id)
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .GroupJoin(
                    _context.Users,
                    log => log.AdminUserId,
                    user => user.Id,
                    (log, users) => new { log, users })
                .SelectMany(
                    x => x.users.DefaultIfEmpty(),
                    (x, user) => new AuditLogResponseDto
                    {
                        Id = x.log.Id,
                        AdminUserId = x.log.AdminUserId,
                        AdminName = user != null
                            ? user.FullName
                            : "Unknown Admin",
                        Action = x.log.Action,
                        EntityType = x.log.EntityType,
                        EntityId = x.log.EntityId,
                        Details = x.log.Details,
                        IpAddress = x.log.IpAddress,
                        CreatedAt = x.log.CreatedAt
                    })
                .ToListAsync();

            var response = new AuditLogPagedResponseDto
            {
                Page = query.Page,
                PageSize = query.PageSize,
                TotalRecords = totalRecords,
                TotalPages = (int)Math.Ceiling(
                    totalRecords / (double)query.PageSize),
                Logs = logs
            };

            return Ok(response);
        }
    }
}