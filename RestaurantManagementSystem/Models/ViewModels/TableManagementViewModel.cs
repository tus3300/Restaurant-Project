using RestaurantManagementSystem.Models.Entities;
using RestaurantManagementSystem.Models.Enums;
using System.Collections.Generic;

namespace RestaurantManagementSystem.Models.ViewModels
{
    public class TableManagementViewModel
    {
        public int TotalTables { get; set; }
        public int AvailableTables { get; set; }
        public int OccupiedTables { get; set; } 
        public int ReservedTables { get; set; } 

        public IEnumerable<Table> Tables { get; set; }

        public IEnumerable<string> Locations { get; set; }
    }
}