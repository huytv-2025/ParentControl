using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using ParentControl.Web.Data;
using ParentControl.Web.Models;

namespace ParentControl.Web.Hubs
{
    public class NotificationHub : Hub
    {
        private readonly ApplicationDbContext _db;

        public NotificationHub(ApplicationDbContext db) => _db = db;

        private string Nha => DangNhap.Nha(Context.User);
        private string NhomWeb => "web:" + Nha;

        // Thiết bị này có thuộc nhà đang kết nối không?
        private async Task<bool> CuaNha(string deviceId)
        {
            if (string.IsNullOrWhiteSpace(deviceId)) return false;
            var key = "dev:" + deviceId;
            if (Context.Items.ContainsKey(key)) return true;

            var nha = Nha;
            var ok = await _db.NotificationDevices
                .AnyAsync(x => x.DeviceId == deviceId && x.FamilyCode == nha);
            if (ok) Context.Items[key] = true;
            return ok;
        }

        // Trang web của nhà nào vào nhóm nhà đó
        public override async Task OnConnectedAsync()
        {
            if (Context.User?.IsInRole("device") != true)
                await Groups.AddToGroupAsync(Context.ConnectionId, NhomWeb);
            await base.OnConnectedAsync();
        }

        public async Task RegisterDevice(string deviceId)
        {
            if (string.IsNullOrWhiteSpace(deviceId)) return;

            // Máy Windows mới: tự thêm vào đúng nhà (nhà xác định theo DeviceKey)
            if (Context.User?.IsInRole("device") == true &&
                !await _db.NotificationDevices.AnyAsync(x => x.DeviceId == deviceId))
            {
                var name = Context.GetHttpContext()?.Request.Headers["X-Device-Name"].ToString();
                _db.NotificationDevices.Add(new NotificationDevice
                {
                    DeviceId = deviceId,
                    DeviceName = string.IsNullOrWhiteSpace(name) ? "Máy tính" : name,
                    Platform = "Windows",
                    FamilyCode = Nha,
                    CreatedAt = DateTime.Now,
                    LastSeen = DateTime.Now
                });
                await _db.SaveChangesAsync();
            }

            if (!await CuaNha(deviceId))
            {
                Console.WriteLine($"RegisterDevice bị từ chối: {deviceId} / {Nha}");
                return;
            }
            await Groups.AddToGroupAsync(Context.ConnectionId, deviceId);
        }

        public async Task UpdateActivity(
            string deviceId,
            bool isBrowserActive,
            string browserName,
            string applicationName,
            string windowTitle,
            long usageSeconds)
        {
            if (!await CuaNha(deviceId)) return;

            await Clients.Group(NhomWeb).SendAsync(
                "DeviceActivityUpdated",
                deviceId,
                isBrowserActive,
                browserName ?? "",
                applicationName ?? "",
                windowTitle ?? "",
                usageSeconds);
        }

        public async Task VoicePlaybackAcknowledged(
            string deviceId,
            string soundId,
            bool playedSuccessfully)
        {
            if (!await CuaNha(deviceId)) return;

            // Tên sự kiện khớp với app.js
            await Clients.Group(NhomWeb).SendAsync(
                "DeviceVoicePlaybackAcknowledged",
                deviceId,
                soundId,
                playedSuccessfully);
        }

        public async Task SendVoiceAlert(
            string deviceId,
            string title,
            string body,
            string soundId,
            int durationMinutes)
        {
            if (string.IsNullOrWhiteSpace(soundId) || !await CuaNha(deviceId)) return;

            await Clients.Group(deviceId).SendAsync(
                "ParentControlVoiceAlert",
                title ?? "ParentControl",
                body ?? "Bạn có một cảnh báo âm thanh.",
                soundId,
                durationMinutes);
        }

        public async Task SendWebRtcOffer(string deviceId, string offerJson)
        {
            if (string.IsNullOrWhiteSpace(offerJson) || !await CuaNha(deviceId)) return;
            await Clients.Group(deviceId).SendAsync("WebRtcOffer", deviceId, offerJson);
        }

        public async Task StartWebRtcCall(string deviceId, string callId)
        {
            if (string.IsNullOrWhiteSpace(callId) || !await CuaNha(deviceId)) return;
            await Clients.Group(deviceId).SendAsync("WebRtcCallRequested", callId);
        }

        public async Task SendWebRtcAnswer(string deviceId, string callId, string answer)
        {
            if (string.IsNullOrWhiteSpace(callId) || string.IsNullOrWhiteSpace(answer) ||
                !await CuaNha(deviceId)) return;
            await Clients.Group(deviceId).SendAsync("WebRtcAnswer", callId, answer);
        }

        public async Task EndWebRtcCall(string deviceId, string callId)
        {
            if (string.IsNullOrWhiteSpace(callId) || !await CuaNha(deviceId)) return;
            await Clients.Group(deviceId).SendAsync("WebRtcCallEnded", callId);
        }

        public async Task JoinAssetQrSession(string sessionId)
        {
            if (string.IsNullOrWhiteSpace(sessionId)) return;
            await Groups.AddToGroupAsync(Context.ConnectionId, "AssetQr:" + sessionId);
        }
    }
}