namespace SmartJewelry.Web.ViewModels.Admin;

public class AuditLogListViewModel
{
    public List<ActivityLogViewModel> Logs { get; set; } = new();
    public int CurrentPage { get; set; } = 1;
    public int TotalPages { get; set; }
    public int TotalCount { get; set; }
    public string? EntityNameFilter { get; set; }
    public string? ActionTypeFilter { get; set; }
}

public class ActivityLogViewModel
{
    public int LogId { get; set; }
    public string EntityName { get; set; } = string.Empty;
    public int? EntityId { get; set; }
    public string ActionType { get; set; } = string.Empty;
    public string? Username { get; set; }
    public DateTime ActionTimestamp { get; set; }
    public string? OldValuesJson { get; set; }
    public string? NewValuesJson { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
}
