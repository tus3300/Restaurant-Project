using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Models.Entities;
using RestaurantManagementSystem.Models.ViewModels;
using System;
using System.Linq;
using System.Web.Mvc;
using System.Data.Entity;
using RestaurantManagementSystem.Filters;
using Microsoft.AspNet.SignalR;
using RestaurantManagementSystem.Hubs;
using System.Net.Mail;
using System.Net;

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

        [HttpGet]
        public JsonResult GetPendingAlerts()
        {
            try
            {
                int pendingOrders = _db.Orders.Count(o => o.Status == OrderStatus.Pending);
                int pendingReservations = _db.Reservations.Count(r => r.Status == ReservationStatus.Pending);

                return Json(new { success = true, orders = pendingOrders, reservations = pendingReservations }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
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

                var hubContext = Microsoft.AspNet.SignalR.GlobalHost.ConnectionManager.GetHubContext<RestaurantManagementSystem.Hubs.RestaurantHub>();
                hubContext.Clients.All.updateAdminData();
                hubContext.Clients.All.updateCustomerData();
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

                    var hubContext = Microsoft.AspNet.SignalR.GlobalHost.ConnectionManager.GetHubContext<RestaurantHub>();
                    hubContext.Clients.All.updateAdminData();
                    hubContext.Clients.All.updateCustomerData();

                    return Json(new { success = true, message = "Xóa đơn hàng thành công!" });
                }
                return Json(new { success = false, message = "Không tìm thấy đơn hàng!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult AdminConfirmPayment(int orderId)
        {
            try
            {
                var order = _db.Orders
                               .Include(o => o.OrderItems.Select(oi => oi.Product))
                               .Include(o => o.Table)
                               .Include(o => o.User)
                               .FirstOrDefault(o => o.OrderId == orderId);

                if (order == null) return Json(new { success = false, message = "Không tìm thấy đơn hàng!" });

                if (order.Status != OrderStatus.Completed && order.Status != OrderStatus.Cancelled)
                {
                    order.Status = OrderStatus.Completed;

                    var billing = new Billing
                    {
                        InvoiceNumber = "INV" + DateTime.Now.ToString("yyyyMMddHHmmss"),
                        TotalAmount = order.TotalAmount,
                        PaymentStatus = PaymentStatus.Paid,
                        PaymentMethod = "Thanh toán QR / Admin Xác nhận",
                        PaymentDate = DateTime.Now,
                        CreatedAt = DateTime.Now,
                        Order = order
                    };
                    _db.Billings.Add(billing);

                    if (order.TableId != null && order.TableId > 0)
                    {
                        var table = _db.Tables.Find(order.TableId);
                        if (table != null) table.Status = TableStatus.Available;
                    }

                    _db.SaveChanges();
                    var hubContext = GlobalHost.ConnectionManager.GetHubContext<RestaurantHub>();
                    hubContext.Clients.All.updateAdminData();
                    hubContext.Clients.All.updateCustomerData();

                    if (order.User != null && !string.IsNullOrEmpty(order.User.Email))
                    {
                        string tableInfo = order.Table != null ? $"Bàn {order.Table.TableNumber}" : "Mua mang về";
                        string emailBody = $@"
                            <div style='font-family: Arial, sans-serif; max-width: 600px; margin: auto; border: 1px solid #ddd; padding: 20px; border-radius: 10px;'>
                                <h2 style='color: #10b981; text-align: center;'>Nhà Hàng T&T - Thanh Toán Thành Công</h2>
                                <p>Xin chào <strong>{order.User.FullName}</strong>,</p>
                                <p>Đơn hàng của bạn đã được thanh toán thành công. Cảm ơn quý khách đã dùng bữa!</p>
                                <table style='width: 100%; border-collapse: collapse; margin-top: 15px;'>
                                    <tr style='background-color: #f9fafb; border-bottom: 2px solid #ddd;'>
                                        <th style='padding: 10px; text-align: left;'>Mã đơn:</th>
                                        <td style='padding: 10px; text-align: right;'><strong>#{order.OrderNumber}</strong></td>
                                    </tr>
                                    <tr style='border-bottom: 1px solid #ddd;'>
                                        <th style='padding: 10px; text-align: left;'>Vị trí:</th>
                                        <td style='padding: 10px; text-align: right;'>{tableInfo}</td>
                                    </tr>
                                </table>
                                <h4 style='margin-top: 20px;'>Chi tiết món ăn:</h4>
                                <table style='width: 100%; border-collapse: collapse;'>";

                        foreach (var item in order.OrderItems)
                        {
                            emailBody += $@"
                                    <tr>
                                        <td style='padding: 8px 0; border-bottom: 1px dashed #eee;'>{item.Quantity}x {item.Product.ProductName}</td>
                                        <td style='padding: 8px 0; border-bottom: 1px dashed #eee; text-align: right;'>{(item.UnitPrice * item.Quantity).ToString("N0")} đ</td>
                                    </tr>";
                        }

                        emailBody += $@"
                                </table>
                                <h3 style='text-align: right; color: #10b981; margin-top: 15px;'>Tổng thanh toán: {order.TotalAmount.ToString("N0")} VNĐ</h3>
                            </div>";

                        try
                        {
                            MailMessage mail = new MailMessage();
                            mail.From = new MailAddress("nvtu237@gmail.com", "Nhà Hàng T&T");
                            mail.To.Add(order.User.Email);
                            mail.Subject = $"[Nhà Hàng T&T] Hóa đơn điện tử - Đơn hàng #{order.OrderNumber}";
                            mail.Body = emailBody;
                            mail.IsBodyHtml = true;

                            SmtpClient smtp = new SmtpClient("smtp.gmail.com", 587);
                            smtp.EnableSsl = true;
                            smtp.UseDefaultCredentials = false;

                            smtp.Credentials = new NetworkCredential("nvtu237@gmail.com", "ehnrwpvncvozzjva");

                            smtp.Send(mail);
                        }
                        catch (SmtpException smtpEx)
                        {
                            return Json(new { success = false, message = "Thanh toán OK trong Database. Nhưng LỖI SMTP GOOGLE: " + smtpEx.Message });
                        }
                        catch (Exception mailEx)
                        {
                            return Json(new { success = false, message = "Thanh toán OK. Nhưng LỖI TẠO EMAIL: " + mailEx.Message });
                        }
                    }
                    else
                    {
                        return Json(new { success = true, message = "Đã xác nhận thanh toán & giải phóng bàn! (Khách hàng này không có Email trong hệ thống)" });
                    }

                    return Json(new { success = true, message = "Đã xác nhận thanh toán, giải phóng bàn & gửi Email hóa đơn cho khách thành công!" });
                }

                return Json(new { success = false, message = "Đơn hàng này đã được xử lý xong từ trước." });
            }
            catch (System.Data.Entity.Validation.DbEntityValidationException dbEx)
            {
                string errorMsgs = string.Join("; ", dbEx.EntityValidationErrors.SelectMany(x => x.ValidationErrors).Select(x => x.ErrorMessage));
                return Json(new { success = false, message = "Lỗi dữ liệu Database: " + errorMsgs });
            }
            catch (Exception ex)
            {
                string errorMsg = ex.InnerException != null ? (ex.InnerException.InnerException != null ? ex.InnerException.InnerException.Message : ex.InnerException.Message) : ex.Message;
                return Json(new { success = false, message = "Lỗi SQL: " + errorMsg });
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _db.Dispose();
            base.Dispose(disposing);
        }
    }
}