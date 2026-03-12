using RestaurantManagementSystem.Models.Enums;
using RestaurantManagementSystem.Models.ViewModels;
using RestaurantManagementSystem.Services;
using System.Linq;
using System.Web.Mvc;
using System.Web.Security;

namespace RestaurantManagementSystem.Controllers
{
    public class AccountController : Controller
    {
        private UserService _userService = new UserService();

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

                TempData["SuccessMessage"] = "Đăng ký thành công! Vui lòng đăng nhập.";
                return RedirectToAction("Login");
            }
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Logout()
        {
            FormsAuthentication.SignOut();
            return RedirectToAction("Index", "Home");
        }
    }
}