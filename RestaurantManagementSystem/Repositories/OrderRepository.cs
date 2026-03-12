using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Models.Entities;

namespace RestaurantManagementSystem.Repositories
{
    public class OrderRepository
    {
        private readonly ApplicationDbContext _db;

        public OrderRepository()
        {
            _db = new ApplicationDbContext();
        }

        public IEnumerable<Order> GetAll()
        {
            return _db.Orders.Include(o => o.User).Include(o => o.Table).ToList();
        }

        public Order GetById(int id)
        {
            return _db.Orders.Include(o => o.OrderItems.Select(i => i.Product))
                             .FirstOrDefault(o => o.OrderId == id);
        }

        public void Add(Order order)
        {
            _db.Orders.Add(order);
            _db.SaveChanges();
        }

        public void Update(Order order)
        {
            _db.Entry(order).State = EntityState.Modified;
            _db.SaveChanges();
        }
    }
}