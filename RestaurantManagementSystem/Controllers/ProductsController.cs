using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Models.Entities;
using RestaurantManagementSystem.Models.ViewModels;
using System;
using System.Linq;
using System.Web.Mvc;
using System.Data.Entity;
using RestaurantManagementSystem.Filters;

namespace RestaurantManagementSystem.Controllers
{
    [AdminAuthorize]
    public class ProductsController : Controller
    {
        private ApplicationDbContext _db = new ApplicationDbContext();

        public ActionResult Index()
        {
            var viewModel = new ProductCategoryViewModel();

            viewModel.Categories = _db.Categories.OrderBy(c => c.CategoryId).ToList();
            viewModel.Products = _db.Products.Include(p => p.Category).OrderBy(p => p.ProductId).ToList();

            viewModel.TotalCategories = viewModel.Categories.Count();
            viewModel.TotalProducts = viewModel.Products.Count();
            viewModel.AvailableProducts = viewModel.Products.Count(p => p.IsAvailable);
            viewModel.UnavailableProducts = viewModel.TotalProducts - viewModel.AvailableProducts;

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult SaveCategory(int CategoryId, string CategoryName, string Description, string ImageUrl)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(CategoryName))
                    return Json(new { success = false, message = "Tên danh mục không được để trống!" });

                if (CategoryId == 0) 
                {
                    var newCat = new Category
                    {
                        CategoryName = CategoryName.Trim(),
                        Description = Description?.Trim(),
                        ImageUrl = ImageUrl?.Trim(), 
                        IsActive = true,
                        CreatedAt = DateTime.Now
                    };
                    _db.Categories.Add(newCat);
                }
                else 
                {
                    var existingCat = _db.Categories.Find(CategoryId);
                    if (existingCat == null) return Json(new { success = false, message = "Không tìm thấy danh mục!" });

                    existingCat.CategoryName = CategoryName.Trim();
                    existingCat.Description = Description?.Trim();
                    existingCat.ImageUrl = ImageUrl?.Trim(); 
                }

                _db.SaveChanges();
                return Json(new { success = true, message = "Lưu danh mục thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult DeleteCategory(int id)
        {
            try
            {
                bool hasProducts = _db.Products.Any(p => p.CategoryId == id);
                if (hasProducts) return Json(new { success = false, message = "Không thể xóa! Danh mục này đang chứa món ăn." });

                var cat = _db.Categories.Find(id);
                if (cat != null)
                {
                    _db.Categories.Remove(cat);
                    _db.SaveChanges();
                    return Json(new { success = true, message = "Xóa danh mục thành công!" });
                }
                return Json(new { success = false, message = "Không tìm thấy danh mục!" });
            }
            catch (Exception ex) { return Json(new { success = false, message = "Lỗi: " + ex.Message }); }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult SaveProduct(int ProductId, string ProductName, int CategoryId, decimal Price, int StockQuantity, string ImageUrl, string Description, bool IsAvailable)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(ProductName))
                    return Json(new { success = false, message = "Tên món ăn không được để trống!" });

                if (ProductId == 0) 
                {
                    var newPro = new Product
                    {
                        ProductName = ProductName.Trim(),
                        CategoryId = CategoryId,
                        Price = Price,
                        StockQuantity = StockQuantity,
                        ImageUrl = ImageUrl?.Trim(),
                        Description = Description?.Trim(),
                        IsAvailable = IsAvailable,
                        CreatedAt = DateTime.Now
                    };
                    _db.Products.Add(newPro);
                }
                else 
                {
                    var existingPro = _db.Products.Find(ProductId);
                    if (existingPro == null) return Json(new { success = false, message = "Không tìm thấy món ăn!" });

                    existingPro.ProductName = ProductName.Trim();
                    existingPro.CategoryId = CategoryId;
                    existingPro.Price = Price;
                    existingPro.StockQuantity = StockQuantity;
                    existingPro.ImageUrl = ImageUrl?.Trim();
                    existingPro.Description = Description?.Trim();
                    existingPro.IsAvailable = IsAvailable;
                }

                _db.SaveChanges();
                return Json(new { success = true, message = "Lưu món ăn thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult DeleteProduct(int id)
        {
            try
            {
                var pro = _db.Products.Find(id);
                if (pro != null)
                {
                    _db.Products.Remove(pro);
                    _db.SaveChanges();
                    return Json(new { success = true, message = "Xóa món ăn thành công!" });
                }
                return Json(new { success = false, message = "Không tìm thấy món ăn!" });
            }
            catch (Exception ex) { return Json(new { success = false, message = "Không thể xóa món ăn đang tồn tại trong hóa đơn!" }); }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _db.Dispose();
            base.Dispose(disposing);
        }
    }
}