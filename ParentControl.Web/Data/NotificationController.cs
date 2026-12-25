using FirebaseAdmin.Messaging;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.SignalR;

using ParentControl.Web.Data;
using ParentControl.Web.Models;
using ParentControl.Web.Hubs;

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


        // =====================================================
        // 1. ĐĂNG KÝ / CẬP NHẬT THIẾT BỊ CÓ FCM
        // =====================================================

        [HttpPost("register")]
        public async Task<IActionResult> Register(
            [FromBody] RegisterTokenRequest request)
        {
            try
            {
                // ==========================================
                // KIỂM TRA REQUEST
                // ==========================================

                if (request == null)
                {
                    return BadRequest(new
                    {
                        success = false,
                        error = "Request bị null."
                    });
                }

                if (string.IsNullOrWhiteSpace(request.DeviceId))
                {
                    return BadRequest(new
                    {
                        success = false,
                        error = "DeviceId trống."
                    });
                }

                if (string.IsNullOrWhiteSpace(request.Token))
                {
                    return BadRequest(new
                    {
                        success = false,
                        error = "FCM Token trống."
                    });
                }


                // ==========================================
                // TÌM DEVICE
                // ==========================================

                var device =
                    await _context.NotificationDevices
                        .FirstOrDefaultAsync(
                            x => x.DeviceId == request.DeviceId);


                // ==========================================
                // TẠO DEVICE MỚI
                // ==========================================

                if (device == null)
                {
                    device = new NotificationDevice
                    {
                        DeviceId = request.DeviceId,

                        DeviceName =
                            string.IsNullOrWhiteSpace(
                                request.DeviceName)
                            ? "Thiết bị"
                            : request.DeviceName,

                        Platform = request.Platform,

                        FcmToken = request.Token,

                        CreatedAt = DateTime.Now,

                        LastSeen = DateTime.Now
                    };

                    _context.NotificationDevices.Add(device);

                    Console.WriteLine(
                        "[FCM] Tạo thiết bị mới: "
                        + request.DeviceId);
                }
                else
                {
                    // ======================================
                    // CẬP NHẬT DEVICE
                    // ======================================

                    device.DeviceName =
                        string.IsNullOrWhiteSpace(
                            request.DeviceName)
                        ? device.DeviceName
                        : request.DeviceName;

                    device.Platform =
                        request.Platform;

                    device.FcmToken =
                        request.Token;

                    device.LastSeen =
                        DateTime.Now;

                    Console.WriteLine(
                        "[FCM] Cập nhật thiết bị: "
                        + request.DeviceId);
                }


                await _context.SaveChangesAsync();


                Console.WriteLine(
                    "====================================");

                Console.WriteLine(
                    "===== FCM DEVICE REGISTERED =====");

                Console.WriteLine(
                    "DeviceId = "
                    + device.DeviceId);

                Console.WriteLine(
                    "DeviceName = "
                    + device.DeviceName);

                Console.WriteLine(
                    "Platform = "
                    + device.Platform);

                Console.WriteLine(
                    "Has FCM Token = "
                    + !string.IsNullOrWhiteSpace(
                        device.FcmToken));

                Console.WriteLine(
                    "====================================");


                return Ok(new
                {
                    success = true,

                    deviceId =
                        device.DeviceId,

                    deviceName =
                        device.DeviceName
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    "===== REGISTER ERROR =====");

                Console.WriteLine(
                    ex.ToString());

                Console.WriteLine(
                    "==========================");


                return StatusCode(500, new
                {
                    success = false,

                    error =
                        ex.Message,

                    detail =
                        ex.ToString()
                });
            }
        }


        // =====================================================
        // 2. LẤY DANH SÁCH THIẾT BỊ
        // =====================================================

        [HttpGet("devices")]
        public async Task<IActionResult> GetDevices()
        {
            try
            {
                Console.WriteLine(
                    "====================================");

                Console.WriteLine(
                    "GET /api/notification/devices");

                Console.WriteLine(
                    "====================================");


                var devices =
                    await _context.NotificationDevices
                        .OrderByDescending(
                            x => x.LastSeen)
                        .Select(x => new
                        {
                            x.Id,

                            x.DeviceId,

                            x.DeviceName,

                            x.Platform,

                            x.CreatedAt,

                            x.LastSeen
                        })
                        .ToListAsync();


                Console.WriteLine(
                    $"Đã lấy được {devices.Count} thiết bị.");


                return Ok(devices);
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    "====================================");

                Console.WriteLine(
                    "GET DEVICES ERROR");

                Console.WriteLine(
                    ex.ToString());

                Console.WriteLine(
                    "====================================");


                return StatusCode(500, new
                {
                    success = false,

                    type =
                        ex.GetType().FullName,

                    error =
                        ex.Message,

                    detail =
                        ex.ToString(),

                    innerException =
                        ex.InnerException?.ToString()
                });
            }
        }


        // =====================================================
        // 3. GỬI CẢNH BÁO
        // =====================================================

        [HttpPost("send")]
        public async Task<IActionResult> Send(
            [FromBody] SendNotificationRequest request)
        {
            try
            {
                // ==========================================
                // 1. KIỂM TRA REQUEST
                // ==========================================

                if (request == null)
                {
                    return BadRequest(new
                    {
                        success = false,
                        error = "Request bị null."
                    });
                }


                if (string.IsNullOrWhiteSpace(
                    request.DeviceId))
                {
                    return BadRequest(new
                    {
                        success = false,
                        error = "DeviceId trống."
                    });
                }


                // ==========================================
                // 2. TÌM DEVICE
                // ==========================================

                var device =
                    await _context.NotificationDevices
                        .FirstOrDefaultAsync(
                            x => x.DeviceId
                                == request.DeviceId);


                if (device == null)
                {
                    return NotFound(new
                    {
                        success = false,

                        error =
                            "Không tìm thấy thiết bị có DeviceId: "
                            + request.DeviceId
                    });
                }


                // ==========================================
                // 3. TITLE
                // ==========================================

                if (string.IsNullOrWhiteSpace(request.Title))
                {
                    request.Title = "ParentControl";
                }

                if (string.IsNullOrWhiteSpace(request.Body))
                {
                    request.Body = "Bạn có một cảnh báo mới.";
                }


                // ==========================================
                // 4. BODY
                // ==========================================

                if (string.IsNullOrWhiteSpace(
                    request.Body))
                {
                    request.Body =
                        "Bạn có một cảnh báo mới.";
                }


                // ==========================================
                // 5. DEVICE INFORMATION
                // ==========================================

                Console.WriteLine(
                    "====================================");

                Console.WriteLine(
                    "===== DEVICE FOUND =====");

                Console.WriteLine(
                    "DeviceId = "
                    + device.DeviceId);

                Console.WriteLine(
                    "DeviceName = "
                    + device.DeviceName);

                Console.WriteLine(
                    "Platform = "
                    + device.Platform);

                Console.WriteLine(
                    "Has FCM Token = "
                    + !string.IsNullOrWhiteSpace(
                        device.FcmToken));

                Console.WriteLine(
                    "Title = "
                    + request.Title);

                Console.WriteLine(
                    "Body = "
                    + request.Body);

                Console.WriteLine(
                    "====================================");


                // =================================================
                // 6. GỬI SIGNALR
                //
                // WINDOWS AGENT SẼ NHẬN Ở ĐÂY
                // =================================================

                Console.WriteLine("===== SIGNALR SEND START =====");

                await _hubContext.Clients
                    .Group(device.DeviceId)
                    .SendAsync(
                        "ParentControlAlert",
                        request.Title,
                        request.Body,
                        request.DurationMinutes
                    );

                Console.WriteLine("===== SIGNALR SEND FINISHED =====");

                Console.WriteLine("DeviceId = " + device.DeviceId);
                Console.WriteLine("Title = " + request.Title);
                Console.WriteLine("Body = " + request.Body);


                // =================================================
                // 7. GỬI FCM NẾU CÓ TOKEN
                // =================================================

                string? messageId = null;


                if (!string.IsNullOrWhiteSpace(
                    device.FcmToken))
                {
                    Console.WriteLine(
                        "====================================");

                    Console.WriteLine(
                        "===== GỬI FCM =====");

                    Console.WriteLine(
                        "DeviceId = "
                        + device.DeviceId);

                    Console.WriteLine(
                        "Platform = "
                        + device.Platform);

                    Console.WriteLine(
                        "====================================");




                //    string? messageId = null;

                    if (!string.IsNullOrWhiteSpace(device.FcmToken))
                    {
                        var message = new Message
                        {
                            Token = device.FcmToken,
                            Data = new Dictionary<string, string>
                            {
                                ["title"] = request.Title,
                                ["body"] = request.Body,
                                ["minutes"] = request.DurationMinutes.ToString()
                            },
                            Android = new AndroidConfig
                            {
                                Priority = Priority.High
                            },
                            Webpush = new WebpushConfig
                            {
                                Headers = new Dictionary<string, string>
                                {
                                    ["Urgency"] = "high"
                                }
                            }
                        };

                        messageId = await FirebaseMessaging
                            .DefaultInstance
                            .SendAsync(message);
                    }
                    else
                    {
                        Console.WriteLine("Không có FCM Token -> chỉ gửi SignalR");
                    }

                    Console.WriteLine(
                        "===== FCM SEND COMPLETED =====");

                    Console.WriteLine(
                        "MessageId = "
                        + messageId);
                }
                else
                {
                    Console.WriteLine(
                        "====================================");

                    Console.WriteLine(
                        "===== KHÔNG CÓ FCM TOKEN =====");

                    Console.WriteLine(
                        "Thiết bị này chỉ sử dụng SignalR.");

                    Console.WriteLine(
                        "====================================");
                }


                // ==========================================
                // 8. HOÀN TẤT
                // ==========================================

                Console.WriteLine(
                    "====================================");

                Console.WriteLine(
                    "===== SEND COMPLETED =====");

                Console.WriteLine(
                    "DeviceId = "
                    + device.DeviceId);

                Console.WriteLine(
                    "Platform = "
                    + device.Platform);

                Console.WriteLine(
                    "====================================");


                return Ok(new
                {
                    success = true,

                    messageId,

                    deviceId =
                        device.DeviceId,

                    deviceName =
                        device.DeviceName,

                    platform =
                        device.Platform
                });

            }

            catch (FirebaseMessagingException ex)
            {
                Console.WriteLine(
                    "====================================");

                Console.WriteLine(
                    "FIREBASE MESSAGING ERROR");

                Console.WriteLine(
                    ex.ToString());

                Console.WriteLine(
                    "====================================");


                return StatusCode(500, new
                {
                    success = false,

                    type =
                        "FirebaseMessagingException",

                    error =
                        ex.Message,

                    detail =
                        ex.ToString(),

                    innerException =
                        ex.InnerException?.ToString()
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    "====================================");

                Console.WriteLine(
                    "GENERAL ERROR");

                Console.WriteLine(
                    ex.ToString());

                Console.WriteLine(
                    "====================================");


                return StatusCode(500, new
                {
                    success = false,

                    type =
                        "Exception",

                    error =
                        ex.Message,

                    detail =
                        ex.ToString(),

                    innerException =
                        ex.InnerException?.ToString()
                });
            }
        }
        // =====================================================
        // 4. GỬI CẢNH BÁO GHI ÂM
        // =====================================================

        [HttpPost("voice-send")]
        public async Task<IActionResult> SendVoice(
    [FromBody] SendVoiceNotificationRequest request)
        {
            try
            {
                // ==========================================
                // 1. KIỂM TRA REQUEST
                // ==========================================

                if (request == null)
                {
                    return BadRequest(new
                    {
                        success = false,
                        error = "Request bị null."
                    });
                }

                if (string.IsNullOrWhiteSpace(request.DeviceId))
                {
                    return BadRequest(new
                    {
                        success = false,
                        error = "DeviceId trống."
                    });
                }

                if (string.IsNullOrWhiteSpace(request.SoundId))
                {
                    return BadRequest(new
                    {
                        success = false,
                        error = "SoundId trống."
                    });
                }


                // ==========================================
                // 2. KIỂM TRA SOUND ID
                // ==========================================

                var validSoundIds = new[]
{
    "canhbao1",
    "canhbao2",
    "canhbao3",
    "canhbao4",
    "canhbao5",
    "canhbao6"
};

                if (!validSoundIds.Contains(request.SoundId))
                {
                    return BadRequest(new
                    {
                        success = false,
                        error = "SoundId không hợp lệ."
                    });
                }


                // ==========================================
                // 3. TÌM DEVICE
                // ==========================================

                var device =
                    await _context.NotificationDevices
                        .FirstOrDefaultAsync(
                            x => x.DeviceId == request.DeviceId);


                if (device == null)
                {
                    return NotFound(new
                    {
                        success = false,

                        error =
                            "Không tìm thấy thiết bị có DeviceId: "
                            + request.DeviceId
                    });
                }


                // ==========================================
                // 4. TITLE
                // ==========================================

                if (string.IsNullOrWhiteSpace(request.Title))
                {
                    request.Title =
                        "🎙️ ParentControl - Cảnh báo";
                }


                // ==========================================
                // 5. BODY
                // ==========================================

                if (string.IsNullOrWhiteSpace(request.Body))
                {
                    request.Body =
                        "Bạn có một cảnh báo mới.";
                }


                // ==========================================
                // 6. LOG
                // ==========================================

                Console.WriteLine(
                    "====================================");

                Console.WriteLine(
                    "===== VOICE ALERT SEND START =====");

                Console.WriteLine(
                    "DeviceId = "
                    + device.DeviceId);

                Console.WriteLine(
                    "DeviceName = "
                    + device.DeviceName);

                Console.WriteLine(
                    "Platform = "
                    + device.Platform);

                Console.WriteLine(
                    "SoundId = "
                    + request.SoundId);

                Console.WriteLine(
                    "Title = "
                    + request.Title);

                Console.WriteLine(
                    "Body = "
                    + request.Body);

                Console.WriteLine(
                    "====================================");


                // ==========================================
                // 7. GỬI SIGNALR
                // ==========================================

                Console.WriteLine(
                    "===== SIGNALR VOICE SEND START =====");
                Console.WriteLine("====================================");
                Console.WriteLine("===== SIGNALR SEND VOICE =====");
                Console.WriteLine("GROUP = " + device.DeviceId);
                Console.WriteLine("TITLE = " + request.Title);
                Console.WriteLine("BODY = " + request.Body);
                Console.WriteLine("SOUND ID = " + request.SoundId);
                Console.WriteLine("DURATION = " + request.DurationMinutes);
                Console.WriteLine("====================================");

                await _hubContext.Clients
                    .Group(device.DeviceId)
                    .SendAsync(
                        "ParentControlVoiceAlert",
                        request.Title,
                        request.Body,
                        request.SoundId,
                        request.DurationMinutes);


                Console.WriteLine(
                    "===== SIGNALR VOICE SEND FINISHED =====");


                // ==========================================
                // 8. HOÀN TẤT
                // ==========================================

                Console.WriteLine(
                    "====================================");

                Console.WriteLine(
                    "===== VOICE ALERT SEND COMPLETED =====");

                Console.WriteLine(
                    "DeviceId = "
                    + device.DeviceId);

                Console.WriteLine(
                    "DeviceName = "
                    + device.DeviceName);

                Console.WriteLine(
                    "SoundId = "
                    + request.SoundId);

                Console.WriteLine(
                    "====================================");


                return Ok(new
                {
                    success = true,

                    deviceId =
                        device.DeviceId,

                    deviceName =
                        device.DeviceName,

                    platform =
                        device.Platform,

                    soundId =
                        request.SoundId
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    "====================================");

                Console.WriteLine(
                    "===== VOICE ALERT SEND ERROR =====");

                Console.WriteLine(
                    ex.ToString());

                Console.WriteLine(
                    "====================================");


                return StatusCode(500, new
                {
                    success = false,

                    type =
                        ex.GetType().FullName,

                    error =
                        ex.Message,

                    detail =
                        ex.ToString(),

                    innerException =
                        ex.InnerException?.ToString()
                });
            }
        }
    }


    // =========================================================
    // REQUEST ĐĂNG KÝ FCM
    // =========================================================

    public class RegisterTokenRequest
    {
        public string DeviceId { get; set; } = "";

        public string DeviceName { get; set; } = "";

        public string Platform { get; set; } = "";

        public string Token { get; set; } = "";
    }


    // =========================================================
    // REQUEST GỬI CẢNH BÁO
    // =========================================================

    public class SendNotificationRequest
    {
        public string DeviceId { get; set; } = "";

        public string Title { get; set; } = "";

        public string Body { get; set; } = "";
        public int DurationMinutes { get; set; } = 0;
    }
    // =========================================================
    // REQUEST GỬI CẢNH BÁO GHI ÂM
    // =========================================================

    public class SendVoiceNotificationRequest
    {
        public string DeviceId { get; set; } = "";

        public string SoundId { get; set; } = "";

        public string Title { get; set; } = "";

        public string Body { get; set; } = "";
        public int DurationMinutes { get; set; } = 0;
    }
}
