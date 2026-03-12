using System.Collections.Generic;
using RestaurantManagementSystem.Models.Entities;

namespace RestaurantManagementSystem.Models.ViewModels
{
    public class DashboardViewModel
    {
        public decimal TotalRevenue { get; set; }
        public int TotalOrders { get; set; }
        public int AvailableTables { get; set; }
        public int PendingOrders { get; set; }
        public List<Order> RecentOrders { get; set; }
    }
}