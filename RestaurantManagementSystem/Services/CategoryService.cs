using System;
using System.Collections.Generic;
using System.Linq;
using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Models.Enums;
using RestaurantManagementSystem.Models.Entities;

namespace RestaurantManagementSystem.Services
{
    public class CategoryService
    {
        private readonly ApplicationDbContext _db;

        public CategoryService()
        {
            _db = new ApplicationDbContext();
        }

        public IEnumerable<Category> GetAllCategories()
        {
            return _db.Categories.ToList();
        }

        public Category GetCategoryById(int id)
        {
            return _db.Categories.Find(id);
        }

        public void AddCategory(Category category)
        {
            category.CreatedAt = DateTime.Now;
            category.IsActive = true; 
            _db.Categories.Add(category);
            _db.SaveChanges();
        }
    }
}