using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Models.Entities;
using RestaurantManagementSystem.Models.ViewModels;
using RestaurantManagementSystem.Models.Enums;
using System;
using System.Linq;
using System.Web.Mvc;
using System.Data.Entity;
using RestaurantManagementSystem.Filters;

namespace RestaurantManagementSystem.Controllers
{
    [AdminAuthorize]
    public class OrdersController : Controller
    {
        private ApplicationDbContext _db = new ApplicationDbContext();

        public ActionResult Index()
        {
            var viewModel = new OrderManagementViewModel();

            viewModel.Orders = _db.Orders
                .Include(o => o.Table)
                .Include(o => o.User)
                .OrderByDescending(o => o.OrderDate)
                .ToList();

            viewModel.EstimatedRevenue = viewModel.Orders
                .Where(o => o.Status == OrderStatus.Completed)
                .Sum(o => (decimal?)o.TotalAmount) ?? 0;

            viewModel.PendingOrders = viewModel.Orders.Count(o => o.Status == OrderStatus.Pending);
            viewModel.ProcessingOrders = viewModel.Orders.Count(o => o.Status == OrderStatus.Preparing);
            viewModel.CompletedOrders = viewModel.Orders.Count(o => o.Status == OrderStatus.Completed);

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult UpdateStatus(int id, int status)
        {
            try
            {
                var order = _db.Orders.Find(id);
                if (order == null)
                    return Json(new { success = false, message = "Không tìm thấy đơn hàng!" });

                order.Status = (OrderStatus)status;
                _db.SaveChanges();

                // --- REAL-TIME SIGNAL ---
                var hubContext = Microsoft.AspNet.SignalR.GlobalHost.ConnectionManager.GetHubContext<RestaurantManagementSystem.Hubs.RestaurantHub>();
                hubContext.Clients.All.updateAdminData();
                hubContext.Clients.All.updateCustomerData();
                // ------------------------

                return Json(new { success = true, message = "Cập nhật trạng thái thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult DeleteOrder(int id)
        {
            try
            {
                var order = _db.Orders.Find(id);
                if (order != null)
                {
                    _db.Orders.Remove(order);
                    _db.SaveChanges();

                    // --- REAL-TIME SIGNAL ---
                    var hubContext = Microsoft.AspNet.SignalR.GlobalHost.ConnectionManager.GetHubContext<RestaurantManagementSystem.Hubs.RestaurantHub>();
                    hubContext.Clients.All.updateAdminData();
                    hubContext.Clients.All.updateCustomerData();
                    // ------------------------

                    return Json(new { success = true, message = "Xóa đơn hàng thành công!" });
                }
                return Json(new { success = false, message = "Không tìm thấy đơn hàng!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _db.Dispose();
            base.Dispose(disposing);
        }
    }
}