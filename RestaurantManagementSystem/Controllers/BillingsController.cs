using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Models.Entities;
using RestaurantManagementSystem.Models.ViewModels;
using RestaurantManagementSystem.Models.Enums;
using System;
using System.Linq;
using System.Web.Mvc;
using System.Data.Entity;
using System.Net.Mail;
using System.Net;
using RestaurantManagementSystem.Filters;

namespace RestaurantManagementSystem.Controllers
{
    [AdminAuthorize]
    public class BillingsController : Controller
    {
        private ApplicationDbContext _db = new ApplicationDbContext();

        public ActionResult Index()
        {
            var viewModel = new BillingManagementViewModel();
            var today = DateTime.Today;

            viewModel.Billings = _db.Billings
                .Include(b => b.Order)
                .Include(b => b.Order.User)
                .OrderByDescending(b => b.CreatedAt)
                .ToList();

            viewModel.TotalRevenue = viewModel.Billings
                .Where(b => b.PaymentStatus == PaymentStatus.Paid)
                .Sum(b => (decimal?)b.TotalAmount) ?? 0;

            viewModel.UnpaidCount = viewModel.Billings.Count(b => b.PaymentStatus == PaymentStatus.Unpaid);

            viewModel.TodaysRevenue = viewModel.Billings
                .Where(b => b.PaymentStatus == PaymentStatus.Paid &&
                            b.PaymentDate.HasValue &&
                            b.PaymentDate.Value.Date == today)
                .Sum(b => (decimal?)b.TotalAmount) ?? 0;

            viewModel.RefundedCount = viewModel.Billings.Count(b => b.PaymentStatus == PaymentStatus.Refunded);

            return View(viewModel);
        }

