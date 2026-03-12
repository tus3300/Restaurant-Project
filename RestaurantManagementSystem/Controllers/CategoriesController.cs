using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Models.Entities;
using System.Web.Mvc;
using RestaurantManagementSystem.Services;
using RestaurantManagementSystem.Filters;

namespace RestaurantManagementSystem.Controllers
{
    [AdminAuthorize]
    public class CategoriesController : Controller
    {
        private CategoryService _categoryService = new CategoryService();

        public ActionResult Index()
        {
            var categories = _categoryService.GetAllCategories();
            return View(categories);
            return View(); 
        }

        public ActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Category category)
        {
            if (ModelState.IsValid)
            {
                _categoryService.AddCategory(category);
                return RedirectToAction("Index");
            }
            return View(category);
        }
    }
}