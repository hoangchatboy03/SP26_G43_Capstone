using System.ComponentModel.DataAnnotations;

namespace SmartJewelry.Web.ViewModels.Admin;

public class EditUserViewModel
{
    public int UserId { get; set; }

    [Required(ErrorMessage = "Tên đăng nhập là bắt buộc")]
    [StringLength(50, ErrorMessage = "Tên đăng nhập không được quá 50 ký tự")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email là bắt buộc")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vai trò là bắt buộc")]
    public string Role { get; set; } = string.Empty;

    public bool IsActive { get; set; }
    public bool EmailVerified { get; set; }

    // Optional password reset
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu phải có ít nhất 6 ký tự")]
    [DataType(DataType.Password)]
    public string? NewPassword { get; set; }

    [Compare("NewPassword", ErrorMessage = "Mật khẩu và xác nhận mật khẩu không khớp")]
    [DataType(DataType.Password)]
    public string? ConfirmNewPassword { get; set; }
}