        [HttpGet]
        public JsonResult GetBillingDetails(int id)
        {
            var billing = _db.Billings
                .Include(b => b.Order)
                .Include(b => b.Order.User)
                .FirstOrDefault(b => b.BillingId == id);

            if (billing == null) return Json(new { success = false }, JsonRequestBehavior.AllowGet);

            return Json(new
            {
                success = true,
                data = new
                {
                    Id = billing.BillingId,
                    InvoiceNo = billing.InvoiceNumber,
                    OrderNo = billing.Order.OrderNumber,
                    CustomerName = billing.Order.User.FullName ?? billing.Order.User.Email,
                    CustomerEmail = billing.Order.User.Email,
                    Amount = billing.TotalAmount,
                    Status = (int)billing.PaymentStatus,
                    Date = billing.CreatedAt.ToString("dd/MM/yyyy HH:mm")
                }
            }, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public JsonResult ProcessPaymentRequest(int id)
        {
            try
            {
                var billing = _db.Billings.Include(b => b.Order).Include(b => b.Order.User).FirstOrDefault(b => b.BillingId == id);
                if (billing == null) return Json(new { success = false, message = "Không tìm thấy hóa đơn!" });

                string customerEmail = billing.Order.User.Email;
                if (string.IsNullOrEmpty(customerEmail))
                {
                    return Json(new { success = false, message = "Khách hàng không có email để gửi!" });
                }

                string bankBin = "970422";
                string bankAccount = "123456789";
                string accountName = "NHA HANG DATN";

                string qrUrl = $"https://img.vietqr.io/image/{bankBin}-{bankAccount}-compact.png?amount={(int)billing.TotalAmount}&addInfo={billing.InvoiceNumber}&accountName={accountName}";

                bool isEmailSent = SendInvoiceEmail(billing, qrUrl, customerEmail);

                if (isEmailSent)
                {
                    return Json(new
                    {
                        success = true,
                        message = "Đã gửi hóa đơn và mã QR qua Email thành công!",
                        amount = billing.TotalAmount,
                        invoiceNo = billing.InvoiceNumber
                    });
                }
                else
                {
                    return Json(new { success = false, message = "Không thể gửi Email. Vui lòng kiểm tra lại cấu hình SMTP!" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }

        private bool SendInvoiceEmail(Billing billing, string qrUrl, string toEmail)
        {
            try
            {
                string fromEmail = "nvtu237@gmail.com";
                string appPassword = "ehnr wpvn cvoz zjva";
                string customerName = billing.Order.User.FullName ?? billing.Order.User.Email;
                string emailBody = $@"
                <div style='font-family: Arial, sans-serif; max-width: 650px; margin: 0 auto; color: #333; line-height: 1.6;'>
                    <h2 style='color: #0f172a; margin-bottom: 5px; font-size: 22px;'>Hóa đơn #{billing.InvoiceNumber}</h2>
                    <p style='color: #64748b; margin-top: 0; font-size: 14px;'>Tham chiếu Đơn hàng: {billing.Order.OrderNumber}</p>
                    
                    <table width='100%' cellpadding='0' cellspacing='0' style='margin-top: 20px; border-collapse: separate; border-spacing: 15px 0;'>
                        <tr>
                            <td width='60%' valign='top'>
                                <div style='background-color: #f9fafb; border-radius: 8px; padding: 20px; border: 1px solid #f1f5f9; margin-bottom: 15px;'>
                                    <p style='margin: 0 0 15px 0; font-size: 13px; font-weight: bold; color: #94a3b8; text-transform: uppercase;'>THÔNG TIN KHÁCH HÀNG</p>
                                    <table width='100%' cellpadding='4' cellspacing='0' style='font-size: 14px;'>
                                        <tr>
                                            <td style='color: #64748b; width: 100px;'>Khách hàng:</td>
                                            <td style='font-weight: bold; color: #0f172a;'>{customerName}</td>
                                        </tr>
                                        <tr>
                                            <td style='color: #64748b;'>Email liên hệ:</td>
                                            <td style='font-weight: bold; color: #0f172a;'>{toEmail}</td>
                                        </tr>
                                        <tr>
                                            <td style='color: #64748b;'>Thời gian tạo:</td>
                                            <td style='font-weight: bold; color: #0f172a;'>{billing.CreatedAt.ToString("dd/MM/yyyy HH:mm")}</td>
                                        </tr>
                                    </table>
                                </div>

                                <div style='background-color: #fff7ed; border-radius: 8px; padding: 20px; border: 1px solid #ffedd5;'>
                                    <table width='100%'>
                                        <tr>
                                            <td style='font-size: 16px; font-weight: 600; color: #334155;'>Tổng thanh toán:</td>
                                            <td align='right' style='font-size: 24px; font-weight: bold; color: #ea580c;'>{billing.TotalAmount.ToString("N0")} ₫</td>
                                        </tr>
                                        <tr>
                                            <td colspan='2' style='padding-top: 10px; font-size: 14px;'>
                                                <span style='color: #334155;'>Trạng thái:</span> 
                                                <span style='color: #d97706; font-weight: bold;'>Chưa thanh toán</span>
                                            </td>
                                        </tr>
                                    </table>
                                </div>
                            </td>

                            <td width='40%' valign='top'>
                                <div style='border: 2px dashed #cbd5e1; border-radius: 8px; padding: 20px; text-align: center; background-color: #f8fafc;'>
                                    <p style='margin: 0 0 15px 0; font-size: 14px; font-weight: bold; color: #1e293b;'>Quét QR để thanh toán</p>
                                    <img src='{qrUrl}' alt='QR Code' style='width: 100%; max-width: 180px; height: auto; border-radius: 8px; border: 1px solid #e2e8f0; padding: 5px; background: white;' />
                                    <p style='margin: 15px 0 0 0; font-size: 12px; color: #64748b;'>Hỗ trợ bởi VietQR</p>
                                </div>
                            </td>
                        </tr>
                    </table>
                    <div style='margin-top: 30px; text-align: center; font-size: 13px; color: #94a3b8;'>
                        Email này được gửi tự động từ Hệ thống Quản lý Nhà hàng.
                    </div>
                </div>";

                using (MailMessage mail = new MailMessage())
                {
                    mail.From = new MailAddress(fromEmail, "Nhà Hàng DATN");
                    mail.To.Add(toEmail);
                    mail.Subject = $"[Hóa Đơn] Yêu cầu thanh toán đơn hàng #{billing.InvoiceNumber}";
                    mail.Body = emailBody;
                    mail.IsBodyHtml = true;

                    using (SmtpClient smtp = new SmtpClient("smtp.gmail.com", 587))
                    {
                        smtp.Credentials = new NetworkCredential(fromEmail, appPassword);
                        smtp.EnableSsl = true;
                        smtp.Send(mail);
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("LỖI GỬI MAIL: " + ex.Message);
                return false;
            }
        }

        [HttpPost]
        public JsonResult ConfirmPayment(int id)
        {
            var billing = _db.Billings.Find(id);
            if (billing != null)
            {
                billing.PaymentStatus = PaymentStatus.Paid;
                billing.PaymentDate = DateTime.Now;
                billing.PaymentMethod = "Chuyển khoản (QR/Tiền mặt)";
                _db.SaveChanges();

                var hubContext = Microsoft.AspNet.SignalR.GlobalHost.ConnectionManager.GetHubContext<RestaurantManagementSystem.Hubs.RestaurantHub>();
                hubContext.Clients.All.updateAdminData();
                hubContext.Clients.All.updateCustomerData();

                return Json(new { success = true });
            }
            return Json(new { success = false });
        }

        [HttpGet]
        public JsonResult CheckPaymentStatus(int id)
        {
            var billing = _db.Billings.Find(id);
            if (billing != null && billing.PaymentStatus == PaymentStatus.Paid)
            {
                return Json(new { isPaid = true }, JsonRequestBehavior.AllowGet);
            }
            return Json(new { isPaid = false }, JsonRequestBehavior.AllowGet);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _db.Dispose();
            base.Dispose(disposing);
        }
    }
}