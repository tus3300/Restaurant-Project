using System;
using System.IO;
using System.Linq;
using System.Web;

namespace RestaurantManagementSystem.Helpers
{
    public class ImageUploadHelper
    {
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
        private const int MaxFileSize = 5 * 1024 * 1024; // 5MB

        public static class Folders
        {
            public const string Products = "Products";
            public const string Categories = "Categories";
            public const string Users = "Users";
        }

        public static string UploadImage(HttpPostedFileBase file, string folder)
        {
            if (file == null || file.ContentLength == 0)
            {
                return null;
            }

            // Validate file size
            if (file.ContentLength > MaxFileSize)
            {
                throw new Exception("Kích thước file không được vượt quá 5MB");
            }

            // Validate file extension
            string extension = Path.GetExtension(file.FileName).ToLower();
            if (!AllowedExtensions.Contains(extension))
            {
                throw new Exception("Chỉ chấp nhận file ảnh: jpg, jpeg, png, gif, webp");
            }

            try
            {
                // Tạo tên file unique
                string fileName = $"{Guid.NewGuid()}{extension}";

                // Tạo đường dẫn thư mục
                string uploadPath = HttpContext.Current.Server.MapPath($"~/Content/Images/{folder}");

                // Tạo thư mục nếu chưa tồn tại
                if (!Directory.Exists(uploadPath))
                {
                    Directory.CreateDirectory(uploadPath);
                }

                // Lưu file
                string filePath = Path.Combine(uploadPath, fileName);
                file.SaveAs(filePath);

                // Trả về đường dẫn relative
                return $"/Content/Images/{folder}/{fileName}";
            }
            catch (Exception ex)
            {
                throw new Exception($"Lỗi khi upload file: {ex.Message}");
            }
        }

        public static bool DeleteImage(string imageUrl)
        {
            if (string.IsNullOrEmpty(imageUrl))
            {
                return false;
            }

            try
            {
                string filePath = HttpContext.Current.Server.MapPath($"~{imageUrl}");

                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error deleting image: {ex.Message}");
                return false;
            }
        }

        public static string UpdateImage(HttpPostedFileBase newFile, string oldImageUrl, string folder)
        {
            // Xóa ảnh cũ nếu có
            if (!string.IsNullOrEmpty(oldImageUrl))
            {
                DeleteImage(oldImageUrl);
            }

            // Upload ảnh mới
            return UploadImage(newFile, folder);
        }

        public static bool IsValidImageFile(HttpPostedFileBase file)
        {
            if (file == null || file.ContentLength == 0)
            {
                return false;
            }

            // Check file size
            if (file.ContentLength > MaxFileSize)
            {
                return false;
            }

            // Check extension
            string extension = Path.GetExtension(file.FileName).ToLower();
            return AllowedExtensions.Contains(extension);
        }

        public static string GetImageFullPath(string imageUrl)
        {
            if (string.IsNullOrEmpty(imageUrl))
            {
                return "/Content/Images/default-image.png";
            }

            return imageUrl;
        }
    }
}