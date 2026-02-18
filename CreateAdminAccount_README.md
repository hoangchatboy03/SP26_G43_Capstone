# Hướng dẫn tạo tài khoản Admin

## Cách 1: Chạy SQL Script (Khuyến nghị)

### Bước 1: Mở SQL Server Management Studio (SSMS)
1. Kết nối đến SQL Server của bạn
2. Chọn database Smart Jewelry

### Bước 2: Chạy script
1. Mở file: `SmartJewelry.Web/SQL/CreateAdminAccount.sql`
2. Nhấn F5 hoặc Execute
3. Kiểm tra kết quả

### Thông tin đăng nhập:
```
Email: admin@smartjewelry.com
Password: Admin@123
```

## Cách 2: Tạo Admin qua C# Code (Tạm thời)

Nếu bạn muốn tạo qua code, thêm đoạn code này vào Program.cs (xóa sau khi tạo xong):

```csharp
// Thêm vào trước app.Run();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AiJgsmsFinalContext>();
    
    if (!context.Users.Any(u => u.Email == "admin@smartjewelry.com"))
    {
        var adminUser = new User
        {
            Username = "admin",
            Email = "admin@smartjewelry.com",
            Role = "Admin",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
            CreatedAt = DateTime.Now,
            UpdatedAt = DateTime.Now,
            IsActive = true,
            EmailVerified = true
        };
        
        context.Users.Add(adminUser);
        context.SaveChanges();
        
        var admin = new Admin
        {
            UserId = adminUser.UserId,
            PermissionLevel = "SuperAdmin"
        };
        
        context.Admins.Add(admin);
        context.SaveChanges();
        
        Console.WriteLine("Admin account created!");
    }
}
```

## Cách 3: Insert thủ công qua SQL

```sql
-- Tạo User
INSERT INTO [User] (Username, Email, Role, PasswordHash, CreatedAt, UpdatedAt, IsActive, EmailVerified)
VALUES ('admin', 'admin@smartjewelry.com', 'Admin', 
        '$2a$11$8Z2HqhgYW.XOQz5eGJ5rYuO6KZqF7YVGxN5YdLx5K0KjM8vE7jR9O',
        GETDATE(), GETDATE(), 1, 1);

-- Lấy UserId vừa tạo và tạo Admin record
DECLARE @UserId INT = SCOPE_IDENTITY();
INSERT INTO [Admin] (UserId, PermissionLevel) VALUES (@UserId, 'SuperAdmin');
```

## Tài khoản test đã tạo sẵn:

| Role | Email | Password |
|------|-------|----------|
| Admin | admin@smartjewelry.com | Admin@123 |
| Store Manager | manager@smartjewelry.com | Admin@123 |
| Sales Staff | sales@smartjewelry.com | Admin@123 |
| Inventory Manager | inventory@smartjewelry.com | Admin@123 |
| Content Creator | content@smartjewelry.com | Admin@123 |

## Lưu ý bảo mật:
- ⚠️ **Đổi mật khẩu ngay sau khi đăng nhập lần đầu**
- ⚠️ Không dùng mật khẩu mặc định trong production
- ⚠️ Xóa các tài khoản test không cần thiết

## Troubleshooting:

### Lỗi: "Cannot insert duplicate key"
→ Tài khoản đã tồn tại. Sử dụng query sau để reset:
```sql
DELETE FROM [Admin] WHERE UserId IN (SELECT UserId FROM [User] WHERE Email = 'admin@smartjewelry.com');
DELETE FROM [User] WHERE Email = 'admin@smartjewelry.com';
```

### Password không đúng
→ Password hash trong script là: `Admin@123`
→ Nếu vẫn không đăng nhập được, tạo hash mới:
1. Vào trang Register
2. Đăng ký tài khoản mới
3. Copy PasswordHash từ database
4. Update vào tài khoản admin
