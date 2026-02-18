using System.ComponentModel.DataAnnotations;

namespace SmartJewelry.Web.ViewModels.Admin;

public class SystemConfigViewModel
{
    public int ConfigId { get; set; }

    [Required]
    public string ConfigKey { get; set; } = string.Empty;

    [Required]
    public string ConfigValue { get; set; } = string.Empty;

    [Required]
    public string ConfigType { get; set; } = string.Empty;

    public string? Description { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedByUsername { get; set; }
}
