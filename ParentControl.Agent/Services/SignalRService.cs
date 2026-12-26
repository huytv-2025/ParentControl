using Microsoft.AspNetCore.SignalR.Client;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace ParentControl.Agent.Services
{
    public class SignalRService
    {
        private readonly HubConnection _connection;

        private readonly string _deviceId;
        private readonly string _hubUrl;

        // =====================================================
        // CHỐNG NHIỀU LUỒNG CÙNG RECONNECT
        // =====================================================

        private readonly SemaphoreSlim _reconnectLock =
            new SemaphoreSlim(1, 1);

        private CancellationTokenSource _cts =
            new CancellationTokenSource();

        private bool _isStarted = false;
        private int _alertReceiveCount = 0;
        private int _voiceAlertReceiveCount = 0;
        public event Action<string, string, int> AlertReceived;

                public event Action<
            string,
            string,
            string,
            int> VoiceAlertReceived;

        public event Action<
            string,
            bool,
            string,
            string,
            string,
            long> ActivityUpdated;
        public event Action<string, string> WebRtcOfferReceived;
        // =====================================================
        // CONSTRUCTOR
        // =====================================================

        public SignalRService(
            string hubUrl,
            string deviceId)
        {
            _hubUrl = hubUrl;
            _deviceId = deviceId;

            _connection =
                new HubConnectionBuilder()

                   .WithUrl(_hubUrl, o =>
{
    o.Headers["X-Device-Key"] =
        Environment.GetEnvironmentVariable("PC_DEVICE_KEY") ?? "";
    o.Headers["X-Device-Name"] = Environment.MachineName;
})

                    // =================================================
                    // QUAN TRỌNG:
                    // RECONNECT VÔ HẠN
                    // =================================================

                    .WithAutomaticReconnect(
                        new[]
                        {
                            TimeSpan.Zero,
                            TimeSpan.FromSeconds(2),
                            TimeSpan.FromSeconds(5),
                            TimeSpan.FromSeconds(10),
                            TimeSpan.FromSeconds(30)
                        })

                    .Build();


            // =====================================================
            // NHẬN CẢNH BÁO
            // =====================================================

            _connection.On<string, string, int>(
    "ParentControlAlert",
    (title, body, durationMinutes) =>
    {
        int count = Interlocked.Increment(ref _alertReceiveCount);

        AgentLogger.Log("====================================");
        AgentLogger.Log("===== PARENT CONTROL ALERT =====");
        AgentLogger.Log("ReceiveCount = " + count);
        AgentLogger.Log("Time = " + DateTime.Now.ToString("HH:mm:ss.fff"));
        AgentLogger.Log("Title = " + title);
        AgentLogger.Log("Body = " + body);
        AgentLogger.Log("DurationMinutes = " + durationMinutes);
        AgentLogger.Log("DeviceId = " + _deviceId);
        AgentLogger.Log("ConnectionId = " + _connection.ConnectionId);
        AgentLogger.Log("====================================");

        try
        {
            if (AlertReceived != null)
            {
                AgentLogger.Log("===== CALLING AlertReceived =====");

                AlertReceived.Invoke(
                    title,
                    body,
                    durationMinutes);

                AgentLogger.Log("===== AlertReceived FINISHED =====");
            }
        }
        catch (Exception ex)
        {
            AgentLogger.Log(
                "ALERT EVENT ERROR = " +
                ex);
        }
    });

            _connection.On<string, string, string, int>(
    "ParentControlVoiceAlert",
    (title, body, soundId, durationMinutes) =>
    {
        Console.WriteLine("====================================");
        Console.WriteLine("===== VOICE ALERT RECEIVED =====");
        Console.WriteLine("Title = " + title);
        Console.WriteLine("Body = " + body);
        Console.WriteLine("SoundId = " + soundId);
        Console.WriteLine("DurationMinutes = " + durationMinutes);
        Console.WriteLine("====================================");

        if (VoiceAlertReceived != null)
        {
            VoiceAlertReceived.Invoke(
                title,
                body,
                soundId,
                durationMinutes);
        }
    });
            // =====================================================
            // WEBRTC - NHẬN OFFER TỪ WEB
            // =====================================================

            // =====================================================
            // WEBRTC - NHẬN OFFER TỪ WEB
            // =====================================================

            _connection.On<string, string>(
                "WebRtcOffer",
                (receivedDeviceId, offerJson) =>
                {
                    try
                    {
                        AgentLogger.Log(
                            "====================================");

                        AgentLogger.Log(
                            "===== WEBRTC OFFER RECEIVED =====");

                        AgentLogger.Log(
                            "DeviceId = " + receivedDeviceId);

                        AgentLogger.Log(
                            "OfferJson = " + offerJson);

                        AgentLogger.Log(
                            "====================================");

                        if (WebRtcOfferReceived != null)
                        {
                            AgentLogger.Log(
                                "===== CALLING WebRtcOfferReceived =====");

                            WebRtcOfferReceived.Invoke(
                                receivedDeviceId,
                                offerJson);

                            AgentLogger.Log(
                                "===== WebRtcOfferReceived FINISHED =====");
                        }
                        else
                        {
                            AgentLogger.Log(
                                "⚠️ WebRtcOfferReceived chưa được đăng ký.");
                        }
                    }
                    catch (Exception ex)
                    {
                        AgentLogger.Log(
                            "===== WEBRTC OFFER EVENT ERROR =====");

                        AgentLogger.Log(
                            ex.ToString());
                    }
                });
            // =====================================================
            // SIGNALR ĐANG RECONNECT
            // =====================================================

            _connection.Reconnecting += error =>
            {
                AgentLogger.Log(
                    "====================================");

                AgentLogger.Log(
                    "===== SIGNALR RECONNECTING =====");

                AgentLogger.Log(
                    "DeviceId = " + _deviceId);

                if (error != null)
                {
                    AgentLogger.Log(
                        "ERROR = " +
                        error);
                }

                AgentLogger.Log(
                    "====================================");

                return Task.CompletedTask;
            };


            // =====================================================
            // SIGNALR RECONNECTED
            // =====================================================

            _connection.Reconnected += async connectionId =>
            {
                AgentLogger.Log(
                    "====================================");

                AgentLogger.Log(
                    "===== SIGNALR RECONNECTED =====");

                AgentLogger.Log(
                    "ConnectionId = " +
                    connectionId);

                AgentLogger.Log(
                    "DeviceId = " +
                    _deviceId);

                try
                {
                    // QUAN TRỌNG:
                    // connection mới không còn group cũ
                    await RegisterDevice();

                    AgentLogger.Log(
                        "===== DEVICE REGISTERED AGAIN =====");
                }
                catch (Exception ex)
                {
                    AgentLogger.Log(
                        "REGISTER AGAIN ERROR = " +
                        ex);
                }

                AgentLogger.Log(
                    "====================================");
            };


            // =====================================================
            // SIGNALR CLOSED
            // =====================================================

            _connection.Closed += async error =>
            {
                AgentLogger.Log(
                    "====================================");

                AgentLogger.Log(
                    "===== SIGNALR CLOSED =====");

                AgentLogger.Log(
                    "DeviceId = " +
                    _deviceId);

                if (error != null)
                {
                    AgentLogger.Log(
                        "ERROR = " +
                        error);
                }

                AgentLogger.Log(
                    "===== STARTING MANUAL RECONNECT =====");

                AgentLogger.Log(
                    "====================================");

                // Tự reconnect vô hạn
                _ = Task.Run(
                    () => ReconnectLoopAsync(
                        _cts.Token));

                await Task.CompletedTask;
            };
        }


        // =====================================================
        // START SIGNALR
        // =====================================================

        public async Task StartAsync()
        {
            if (_isStarted)
            {
                AgentLogger.Log(
                    "===== SIGNALR ALREADY STARTED =====");

                return;
            }

            _isStarted = true;

            AgentLogger.Log(
                "====================================");

            AgentLogger.Log(
                "===== SIGNALR START =====");

            AgentLogger.Log(
                "DeviceId = " +
                _deviceId);

            AgentLogger.Log(
                "Hub URL = " +
                _hubUrl);

            AgentLogger.Log(
                "====================================");


                    _ = Task.Run(
            () => ReconnectLoopAsync(
                _cts.Token));

        }


        // =====================================================
        // CONNECT
        // =====================================================

        private async Task ConnectAsync()
        {
            try
            {
                if (_connection.State ==
                    HubConnectionState.Connected)
                {
                    return;
                }

                AgentLogger.Log(
                    "===== TRY SIGNALR CONNECT =====");

                AgentLogger.Log(
                    "State = " +
                    _connection.State);

                await _connection.StartAsync(
                    _cts.Token);

                AgentLogger.Log(
                    "===== SIGNALR CONNECTED =====");

                AgentLogger.Log(
                    "ConnectionId = " +
                    _connection.ConnectionId);


                // =============================================
                // REGISTER DEVICE
                // =============================================

                await RegisterDevice();

                AgentLogger.Log(
                    "===== DEVICE REGISTERED =====");
            }
            catch (OperationCanceledException)
            {
                AgentLogger.Log(
                    "===== SIGNALR CONNECT CANCELED =====");
            }
            catch (Exception ex)
            {
                AgentLogger.Log(
                    "===== SIGNALR CONNECT ERROR =====");

                AgentLogger.Log(
                    ex.ToString());

                throw;
            }
        }


        // =====================================================
        // REGISTER DEVICE
        // =====================================================

        private async Task RegisterDevice()
        {
            if (_connection.State !=
                HubConnectionState.Connected)
            {
                AgentLogger.Log(
                    "REGISTER SKIPPED - NOT CONNECTED");

                return;
            }

            AgentLogger.Log(
                "===== REGISTER DEVICE =====");

            AgentLogger.Log(
                "DeviceId = " +
                _deviceId);

            await _connection.InvokeAsync(
                "RegisterDevice",
                _deviceId);

            AgentLogger.Log(
                "===== REGISTER SUCCESS =====");
        }


        // =====================================================
        // RECONNECT LOOP
        // =====================================================

        private async Task ReconnectLoopAsync(
            CancellationToken cancellationToken)
        {
            // Không cho 2 vòng reconnect chạy cùng lúc
            if (!await _reconnectLock.WaitAsync(
                    0,
                    cancellationToken))
            {
                return;
            }

            try
            {
                while (
                    !cancellationToken.IsCancellationRequested &&
                    _connection.State !=
                    HubConnectionState.Connected)
                {
                    try
                    {
                        AgentLogger.Log(
                            "====================================");

                        AgentLogger.Log(
                            "===== MANUAL RECONNECT =====");

                        AgentLogger.Log(
                            "DeviceId = " +
                            _deviceId);

                        AgentLogger.Log(
                            "Current State = " +
                            _connection.State);

                        AgentLogger.Log(
                            "====================================");


                        await ConnectAsync();


                        if (_connection.State ==
                            HubConnectionState.Connected)
                        {
                            AgentLogger.Log(
                                "===== MANUAL RECONNECT SUCCESS =====");

                            break;
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        AgentLogger.Log(
                            "===== RECONNECT FAILED =====");

                        AgentLogger.Log(
                            ex.Message);

                        AgentLogger.Log(
                            "===== RETRY AFTER 10 SECONDS =====");

                        try
                        {
                            await Task.Delay(
                                TimeSpan.FromSeconds(10),
                                cancellationToken);
                        }
                        catch
                        {
                            break;
                        }
                    }
                }
            }
            finally
            {
                _reconnectLock.Release();
            }
        }


        // =====================================================
        // SEND ACTIVITY
        // =====================================================

        public async Task SendActivityAsync(
            bool isBrowserActive,
            string browserName,
            string applicationName,
            string windowTitle,
            long usageSeconds)
        {
            try
            {
                if (_connection.State !=
                    HubConnectionState.Connected)
                {
                    AgentLogger.Log(
                        "===== SIGNALR NOT CONNECTED =====");

                    AgentLogger.Log(
                        "State = " +
                        _connection.State);

                    // Nếu bị mất kết nối thì kích hoạt reconnect
                    _ = Task.Run(
                        () => ReconnectLoopAsync(
                            _cts.Token));

                    return;
                }


                await _connection.InvokeAsync(
                    "UpdateActivity",
                    _deviceId,
                    isBrowserActive,
                    browserName ?? "",
                    applicationName ?? "",
                    windowTitle ?? "",
                    usageSeconds);


                AgentLogger.Log(
                    "===== ACTIVITY SENT =====");

                AgentLogger.Log(
                    "DeviceId = " +
                    _deviceId);

                AgentLogger.Log(
                    "Browser = " +
                    browserName);

                AgentLogger.Log(
                    "Application = " +
                    applicationName);

                AgentLogger.Log(
                    "UsageSeconds = " +
                    usageSeconds);
            }
            catch (Exception ex)
            {
                AgentLogger.Log(
                    "===== SEND ACTIVITY ERROR =====");

                AgentLogger.Log(
                    ex.ToString());

                // Nếu gửi lỗi thì kích hoạt reconnect
                _ = Task.Run(
                    () => ReconnectLoopAsync(
                        _cts.Token));
            }
        }
        // =====================================================
        // BÁO MÁY NHẬN ĐÃ NHẬN ÂM THANH
        // =====================================================

        
        // =====================================================
        // BÁO MÁY NHẬN ĐÃ PHÁT XONG
        // =====================================================

        public async Task SendVoicePlayedAsync(string soundId)
        {
            try
            {
                if (_connection.State !=
                    HubConnectionState.Connected)
                {
                    AgentLogger.Log(
                        "[VOICE PLAYED] SignalR chưa kết nối");

                    return;
                }

                await _connection.InvokeAsync(
                    "VoicePlayed",
                    _deviceId,
                    soundId);

                AgentLogger.Log(
                    "===== VOICE PLAYED ACK SENT =====");

                AgentLogger.Log(
                    "DeviceId = " + _deviceId);

                AgentLogger.Log(
                    "SoundId = " + soundId);
            }
            catch (Exception ex)
            {
                AgentLogger.Log(
                    "===== VOICE PLAYED ACK ERROR =====");

                AgentLogger.Log(
                    ex.ToString());
            }
        }
        // =====================================================
        // STOP
        // =====================================================

        public async Task StopAsync()
        {
            try
            {
                AgentLogger.Log(
                    "===== SIGNALR STOP =====");

                _cts.Cancel();

                if (_connection.State !=
                    HubConnectionState.Disconnected)
                {
                    await _connection.StopAsync();
                }

                AgentLogger.Log(
                    "===== SIGNALR STOPPED =====");
            }
            catch (Exception ex)
            {
                AgentLogger.Log(
                    "===== SIGNALR STOP ERROR =====");

                AgentLogger.Log(
                    ex.ToString());
            }
        }
        public async Task SendVoiceAcknowledgementAsync(
    string soundId,
    bool playedSuccessfully)
        {
            try
            {
                if (_connection.State !=
                    HubConnectionState.Connected)
                {
                    AgentLogger.Log(
                        "[VOICE ACK] SignalR chưa kết nối");

                    return;
                }

                await _connection.InvokeAsync(
                    "VoicePlaybackAcknowledged",
                    _deviceId,
                    soundId,
                    playedSuccessfully);

                AgentLogger.Log(
                    "===== VOICE PLAYBACK ACK SENT =====");

                AgentLogger.Log(
                    "DeviceId = " + _deviceId);

                AgentLogger.Log(
                    "SoundId = " + soundId);

                AgentLogger.Log(
                    "PlayedSuccessfully = " +
                    playedSuccessfully);
            }
            catch (Exception ex)
            {
                AgentLogger.Log(
                    "===== VOICE PLAYBACK ACK ERROR =====");

                AgentLogger.Log(
                    ex.ToString());
            }
        }
    }
}