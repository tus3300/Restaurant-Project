using RestaurantManagementSystem.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace RestaurantManagementSystem.Models.Entities
{
    public class Table
    {
        [Key]
        public int TableId { get; set; }
        [Required, StringLength(20)]
        public string TableNumber { get; set; }
        public int Capacity { get; set; }
        [StringLength(100)]
        public string Location { get; set; }
        public TableStatus Status { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        public virtual ICollection<Order> Orders { get; set; }
        public virtual ICollection<Reservation> Reservations { get; set; }
    }
}