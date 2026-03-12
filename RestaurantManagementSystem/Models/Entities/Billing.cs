using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RestaurantManagementSystem.Models.Entities
{
    public class Billing
    {
        [Key]
        public int BillingId { get; set; } 
        [Required, StringLength(50)]
        public string InvoiceNumber { get; set; }
        public decimal TotalAmount { get; set; }
        public PaymentStatus PaymentStatus { get; set; }
        [StringLength(50)]
        public string PaymentMethod { get; set; }
        public DateTime? PaymentDate { get; set; }
        public DateTime CreatedAt { get; set; }

        [ForeignKey("BillingId")]
        public virtual Order Order { get; set; }
    }
}