using Microsoft.AspNetCore.SignalR;
using ParentControl.Web.Data;

namespace ParentControl.Web.Hubs
{
    public class NotificationHub : Hub
    {
        private readonly ApplicationDbContext _context;

        public NotificationHub(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // =====================================================
        // ĐĂNG KÝ DEVICE VÀO GROUP
        // =====================================================
        // =====================================================
        // WEBRTC - WEB GỬI OFFER CHO AGENT
        // =====================================================

        public async Task SendWebRtcOffer(
    string deviceId,
    string offerJson)
        {
            try
            {
                Console.WriteLine("====================================");
                Console.WriteLine("===== WEBRTC OFFER RECEIVED BY HUB =====");
                Console.WriteLine("DeviceId = " + deviceId);
                Console.WriteLine("OfferJson = " + offerJson);
                Console.WriteLine("====================================");

                if (string.IsNullOrWhiteSpace(deviceId))
                {
                    Console.WriteLine(
                        "❌ WEBRTC OFFER: DeviceId rỗng.");

                    return;
                }

                if (string.IsNullOrWhiteSpace(offerJson))
                {
                    Console.WriteLine(
                        "❌ WEBRTC OFFER: OfferJson rỗng.");

                    return;
                }

                await Clients
                    .Group(deviceId)
                    .SendAsync(
                        "WebRtcOffer",
                        deviceId,
                        offerJson);

                Console.WriteLine(
                    "===== WEBRTC OFFER SENT TO AGENT =====");

                Console.WriteLine(
                    "Group = " + deviceId);

                Console.WriteLine("====================================");
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    "===== WEBRTC OFFER HUB ERROR =====");

                Console.WriteLine(ex.ToString());

                throw;
            }
        }
        public async Task RegisterDevice(string deviceId)
        {
            Console.WriteLine("====================================");
            Console.WriteLine("===== SIGNALR RegisterDevice =====");
            Console.WriteLine($"ConnectionId = {Context.ConnectionId}");
            Console.WriteLine($"DeviceId = '{deviceId}'");

            try
            {
                if (string.IsNullOrWhiteSpace(deviceId))
                {
                    Console.WriteLine(
                        "ERROR: DeviceId is empty!");

                    return;
                }

                await Groups.AddToGroupAsync(
                    Context.ConnectionId,
                    deviceId);

                Console.WriteLine(
                    $"SUCCESS: Device registered: {deviceId}");

                Console.WriteLine("====================================");
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    "===== REGISTER DEVICE ERROR =====");

                Console.WriteLine(
                    ex.ToString());

                Console.WriteLine(
                    "================================");

                throw;
            }
        }


        // =====================================================
        // CẬP NHẬT ACTIVITY TỪ AGENT
        // =====================================================

        public async Task UpdateActivity(
            string deviceId,
            bool isBrowserActive,
            string browserName,
            string applicationName,
            string windowTitle,
            long usageSeconds)
        {
            if (string.IsNullOrWhiteSpace(deviceId))
                return;

            Console.WriteLine(
                "====================================");

            Console.WriteLine(
                "===== DEVICE ACTIVITY =====");

            Console.WriteLine(
                $"DeviceId = {deviceId}");

            Console.WriteLine(
                $"IsBrowserActive = {isBrowserActive}");

            Console.WriteLine(
                $"Browser = {browserName}");

            Console.WriteLine(
                $"Application = {applicationName}");

            Console.WriteLine(
                $"WindowTitle = {windowTitle}");

            Console.WriteLine(
                $"UsageSeconds = {usageSeconds}");

            Console.WriteLine(
                "====================================");


            // Gửi cho Web quản lý
            await Clients.All.SendAsync(
                "DeviceActivityUpdated",

                deviceId,

                isBrowserActive,

                browserName ?? "",

                applicationName ?? "",

                windowTitle ?? "",

                usageSeconds);
        }


