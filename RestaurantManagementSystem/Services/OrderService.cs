using System;
using System.Collections.Generic;
using System.Linq;
using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Models.Enums;
using RestaurantManagementSystem.Models.Entities;
using RestaurantManagementSystem.Repositories;

namespace RestaurantManagementSystem.Services
{
    public class OrderService
    {
        private readonly OrderRepository _orderRepo;
        private readonly ProductRepository _productRepo;

        public OrderService()
        {
            _orderRepo = new OrderRepository();
            _productRepo = new ProductRepository();
        }

        public Order GetOrderById(int id)
        {
            return _orderRepo.GetById(id);
        }

        public Order CreateOrderFromCart(int userId, int? tableId, List<OrderItem> cartItems, string notes)
        {
            if (cartItems == null || !cartItems.Any())
                throw new Exception("Giỏ hàng trống.");

            decimal subtotal = 0;

            foreach (var item in cartItems)
            {
                var product = _productRepo.GetById(item.ProductId);
                if (product != null)
                {
                    item.UnitPrice = product.Price; 
                    item.TotalPrice = product.Price * item.Quantity;
                    item.CreatedAt = DateTime.Now;
                    subtotal += item.TotalPrice;

                    if (product.StockQuantity >= item.Quantity)
                    {
                        product.StockQuantity -= item.Quantity;
                        _productRepo.Update(product);
                    }
                    else
                    {
                        throw new Exception($"Món {product.ProductName} không đủ số lượng phục vụ.");
                    }
                }
            }

            var order = new Order
            {
                OrderNumber = "ORD" + DateTime.Now.ToString("yyyyMMddHHmmss"),
                UserId = userId,
                TableId = tableId,
                OrderDate = DateTime.Now,
                CreatedAt = DateTime.Now,
                Notes = notes,
                Status = OrderStatus.Pending,
                Subtotal = subtotal,
                Tax = subtotal * 0.1m, // Thuế VAT 10%
                Discount = 0,
                OrderItems = cartItems
            };

            order.TotalAmount = order.Subtotal + order.Tax - order.Discount;

            _orderRepo.Add(order);
            return order;
        }

        public IEnumerable<Order> GetAllOrders()
        {
            return _orderRepo.GetAll();
        }
    }
}