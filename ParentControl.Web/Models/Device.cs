namespace ParentControl.Web.Models;

public class Device
{
    public int Id { get; set; }

    public string DeviceName { get; set; } = "";

    public string Platform { get; set; } = "";

    public string? FcmToken { get; set; }

    public bool IsOnline { get; set; }

    public DateTime? LastSeen { get; set; }
}