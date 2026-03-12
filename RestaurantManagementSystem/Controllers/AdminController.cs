using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Models.ViewModels;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using RestaurantManagementSystem.Filters;
using RestaurantManagementSystem.Models.Enums;

namespace RestaurantManagementSystem.Controllers
{
    [AdminAuthorize]
    public class AdminController : Controller
    {
        private ApplicationDbContext _db = new ApplicationDbContext();

        public ActionResult Dashboard()
        {
            decimal totalRevenue = _db.Orders.Any() ? _db.Orders.Sum(o => o.TotalAmount) : 0;
            int totalOrders = _db.Orders.Count();
            int availableTables = _db.Tables.Count(t => t.Status == 0);
            int pendingOrders = _db.Orders.Count(o => o.Status == 0);

            var recentOrders = _db.Orders
                                  .Include(o => o.Table)
                                  .OrderByDescending(o => o.CreatedAt)
                                  .Take(5)
                                  .ToList();

            var model = new DashboardViewModel
            {
                TotalRevenue = totalRevenue,
                TotalOrders = totalOrders,
                AvailableTables = availableTables,
                PendingOrders = pendingOrders,
                RecentOrders = recentOrders
            };

            return View(model);
        }

        [HttpGet]
        public JsonResult GetRealtimeData()
        {
            using (var db = new ApplicationDbContext())
            {
                int supportAlerts = db.Reservations.Count(r => r.Status == ReservationStatus.Pending && r.IsSupportRequested == true);
                int pendingOrdersCount = db.Orders.Count(o => o.Status == OrderStatus.Pending);
                int pendingReservationsCount = db.Reservations.Count(r => r.Status == ReservationStatus.Pending);

                return Json(new
                {
                    supportCount = supportAlerts,
                    pendingOrders = pendingOrdersCount,
                    pendingReservations = pendingReservationsCount
                }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpGet]
        public JsonResult GetChartData(string timeframe = "week")
        {
            var today = DateTime.Today;
            List<string> revenueLabels = new List<string>();
            List<decimal> revenueData = new List<decimal>();

            var completedOrders = _db.Orders.Where(o => (int)o.Status == 2).ToList();

            if (timeframe == "year")
            {
                for (int i = 1; i <= 12; i++)
                {
                    revenueLabels.Add("Tháng " + i);
                    var monthTotal = completedOrders
                        .Where(o => o.CreatedAt.Year == today.Year && o.CreatedAt.Month == i)
                        .Sum(o => o.TotalAmount);
                    revenueData.Add(monthTotal);
                }
            }
            else if (timeframe == "month")
            {
                revenueLabels = new List<string> { "Tuần 1", "Tuần 2", "Tuần 3", "Tuần 4" };
                var monthOrders = completedOrders
                    .Where(o => o.CreatedAt.Year == today.Year && o.CreatedAt.Month == today.Month).ToList();

                revenueData.Add(monthOrders.Where(o => o.CreatedAt.Day <= 7).Sum(o => o.TotalAmount));
                revenueData.Add(monthOrders.Where(o => o.CreatedAt.Day > 7 && o.CreatedAt.Day <= 14).Sum(o => o.TotalAmount));
                revenueData.Add(monthOrders.Where(o => o.CreatedAt.Day > 14 && o.CreatedAt.Day <= 21).Sum(o => o.TotalAmount));
                revenueData.Add(monthOrders.Where(o => o.CreatedAt.Day > 21).Sum(o => o.TotalAmount));
            }
            else
            {
                for (int i = 6; i >= 0; i--)
                {
                    var d = today.AddDays(-i);
                    revenueLabels.Add(d.ToString("dd/MM"));
                    var dayTotal = completedOrders
                        .Where(o => o.CreatedAt.Date == d.Date)
                        .Sum(o => o.TotalAmount);
                    revenueData.Add(dayTotal);
                }
            }

            var categorySales = _db.OrderItems
                .Include(oi => oi.Product)
                .Include(oi => oi.Product.Category)
                .GroupBy(oi => oi.Product.Category.CategoryName)
                .Select(g => new
                {
                    CategoryName = g.Key,
                    TotalCategoryRevenue = g.Sum(oi => oi.Quantity * oi.UnitPrice)
                })
                .OrderByDescending(x => x.TotalCategoryRevenue)
                .ToList();

            List<string> categoryLabels = categorySales.Select(c => c.CategoryName).ToList();
            List<decimal> categoryData = categorySales.Select(c => c.TotalCategoryRevenue).ToList();

            return Json(new
            {
                revenueLabels = revenueLabels,
                revenueData = revenueData,
                categoryLabels = categoryLabels,
                categoryData = categoryData
            }, JsonRequestBehavior.AllowGet);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _db.Dispose();
            base.Dispose(disposing);
        }
    }
}   