using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Models.Entities;

namespace RestaurantManagementSystem.Repositories
{
    public class ProductRepository
    {
        private readonly ApplicationDbContext _db;

        public ProductRepository()
        {
            _db = new ApplicationDbContext();
        }

        public IEnumerable<Product> GetAll()
        {
            return _db.Products.Include(p => p.Category).ToList();
        }

        public IEnumerable<Product> GetActiveProducts()
        {
            return _db.Products.Include(p => p.Category).Where(p => p.IsAvailable).ToList();
        }

        public Product GetById(int id)
        {
            return _db.Products.Include(p => p.Category).FirstOrDefault(p => p.ProductId == id);
        }

        public void Add(Product product)
        {
            _db.Products.Add(product);
            _db.SaveChanges();
        }

        public void Update(Product product)
        {
            _db.Entry(product).State = EntityState.Modified;
            _db.SaveChanges();
        }

        public void Delete(int id)
        {
            var product = _db.Products.Find(id);
            if (product != null)
            {
                _db.Products.Remove(product);
                _db.SaveChanges();
            }
        }
    }
}