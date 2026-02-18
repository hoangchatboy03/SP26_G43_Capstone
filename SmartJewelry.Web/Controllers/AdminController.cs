using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartJewelry.Web.ViewModels.Admin;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace SmartJewelry.Web.Controllers;

// Simple ApiResponse class for deserialization
public class ApiResponse<T>
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
    public List<string>? Errors { get; set; }
}

[Authorize(Roles = "admin")]
public class AdminController : Controller
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<AdminController> _logger;
    private readonly IConfiguration _configuration;

    public AdminController(
        IHttpClientFactory httpClientFactory,
        ILogger<AdminController> logger,
        IConfiguration configuration)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
        _configuration = configuration;
    }

    // GET: /Admin/Dashboard
    public async Task<IActionResult> Dashboard()
    {
        try
        {
            var client = _httpClientFactory.CreateClient("SmartJewelryAPI");
            var apiBaseUrl = _configuration["AppSettings:ApiBaseUrl"] ?? "http://localhost:5000";
            
            // Get token from claims
            var token = User.Claims.FirstOrDefault(c => c.Type == "AccessToken")?.Value;
            if (!string.IsNullOrEmpty(token))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            var dashboardData = new DashboardViewModel
            {
                TotalUsers = await GetTotalUsersAsync(client, apiBaseUrl),
                ActiveUsers = await GetActiveUsersAsync(client, apiBaseUrl),
                TotalOrders = await GetTotalOrdersAsync(client, apiBaseUrl),
                RecentActivities = await GetRecentActivitiesAsync(client, apiBaseUrl),
                MonthlyRevenue = await GetMonthlyRevenueAsync(client, apiBaseUrl),
                UsersByRole = await GetUsersByRoleAsync(client, apiBaseUrl),
                OrdersByStatus = await GetOrdersByStatusAsync(client, apiBaseUrl)
            };

            return View(dashboardData);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading admin dashboard");
            ViewData["ErrorMessage"] = "Không thể tải dữ liệu dashboard. Vui lòng thử lại sau.";
            return View(new DashboardViewModel());
        }
    }

    // GET: /Admin/Users
    public async Task<IActionResult> Users(string? role = null, bool? isActive = null, int page = 1, int pageSize = 20)
    {
        try
        {
            var client = _httpClientFactory.CreateClient("SmartJewelryAPI");
            var apiBaseUrl = _configuration["AppSettings:ApiBaseUrl"] ?? "http://localhost:5000";
            
            var token = User.Claims.FirstOrDefault(c => c.Type == "AccessToken")?.Value;
            if (!string.IsNullOrEmpty(token))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            var queryParams = new List<string>();
            if (!string.IsNullOrEmpty(role)) queryParams.Add($"role={role}");
            if (isActive.HasValue) queryParams.Add($"isActive={isActive.Value}");
            queryParams.Add($"page={page}");
            queryParams.Add($"pageSize={pageSize}");

            var queryString = queryParams.Any() ? "?" + string.Join("&", queryParams) : "";
            var response = await client.GetAsync($"admin/users{queryString}");

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var apiResponse = JsonSerializer.Deserialize<ApiResponse<object>>(content, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (apiResponse?.Success == true && apiResponse.Data != null)
                {
                    // Deserialize the Data property to UserListViewModel
                    var dataJson = JsonSerializer.Serialize(apiResponse.Data);
                    var result = JsonSerializer.Deserialize<UserListViewModel>(dataJson, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });
                    
                    return View(result ?? new UserListViewModel());
                }
            }

            ViewData["ErrorMessage"] = "Không thể tải danh sách người dùng.";
            return View(new UserListViewModel());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading users list");
            ViewData["ErrorMessage"] = "Đã xảy ra lỗi khi tải danh sách người dùng.";
            return View(new UserListViewModel());
        }
    }

    // GET: /Admin/CreateUser
    public IActionResult CreateUser()
    {
        // Clear any potential cached data
        ModelState.Clear();
        
        var model = new CreateUserViewModel
        {
            Username = string.Empty,
            Email = string.Empty,
            Role = string.Empty,
            Password = string.Empty,
            ConfirmPassword = string.Empty,
            IsActive = true,
            EmailVerified = false
        };
        
        return View(model);
    }

    // POST: /Admin/CreateUser
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateUser(CreateUserViewModel model)
    {
        if (!ModelState.IsValid)
        {
            // Clear sensitive data before returning
            model.Password = string.Empty;
            model.ConfirmPassword = string.Empty;
            return View(model);
        }

        try
        {
            var client = _httpClientFactory.CreateClient("SmartJewelryAPI");
            var apiBaseUrl = _configuration["AppSettings:ApiBaseUrl"] ?? "http://localhost:5000";
            
            var token = User.Claims.FirstOrDefault(c => c.Type == "AccessToken")?.Value;
            if (!string.IsNullOrEmpty(token))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            var json = JsonSerializer.Serialize(model);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            
            var response = await client.PostAsync("admin/users", content);

            if (response.IsSuccessStatusCode)
            {
                TempData["SuccessMessage"] = "Tạo người dùng mới thành công!";
                return RedirectToAction(nameof(Users));
            }

            var errorContent = await response.Content.ReadAsStringAsync();
            ViewData["ErrorMessage"] = $"Không thể tạo người dùng: {errorContent}";
            
            // Clear sensitive data before returning
            model.Password = string.Empty;
            model.ConfirmPassword = string.Empty;
            return View(model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating user");
            ViewData["ErrorMessage"] = "Đã xảy ra lỗi khi tạo người dùng.";
            
            // Clear sensitive data before returning
            model.Password = string.Empty;
            model.ConfirmPassword = string.Empty;
            return View(model);
        }
    }

    // GET: /Admin/EditUser/{id}
    public async Task<IActionResult> EditUser(int id)
    {
        try
        {
            var client = _httpClientFactory.CreateClient("SmartJewelryAPI");
            var apiBaseUrl = _configuration["AppSettings:ApiBaseUrl"] ?? "http://localhost:5000";
            
            var token = User.Claims.FirstOrDefault(c => c.Type == "AccessToken")?.Value;
            if (!string.IsNullOrEmpty(token))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            var response = await client.GetAsync($"admin/users/{id}");

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var apiResponse = JsonSerializer.Deserialize<ApiResponse<object>>(content, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (apiResponse?.Success == true && apiResponse.Data != null)
                {
                    // Deserialize the Data property to EditUserViewModel
                    var dataJson = JsonSerializer.Serialize(apiResponse.Data);
                    var user = JsonSerializer.Deserialize<EditUserViewModel>(dataJson, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                    return View(user);
                }
            }

            ViewData["ErrorMessage"] = "Không tìm thấy người dùng.";
            return RedirectToAction(nameof(Users));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading user for edit");
            ViewData["ErrorMessage"] = "Đã xảy ra lỗi khi tải thông tin người dùng.";
            return RedirectToAction(nameof(Users));
        }
    }

    // POST: /Admin/EditUser/{id}
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditUser(int id, EditUserViewModel model)
    {
        if (id != model.UserId)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var client = _httpClientFactory.CreateClient("SmartJewelryAPI");
            var apiBaseUrl = _configuration["AppSettings:ApiBaseUrl"] ?? "http://localhost:5000";
            
            var token = User.Claims.FirstOrDefault(c => c.Type == "AccessToken")?.Value;
            if (!string.IsNullOrEmpty(token))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            var json = JsonSerializer.Serialize(model);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            
            var response = await client.PutAsync($"admin/users/{id}", content);

            if (response.IsSuccessStatusCode)
            {
                TempData["SuccessMessage"] = "Cập nhật thông tin người dùng thành công!";
                return RedirectToAction(nameof(Users));
            }

            var errorContent = await response.Content.ReadAsStringAsync();
            ViewData["ErrorMessage"] = $"Không thể cập nhật người dùng: {errorContent}";
            return View(model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating user");
            ViewData["ErrorMessage"] = "Đã xảy ra lỗi khi cập nhật người dùng.";
            return View(model);
        }
    }

    // POST: /Admin/ToggleUserStatus/{id}
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleUserStatus(int id)
    {
        try
        {
            var client = _httpClientFactory.CreateClient("SmartJewelryAPI");
            var apiBaseUrl = _configuration["AppSettings:ApiBaseUrl"] ?? "http://localhost:5000";
            
            var token = User.Claims.FirstOrDefault(c => c.Type == "AccessToken")?.Value;
            if (!string.IsNullOrEmpty(token))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            var response = await client.PostAsync($"admin/users/{id}/toggle-status", null);

            if (response.IsSuccessStatusCode)
            {
                TempData["SuccessMessage"] = "Cập nhật trạng thái người dùng thành công!";
            }
            else
            {
                TempData["ErrorMessage"] = "Không thể cập nhật trạng thái người dùng.";
            }

            return RedirectToAction(nameof(Users));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error toggling user status");
            TempData["ErrorMessage"] = "Đã xảy ra lỗi khi cập nhật trạng thái.";
            return RedirectToAction(nameof(Users));
        }
    }

    // GET: /Admin/SystemConfig
    public async Task<IActionResult> SystemConfig()
    {
        try
        {
            var client = _httpClientFactory.CreateClient("SmartJewelryAPI");
            var apiBaseUrl = _configuration["AppSettings:ApiBaseUrl"] ?? "http://localhost:5000";
            
            var token = User.Claims.FirstOrDefault(c => c.Type == "AccessToken")?.Value;
            if (!string.IsNullOrEmpty(token))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            var response = await client.GetAsync("admin/system-config");

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var configs = JsonSerializer.Deserialize<List<SystemConfigViewModel>>(content, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                return View(configs ?? new List<SystemConfigViewModel>());
            }

            ViewData["ErrorMessage"] = "Không thể tải cấu hình hệ thống.";
            return View(new List<SystemConfigViewModel>());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading system config");
            ViewData["ErrorMessage"] = "Đã xảy ra lỗi khi tải cấu hình hệ thống.";
            return View(new List<SystemConfigViewModel>());
        }
    }

    // GET: /Admin/AuditLogs
    public async Task<IActionResult> AuditLogs(string? entityName = null, string? actionType = null, int page = 1, int pageSize = 50)
    {
        try
        {
            var client = _httpClientFactory.CreateClient("SmartJewelryAPI");
            var apiBaseUrl = _configuration["AppSettings:ApiBaseUrl"] ?? "http://localhost:5000";
            
            var token = User.Claims.FirstOrDefault(c => c.Type == "AccessToken")?.Value;
            if (!string.IsNullOrEmpty(token))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            var queryParams = new List<string>();
            if (!string.IsNullOrEmpty(entityName)) queryParams.Add($"entityName={entityName}");
            if (!string.IsNullOrEmpty(actionType)) queryParams.Add($"actionType={actionType}");
            queryParams.Add($"page={page}");
            queryParams.Add($"pageSize={pageSize}");

            var queryString = queryParams.Any() ? "?" + string.Join("&", queryParams) : "";
            var response = await client.GetAsync($"admin/audit-logs{queryString}");

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<AuditLogListViewModel>(content, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                return View(result ?? new AuditLogListViewModel());
            }

            ViewData["ErrorMessage"] = "Không thể tải audit logs.";
            return View(new AuditLogListViewModel());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading audit logs");
            ViewData["ErrorMessage"] = "Đã xảy ra lỗi khi tải audit logs.";
            return View(new AuditLogListViewModel());
        }
    }

    // Helper methods
    private async Task<int> GetTotalUsersAsync(HttpClient client, string apiBaseUrl)
    {
        try
        {
            var response = await client.GetAsync("admin/stats/total-users");
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<int>(content);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting total users count");
        }
        return 0;
    }

    private async Task<int> GetActiveUsersAsync(HttpClient client, string apiBaseUrl)
    {
        try
        {
            var response = await client.GetAsync("admin/stats/active-users");
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<int>(content);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting active users count");
        }
        return 0;
    }

    private async Task<int> GetTotalOrdersAsync(HttpClient client, string apiBaseUrl)
    {
        try
        {
            var response = await client.GetAsync("admin/stats/total-orders");
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<int>(content);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting total orders count");
        }
        return 0;
    }

    private async Task<List<ActivityLogViewModel>> GetRecentActivitiesAsync(HttpClient client, string apiBaseUrl)
    {
        try
        {
            var response = await client.GetAsync("admin/stats/recent-activities?limit=10");
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<List<ActivityLogViewModel>>(content, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                }) ?? new List<ActivityLogViewModel>();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting recent activities");
        }
        return new List<ActivityLogViewModel>();
    }

    private async Task<List<MonthlyRevenueData>> GetMonthlyRevenueAsync(HttpClient client, string apiBaseUrl)
    {
        try
        {
            var response = await client.GetAsync("admin/stats/monthly-revenue");
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<List<MonthlyRevenueData>>(content, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                }) ?? new List<MonthlyRevenueData>();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting monthly revenue");
        }
        
        // Fallback to sample data if API not available
        return GenerateSampleMonthlyRevenue();
    }

    private async Task<Dictionary<string, int>> GetUsersByRoleAsync(HttpClient client, string apiBaseUrl)
    {
        try
        {
            var response = await client.GetAsync("admin/stats/users-by-role");
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<Dictionary<string, int>>(content, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                }) ?? new Dictionary<string, int>();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting users by role");
        }
        
        // Fallback to sample data if API not available
        return GenerateSampleUsersByRole();
    }

    private async Task<Dictionary<string, int>> GetOrdersByStatusAsync(HttpClient client, string apiBaseUrl)
    {
        try
        {
            var response = await client.GetAsync("admin/stats/orders-by-status");
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<Dictionary<string, int>>(content, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                }) ?? new Dictionary<string, int>();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting orders by status");
        }
        
        // Fallback to sample data if API not available
        return GenerateSampleOrdersByStatus();
    }

    // Sample data generators (temporary until API endpoints are created)
    private List<MonthlyRevenueData> GenerateSampleMonthlyRevenue()
    {
        var random = new Random();
        var months = new[] { "Tháng 1", "Tháng 2", "Tháng 3", "Tháng 4", "Tháng 5", "Tháng 6", 
                            "Tháng 7", "Tháng 8", "Tháng 9", "Tháng 10", "Tháng 11", "Tháng 12" };
        
        return months.Select((month, index) => new MonthlyRevenueData
        {
            Month = month,
            Revenue = 40 + (index * 5) + random.Next(-5, 10) // Tăng dần với chút biến động
        }).ToList();
    }

    private Dictionary<string, int> GenerateSampleUsersByRole()
    {
        return new Dictionary<string, int>
        {
            { "Khách hàng", 150 },
            { "Nhân viên bán hàng", 25 },
            { "Quản lý kho", 12 },
            { "Quản lý cửa hàng", 8 },
            { "Admin", 5 },
            { "Content Creator", 10 }
        };
    }

    private Dictionary<string, int> GenerateSampleOrdersByStatus()
    {
        return new Dictionary<string, int>
        {
            { "Chờ xử lý", 25 },
            { "Đang xử lý", 35 },
            { "Đang giao", 18 },
            { "Hoàn thành", 120 },
            { "Đã hủy", 8 }
        };
    }
}
