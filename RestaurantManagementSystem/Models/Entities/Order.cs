using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using RestaurantManagementSystem.Models;

namespace RestaurantManagementSystem.Models.Entities
{
    public class Order
    {
        public Order()
        {
            OrderItems = new HashSet<OrderItem>();
        }

        [Key]
        public int OrderId { get; set; }

        [Required]
        [StringLength(50)]
        public string OrderNumber { get; set; }

        public int UserId { get; set; }
        [ForeignKey("UserId")]
        public virtual ApplicationUser User { get; set; }

        public int? TableId { get; set; }
        [ForeignKey("TableId")]
        public virtual Table Table { get; set; }

        public OrderStatus Status { get; set; }
        public decimal Subtotal { get; set; }
        public decimal Tax { get; set; }
        public decimal Discount { get; set; }
        public decimal TotalAmount { get; set; }

        [StringLength(500)]
        public string Notes { get; set; }

        public DateTime OrderDate { get; set; }
        public DateTime CreatedAt { get; set; }

        public virtual System.Collections.Generic.ICollection<Billing> Billings { get; set; }

        public virtual ICollection<OrderItem> OrderItems { get; set; }
    }
}