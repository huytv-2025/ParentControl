using Microsoft.AspNetCore.SignalR;

namespace ParentControl.Web.Hubs
{
    public class LiquidationScanHub : Hub
    {
        // Máy tính tham gia phiên thanh lý
        public async Task JoinAsDesktop(string sessionId)
        {
            if (string.IsNullOrWhiteSpace(sessionId))
                return;

            await Groups.AddToGroupAsync(
                Context.ConnectionId,
                sessionId
            );
        }

        // Điện thoại tham gia phiên thanh lý
        public async Task JoinAsPhone(string sessionId)
        {
            if (string.IsNullOrWhiteSpace(sessionId))
                return;

            await Groups.AddToGroupAsync(
                Context.ConnectionId,
                sessionId
            );

            await Clients.Group(sessionId).SendAsync(
                "PhoneConnected",
                new
                {
                    sessionId = sessionId
                }
            );
        }

        // Điện thoại gửi mã QR vừa quét
        public async Task SendScan(
            string sessionId,
            string text)
        {
            if (string.IsNullOrWhiteSpace(sessionId))
                return;

            await Clients.Group(sessionId).SendAsync(
                "ScanReceived",
                new
                {
                    sessionId = sessionId,
                    text = text
                }
            );
        }
    }
}