        // =====================================================
        // GỬI CẢNH BÁO ÂM THANH
        // =====================================================

        public async Task SendVoiceAlert(
    string deviceId,
    string title,
    string body,
    string soundId,
    int durationMinutes)
        {
            Console.WriteLine("====================================");
            Console.WriteLine("===== SIGNALR SEND VOICE ALERT =====");
            Console.WriteLine($"DeviceId = '{deviceId}'");
            Console.WriteLine($"Title = '{title}'");
            Console.WriteLine($"Body = '{body}'");
            Console.WriteLine($"SoundId = '{soundId}'");
            Console.WriteLine("====================================");

            if (string.IsNullOrWhiteSpace(deviceId))
            {
                Console.WriteLine(
                    "VOICE ERROR: DeviceId is empty!");

                return;
            }

            if (string.IsNullOrWhiteSpace(soundId))
            {
                Console.WriteLine(
                    "VOICE ERROR: SoundId is empty!");

                return;
            }

            try
            {
                await Clients.Group(deviceId).SendAsync(
    "ParentControlVoiceAlert",
    title ?? "ParentControl",
    body ?? "Bạn có một cảnh báo âm thanh.",
    soundId,
    durationMinutes);
                Console.WriteLine($"DurationMinutes = {durationMinutes}");
                Console.WriteLine(
                    "===== VOICE ALERT SENT TO GROUP =====");

                Console.WriteLine(
                    $"Group = '{deviceId}'");

                Console.WriteLine(
                    $"SoundId = '{soundId}'");

                Console.WriteLine(
                    "====================================");
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    "===== VOICE ALERT SEND ERROR =====");

                Console.WriteLine(ex.ToString());

                Console.WriteLine(
                    "====================================");

                throw;
            }
        }

        // =====================================================
        // MÁY NHẬN ĐÃ NHẬN ÂM THANH
        // =====================================================


        public async Task VoicePlaybackAcknowledged(
            string deviceId,
            string soundId,
            bool playedSuccessfully)
        {
            Console.WriteLine(
                "====================================");

            Console.WriteLine(
                "===== VOICE PLAYBACK ACK =====");

            Console.WriteLine(
                $"DeviceId = {deviceId}");

            Console.WriteLine(
                $"SoundId = {soundId}");

            Console.WriteLine(
                $"PlayedSuccessfully = {playedSuccessfully}");

            Console.WriteLine(
                "====================================");


            // Gửi kết quả về Web quản lý
            await Clients.All.SendAsync(
                "VoicePlaybackAcknowledged",

                deviceId,

                soundId,

                playedSuccessfully);
        }
        public async Task StartWebRtcCall(
    string deviceId,
    string callId)
        {
            if (string.IsNullOrWhiteSpace(deviceId))
                return;

            if (string.IsNullOrWhiteSpace(callId))
                return;

            await Clients.Group(deviceId).SendAsync(
                "WebRtcCallRequested",
                callId);
        }
        
        public async Task SendWebRtcAnswer(
    string deviceId,
    string callId,
    string answer)
        {
            if (string.IsNullOrWhiteSpace(deviceId) ||
                string.IsNullOrWhiteSpace(callId) ||
                string.IsNullOrWhiteSpace(answer))
                return;

            await Clients.Group(deviceId).SendAsync(
                "WebRtcAnswer",
                callId,
                answer);
        }
        public async Task EndWebRtcCall(
    string deviceId,
    string callId)
        {
            if (string.IsNullOrWhiteSpace(deviceId) ||
                string.IsNullOrWhiteSpace(callId))
                return;

            await Clients.Group(deviceId).SendAsync(
                "WebRtcCallEnded",
                callId);
        }
        public async Task JoinAssetQrSession(string sessionId)
        {
            if (string.IsNullOrWhiteSpace(sessionId))
                return;

            await Groups.AddToGroupAsync(
                Context.ConnectionId,
                "AssetQr:" + sessionId
            );
        }
    }
}