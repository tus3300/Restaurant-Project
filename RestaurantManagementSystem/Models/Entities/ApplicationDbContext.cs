using RestaurantManagementSystem.Models.Entities;
using System.Data.Entity;

namespace RestaurantManagementSystem.Models
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext() : base("DefaultConnection") { }

        public DbSet<Category> Categories { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<ApplicationUser> ApplicationUsers { get; set; }
        public DbSet<Table> Tables { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<Billing> Billings { get; set; }
        public DbSet<Reservation> Reservations { get; set; }
        public DbSet<UserAddress> UserAddresses { get; set; }

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Order>()
                .HasOptional(o => o.Billing)
                .WithRequired(b => b.Order);

            base.OnModelCreating(modelBuilder);
        }
    }
} 