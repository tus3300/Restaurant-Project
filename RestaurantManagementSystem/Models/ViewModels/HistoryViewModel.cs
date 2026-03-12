using RestaurantManagementSystem.Models.Entities;
using System.Collections.Generic;

namespace RestaurantManagementSystem.Models.ViewModels
{
    public class HistoryViewModel
    {
        public List<Reservation> Reservations { get; set; }
        public List<Order> Orders { get; set; }
    }
}