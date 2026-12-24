namespace ParentControl.Web.Models
{
    public class NotificationDevice
    {
        public int Id { get; set; }

        // ==========================================
        // THÔNG TIN THIẾT BỊ
        // ==========================================

        // ID duy nhất của thiết bị
        public string DeviceId { get; set; } = "";

        // Tên hiển thị
        public string DeviceName { get; set; } = "";

        // iOS / Windows
        public string Platform { get; set; } = "";

        // FCM registration token
        public string FcmToken { get; set; } = "";

        public DateTime CreatedAt { get; set; }

        public DateTime LastSeen { get; set; }


        // ==========================================
        // THÔNG TIN ACTIVITY
        // ==========================================

        // Có đang sử dụng trình duyệt hay không
        public bool IsBrowserActive { get; set; }

        // Tên trình duyệt
        // Ví dụ: Chrome / Edge / Firefox
        public string BrowserName { get; set; } = "";

        // Tên ứng dụng
        // Ví dụ: Google Chrome / Microsoft Edge
        public string ApplicationName { get; set; } = "";

        // Tiêu đề cửa sổ hiện tại
        public string WindowTitle { get; set; } = "";

        // Tổng số giây sử dụng
        public long UsageSeconds { get; set; }
    }
}