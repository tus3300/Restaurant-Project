using RestaurantManagementSystem.Models.Entities;

namespace RestaurantManagementSystem.Models.ViewModels
{
    public class CartItem
    {
        public Product Product { get; set; }
        public int Quantity { get; set; }
        public decimal TotalPrice => Product.Price * Quantity;
    }
}