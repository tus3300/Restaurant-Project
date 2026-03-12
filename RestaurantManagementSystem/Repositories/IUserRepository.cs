using System.Collections.Generic;
using RestaurantManagementSystem.Models.Entities;

namespace RestaurantManagementSystem.Repositories
{
    public interface IUserRepository
    {
        IEnumerable<ApplicationUser> GetAll();
        ApplicationUser GetById(int id);
        ApplicationUser GetByEmail(string email);
        void Add(ApplicationUser user);
        void Update(ApplicationUser user);
        void Delete(int id);
    }
}