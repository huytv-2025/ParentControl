namespace ParentControl.Web.Models
{
    public class NotificationDevice
    {
        public int Id { get; set; }
        public string FamilyCode { get; set; } = "huy";
        public string DeviceId { get; set; } = "";
        public string DeviceName { get; set; } = "";
        public string Platform { get; set; } = "";
        public string FcmToken { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public DateTime LastSeen { get; set; }
        public bool IsBrowserActive { get; set; }
        public string BrowserName { get; set; } = "";
        public string ApplicationName { get; set; } = "";
        public string WindowTitle { get; set; } = "";
        public long UsageSeconds { get; set; }
    }
}