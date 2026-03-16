namespace RestaurantManagementSystem.Migrations
{
    using RestaurantManagementSystem.Models;
    using RestaurantManagementSystem.Models.Entities;
    using RestaurantManagementSystem.Models;
    using System;
    using System.Collections.Generic;
    using System.Data.Entity;
    using System.Data.Entity.Migrations;
    using System.Linq;

    internal sealed class Configuration : DbMigrationsConfiguration<ApplicationDbContext>
    {
        public Configuration()
        {
            AutomaticMigrationsEnabled = false;
        }

        protected override void Seed(ApplicationDbContext context)
        {
            SeedUsers(context);
            SeedUserAddresses(context);
            SeedCategories(context);
            SeedProducts(context);
            SeedTables(context);

            context.SaveChanges(); 

            SeedReservations(context);
            SeedOrdersAndBillings(context);
        }

        private void SeedUsers(ApplicationDbContext context)
        {
            if (!context.ApplicationUsers.Any())
            {
                var users = new List<ApplicationUser>
                {
                    new ApplicationUser { FullName = "Nguyễn Văn Tú (Admin)", Email = "admin@example.com", PasswordHash = "0192023A7BBD73250516F069DF18B500", Role = UserRole.Admin, IsEmailVerified = true, PhoneNumber = "0988888888", CreatedAt = DateTime.Now },
                    new ApplicationUser { FullName = "Khách hàng 1", Email = "khach1@example.com", PasswordHash = "0192023A7BBD73250516F069DF18B500", Role = UserRole.User, IsEmailVerified = true, PhoneNumber = "0912345678", CreatedAt = DateTime.Now },
                    new ApplicationUser { FullName = "Khách hàng 2", Email = "khach2@example.com", PasswordHash = "0192023A7BBD73250516F069DF18B500", Role = UserRole.User, IsEmailVerified = true, PhoneNumber = "0923456789", CreatedAt = DateTime.Now }
                };
                context.ApplicationUsers.AddRange(users);
                context.SaveChanges();
            }
        }

        private void SeedUserAddresses(ApplicationDbContext context)
        {
            if (!context.UserAddresses.Any())
            {
                var users = context.ApplicationUsers.Where(u => u.Role == UserRole.User).ToList();
                if (users.Count > 0)
                {
                    context.UserAddresses.AddOrUpdate(a => a.UserId,
                        new UserAddress
                        {
                            UserId = users[0].UserId,
                            AddressLine = "123 Cầu Giấy, Hà Nội",
                            IsDefault = true,
                            CreatedAt = DateTime.Now
                        },
                        new UserAddress
                        {
                            UserId = users[1].UserId,
                            AddressLine = "45 Lê Văn Lương, Hà Nội",
                            IsDefault = true,
                            CreatedAt = DateTime.Now
                        }
                    );
                    context.SaveChanges(); 
                }
            }
        }

        private void SeedCategories(ApplicationDbContext context)
        {
            if (!context.Categories.Any())
            {
                context.Categories.AddOrUpdate(c => c.CategoryName,
                    new Category { CategoryName = "Khai vị", Description = "Món ăn nhẹ đầu bữa", IsActive = true, CreatedAt = DateTime.Now },
                    new Category { CategoryName = "Món chính", Description = "Các món lẩu và nướng đặc biệt", IsActive = true, CreatedAt = DateTime.Now },
                    new Category { CategoryName = "Đồ uống", Description = "Nước giải khát", IsActive = true, CreatedAt = DateTime.Now }
                );
                context.SaveChanges();
            }
        }

        private void SeedProducts(ApplicationDbContext context)
        {
            if (!context.Products.Any())
            {
                var cat1 = context.Categories.FirstOrDefault(c => c.CategoryName == "Khai vị")?.CategoryId ?? 1;
                var cat2 = context.Categories.FirstOrDefault(c => c.CategoryName == "Món chính")?.CategoryId ?? 2;
                var cat3 = context.Categories.FirstOrDefault(c => c.CategoryName == "Đồ uống")?.CategoryId ?? 3;

                context.Products.AddOrUpdate(p => p.ProductName,
                    new Product { ProductName = "Nem rán", CategoryId = cat1, Price = 85000, StockQuantity = 100, IsAvailable = true, IsFeatured = true, CreatedAt = DateTime.Now },
                    new Product { ProductName = "Lẩu Thái", CategoryId = cat2, Price = 450000, StockQuantity = 30, IsAvailable = true, IsFeatured = true, CreatedAt = DateTime.Now },
                    new Product { ProductName = "Bò Nướng", CategoryId = cat2, Price = 550000, StockQuantity = 20, IsAvailable = true, IsFeatured = true, CreatedAt = DateTime.Now },
                    new Product { ProductName = "Coca Cola", CategoryId = cat3, Price = 20000, StockQuantity = 500, IsAvailable = true, IsFeatured = false, CreatedAt = DateTime.Now },
                    new Product { ProductName = "Nước Ép Dưa Hấu", CategoryId = cat3, Price = 45000, StockQuantity = 100, IsAvailable = true, IsFeatured = true, CreatedAt = DateTime.Now }
                );
                context.SaveChanges();
            }
        }

        private void SeedTables(ApplicationDbContext context)
        {
            if (!context.Tables.Any())
            {
                for (int i = 1; i <= 8; i++)
                {
                    context.Tables.Add(new Table { TableNumber = "Bàn " + i, Capacity = 4, Location = "Sảnh chính", Status = TableStatus.Available, IsActive = true, CreatedAt = DateTime.Now });
                }
                context.SaveChanges();
            }
        }

        private void SeedReservations(ApplicationDbContext context)
        {
            if (!context.Reservations.Any())
            {
                var user = context.ApplicationUsers.FirstOrDefault(u => u.Role == UserRole.User);
                var table = context.Tables.FirstOrDefault();

                if (user != null && table != null)
                {
                    context.Reservations.Add(new Reservation
                    {
                        UserId = user.UserId,
                        TableId = table.TableId,

                        CustomerName = user.FullName,
                        CustomerPhone = user.PhoneNumber ?? "0912345678",

                        ReservationDate = DateTime.Today.AddDays(1),
                        ReservationTime = new TimeSpan(19, 0, 0),
                        NumberOfGuests = 4,
                        Status = ReservationStatus.Confirmed,
                        CreatedAt = DateTime.Now
                    });
                    context.SaveChanges();
                }
            }
        }

        private void SeedOrdersAndBillings(ApplicationDbContext context)
        {
            if (!context.Orders.Any())
            {
                var products = context.Products.ToList();
                var tables = context.Tables.ToList();
                var user = context.ApplicationUsers.FirstOrDefault(u => u.Role == UserRole.User);

                if (products.Count < 3 || tables.Count < 2 || user == null) return;

                var random = new Random();
                var today = DateTime.Now;

                for (int i = 0; i < 30; i++)
                {
                    int daysAgo = random.Next(0, 7);
                    var orderDate = today.AddDays(-daysAgo).AddHours(-random.Next(1, 10));

                    var order = new Order
                    {
                        OrderNumber = "ORD" + orderDate.ToString("yyyyMMddHHmmss") + i,
                        UserId = user.UserId, 
                        TableId = tables[random.Next(tables.Count)].TableId,
                        Status = (OrderStatus)random.Next(0, 3), 
                        OrderDate = orderDate,
                        CreatedAt = orderDate,
                        Subtotal = 0,
                        Tax = 0,
                        Discount = 0,
                        TotalAmount = 0
                    };

                    int numItems = random.Next(2, 5);
                    decimal totalOrderAmount = 0;
                    order.OrderItems = new List<OrderItem>();

                    for (int j = 0; j < numItems; j++)
                    {
                        var product = products[random.Next(products.Count)];
                        int qty = random.Next(1, 4);

                        order.OrderItems.Add(new OrderItem
                        {
                            ProductId = product.ProductId,
                            Quantity = qty,
                            UnitPrice = product.Price
                        });
                        totalOrderAmount += (product.Price * qty);
                    }

                    order.Subtotal = totalOrderAmount;
                    order.TotalAmount = totalOrderAmount;

                    if (order.Status == OrderStatus.Completed)
                    {
                        if (order.Billings == null)
                        {
                            order.Billings = new List<Billing>();
                        }

                        order.Billings.Add(new Billing
                        {
                            InvoiceNumber = "INV" + orderDate.ToString("yyyyMMddHHmmss") + i,
                            TotalAmount = totalOrderAmount,
                            PaymentStatus = PaymentStatus.Paid,
                            PaymentMethod = random.Next(0, 2) == 0 ? "Tiền mặt" : "Chuyển khoản",
                            PaymentDate = orderDate.AddMinutes(45),
                            CreatedAt = orderDate
                        });
                    }

                    context.Orders.Add(order);
                }
                context.SaveChanges();
            }
        }
    }
}