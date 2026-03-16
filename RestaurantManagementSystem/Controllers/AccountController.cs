using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Models.ViewModels;
using RestaurantManagementSystem.Services;
using System;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Web.Mvc;
using System.Web.Security;

namespace RestaurantManagementSystem.Controllers
{
    public class AccountController : Controller
    {
        private UserService _userService = new UserService();
        private readonly string _secretKey = "TnT_Restaurant_Token_2026";

        [AllowAnonymous]
        public ActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public ActionResult Login(LoginViewModel model)
        {
            if (ModelState.IsValid)
            {
                bool isValid = _userService.AuthenticateUser(model.Email, model.Password);

                if (isValid)
                {
                    var user = _userService.GetUserByEmail(model.Email);

                    if (!user.IsEmailVerified)
                    {
                        ModelState.AddModelError("", "Tài khoản chưa được xác thực. Vui lòng kiểm tra Email (kể cả hộp thư rác)!");
                        return View(model);
                    }

                    FormsAuthentication.SetAuthCookie(user.Email, false);
                    if (user.Role == UserRole.Admin)
                    {
                        return RedirectToAction("Dashboard", "Admin");
                    }
                    else
                    {
                        return RedirectToAction("Index", "Home");
                    }
                }

                ViewBag.Error = "Tên đăng nhập hoặc mật khẩu không chính xác.";
            }

            return View(model);
        }

        [AllowAnonymous]
        public ActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public ActionResult Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                string errorMessage;
                bool isCreated = _userService.RegisterUser(model, out errorMessage);

                if (!isCreated)
                {
                    ModelState.AddModelError("", errorMessage);
                    return View(model);
                }

                string token = GenerateVerificationToken(model.Email);
                string verificationLink = Url.Action("VerifyEmail", "Account", new { email = model.Email, token = token }, protocol: Request.Url.Scheme);

                SendVerificationEmail(model.Email, verificationLink);

                TempData["SuccessMessage"] = "Đăng ký thành công! Vui lòng kiểm tra Email (bao gồm cả thư rác) để xác thực tài khoản.";
                return RedirectToAction("Login");
            }
            return View(model);
        }

        [HttpGet]
        [AllowAnonymous]
        public ActionResult VerifyEmail(string email, string token)
        {
            string expectedToken = GenerateVerificationToken(email);

            if (token == expectedToken)
            {
                var user = _userService.GetUserByEmail(email);
                if (user != null)
                {
                    if (!user.IsEmailVerified)
                    {
                        _userService.VerifyUserEmail(email);
                        ViewBag.Status = "Success";
                    }
                    else
                    {
                        ViewBag.Status = "AlreadyVerified";
                    }
                }
                else
                {
                    ViewBag.Status = "Invalid";
                }
            }
            else
            {
                ViewBag.Status = "Invalid";
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Logout()
        {
            FormsAuthentication.SignOut();
            return RedirectToAction("Index", "Home");
        }


        private string GenerateVerificationToken(string email)
        {
            using (var md5 = MD5.Create())
            {
                byte[] inputBytes = Encoding.UTF8.GetBytes(email + _secretKey);
                byte[] hashBytes = md5.ComputeHash(inputBytes);
                return BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
            }
        }

        private void SendVerificationEmail(string toEmail, string link)
        {
            var fromAddress = new MailAddress("nvtu237@gmail.com", "Nhà hàng T&T");
            var toAddress = new MailAddress(toEmail);
            const string fromPassword = "ehnr wpvn cvoz zjva";

            string body = $"<h3>Chào mừng bạn đến với Nhà hàng T&T!</h3>" +
                          $"<p>Vui lòng click vào đường dẫn bên dưới để xác thực tài khoản của bạn:</p>" +
                          $"<a href='{link}' style='padding:10px 20px; background-color:#3b82f6; color:white; text-decoration:none; border-radius:5px;'>Xác thực ngay</a>";

            using (var smtp = new SmtpClient
            {
                Host = "smtp.gmail.com",
                Port = 587,
                EnableSsl = true,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(fromAddress.Address, fromPassword)
            })
            {
                using (var message = new MailMessage(fromAddress, toAddress)
                {
                    Subject = "Xác thực tài khoản - Nhà hàng T&T",
                    Body = body,
                    IsBodyHtml = true
                })
                {
                    smtp.Send(message);
                }
            }
        }
    }
}