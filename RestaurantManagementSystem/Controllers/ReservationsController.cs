using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Models.Entities;
using RestaurantManagementSystem.Models.ViewModels;
using RestaurantManagementSystem.Models;
using System;
using System.Linq;
using System.Web.Mvc;
using System.Data.Entity;
using RestaurantManagementSystem.Filters;
using Microsoft.AspNet.SignalR;
using RestaurantManagementSystem.Hubs;

namespace RestaurantManagementSystem.Controllers
{
    [AdminAuthorize]
    public class ReservationsController : Controller
    {
        private ApplicationDbContext _db = new ApplicationDbContext();

        public ActionResult Index()
        {
            var viewModel = new ReservationManagementViewModel();

            viewModel.Reservations = _db.Reservations
                .Include(r => r.Table)
                .Include(r => r.User)
                .OrderBy(r => r.ReservationId)
                .ToList();

            viewModel.Tables = _db.Tables.Where(t => t.IsActive).OrderBy(t => t.TableNumber).ToList();
            viewModel.Users = _db.ApplicationUsers.Where(u => u.Role == UserRole.User).OrderBy(u => u.FullName).ToList();

            viewModel.TotalReservations = viewModel.Reservations.Count();
            viewModel.PendingReservations = viewModel.Reservations.Count(r => r.Status == ReservationStatus.Pending);
            viewModel.ConfirmedReservations = viewModel.Reservations.Count(r => r.Status == ReservationStatus.Confirmed);
            viewModel.CancelledReservations = viewModel.Reservations.Count(r => r.Status == ReservationStatus.Cancelled);
            viewModel.CompletedReservations = viewModel.Reservations.Count(r => r.Status == ReservationStatus.Completed);

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult SaveReservation(int ReservationId, int UserId, int TableId, DateTime ReservationDate, string ReservationTime, int NumberOfGuests, int Status, string SpecialRequests)
        {
            try
            {
                if (UserId <= 0) return Json(new { success = false, message = "Vui lòng chọn khách hàng!" });
                if (NumberOfGuests <= 0) return Json(new { success = false, message = "Số lượng khách phải lớn hơn 0!" });

                TimeSpan parsedTime;
                if (!TimeSpan.TryParse(ReservationTime, out parsedTime))
                {
                    return Json(new { success = false, message = "Định dạng giờ không hợp lệ!" });
                }

                // SỬA Ở ĐÂY: Dùng int thay vì int?
                int oldTableId = 0;

                if (ReservationId == 0)
                {
                    var newRes = new Reservation
                    {
                        UserId = UserId,
                        TableId = TableId,
                        ReservationDate = ReservationDate.Date,
                        ReservationTime = parsedTime,
                        NumberOfGuests = NumberOfGuests,
                        SpecialRequests = SpecialRequests?.Trim(),
                        Status = (ReservationStatus)Status,
                        CreatedAt = DateTime.Now
                    };
                    _db.Reservations.Add(newRes);
                }
                else
                {
                    var existingRes = _db.Reservations.Find(ReservationId);
                    if (existingRes == null) return Json(new { success = false, message = "Không tìm thấy đơn đặt bàn!" });

                    oldTableId = existingRes.TableId; // Lưu lại ID bàn cũ

                    existingRes.UserId = UserId;
                    existingRes.TableId = TableId;
                    existingRes.ReservationDate = ReservationDate.Date;
                    existingRes.ReservationTime = parsedTime;
                    existingRes.NumberOfGuests = NumberOfGuests;
                    existingRes.SpecialRequests = SpecialRequests?.Trim();
                    existingRes.Status = (ReservationStatus)Status;
                    existingRes.UpdatedAt = DateTime.Now;
                }

                // ĐỒNG BỘ: Giải phóng bàn cũ nếu Admin đổi khách sang bàn khác
                if (oldTableId > 0 && oldTableId != TableId)
                {
                    var oldTable = _db.Tables.Find(oldTableId);
                    if (oldTable != null) oldTable.Status = TableStatus.Available;
                }

                // ĐỒNG BỘ: Cập nhật trạng thái cho bàn mới/hiện tại
                var currentTable = _db.Tables.Find(TableId);
                if (currentTable != null)
                {
                    if (Status == (int)ReservationStatus.Confirmed)
                        currentTable.Status = TableStatus.Reserved;
                    else if (Status == (int)ReservationStatus.Cancelled || Status == (int)ReservationStatus.Completed)
                        currentTable.Status = TableStatus.Available;
                }

                _db.SaveChanges();

                var hubContext = GlobalHost.ConnectionManager.GetHubContext<RestaurantHub>();
                hubContext.Clients.All.updateAdminData();

                return Json(new { success = true, message = "Lưu thông tin đặt bàn thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult DeleteReservation(int id)
        {
            try
            {
                var res = _db.Reservations.Find(id);
                if (res != null)
                {
                    // SỬA Ở ĐÂY: Trực tiếp lấy TableId thay vì dùng .HasValue
                    if (res.TableId > 0)
                    {
                        var table = _db.Tables.Find(res.TableId);
                        if (table != null) table.Status = TableStatus.Available;
                    }

                    _db.Reservations.Remove(res);
                    _db.SaveChanges();

                    var hubContext = GlobalHost.ConnectionManager.GetHubContext<RestaurantHub>();
                    hubContext.Clients.All.updateAdminData();

                    return Json(new { success = true, message = "Xóa đơn đặt bàn thành công!" });
                }
                return Json(new { success = false, message = "Không tìm thấy đơn đặt bàn!" });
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