using RestaurantManagementSystem.Models.Entities;
using System;
using System.Collections.Generic;

namespace RestaurantManagementSystem.Models.ViewModels
{
    public class BookingViewModel
    {
        public List<Table> Tables { get; set; }
        public DateTime? SelectedDate { get; set; }
        public TimeSpan? SelectedTime { get; set; }
        public int? SelectedGuests { get; set; }
        public bool HasSearched { get; set; }
        public int AvailableTablesCount { get; set; }
        public Dictionary<int, string> TableVisualStates { get; set; }
    }
}