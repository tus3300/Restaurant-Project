using System;
using System.Linq;
using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Models.Enums;
using RestaurantManagementSystem.Models.Entities;

namespace RestaurantManagementSystem.Services
{
    public class BillingService
    {
        private readonly ApplicationDbContext _db;

        public BillingService()
        {
            _db = new ApplicationDbContext();
        }

        public bool ProcessPayment(int orderId, string paymentMethod, out string errorMessage)
        {
            errorMessage = string.Empty;

            var order = _db.Orders.Find(orderId);
            if (order == null)
            {
                errorMessage = "Không tìm thấy đơn hàng.";
                return false;
            }

            var existingBilling = _db.Billings.Find(orderId);

            if (existingBilling != null && existingBilling.PaymentStatus == PaymentStatus.Paid)
            {
                errorMessage = "Đơn hàng này đã được thanh toán từ trước.";
                return false;
            }

            var billing = new Billing
            {
                BillingId = order.OrderId, 
                InvoiceNumber = "INV" + DateTime.Now.ToString("yyyyMMddHHmmss"),
                TotalAmount = order.TotalAmount,
                PaymentMethod = paymentMethod,
                PaymentStatus = PaymentStatus.Paid, 
                PaymentDate = DateTime.Now,
                CreatedAt = DateTime.Now
            };

            if (existingBilling == null)
            {
                _db.Billings.Add(billing);
            }
            else
            {
                _db.Entry(existingBilling).CurrentValues.SetValues(billing);
            }

            order.Status = OrderStatus.Completed;

            try
            {
                _db.SaveChanges();
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = "Lỗi hệ thống khi xuất hóa đơn: " + ex.Message;
                return false;
            }
        }

        public Billing GetBillingDetails(int orderId)
        {
            return _db.Billings.Find(orderId);
        }
    }
}