using RestaurantManagementSystem.Models.Entities;
using System.Collections.Generic;

namespace RestaurantManagementSystem.Models.ViewModels
{
    public class BillingManagementViewModel
    {
        public decimal TotalRevenue { get; set; }
        public int UnpaidCount { get; set; }
        public decimal TodaysRevenue { get; set; }
        public int RefundedCount { get; set; }
        public IEnumerable<Billing> Billings { get; set; }
    }
}