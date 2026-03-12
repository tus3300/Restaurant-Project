using System;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using System.Configuration;

namespace RestaurantManagementSystem.Helpers
{
    public class EmailService
    {
        private readonly string _smtpHost;
        private readonly int _smtpPort;
        private readonly string _smtpUsername;
        private readonly string _smtpPassword;
        private readonly string _fromEmail;
        private readonly string _fromName;

        public EmailService()
        {
            _smtpHost = ConfigurationManager.AppSettings["SmtpHost"] ?? "smtp.gmail.com";
            _smtpPort = int.Parse(ConfigurationManager.AppSettings["SmtpPort"] ?? "587");
            _smtpUsername = ConfigurationManager.AppSettings["SmtpUsername"];
            _smtpPassword = ConfigurationManager.AppSettings["SmtpPassword"];
            _fromEmail = ConfigurationManager.AppSettings["FromEmail"];
            _fromName = ConfigurationManager.AppSettings["FromName"] ?? "Restaurant Management";
        }

        public async Task<bool> SendEmailAsync(string toEmail, string subject, string body)
        {
            try
            {
                using (var client = new SmtpClient(_smtpHost, _smtpPort))
                {
                    client.EnableSsl = true;
                    client.Credentials = new NetworkCredential(_smtpUsername, _smtpPassword);

                    var mailMessage = new MailMessage
                    {
                        From = new MailAddress(_fromEmail, _fromName),
                        Subject = subject,
                        Body = body,
                        IsBodyHtml = true
                    };

                    mailMessage.To.Add(toEmail);

                    await client.SendMailAsync(mailMessage);
                    return true;
                }
            }
            catch (Exception ex)
            {
                // Log error
                System.Diagnostics.Debug.WriteLine($"Error sending email: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> SendVerificationEmailAsync(string toEmail, string fullName, string verificationLink)
        {
            string subject = "Xác nhận tài khoản - Restaurant Management";
            string body = $@"
                <html>
                <body style='font-family: Arial, sans-serif;'>
                    <h2>Xin chào {fullName},</h2>
                    <p>Cảm ơn bạn đã đăng ký tài khoản tại Restaurant Management.</p>
                    <p>Vui lòng nhấn vào liên kết dưới đây để xác nhận email của bạn:</p>
                    <p><a href='{verificationLink}' style='background-color: #4CAF50; color: white; padding: 10px 20px; text-decoration: none; border-radius: 5px;'>Xác nhận Email</a></p>
                    <p>Hoặc sao chép liên kết sau vào trình duyệt:</p>
                    <p>{verificationLink}</p>
                    <p>Liên kết này sẽ hết hạn sau 24 giờ.</p>
                    <br>
                    <p>Trân trọng,</p>
                    <p>Restaurant Management Team</p>
                </body>
                </html>
            ";

            return await SendEmailAsync(toEmail, subject, body);
        }

        public async Task<bool> SendPasswordResetEmailAsync(string toEmail, string fullName, string resetLink)
        {
            string subject = "Đặt lại mật khẩu - Restaurant Management";
            string body = $@"
                <html>
                <body style='font-family: Arial, sans-serif;'>
                    <h2>Xin chào {fullName},</h2>
                    <p>Chúng tôi nhận được yêu cầu đặt lại mật khẩu cho tài khoản của bạn.</p>
                    <p>Vui lòng nhấn vào liên kết dưới đây để đặt lại mật khẩu:</p>
                    <p><a href='{resetLink}' style='background-color: #2196F3; color: white; padding: 10px 20px; text-decoration: none; border-radius: 5px;'>Đặt lại mật khẩu</a></p>
                    <p>Hoặc sao chép liên kết sau vào trình duyệt:</p>
                    <p>{resetLink}</p>
                    <p>Liên kết này sẽ hết hạn sau 1 giờ.</p>
                    <p>Nếu bạn không yêu cầu đặt lại mật khẩu, vui lòng bỏ qua email này.</p>
                    <br>
                    <p>Trân trọng,</p>
                    <p>Restaurant Management Team</p>
                </body>
                </html>
            ";

            return await SendEmailAsync(toEmail, subject, body);
        }

        public async Task<bool> SendReservationConfirmationAsync(string toEmail, string fullName, DateTime reservationDate, TimeSpan reservationTime, string tableNumber)
        {
            string subject = "Xác nhận đặt bàn - Restaurant Management";
            string body = $@"
                <html>
                <body style='font-family: Arial, sans-serif;'>
                    <h2>Xin chào {fullName},</h2>
                    <p>Đặt bàn của bạn đã được xác nhận thành công!</p>
                    <div style='background-color: #f5f5f5; padding: 15px; border-radius: 5px; margin: 20px 0;'>
                        <p><strong>Thông tin đặt bàn:</strong></p>
                        <ul>
                            <li>Ngày: {reservationDate:dd/MM/yyyy}</li>
                            <li>Giờ: {reservationTime}</li>
                            <li>Bàn số: {tableNumber}</li>
                        </ul>
                    </div>
                    <p>Chúng tôi rất mong được phục vụ bạn!</p>
                    <br>
                    <p>Trân trọng,</p>
                    <p>Restaurant Management Team</p>
                </body>
                </html>
            ";

            return await SendEmailAsync(toEmail, subject, body);
        }

        public async Task<bool> SendOrderConfirmationAsync(string toEmail, string fullName, string orderNumber, decimal totalAmount)
        {
            string subject = "Xác nhận đơn hàng - Restaurant Management";
            string body = $@"
                <html>
                <body style='font-family: Arial, sans-serif;'>
                    <h2>Xin chào {fullName},</h2>
                    <p>Đơn hàng của bạn đã được xác nhận!</p>
                    <div style='background-color: #f5f5f5; padding: 15px; border-radius: 5px; margin: 20px 0;'>
                        <p><strong>Thông tin đơn hàng:</strong></p>
                        <ul>
                            <li>Mã đơn hàng: {orderNumber}</li>
                            <li>Tổng tiền: {totalAmount:N0} VNĐ</li>
                        </ul>
                    </div>
                    <p>Cảm ơn bạn đã đặt hàng tại nhà hàng của chúng tôi!</p>
                    <br>
                    <p>Trân trọng,</p>
                    <p>Restaurant Management Team</p>
                </body>
                </html>
            ";

            return await SendEmailAsync(toEmail, subject, body);
        }
    }
}