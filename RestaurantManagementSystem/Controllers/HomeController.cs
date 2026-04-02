using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Models.Entities;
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
                SelectedGuests = 2,
                TableVisualStates = new Dictionary<int, string>()
            };
            return View(viewModel);
        }

        [HttpPost]
        public ActionResult Booking(DateTime searchDate, TimeSpan searchTime, int searchGuests)
        {
            var allTables = _db.Tables.Where(t => t.IsActive && t.Status != TableStatus.OutOfOrder && t.Capacity >= searchGuests).ToList();

            TimeSpan safeSearchTime = new TimeSpan(searchTime.Hours, searchTime.Minutes, 0);

            var startTimeLimit = safeSearchTime.Subtract(new TimeSpan(2, 0, 0));
            if (startTimeLimit < TimeSpan.Zero) startTimeLimit = TimeSpan.Zero;

            var endTimeLimit = safeSearchTime.Add(new TimeSpan(2, 0, 0));
            if (endTimeLimit >= new TimeSpan(24, 0, 0)) endTimeLimit = new TimeSpan(23, 59, 59);

            var overlappingReservations = _db.Reservations
                .Where(r => r.ReservationDate == searchDate.Date &&
                            (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Confirmed) &&
                            r.ReservationTime > startTimeLimit &&
                            r.ReservationTime < endTimeLimit)
                .Select(r => new { r.TableId, r.Status })
                .ToList();

            var tableVisualStates = new Dictionary<int, string>();
            int availableCount = 0;

            foreach (var t in allTables)
            {
                var res = overlappingReservations.FirstOrDefault(r => r.TableId == t.TableId);

                if (res != null)
                {
                    if (res.Status == ReservationStatus.Pending)
                        tableVisualStates[t.TableId] = "Pending";
                    else
                        tableVisualStates[t.TableId] = "Reserved";
                }
                else
                {
                    tableVisualStates[t.TableId] = "Available";
                    availableCount++;
                }
            }

            var viewModel = new BookingViewModel
            {
                Tables = allTables.OrderBy(t => tableVisualStates.ContainsKey(t.TableId) ? tableVisualStates[t.TableId] : "Available").ThenBy(t => t.Capacity).ThenBy(t => t.TableNumber).ToList(),
                HasSearched = true,
                SelectedDate = searchDate,
                SelectedTime = safeSearchTime,
                SelectedGuests = searchGuests,
                AvailableTablesCount = availableCount,
                TableVisualStates = tableVisualStates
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
                if (table == null || table.Status == TableStatus.OutOfOrder)
                {
                    TempData["ErrorMessage"] = "Rất tiếc! Bàn này không tồn tại hoặc đang bảo trì.";
                    return RedirectToAction("Booking");
                }

                string userEmail = User.Identity.Name;
                var user = _db.ApplicationUsers.FirstOrDefault(u => u.Email == userEmail);

                TimeSpan safeTime = new TimeSpan(HiddenTime.Hours, HiddenTime.Minutes, 0);

                var startTimeLimit = safeTime.Subtract(new TimeSpan(2, 0, 0));
                var endTimeLimit = safeTime.Add(new TimeSpan(2, 0, 0));

                var isAlreadyBooked = _db.Reservations.Any(r =>
                    r.TableId == table.TableId &&
                    r.ReservationDate == HiddenDate.Date &&
                    (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Confirmed) &&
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

                TempData["SuccessMessage"] = "Gửi yêu cầu đặt bàn thành công! Vui lòng chờ Admin phê duyệt để bắt đầu gọi món.";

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

            if (Session["CurrentTableId"] != null && Request.IsAuthenticated)
            {
                string userEmail = User.Identity.Name;
                var user = _db.ApplicationUsers.FirstOrDefault(u => u.Email == userEmail);
                if (user != null)
                {
                    int currentTableId = Convert.ToInt32(Session["CurrentTableId"]);

                    var existingOrder = _db.Orders.Include(o => o.OrderItems.Select(oi => oi.Product))
                        .FirstOrDefault(o => o.UserId == user.UserId &&
                                             o.TableId == currentTableId &&
                                             o.Status != OrderStatus.Completed &&
                                             o.Status != OrderStatus.Cancelled);

                    if (existingOrder != null)
                    {
                        ViewBag.ExistingOrderItems = existingOrder.OrderItems.ToList();
                        ViewBag.ExistingTotal = existingOrder.TotalAmount;
                    }
                }
            }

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
        [ValidateAntiForgeryToken]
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

                if (order.Status != OrderStatus.Completed && order.Status != OrderStatus.Cancelled)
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

                    if (order.TableId != null)
                    {
                        var table = _db.Tables.Find(order.TableId);
                        if (table != null) table.Status = TableStatus.Available;
                    }

                    _db.SaveChanges();

                    var hubContext = GlobalHost.ConnectionManager.GetHubContext<RestaurantHub>();
                    hubContext.Clients.All.updateAdminData();

                    string tableInfo = order.Table != null ? $"Bàn {order.Table.TableNumber}" : "Mua mang về";
                    string emailBody = $@"
                        <div style='font-family: Arial, sans-serif; max-width: 600px; margin: auto; border: 1px solid #ddd; padding: 20px; border-radius: 10px;'>
                            <h2 style='color: #e85d2a; text-align: center;'>Nhà Hàng T&T - Yêu Cầu Thanh Toán</h2>
                            <p>Xin chào <strong>{user.FullName}</strong>,</p>
                            <p>Hệ thống đã ghi nhận yêu cầu thanh toán chuyển khoản của bạn. Admin sẽ kiểm tra và xác nhận hóa đơn trong giây lát.</p>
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
                        </div>";

                    try
                    {
                        MailMessage mail = new MailMessage();
                        mail.From = new MailAddress("nvtu237@gmail.com", "Nhà Hàng T&T");
                        mail.To.Add(userEmail);
                        mail.Subject = $"[Nhà Hàng T&T] Tiếp nhận yêu cầu thanh toán #{order.OrderNumber}";
                        mail.Body = emailBody;
                        mail.IsBodyHtml = true;

                        SmtpClient smtp = new SmtpClient("smtp.gmail.com", 587);
                        smtp.EnableSsl = true;
                        smtp.UseDefaultCredentials = false;
                        smtp.Credentials = new NetworkCredential("nvtu237@gmail.com", "ehnrwpvncvozzjva");
                        smtp.Send(mail);
                    }
                    catch (Exception mailEx) { return Json(new { success = true, message = "Đã báo Admin kiểm tra tiền, nhưng lỗi gửi email: " + mailEx.Message }); }

                    return Json(new { success = true, message = "Đã gửi thông báo cho Admin xác nhận khoản tiền!" });
                }

                return Json(new { success = false, message = "Đơn hàng không hợp lệ hoặc đã thanh toán." });
            }
            catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
        }

        [HttpGet]
        public JsonResult GetOrderDetailsForPayment(int orderId)
        {
            try
            {
                var order = _db.Orders.FirstOrDefault(o => o.OrderId == orderId);
                if (order == null) return Json(new { success = false, message = "Không tìm thấy đơn hàng." }, JsonRequestBehavior.AllowGet);

                var orderItems = _db.OrderItems.Include(oi => oi.Product).Where(oi => oi.OrderId == orderId).ToList();
                var itemsStr = orderItems.Select(i => new {
                    ProductName = i.Product != null ? i.Product.ProductName : "Món ăn",
                    Quantity = i.Quantity,
                    TotalPrice = (i.UnitPrice * i.Quantity).ToString("N0")
                }).ToList();

                var table = _db.Tables.FirstOrDefault(t => t.TableId == order.TableId);
                string tableName = table != null ? $"Bàn {table.TableNumber}" : "Mua mang về";

                return Json(new { success = true, orderNumber = order.OrderNumber, tableNumber = tableName, totalAmountStr = order.TotalAmount.ToString("N0"), items = itemsStr }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex) { return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet); }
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
                if (existingItem != null) existingItem.Quantity++;
                else cart.Add(new CartItem { Product = product, Quantity = 1 });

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
            catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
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
            catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
        }

        public ActionResult GetCartPartial()
        {
            var cart = Session["Cart"] as List<CartItem> ?? new List<CartItem>();
            return PartialView("_CartPartial", cart);
        }

        [HttpPost]
        public ActionResult CheckoutOrder()
        {
            if (!Request.IsAuthenticated) return Json(new { success = false, redirectUrl = Url.Action("Login", "Account") });

            var cart = Session["Cart"] as List<CartItem>;
            if (cart == null || !cart.Any()) return Json(new { success = false, message = "Giỏ hàng trống!" });

            try
            {
                string userEmail = User.Identity.Name;
                var user = _db.ApplicationUsers.FirstOrDefault(u => u.Email == userEmail);

                int? currentTableId = Session["CurrentTableId"] != null ? Convert.ToInt32(Session["CurrentTableId"]) : (int?)null;

                Order existingOrder = null;

                if (currentTableId != null)
                {
                    existingOrder = _db.Orders.FirstOrDefault(o =>
                        o.UserId == user.UserId &&
                        o.TableId == currentTableId &&
                        o.Status != OrderStatus.Completed &&
                        o.Status != OrderStatus.Cancelled);
                }

                if (existingOrder != null)
                {
                    foreach (var item in cart)
                    {
                        var existingItem = _db.OrderItems.FirstOrDefault(oi => oi.OrderId == existingOrder.OrderId && oi.ProductId == item.Product.ProductId);

                        if (existingItem != null)
                        {
                            existingItem.Quantity += item.Quantity;
                            existingItem.TotalPrice += item.TotalPrice;
                        }
                        else
                        {
                            _db.OrderItems.Add(new OrderItem
                            {
                                OrderId = existingOrder.OrderId,
                                ProductId = item.Product.ProductId,
                                Quantity = item.Quantity,
                                UnitPrice = item.Product.Price,
                                TotalPrice = item.TotalPrice,
                                CreatedAt = DateTime.Now
                            });
                        }
                    }

                    existingOrder.Subtotal = (existingOrder.Subtotal) + cart.Sum(c => c.TotalPrice);
                    existingOrder.TotalAmount = (existingOrder.TotalAmount) + cart.Sum(c => c.TotalPrice);

                    existingOrder.Status = OrderStatus.Pending;
                }
                else
                {
                    var order = new Order
                    {
                        OrderNumber = "ORD" + DateTime.Now.ToString("yyyyMMddHHmmss"),
                        UserId = user.UserId,
                        TableId = currentTableId,
                        OrderDate = DateTime.Now,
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
                }

                _db.SaveChanges();

                Session["Cart"] = null;

                var hubContext = GlobalHost.ConnectionManager.GetHubContext<RestaurantHub>();
                hubContext.Clients.All.updateAdminData();

                return Json(new { success = true, redirectUrl = Url.Action("History", "Home") });
            }
            catch (System.Data.Entity.Validation.DbEntityValidationException dbEx)
            {
                string errorMsgs = string.Join("; ", dbEx.EntityValidationErrors.SelectMany(x => x.ValidationErrors).Select(x => "Cột " + x.PropertyName + ": " + x.ErrorMessage));
                return Json(new { success = false, message = "DB TỪ CHỐI LƯU: " + errorMsgs });
            }
            catch (Exception ex)
            {
                string errorMsg = ex.InnerException != null ? (ex.InnerException.InnerException != null ? ex.InnerException.InnerException.Message : ex.InnerException.Message) : ex.Message;
                return Json(new { success = false, message = "LỖI HỆ THỐNG: " + errorMsg });
            }
        }

        public ActionResult History()
        {
            if (!Request.IsAuthenticated) return View(new HistoryViewModel { Reservations = new List<Reservation>(), Orders = new List<Order>() });

            string userEmail = User.Identity.Name;
            var user = _db.ApplicationUsers.FirstOrDefault(u => u.Email == userEmail);
            var viewModel = new HistoryViewModel();

            if (user != null)
            {
                viewModel.Reservations = _db.Reservations.Include(r => r.Table).Where(r => r.UserId == user.UserId).OrderByDescending(r => r.ReservationDate).ToList();
                viewModel.Orders = _db.Orders.Include(o => o.Table).Include(o => o.OrderItems).Include(o => o.OrderItems.Select(od => od.Product)).Where(o => o.UserId == user.UserId).OrderByDescending(o => o.OrderDate).ToList();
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
                    return Json(new { success = true, message = "Đã gửi thông báo!" });
                }
                return Json(new { success = false, message = "Lỗi!" });
            }
            catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _db.Dispose();
            base.Dispose(disposing);
        }
    }
}