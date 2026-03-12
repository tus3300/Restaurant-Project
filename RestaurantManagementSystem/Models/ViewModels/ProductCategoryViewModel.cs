using RestaurantManagementSystem.Models.Entities;
using System.Collections.Generic;

namespace RestaurantManagementSystem.Models.ViewModels
{
    public class ProductCategoryViewModel
    {
        public int TotalCategories { get; set; }
        public int TotalProducts { get; set; }
        public int AvailableProducts { get; set; }
        public int UnavailableProducts { get; set; }

        public IEnumerable<Category> Categories { get; set; }
        public IEnumerable<Product> Products { get; set; }
    }
}