namespace SmartJewelry.Web.ViewModels.Admin;

public class DashboardViewModel
{
    public int TotalUsers { get; set; }
    public int ActiveUsers { get; set; }
    public int TotalOrders { get; set; }
    public decimal TotalRevenue { get; set; }
    public List<ActivityLogViewModel> RecentActivities { get; set; } = new();
    public List<OrderStatViewModel> RecentOrders { get; set; } = new();
    
    // Chart data
    public List<MonthlyRevenueData> MonthlyRevenue { get; set; } = new();
    public Dictionary<string, int> UsersByRole { get; set; } = new();
    public Dictionary<string, int> OrdersByStatus { get; set; } = new();
}

public class MonthlyRevenueData
{
    public string Month { get; set; } = string.Empty;
    public decimal Revenue { get; set; }
}

public class OrderStatViewModel
{
    public int OrderId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
