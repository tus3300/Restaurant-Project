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
            viewModel.PendingReservations = viewModel.Reservations.Count(r => r.Status == ReservationStatus.Pending); // 0
            viewModel.ConfirmedReservations = viewModel.Reservations.Count(r => r.Status == ReservationStatus.Confirmed); // 1
            viewModel.CancelledReservations = viewModel.Reservations.Count(r => r.Status == ReservationStatus.Cancelled); // 2
            viewModel.CompletedReservations = viewModel.Reservations.Count(r => r.Status == ReservationStatus.Completed); // 3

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

                    existingRes.UserId = UserId;
                    existingRes.TableId = TableId;
                    existingRes.ReservationDate = ReservationDate.Date;
                    existingRes.ReservationTime = parsedTime;
                    existingRes.NumberOfGuests = NumberOfGuests;
                    existingRes.SpecialRequests = SpecialRequests?.Trim();
                    existingRes.Status = (ReservationStatus)Status;
                    existingRes.UpdatedAt = DateTime.Now;
                }

                _db.SaveChanges();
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
                    _db.Reservations.Remove(res);
                    _db.SaveChanges();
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