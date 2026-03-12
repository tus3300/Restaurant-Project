using RestaurantManagementSystem.Models.Enums;
using System;
using System.ComponentModel.DataAnnotations;

namespace RestaurantManagementSystem.Models.Entities
{
    public class ApplicationUser
    {
        [Key]
        public int UserId { get; set; }

        [Required, StringLength(100)]
        public string FullName { get; set; }

        [Required, StringLength(100)]
        public string Email { get; set; }

        [Required, StringLength(255)]
        public string PasswordHash { get; set; }

        public string PhoneNumber { get; set; }

        public UserRole Role { get; set; }

        public bool IsEmailVerified { get; set; }


        [Required]

        public DateTime CreatedAt { get; set; } = DateTime.Now;

    }
}