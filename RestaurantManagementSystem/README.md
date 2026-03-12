# HỆ THỐNG QUẢN LÝ NHÀ HÀNG
## Restaurant Management System

### Thông tin đề tài
- **Sinh viên**: Nguyễn Văn Tú
- **Mã SV**: 21012098
- **Lớp**: K15-CNTT4
- **Ngành**: Công nghệ thông tin
- **Khóa**: 2021-2025

### Mô tả dự án
Hệ thống website quản lý nhà hàng hỗ trợ tự động hóa quy trình, bao gồm:
- Quản lý người dùng, danh mục, sản phẩm
- Quản lý đặt bàn, đơn hàng, hóa đơn
- Dashboard thống kê theo thời gian thực
- Gửi email tự động

### Công nghệ sử dụng
- **Backend**: ASP.NET MVC 5, C#
- **Database**: SQL Server, Entity Framework 6
- **Frontend**: HTML5, CSS3, Bootstrap, jQuery
- **Email**: SMTP (Gmail)

### Cấu trúc dự án

```
RestaurantManagementSystem/
├── Controllers/          # Xử lý logic nghiệp vụ
├── Models/              # Models và Database Context
│   ├── Entities/        # Các entity classes
│   ├── Enums/          # Enumerations
│   ├── ViewModels/     # View models
│   └── ApplicationDbContext.cs
├── Services/           # Business logic layer
├── Repositories/       # Data access layer
├── Helpers/           # Utility classes
├── Views/             # Giao diện người dùng
├── Content/           # CSS, Images
└── Scripts/           # JavaScript files
```

### Các bước cài đặt

#### 1. Yêu cầu hệ thống
- Visual Studio 2019 trở lên
- SQL Server 2016 trở lên
- .NET Framework 4.7.2 trở lên

#### 2. Cài đặt NuGet Packages
Mở Package Manager Console và chạy:

```powershell
# Entity Framework
Install-Package EntityFramework -Version 6.4.4

# ASP.NET MVC
Install-Package Microsoft.AspNet.Mvc -Version 5.2.7

# Bootstrap
Install-Package bootstrap -Version 5.3.0

# jQuery
Install-Package jQuery -Version 3.6.0

# Newtonsoft.Json
Install-Package Newtonsoft.Json -Version 13.0.1
```

#### 3. Cấu hình Database

**3.1. Cập nhật Connection String trong Web.config:**
```xml
<connectionStrings>
  <add name="DefaultConnection" 
       connectionString="Data Source=YOUR_SERVER_NAME;Initial Catalog=RestaurantDB;Integrated Security=True;MultipleActiveResultSets=True" 
       providerName="System.Data.SqlClient" />
</connectionStrings>
```

**3.2. Tạo Database bằng Code First Migration:**

Mở Package Manager Console và chạy:
```powershell
# Enable Migrations
Enable-Migrations

# Tạo migration đầu tiên
Add-Migration InitialCreate

# Cập nhật database
Update-Database
```

#### 4. Cấu hình Email (Gmail)

**4.1. Tạo App Password cho Gmail:**
- Truy cập: https://myaccount.google.com/security
- Bật "2-Step Verification"
- Tạo "App Password"

**4.2. Cập nhật trong Web.config:**
```xml
<appSettings>
  <add key="SmtpUsername" value="your-email@gmail.com" />
  <add key="SmtpPassword" value="your-app-password" />
  <add key="FromEmail" value="your-email@gmail.com" />
</appSettings>
```

#### 5. Chạy ứng dụng
- Nhấn F5 hoặc click "Start" trong Visual Studio
- Ứng dụng sẽ chạy tại: http://localhost:port

### Tài khoản mặc định (sau khi seed data)

**Admin:**
- Email: admin@restaurant.com
- Password: Admin@123

**Manager:**
- Email: manager@restaurant.com
- Password: Manager@123

**Customer:**
- Email: customer@restaurant.com
- Password: Customer@123

### Chức năng chính

#### A. Phía người dùng (Customer)
1. **Trang chủ**: Hiển thị thông tin nhà hàng, món ăn nổi bật
2. **Danh mục món ăn**: Xem danh sách món ăn theo danh mục
3. **Giỏ hàng**: Thêm, xóa, cập nhật món ăn
4. **Đặt bàn**: Đặt bàn trước
5. **Tài khoản**: Đăng ký, đăng nhập, quản lý thông tin cá nhân

#### B. Phía quản trị (Admin/Manager)
1. **Dashboard**: Thống kê tổng quan
2. **Quản lý người dùng**: CRUD người dùng
3. **Quản lý danh mục**: CRUD danh mục món ăn
4. **Quản lý sản phẩm**: CRUD sản phẩm/món ăn
5. **Quản lý bàn**: CRUD bàn ăn
6. **Quản lý đặt bàn**: Xử lý đặt bàn
7. **Quản lý đơn hàng**: Xử lý đơn hàng
8. **Quản lý hóa đơn**: Tạo và quản lý hóa đơn

### Các bước tiếp theo cần làm

1. **Tạo Controllers**
   - AccountController
   - CategoriesController
   - ProductsController
   - TablesController
   - ReservationsController
   - OrdersController
   - BillingController
   - AdminController

2. **Tạo Services**
   - UserService
   - ReservationService
   - OrderService
   - BillingService

3. **Tạo Repositories**
   - UserRepository
   - ProductRepository
   - OrderRepository

4. **Tạo Views**
   - Layout chung
   - Views cho từng controller
   - Partial views

5. **Tạo JavaScript**
   - cart.js (giỏ hàng)
   - reservation.js (đặt bàn)
   - dashboard.js (thống kê)

6. **Seed Data**
   - Tạo dữ liệu mẫu cho testing

7. **Testing**
   - Kiểm tra các chức năng
   - Fix bugs

### Tài liệu tham khảo
- ASP.NET MVC: https://docs.microsoft.com/en-us/aspnet/mvc/
- Entity Framework: https://docs.microsoft.com/en-us/ef/
- Bootstrap: https://getbootstrap.com/
- jQuery: https://jquery.com/

### Liên hệ
- Email: nguyenvantu@example.com
- GitHub: https://github.com/nguyenvantu

---
**Lưu ý**: Đây là phiên bản khởi đầu của dự án. Các chức năng sẽ được bổ sung dần trong quá trình phát triển.