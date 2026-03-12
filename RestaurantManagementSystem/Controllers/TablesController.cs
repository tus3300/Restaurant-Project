using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Models.Entities;
using RestaurantManagementSystem.Models.Enums;
using RestaurantManagementSystem.Models.ViewModels;
using System;
using System.Linq;
using System.Web.Mvc;
using RestaurantManagementSystem.Filters;

namespace RestaurantManagementSystem.Controllers
{
    [AdminAuthorize]
    public class TablesController : Controller
    {
        private ApplicationDbContext _db = new ApplicationDbContext();

        public ActionResult Index()
        {
            var viewModel = new TableManagementViewModel();
            viewModel.Tables = _db.Tables.OrderBy(t => t.TableId).ToList();
            viewModel.TotalTables = viewModel.Tables.Count();
            viewModel.AvailableTables = viewModel.Tables.Count(t => t.Status == TableStatus.Available);
            viewModel.OccupiedTables = viewModel.Tables.Count(t => t.Status == TableStatus.Occupied);
            viewModel.ReservedTables = viewModel.Tables.Count(t => t.Status == TableStatus.Reserved);
            viewModel.Locations = viewModel.Tables
                .Where(t => !string.IsNullOrEmpty(t.Location))
                .Select(t => t.Location)
                .Distinct()
                .ToList();
            return View(viewModel);
        }

        [HttpPost]
        public JsonResult SaveTable(int TableId, string TableNumber, int Capacity, string Location, int Status)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(TableNumber))
                    return Json(new { success = false, message = "Tên/Mã bàn không được để trống!" });

                if (Capacity <= 0)
                    return Json(new { success = false, message = "Sức chứa phải lớn hơn 0!" });

                if (TableId == 0)
                {
                    if (_db.Tables.Any(t => t.TableNumber.ToLower() == TableNumber.ToLower().Trim()))
                    {
                        return Json(new { success = false, message = "Tên/Mã bàn này đã tồn tại!" });
                    }

                    var newTable = new Table
                    {
                        TableNumber = TableNumber.Trim(),
                        Capacity = Capacity,
                        Location = string.IsNullOrWhiteSpace(Location) ? "Sảnh chính" : Location.Trim(),
                        Status = (TableStatus)Status,
                        IsActive = true,
                        CreatedAt = DateTime.Now
                    };
                    _db.Tables.Add(newTable);
                }
                else
                {
                    var existingTable = _db.Tables.Find(TableId);
                    if (existingTable == null) return Json(new { success = false, message = "Không tìm thấy bàn!" });

                    if (_db.Tables.Any(t => t.TableNumber.ToLower() == TableNumber.ToLower().Trim() && t.TableId != TableId))
                    {
                        return Json(new { success = false, message = "Tên/Mã bàn này đã được sử dụng cho bàn khác!" });
                    }

                    existingTable.TableNumber = TableNumber.Trim();
                    existingTable.Capacity = Capacity;
                    existingTable.Location = string.IsNullOrWhiteSpace(Location) ? "Sảnh chính" : Location.Trim();
                    existingTable.Status = (TableStatus)Status;
                }

                _db.SaveChanges();
                return Json(new { success = true, message = "Lưu thông tin bàn thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }

        [HttpPost]
        public JsonResult DeleteTable(int id)
        {
            try
            {
                bool isUsedInOrders = _db.Orders.Any(o => o.TableId == id);
                bool isUsedInReservations = _db.Reservations.Any(r => r.TableId == id);

                if (isUsedInOrders || isUsedInReservations)
                {
                    return Json(new { success = false, message = "Không thể xóa! Bàn này đang được sử dụng trong Đơn hàng hoặc Lịch đặt." });
                }

                var table = _db.Tables.Find(id);
                if (table != null)
                {
                    _db.Tables.Remove(table);
                    _db.SaveChanges();
                    return Json(new { success = true, message = "Xóa bàn thành công!" });
                }
                return Json(new { success = false, message = "Không tìm thấy bàn!" });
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