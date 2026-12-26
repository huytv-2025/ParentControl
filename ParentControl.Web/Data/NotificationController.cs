using FirebaseAdmin.Messaging;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using ParentControl.Web.Data;
using ParentControl.Web.Hubs;
using ParentControl.Web.Models;

namespace ParentControl.Web.Controllers
{
    [ApiController]
    [Route("api/notification")]
    public class NotificationController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IHubContext<NotificationHub> _hubContext;

        public NotificationController(
            ApplicationDbContext context,
            IHubContext<NotificationHub> hubContext)
        {
            _context = context;
            _hubContext = hubContext;
        }

        private string Nha => DangNhap.Nha(User);

        // Chỉ tìm thấy thiết bị của đúng nhà
        private Task<NotificationDevice?> TimMay(string deviceId)
        {
            var nha = Nha;
            return _context.NotificationDevices
                .FirstOrDefaultAsync(x => x.DeviceId == deviceId && x.FamilyCode == nha);
        }

        private IActionResult KhongThay() =>
            NotFound(new { success = false, error = "Không tìm thấy thiết bị." });

        private IActionResult Loi(Exception ex)
        {
            Console.WriteLine(ex.ToString());
            return StatusCode(500, new { success = false, error = ex.Message });
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterTokenRequest request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.DeviceId) ||
                    string.IsNullOrWhiteSpace(request.Token))
                    return BadRequest(new { success = false, error = "DeviceId hoặc FCM Token trống." });

                var device = await _context.NotificationDevices
                    .FirstOrDefaultAsync(x => x.DeviceId == request.DeviceId);

                if (device != null && device.FamilyCode != Nha)
                    return StatusCode(403, new { success = false, error = "Thiết bị thuộc nhà khác." });

                if (device == null)
                {
                    device = new NotificationDevice
                    {
                        DeviceId = request.DeviceId,
                        DeviceName = "Thiết bị",
                        FamilyCode = Nha,
                        CreatedAt = DateTime.Now
                    };
                    _context.NotificationDevices.Add(device);
                }

                if (!string.IsNullOrWhiteSpace(request.DeviceName))
                    device.DeviceName = request.DeviceName;
                device.Platform = request.Platform;
                device.FcmToken = request.Token;
                device.LastSeen = DateTime.Now;

                await _context.SaveChangesAsync();
                return Ok(new { success = true, deviceId = device.DeviceId, deviceName = device.DeviceName });
            }
            catch (Exception ex) { return Loi(ex); }
        }

        [HttpGet("devices")]
        public async Task<IActionResult> GetDevices()
        {
            try
            {
                var nha = Nha;
                var devices = await _context.NotificationDevices
                    .Where(x => x.FamilyCode == nha)
                    .OrderByDescending(x => x.LastSeen)
                    .Select(x => new { x.Id, x.DeviceId, x.DeviceName, x.Platform, x.CreatedAt, x.LastSeen })
                    .ToListAsync();
                return Ok(devices);
            }
            catch (Exception ex) { return Loi(ex); }
        }

        [HttpPost("send")]
        public async Task<IActionResult> Send([FromBody] SendNotificationRequest request)
        {
            try
            {
                var device = await TimMay(request.DeviceId);
                if (device == null) return KhongThay();

                var title = string.IsNullOrWhiteSpace(request.Title) ? "ParentControl" : request.Title;
                var body = string.IsNullOrWhiteSpace(request.Body) ? "Bạn có một cảnh báo mới." : request.Body;

                // Windows Agent
                await _hubContext.Clients.Group(device.DeviceId)
                    .SendAsync("ParentControlAlert", title, body, request.DurationMinutes);

                // Điện thoại (FCM)
                string? messageId = null;
                if (!string.IsNullOrWhiteSpace(device.FcmToken))
                {
                    messageId = await FirebaseMessaging.DefaultInstance.SendAsync(new Message
                    {
                        Token = device.FcmToken,
                        Data = new Dictionary<string, string>
                        {
                            ["title"] = title,
                            ["body"] = body,
                            ["minutes"] = request.DurationMinutes.ToString()
                        },
                        Android = new AndroidConfig { Priority = Priority.High },
                        Webpush = new WebpushConfig
                        {
                            Headers = new Dictionary<string, string> { ["Urgency"] = "high" }
                        }
                    });
                }

                return Ok(new
                {
                    success = true,
                    messageId,
                    deviceId = device.DeviceId,
                    deviceName = device.DeviceName,
                    platform = device.Platform
                });
            }
            catch (Exception ex) { return Loi(ex); }
        }

        [HttpPost("voice-send")]
        public async Task<IActionResult> SendVoice([FromBody] SendVoiceNotificationRequest request)
        {
            try
            {
                var validSoundIds = new[] { "canhbao1", "canhbao2", "canhbao3", "canhbao4", "canhbao5", "canhbao6" };
                if (!validSoundIds.Contains(request.SoundId))
                    return BadRequest(new { success = false, error = "SoundId không hợp lệ." });

                var device = await TimMay(request.DeviceId);
                if (device == null) return KhongThay();

                var title = string.IsNullOrWhiteSpace(request.Title) ? "🎙️ ParentControl - Cảnh báo" : request.Title;
                var body = string.IsNullOrWhiteSpace(request.Body) ? "Bạn có một cảnh báo mới." : request.Body;

                await _hubContext.Clients.Group(device.DeviceId)
                    .SendAsync("ParentControlVoiceAlert", title, body, request.SoundId, request.DurationMinutes);

                return Ok(new
                {
                    success = true,
                    deviceId = device.DeviceId,
                    deviceName = device.DeviceName,
                    platform = device.Platform,
                    soundId = request.SoundId
                });
            }
            catch (Exception ex) { return Loi(ex); }
        }

        [HttpPost("emergency-alarm")]
        public async Task<IActionResult> SendEmergencyAlarm([FromBody] SendNotificationRequest request)
        {
            var device = await TimMay(request.DeviceId);
            if (device == null) return KhongThay();

            var title = string.IsNullOrWhiteSpace(request.Title) ? "🚨 KHẨN CẤP TỪ BỐ MẸ" : request.Title;
            var body = string.IsNullOrWhiteSpace(request.Body) ? "Dừng sử dụng điện thoại ngay lập tức!" : request.Body;

            await _hubContext.Clients.Group(device.DeviceId)
                .SendAsync("ParentControlAlert", title, body,
                    request.DurationMinutes > 0 ? request.DurationMinutes : 5);

            var token = device.FcmToken;
            if (!string.IsNullOrWhiteSpace(token))
            {
                _ = Task.Run(async () =>
                {
                    for (int i = 1; i <= 5; i++)
                    {
                        try
                        {
                            await FirebaseMessaging.DefaultInstance.SendAsync(new Message
                            {
                                Token = token,
                                Notification = new Notification { Title = $"{title} ({i}/5)", Body = body },
                                Data = new Dictionary<string, string>
                                {
                                    ["title"] = title,
                                    ["body"] = body,
                                    ["type"] = "emergency",
                                    ["count"] = i.ToString()
                                },
                                Apns = new ApnsConfig
                                {
                                    Headers = new Dictionary<string, string> { ["apns-priority"] = "10" },
                                    Aps = new Aps { Sound = "default" }
                                },
                                Webpush = new WebpushConfig
                                {
                                    Headers = new Dictionary<string, string> { ["Urgency"] = "high" }
                                }
                            });
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"[EMERGENCY ALARM ERROR lần {i}]: {ex.Message}");
                        }

                        if (i < 5) await Task.Delay(3000);
                    }
                });
            }

            return Ok(new
            {
                success = true,
                message = "Đã kích hoạt báo động khẩn cấp 5 lần liên tiếp!",
                deviceId = device.DeviceId,
                deviceName = device.DeviceName
            });
        }
    }

    public class RegisterTokenRequest
    {
        public string DeviceId { get; set; } = "";
        public string DeviceName { get; set; } = "";
        public string Platform { get; set; } = "";
        public string Token { get; set; } = "";
    }

    public class SendNotificationRequest
    {
        public string DeviceId { get; set; } = "";
        public string Title { get; set; } = "";
        public string Body { get; set; } = "";
        public int DurationMinutes { get; set; } = 0;
    }

    public class SendVoiceNotificationRequest
    {
        public string DeviceId { get; set; } = "";
        public string SoundId { get; set; } = "";
        public string Title { get; set; } = "";
        public string Body { get; set; } = "";
        public int DurationMinutes { get; set; } = 0;
    }
}