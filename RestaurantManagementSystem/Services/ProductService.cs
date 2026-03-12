using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Models.Entities;
using RestaurantManagementSystem.Repositories;
using System;
using System.Collections.Generic;

namespace RestaurantManagementSystem.Services
{
    public class ProductService
    {
        private readonly ProductRepository _productRepo;

        public ProductService()
        {
            _productRepo = new ProductRepository();
        }

        public IEnumerable<Product> GetAllProducts()
        {
            return _productRepo.GetAll();
        }

        public IEnumerable<Product> GetActiveProducts()
        {
            return _productRepo.GetActiveProducts();
        }

        public void AddProduct(Product product)
        {
            product.CreatedAt = DateTime.Now;
            _productRepo.Add(product);
        }
    }
}