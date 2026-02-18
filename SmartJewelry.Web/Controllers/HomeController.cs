using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SmartJewelry.Web.Controllers;

// Guest có thể vào xem, chỉ khi mua hàng mới cần đăng nhập
public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;

    public HomeController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    // GET: /Home/Index - Trang home cho tất cả mọi người
    public IActionResult Index(bool? preview = null)
    {
        // If user is logged in and is admin, redirect to admin dashboard
        // Unless they explicitly want to preview the website (preview=true)
        if (User.Identity?.IsAuthenticated == true && preview != true)
        {
            var userRole = User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.Role)?.Value;
            if (userRole == "admin")
            {
                return RedirectToAction("Dashboard", "Admin");
            }
        }
        
        return View();
    }
}
