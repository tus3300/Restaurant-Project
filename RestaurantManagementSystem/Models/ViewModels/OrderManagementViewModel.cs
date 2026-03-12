using RestaurantManagementSystem.Models.Entities;
using System.Collections.Generic;

namespace RestaurantManagementSystem.Models.ViewModels
{
    public class OrderManagementViewModel
    {
        public decimal EstimatedRevenue { get; set; }
        public int PendingOrders { get; set; }    
        public int ProcessingOrders { get; set; } 
        public int CompletedOrders { get; set; } 

        public IEnumerable<Order> Orders { get; set; }
    }
}