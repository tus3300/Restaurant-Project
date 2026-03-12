using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Models.Entities;
using RestaurantManagementSystem.Models.Enums;
using RestaurantManagementSystem.Models.ViewModels;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using System.Net.Mail;
using System.Net;
using Microsoft.AspNet.SignalR;
using RestaurantManagementSystem.Hubs;

namespace RestaurantManagementSystem.Controllers
{
    [AllowAnonymous]
    public class HomeController : Controller
    {
        private ApplicationDbContext _db = new ApplicationDbContext();

        public ActionResult Index()
        {
            var viewModel = new HomeViewModel();
            viewModel.Categories = _db.Categories.Where(c => c.IsActive).ToList();
            viewModel.FeaturedProducts = _db.Products.Where(p => p.IsAvailable && p.IsFeatured).Take(8).ToList();
            return View(viewModel);
        }

        [HttpGet]
        public ActionResult Booking()
        {
            var viewModel = new BookingViewModel
            {
                Tables = new List<Table>(),
                HasSearched = false,
                SelectedDate = DateTime.Today,
                SelectedGuests = 2
            };
            return View(viewModel);
        }

        [HttpPost]
        public ActionResult Booking(DateTime searchDate, TimeSpan searchTime, int searchGuests)
        {
            var allTables = _db.Tables.Where(t => t.IsActive && t.Capacity >= searchGuests).ToList();

            TimeSpan safeSearchTime = new TimeSpan(searchTime.Hours, searchTime.Minutes, searchTime.Seconds);

            // Tạo khung giờ chặn (± 2 tiếng)
            var startTimeLimit = safeSearchTime.Subtract(new TimeSpan(2, 0, 0));
            if (startTimeLimit < TimeSpan.Zero) startTimeLimit = TimeSpan.Zero;

            var endTimeLimit = safeSearchTime.Add(new TimeSpan(2, 0, 0));
            if (endTimeLimit >= new TimeSpan(24, 0, 0)) endTimeLimit = new TimeSpan(23, 59, 59);

            // Lọc các bàn có lịch chồng lấn. Dùng dấu < và > thay vì <= để khách sau có thể đặt ngay khi khách trước vừa hết giờ.
            var reservedTableIds = _db.Reservations
                .Where(r => r.ReservationDate == searchDate.Date &&
                            r.Status != ReservationStatus.Cancelled &&
                            r.Status != ReservationStatus.Completed &&
                            r.ReservationTime > startTimeLimit &&
                            r.ReservationTime < endTimeLimit)
                .Select(r => r.TableId)
                .ToList();

            foreach (var t in allTables)
            {
                t.Status = reservedTableIds.Contains(t.TableId) ? TableStatus.Reserved : TableStatus.Available;
            }

            var viewModel = new BookingViewModel
            {
                Tables = allTables.OrderBy(t => t.Status).ThenBy(t => t.Capacity).ThenBy(t => t.TableNumber).ToList(),
                HasSearched = true,
                SelectedDate = searchDate,
                SelectedTime = safeSearchTime,
                SelectedGuests = searchGuests
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SubmitBooking(string CustomerName, string CustomerPhone, string SpecialRequests, string TableNumber, DateTime HiddenDate, TimeSpan HiddenTime, int HiddenGuests)
        {
            if (!Request.IsAuthenticated) return RedirectToAction("Login", "Account");

            try
            {
                var table = _db.Tables.FirstOrDefault(t => t.TableNumber == TableNumber);
                if (table == null) return RedirectToAction("Booking");

                string userEmail = User.Identity.Name;
                var user = _db.ApplicationUsers.FirstOrDefault(u => u.Email == userEmail);

                TimeSpan safeTime = new TimeSpan(HiddenTime.Hours, HiddenTime.Minutes, HiddenTime.Seconds);

                var startTimeLimit = safeTime.Subtract(new TimeSpan(2, 0, 0));
                var endTimeLimit = safeTime.Add(new TimeSpan(2, 0, 0));

                var isAlreadyBooked = _db.Reservations.Any(r =>
                    r.TableId == table.TableId &&
                    r.ReservationDate == HiddenDate.Date &&
                    r.Status != ReservationStatus.Cancelled &&
                    r.Status != ReservationStatus.Completed &&
                    r.ReservationTime > startTimeLimit &&
                    r.ReservationTime < endTimeLimit);

                if (isAlreadyBooked)
                {
                    TempData["ErrorMessage"] = "Rất tiếc! Bàn này vừa được người khác đặt trong khoảng thời gian này.";
                    return RedirectToAction("Booking");
                }

                var reservation = new Reservation
                {
                    CustomerName = CustomerName,
                    CustomerPhone = CustomerPhone,
                    ReservationDate = HiddenDate.Date,
                    ReservationTime = safeTime,
                    NumberOfGuests = HiddenGuests,
                    SpecialRequests = SpecialRequests,
                    TableId = table.TableId,
                    UserId = user.UserId,
                    Status = ReservationStatus.Pending,
                    CreatedAt = DateTime.Now
                };

                _db.Reservations.Add(reservation);
                _db.SaveChanges(); 

                Session["CurrentTableId"] = table.TableId;
                Session["CurrentTableNumber"] = table.TableNumber;
                Session["CurrentReservationTime"] = HiddenDate.Date + safeTime;

                TempData["SuccessMessage"] = "Đặt bàn thành công!";
                TempData["ShowOrderPrompt"] = true;

                var hubContext = GlobalHost.ConnectionManager.GetHubContext<RestaurantHub>();
                hubContext.Clients.All.updateAdminData();

                return RedirectToAction("Booking");
            }
            catch (System.Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi hệ thống: " + ex.Message;
                return RedirectToAction("Booking");
            }
        }
        public ActionResult Order(bool clearTable = false)
        {
            if (clearTable)
            {
                Session["CurrentTableId"] = null;
                Session["CurrentTableNumber"] = null;
                Session["CurrentReservationTime"] = null;
            }

            var viewModel = new HomeViewModel();
            viewModel.Categories = _db.Categories.Where(c => c.IsActive).ToList();
            viewModel.FeaturedProducts = _db.Products.Include(p => p.Category)
                                            .Where(p => p.IsAvailable)
                                            .OrderBy(p => p.CategoryId).ToList();
            return View(viewModel);
        }

        [System.Web.Mvc.Authorize]
        public ActionResult OrderForTable(int reservationId)
        {
            var res = _db.Reservations.Include(r => r.Table).FirstOrDefault(r => r.ReservationId == reservationId);
            if (res != null && res.Status == ReservationStatus.Confirmed)
            {
                Session["CurrentTableId"] = res.TableId;
                Session["CurrentTableNumber"] = res.Table.TableNumber;
                Session["CurrentReservationTime"] = res.ReservationDate.Date + res.ReservationTime;
            }
            return RedirectToAction("Order");
        }

        [HttpPost]
        [System.Web.Mvc.Authorize]
        public JsonResult CancelReservation(int id)
        {
            try
            {
                string userEmail = User.Identity.Name;
                var user = _db.ApplicationUsers.FirstOrDefault(u => u.Email == userEmail);

                var res = _db.Reservations.FirstOrDefault(r => r.ReservationId == id && r.UserId == user.UserId);
                if (res != null && res.Status == ReservationStatus.Pending)
                {
                    res.Status = ReservationStatus.Cancelled;

                    var table = _db.Tables.Find(res.TableId);
                    if (table != null) table.Status = TableStatus.Available;

                    _db.SaveChanges();

                    var hubContext = GlobalHost.ConnectionManager.GetHubContext<RestaurantHub>();
                    hubContext.Clients.All.updateAdminData();

                    return Json(new { success = true });
                }
                return Json(new { success = false, message = "Không thể hủy đơn này!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        [System.Web.Mvc.Authorize]
        public JsonResult PayOrderOnline(int orderId)
        {
            try
            {
                string userEmail = User.Identity.Name;
                var user = _db.ApplicationUsers.FirstOrDefault(u => u.Email == userEmail);

                var order = _db.Orders
                               .Include(o => o.OrderItems.Select(oi => oi.Product))
                               .Include(o => o.Table)
                               .FirstOrDefault(o => o.OrderId == orderId && o.UserId == user.UserId);

                if (order == null) return Json(new { success = false, message = "Không tìm thấy đơn hàng!" });

                if (order.Status == OrderStatus.Pending)
                {
                    order.Status = OrderStatus.Confirmed;

                    var billing = new Billing
                    {
                        InvoiceNumber = "INV" + DateTime.Now.ToString("yyyyMMddHHmmss"),
                        TotalAmount = order.TotalAmount,
                        PaymentStatus = PaymentStatus.Paid,
                        PaymentMethod = "Chuyển khoản VietQR",
                        PaymentDate = DateTime.Now,
                        CreatedAt = DateTime.Now,
                        Order = order
                    };

                    _db.Billings.Add(billing);
                    _db.SaveChanges();

                    var hubContext = GlobalHost.ConnectionManager.GetHubContext<RestaurantHub>();
                    hubContext.Clients.All.updateAdminData();

                    string tableInfo = order.Table != null ? $"Bàn {order.Table.TableNumber}" : "Mua mang về";
                    string emailBody = $@"
                        <div style='font-family: Arial, sans-serif; max-width: 600px; margin: auto; border: 1px solid #ddd; padding: 20px; border-radius: 10px;'>
                            <h2 style='color: #e85d2a; text-align: center;'>Nhà Hàng T&T - Hóa Đơn Điện Tử</h2>
                            <p>Xin chào <strong>{user.FullName}</strong>,</p>
                            <p>Cảm ơn bạn đã đặt món và thanh toán thành công. Dưới đây là thông tin đơn hàng của bạn:</p>
                            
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
                            
                            <h3 style='text-align: right; color: #e85d2a; margin-top: 15px;'>Tổng thanh toán: {order.TotalAmount.ToString("N0")} VNĐ</h3>
                            
                            <div style='background-color: #fff3cd; color: #856404; padding: 15px; border-radius: 8px; margin-top: 25px; text-align: center; border: 1px solid #ffeeba;'>
                                <strong>Lưu ý quan trọng:</strong><br/>
                                Khi đến cửa hàng, bạn vui lòng đưa màn hình email này cho nhân viên để được phục vụ nhanh nhất!
                            </div>
                            
                            <p style='text-align: center; color: #888; font-size: 12px; margin-top: 30px;'>© {DateTime.Now.Year} Hệ thống quản lý Nhà hàng T&T.</p>
                        </div>";

                    try
                    {
                        MailMessage mail = new MailMessage();
                        mail.From = new MailAddress("no-reply@restaurant.com", "Nhà Hàng T&T");
                        mail.To.Add(userEmail);
                        mail.Subject = $"[Nhà Hàng T&T] Xác nhận thanh toán thành công đơn hàng #{order.OrderNumber}";
                        mail.Body = emailBody;
                        mail.IsBodyHtml = true;

                        SmtpClient smtp = new SmtpClient();
                        smtp.Send(mail);
                    }
                    catch (Exception mailEx)
                    {
                        return Json(new { success = true, message = "Thanh toán thành công trên hệ thống, nhưng có lỗi khi gửi email hóa đơn: " + mailEx.Message });
                    }

                    return Json(new
                    {
                        success = true,
                        message = "Thanh toán thành công! Hóa đơn điện tử đã được gửi về email của bạn."
                    });
                }

                return Json(new { success = false, message = "Đơn hàng này đã được thanh toán hoặc không hợp lệ." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }

        [HttpGet]
        public JsonResult GetOrderDetailsForPayment(int orderId)
        {
            try
            {
                var order = _db.Orders.FirstOrDefault(o => o.OrderId == orderId);

                if (order == null)
                    return Json(new { success = false, message = "Không tìm thấy đơn hàng trong CSDL." }, JsonRequestBehavior.AllowGet);

                var orderItems = _db.OrderItems
                                    .Include(oi => oi.Product)
                                    .Where(oi => oi.OrderId == orderId)
                                    .ToList();

                var itemsStr = orderItems.Select(i => new {
                    ProductName = i.Product != null ? i.Product.ProductName : "Món ăn",
                    Quantity = i.Quantity,
                    TotalPrice = (i.UnitPrice * i.Quantity).ToString("N0")
                }).ToList();

                var table = _db.Tables.FirstOrDefault(t => t.TableId == order.TableId);
                string tableName = table != null ? $"Bàn {table.TableNumber}" : "Mua mang về";

                return Json(new
                {
                    success = true,
                    orderNumber = order.OrderNumber,
                    tableNumber = tableName,
                    totalAmountStr = order.TotalAmount.ToString("N0"),
                    items = itemsStr
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                string errorMsg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Json(new { success = false, message = "Lỗi C#: " + errorMsg }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpPost]
        public JsonResult AddToCart(int productId)
        {
            try
            {
                var product = _db.Products.Find(productId);
                if (product == null) return Json(new { success = false, message = "Không tìm thấy món ăn!" });

                var cart = Session["Cart"] as List<CartItem> ?? new List<CartItem>();

                var existingItem = cart.FirstOrDefault(c => c.Product.ProductId == productId);
                if (existingItem != null)
                {
                    existingItem.Quantity++;
                }
                else
                {
                    cart.Add(new CartItem { Product = product, Quantity = 1 });
                }

                Session["Cart"] = cart;

                var cartData = cart.Select(c => new {
                    ProductId = c.Product.ProductId,
                    ProductName = c.Product.ProductName,
                    Quantity = c.Quantity,
                    TotalPrice = c.TotalPrice.ToString("N0")
                }).ToList();

                return Json(new
                {
                    success = true,
                    cartItems = cartData,
                    totalItems = cart.Sum(c => c.Quantity),
                    totalAmount = cart.Sum(c => c.TotalPrice).ToString("N0")
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public JsonResult UpdateCart(int productId, int quantityChange)
        {
            try
            {
                var cart = Session["Cart"] as List<CartItem>;
                if (cart != null)
                {
                    var item = cart.FirstOrDefault(c => c.Product.ProductId == productId);
                    if (item != null)
                    {
                        item.Quantity += quantityChange;
                        if (item.Quantity <= 0) cart.Remove(item);
                        Session["Cart"] = cart;

                        var cartData = cart.Select(c => new {
                            ProductId = c.Product.ProductId,
                            ProductName = c.Product.ProductName,
                            Quantity = c.Quantity,
                            TotalPrice = c.TotalPrice.ToString("N0")
                        }).ToList();

                        return Json(new
                        {
                            success = true,
                            cartItems = cartData,
                            totalItems = cart.Sum(c => c.Quantity),
                            totalAmount = cart.Sum(c => c.TotalPrice).ToString("N0")
                        });
                    }
                }
                return Json(new { success = false });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        public ActionResult GetCartPartial()
        {
            var cart = Session["Cart"] as List<CartItem> ?? new List<CartItem>();
            return PartialView("_CartPartial", cart);
        }

        [HttpPost]
        public ActionResult CheckoutOrder()
        {
            if (!Request.IsAuthenticated)
            {
                return Json(new { success = false, redirectUrl = Url.Action("Login", "Account") });
            }

            var cart = Session["Cart"] as List<CartItem>;
            if (cart == null || !cart.Any())
            {
                return Json(new { success = false, message = "Giỏ hàng của bạn đang trống!" });
            }

            try
            {
                string userEmail = User.Identity.Name;
                var user = _db.ApplicationUsers.FirstOrDefault(u => u.Email == userEmail);

                int? currentTableId = null;
                if (Session["CurrentTableId"] != null)
                {
                    currentTableId = Convert.ToInt32(Session["CurrentTableId"]);
                }

                DateTime? reservationTime = null;
                if (Session["CurrentReservationTime"] != null)
                {
                    reservationTime = Convert.ToDateTime(Session["CurrentReservationTime"]);
                }

                var order = new Order
                {
                    OrderNumber = "ORD" + DateTime.Now.ToString("yyyyMMddHHmmss"),
                    UserId = user.UserId,
                    TableId = currentTableId,
                    OrderDate = reservationTime ?? DateTime.Now,
                    Status = OrderStatus.Pending,
                    CreatedAt = DateTime.Now,
                    Subtotal = cart.Sum(c => c.TotalPrice),
                    TotalAmount = cart.Sum(c => c.TotalPrice)
                };

                _db.Orders.Add(order);
                _db.SaveChanges();

                foreach (var item in cart)
                {
                    _db.OrderItems.Add(new OrderItem
                    {
                        OrderId = order.OrderId,
                        ProductId = item.Product.ProductId,
                        Quantity = item.Quantity,
                        UnitPrice = item.Product.Price,
                        TotalPrice = item.TotalPrice,
                        CreatedAt = DateTime.Now
                    });
                }
                _db.SaveChanges();

                Session["Cart"] = null;
                Session["CurrentTableId"] = null;
                Session["CurrentTableNumber"] = null;
                Session["CurrentReservationTime"] = null;

                var hubContext = GlobalHost.ConnectionManager.GetHubContext<RestaurantHub>();
                hubContext.Clients.All.updateAdminData();

                return Json(new { success = true, redirectUrl = Url.Action("History", "Home") });
            }
            catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
        }

        public ActionResult History()
        {
            if (!Request.IsAuthenticated)
            {
                return View(new HistoryViewModel { Reservations = new List<Reservation>(), Orders = new List<Order>() });
            }

            string userEmail = User.Identity.Name;
            var user = _db.ApplicationUsers.FirstOrDefault(u => u.Email == userEmail);

            var viewModel = new HistoryViewModel();

            if (user != null)
            {
                viewModel.Reservations = _db.Reservations
                                            .Include(r => r.Table)
                                            .Where(r => r.UserId == user.UserId)
                                            .OrderByDescending(r => r.ReservationDate)
                                            .ToList();

                viewModel.Orders = _db.Orders
                                      .Include(o => o.Table)
                                      .Include(o => o.OrderItems)
                                      .Include(o => o.OrderItems.Select(od => od.Product))
                                      .Where(o => o.UserId == user.UserId)
                                      .OrderByDescending(o => o.OrderDate)
                                      .ToList();
            }

            return View(viewModel);
        }

        public ActionResult ClearTableSession()
        {
            Session["CurrentTableId"] = null;
            Session["CurrentTableNumber"] = null;
            Session["CurrentReservationTime"] = null;
            return RedirectToAction("Order");
        }

        [HttpPost]
        [System.Web.Mvc.Authorize]
        public JsonResult RequestSupport(int id)
        {
            try
            {
                var res = _db.Reservations.Find(id);
                if (res != null && res.Status == ReservationStatus.Pending)
                {
                    res.IsSupportRequested = true;
                    _db.SaveChanges();
                    var hubContext = GlobalHost.ConnectionManager.GetHubContext<RestaurantHub>();
                    hubContext.Clients.All.updateAdminData();

                    return Json(new { success = true, message = "Đã gửi thông báo nhắc nhở đến Quản lý nhà hàng!" });
                }
                return Json(new { success = false, message = "Không tìm thấy đơn hoặc đơn đã được xử lý!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _db.Dispose();
            base.Dispose(disposing);
        }
    }
}