using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using RestaurantManagementSystem.Models.Entities;
using RestaurantManagementSystem.Models.ViewModels;
using RestaurantManagementSystem.Repositories;
using RestaurantManagementSystem.Models;

namespace RestaurantManagementSystem.Services
{
    public class UserService
    {
        private readonly UserRepository _userRepo;

        public UserService()
        {
            _userRepo = new UserRepository();
        }

        public IEnumerable<ApplicationUser> GetAllUsers()
        {
            return _userRepo.GetAll();
        }

        public bool RegisterUser(RegisterViewModel model, out string errorMessage)
        {
            errorMessage = string.Empty;

            var existingUser = _userRepo.GetByEmail(model.Email);
            if (existingUser != null)
            {
                errorMessage = "Email này đã được đăng ký. Vui lòng sử dụng email khác!";
                return false;
            }

            var newUser = new ApplicationUser
            {
                FullName = model.FullName,
                Email = model.Email,
                PhoneNumber = model.PhoneNumber,
                PasswordHash = HashPassword(model.Password),
                Role = UserRole.User,
                IsEmailVerified = false
            };

            _userRepo.Add(newUser);
            return true;
        }

        public bool AuthenticateUser(string email, string password)
        {
            var user = _userRepo.GetByEmail(email);
            if (user == null) return false;

            string hashedInput = HashPassword(password);
            return user.PasswordHash == hashedInput;
        }

        public ApplicationUser GetUserByEmail(string email)
        {
            return _userRepo.GetByEmail(email);
        }

        public bool VerifyUserEmail(string email)
        {
            var user = _userRepo.GetByEmail(email);
            if (user != null && !user.IsEmailVerified)
            {
                user.IsEmailVerified = true;

                _userRepo.Update(user);
                return true;
            }
            return false;
        }

        private string HashPassword(string password)
        {
            using (MD5 md5 = MD5.Create())
            {
                byte[] inputBytes = Encoding.UTF8.GetBytes(password);
                byte[] hashBytes = md5.ComputeHash(inputBytes);
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < hashBytes.Length; i++)
                {
                    sb.Append(hashBytes[i].ToString("X2"));
                }
                return sb.ToString();
            }
        }
    }
}