using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Models.Entities;

namespace RestaurantManagementSystem.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly ApplicationDbContext _db;

        public UserRepository()
        {
            _db = new ApplicationDbContext();
        }

        public IEnumerable<ApplicationUser> GetAll()
        {
            return _db.ApplicationUsers.ToList();
        }

        public ApplicationUser GetById(int id)
        {
            return _db.ApplicationUsers.Find(id);
        }

        public ApplicationUser GetByEmail(string email)
        {
            return _db.ApplicationUsers.FirstOrDefault(u => u.Email == email);
        }

        public void Add(ApplicationUser user)
        {
            _db.ApplicationUsers.Add(user);
            _db.SaveChanges();
        }

        public void Update(ApplicationUser user)
        {
            _db.Entry(user).State = EntityState.Modified;
            _db.SaveChanges();
        }

        public void Delete(int id)
        {
            var user = _db.ApplicationUsers.Find(id);
            if (user != null)
            {
                _db.ApplicationUsers.Remove(user);
                _db.SaveChanges();
            }
        }
    }
}