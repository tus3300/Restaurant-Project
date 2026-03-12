using System;

namespace RestaurantManagementSystem.Helpers
{
    public static class DateTimeHelper
    {
        public static DateTime GetCurrentDateTime()
        {
            return DateTime.Now;
        }

        public static string FormatDateTime(DateTime dateTime, string format = "dd/MM/yyyy HH:mm")
        {
            return dateTime.ToString(format);
        }

        public static string FormatDate(DateTime dateTime)
        {
            return dateTime.ToString("dd/MM/yyyy");
        }

        public static string FormatTime(TimeSpan time)
        {
            return time.ToString(@"hh\:mm");
        }

        public static bool IsValidReservationDate(DateTime reservationDate)
        {
            // Ngày đặt bàn phải từ hôm nay trở đi
            return reservationDate.Date >= DateTime.Now.Date;
        }

        public static bool IsValidReservationTime(DateTime reservationDate, TimeSpan reservationTime)
        {
            // Nếu đặt bàn trong ngày hôm nay
            if (reservationDate.Date == DateTime.Now.Date)
            {
                // Giờ đặt phải sau giờ hiện tại ít nhất 1 tiếng
                var currentTime = DateTime.Now.TimeOfDay;
                var minTime = currentTime.Add(TimeSpan.FromHours(1));
                return reservationTime > minTime;
            }

            // Nếu đặt bàn trong tương lai thì hợp lệ
            return true;
        }

        public static bool IsOpeningHours(TimeSpan time)
        {
            // Giờ mở cửa: 9:00 - 22:00
            var openTime = new TimeSpan(9, 0, 0);
            var closeTime = new TimeSpan(22, 0, 0);

            return time >= openTime && time <= closeTime;
        }

        public static string GetTimeAgo(DateTime dateTime)
        {
            var timeSpan = DateTime.Now - dateTime;

            if (timeSpan.TotalMinutes < 1)
                return "Vừa xong";

            if (timeSpan.TotalMinutes < 60)
                return $"{(int)timeSpan.TotalMinutes} phút trước";

            if (timeSpan.TotalHours < 24)
                return $"{(int)timeSpan.TotalHours} giờ trước";

            if (timeSpan.TotalDays < 7)
                return $"{(int)timeSpan.TotalDays} ngày trước";

            if (timeSpan.TotalDays < 30)
                return $"{(int)(timeSpan.TotalDays / 7)} tuần trước";

            if (timeSpan.TotalDays < 365)
                return $"{(int)(timeSpan.TotalDays / 30)} tháng trước";

            return $"{(int)(timeSpan.TotalDays / 365)} năm trước";
        }

        public static DateTime StartOfDay(DateTime date)
        {
            return date.Date;
        }

        public static DateTime EndOfDay(DateTime date)
        {
            return date.Date.AddDays(1).AddTicks(-1);
        }

        public static DateTime StartOfMonth(DateTime date)
        {
            return new DateTime(date.Year, date.Month, 1);
        }

        public static DateTime EndOfMonth(DateTime date)
        {
            return new DateTime(date.Year, date.Month, 1).AddMonths(1).AddTicks(-1);
        }

        public static DateTime StartOfYear(DateTime date)
        {
            return new DateTime(date.Year, 1, 1);
        }

        public static DateTime EndOfYear(DateTime date)
        {
            return new DateTime(date.Year, 12, 31, 23, 59, 59);
        }

        public static int GetAge(DateTime birthDate)
        {
            var today = DateTime.Today;
            var age = today.Year - birthDate.Year;

            if (birthDate.Date > today.AddYears(-age))
                age--;

            return age;
        }
    }
}