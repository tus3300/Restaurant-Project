using RestaurantManagementSystem.Models.Entities;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RestaurantManagementSystem.Models
{
    public class UserAddress
    {
        [Key]
        public int AddressId { get; set; }

        public int UserId { get; set; }

        [Required, StringLength(200)]
        public string AddressLine { get; set; }

        [StringLength(100)]
        public string District { get; set; }

        [StringLength(100)]
        public string City { get; set; }

        [StringLength(20)]
        public string PostalCode { get; set; }

        public bool IsDefault { get; set; }

        public DateTime CreatedAt { get; set; }

        // Navigation Property
        [ForeignKey("UserId")]
        public virtual ApplicationUser User { get; set; }
    }
}