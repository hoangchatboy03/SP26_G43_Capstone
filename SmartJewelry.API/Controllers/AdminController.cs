using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartJewelry.API.Data;
using SmartJewelry.API.DTOs.Common;

namespace SmartJewelry.API.Controllers;

// Request models
public class UpdateUserRequest
{
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool EmailVerified { get; set; }
    public string? NewPassword { get; set; }
}

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "admin")]
public class AdminController : ControllerBase
{
    private readonly AiJgsmsFinalContext _context;
    private readonly ILogger<AdminController> _logger;

    public AdminController(AiJgsmsFinalContext context, ILogger<AdminController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // GET: api/admin/stats/total-users
    [HttpGet("stats/total-users")]
    public async Task<ActionResult<int>> GetTotalUsers()
    {
        try
        {
            var count = await _context.Users.CountAsync();
            return Ok(count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting total users count");
            return Ok(0);
        }
    }

    // GET: api/admin/stats/active-users
    [HttpGet("stats/active-users")]
    public async Task<ActionResult<int>> GetActiveUsers()
    {
        try
        {
            var count = await _context.Users.CountAsync(u => u.IsActive == true);
            return Ok(count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting active users count");
            return Ok(0);
        }
    }

    // GET: api/admin/stats/total-orders
    [HttpGet("stats/total-orders")]
    public async Task<ActionResult<int>> GetTotalOrders()
    {
        try
        {
            var count = await _context.Orders.CountAsync();
            return Ok(count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting total orders count");
            return Ok(0);
        }
    }

    // GET: api/admin/stats/recent-activities
    [HttpGet("stats/recent-activities")]
    public async Task<ActionResult<List<object>>> GetRecentActivities([FromQuery] int limit = 10)
    {
        try
        {
            var activities = await _context.ActivityLogs
                .OrderByDescending(a => a.ActionTimestamp)
                .Take(limit)
                .Select(a => new
                {
                    a.LogId,
                    a.EntityName,
                    a.EntityId,
                    a.ActionType,
                    Username = a.User != null ? a.User.Username : "System",
                    a.ActionTimestamp,
                    a.OldValuesJson,
                    a.NewValuesJson,
                    a.IpAddress,
                    a.UserAgent
                })
                .ToListAsync();

            return Ok(activities);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting recent activities");
            return Ok(new List<object>());
        }
    }

    // GET: api/admin/users
    [HttpGet("users")]
    public async Task<ActionResult<ApiResponse<object>>> GetUsers(
        [FromQuery] string? role = null,
        [FromQuery] bool? isActive = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        try
        {
            var query = _context.Users.AsQueryable();

            // Apply filters
            if (!string.IsNullOrEmpty(role))
            {
                query = query.Where(u => u.Role == role);
            }

            if (isActive.HasValue)
            {
                query = query.Where(u => u.IsActive == isActive);
            }

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            var users = await query
                .OrderByDescending(u => u.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(u => new
                {
                    u.UserId,
                    u.Username,
                    u.Email,
                    u.Role,
                    u.IsActive,
                    u.EmailVerified,
                    u.CreatedAt,
                    u.LastLogin
                })
                .ToListAsync();

            var result = new
            {
                Users = users,
                CurrentPage = page,
                TotalPages = totalPages,
                TotalCount = totalCount,
                SelectedRole = role,
                IsActiveFilter = isActive
            };

            return Ok(new ApiResponse<object>
            {
                Success = true,
                Data = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting users list");
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Không thể tải danh sách người dùng"
            });
        }
    }

    // GET: api/admin/users/{id}
    [HttpGet("users/{id}")]
    public async Task<ActionResult<ApiResponse<object>>> GetUser(int id)
    {
        try
        {
            var user = await _context.Users
                .Where(u => u.UserId == id)
                .Select(u => new
                {
                    u.UserId,
                    u.Username,
                    u.Email,
                    u.Role,
                    u.IsActive,
                    u.EmailVerified
                })
                .FirstOrDefaultAsync();

            if (user == null)
            {
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = "Không tìm thấy người dùng"
                });
            }

            return Ok(new ApiResponse<object>
            {
                Success = true,
                Data = user
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting user {UserId}", id);
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Không thể tải thông tin người dùng"
            });
        }
    }

    // PUT: api/admin/users/{id}
    [HttpPut("users/{id}")]
    public async Task<ActionResult<ApiResponse<object>>> UpdateUser(int id, [FromBody] UpdateUserRequest request)
    {
        try
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = "Không tìm thấy người dùng"
                });
            }

            // Get current logged-in user ID
            var currentUserIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
            if (currentUserIdClaim != null && int.TryParse(currentUserIdClaim.Value, out int currentUserId))
            {
                // Check if admin is trying to change their own role
                if (currentUserId == id && user.Role != request.Role)
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Bạn không thể thay đổi role của chính mình"
                    });
                }

                // Check if admin is trying to deactivate themselves
                if (currentUserId == id && !request.IsActive && user.IsActive == true)
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Bạn không thể khóa tài khoản của chính mình"
                    });
                }
            }

            // Update user properties
            user.Username = request.Username;
            user.Email = request.Email;
            user.Role = request.Role;
            user.IsActive = request.IsActive;
            user.EmailVerified = request.EmailVerified;
            user.UpdatedAt = DateTime.Now;

            // Update password if provided
            if (!string.IsNullOrEmpty(request.NewPassword))
            {
                user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
            }

            await _context.SaveChangesAsync();

            return Ok(new ApiResponse<object>
            {
                Success = true,
                Message = "Cập nhật người dùng thành công"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating user {UserId}", id);
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Không thể cập nhật người dùng"
            });
        }
    }

    // POST: api/admin/users/{id}/toggle-status
    [HttpPost("users/{id}/toggle-status")]
    public async Task<ActionResult<ApiResponse<object>>> ToggleUserStatus(int id)
    {
        try
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = "Không tìm thấy người dùng"
                });
            }

            // Get current logged-in user ID
            var currentUserIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
            if (currentUserIdClaim != null && int.TryParse(currentUserIdClaim.Value, out int currentUserId))
            {
                // Check if admin is trying to toggle their own status
                if (currentUserId == id)
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Bạn không thể khóa/mở khóa tài khoản của chính mình"
                    });
                }
            }

            user.IsActive = user.IsActive == true ? false : true;
            user.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            return Ok(new ApiResponse<object>
            {
                Success = true,
                Message = $"Đã {(user.IsActive == true ? "kích hoạt" : "khóa")} tài khoản thành công"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error toggling user status {UserId}", id);
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Không thể cập nhật trạng thái người dùng"
            });
        }
    }

    // GET: api/admin/system-config
    [HttpGet("system-config")]
    public async Task<ActionResult<ApiResponse<List<object>>>> GetSystemConfig()
    {
        try
        {
            var configs = await _context.SystemConfigs
                .OrderBy(c => c.ConfigType)
                .ThenBy(c => c.ConfigKey)
                .Select(c => new
                {
                    c.ConfigId,
                    c.ConfigKey,
                    c.ConfigValue,
                    c.ConfigType,
                    c.Description,
                    c.UpdatedAt,
                    UpdatedByUsername = c.UpdatedBy.HasValue && c.UpdatedByNavigation != null && c.UpdatedByNavigation.User != null
                        ? c.UpdatedByNavigation.User.Username 
                        : null
                })
                .ToListAsync();

            return Ok(new ApiResponse<List<object>>
            {
                Success = true,
                Data = configs.Cast<object>().ToList()
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting system config");
            return StatusCode(500, new ApiResponse<List<object>>
            {
                Success = false,
                Message = "Không thể tải cấu hình hệ thống"
            });
        }
    }

    // GET: api/admin/audit-logs
    [HttpGet("audit-logs")]
    public async Task<ActionResult<ApiResponse<object>>> GetAuditLogs(
        [FromQuery] string? entityName = null,
        [FromQuery] string? actionType = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        try
        {
            var query = _context.ActivityLogs.AsQueryable();

            // Apply filters
            if (!string.IsNullOrEmpty(entityName))
            {
                query = query.Where(a => a.EntityName == entityName);
            }

            if (!string.IsNullOrEmpty(actionType))
            {
                query = query.Where(a => a.ActionType == actionType);
            }

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            var logs = await query
                .OrderByDescending(a => a.ActionTimestamp)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(a => new
                {
                    a.LogId,
                    a.EntityName,
                    a.EntityId,
                    a.ActionType,
                    Username = a.User != null ? a.User.Username : "System",
                    a.ActionTimestamp,
                    a.OldValuesJson,
                    a.NewValuesJson,
                    a.IpAddress,
                    a.UserAgent
                })
                .ToListAsync();

            var result = new
            {
                Logs = logs,
                CurrentPage = page,
                TotalPages = totalPages,
                TotalCount = totalCount,
                EntityNameFilter = entityName,
                ActionTypeFilter = actionType
            };

            return Ok(new ApiResponse<object>
            {
                Success = true,
                Data = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting audit logs");
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Không thể tải audit logs"
            });
        }
    }
}
