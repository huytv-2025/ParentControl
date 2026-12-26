    using ParentControl.Agent.Services;
    using System;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Net.Http;
    using System.Speech.Synthesis;
    using System.Threading.Tasks;
    using System.Timers;
    using System.Windows;
using System.Windows.Controls;
    using System.Windows.Media;
using AForge.Video;
using AForge.Video.DirectShow;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Media.Imaging;



namespace ParentControl.Agent
    {
        public partial class MainWindow : Window
        {
        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);
        private FilterInfoCollection _cameraDevices;
        private VideoCaptureDevice _cameraDevice;
        private bool _cameraRunning = false;
        private SignalRService _signalRService;
            private bool _isStarted = false;
            // Bộ đọc giọng nói của Windows
            private readonly SpeechSynthesizer _speech;
        private readonly SpeechSynthesizer _countdownSpeech;
        // Lưu nội dung cảnh báo hiện tại
        private string _currentTitle = "";
            private string _currentBody = "";
            private BrowserActivityService _browserActivityService;
            private Timer _browserTimer;
        private bool _countdownSpeechStarted = false;
        private long _usageSeconds = 0;
        private System.Windows.Threading.DispatcherTimer _countdownTimer;

        private int _remainingSeconds = 0;
        private int _lastSpokenSeconds = -1;
        private bool _lastBrowserActive = false;
            private string _lastBrowserName = "";
            private bool _isSendingActivity = false;
        private bool _voiceAlertFinished = false;

        private readonly VoicePlayerService _voicePlayer;
            public MainWindow()
            {
                InitializeComponent();

                // ==============================
                // KHỞI TẠO GIỌNG ĐỌC
                // ==============================
                _voicePlayer = new VoicePlayerService();

                _browserActivityService =
                    new BrowserActivityService();

              //  Loaded += MainWindow_Loaded;
                _speech = new SpeechSynthesizer();
            _speech.SpeakCompleted += Speech_SpeakCompleted;
            // ====================================
            // KHỞI TẠO VOICE RIÊNG CHO COUNTDOWN
            // ====================================
            _countdownSpeech = new SpeechSynthesizer();

            _countdownSpeech.Volume = 100;
            _countdownSpeech.Rate = -2;

            var viVoices = _countdownSpeech.GetInstalledVoices(
                new CultureInfo("vi-VN"));

            if (viVoices.Count > 0)
            {
                _countdownSpeech.SelectVoice(
                    viVoices[0].VoiceInfo.Name);

                Console.WriteLine("===== COUNTDOWN VOICE =====");
                Console.WriteLine(
                    "VOICE = " + _countdownSpeech.Voice.Name);
                Console.WriteLine(
                    "CULTURE = " +
                    _countdownSpeech.Voice.Culture.Name);
            }
            else
            {
                Console.WriteLine(
                    "===== KHÔNG CÓ VOICE TIẾNG VIỆT =====");
            }

            // ====================================
            // KIỂM TRA VOICE TTS
            // ====================================
            Console.WriteLine("====================================");
            Console.WriteLine("===== KIỂM TRA VOICE TTS =====");

            foreach (var voice in _speech.GetInstalledVoices())
                {
                    var info = voice.VoiceInfo;

                    Console.WriteLine(
                        "Voice: " + info.Name);

                    Console.WriteLine(
                        "Culture: " + info.Culture);

                    Console.WriteLine(
                        "Gender: " + info.Gender);

                    Console.WriteLine("------------------------------------");
                }

                Console.WriteLine(
                    "VOICE ĐANG SỬ DỤNG: " +
                    _speech.Voice.Name);

                Console.WriteLine(
                    "CULTURE ĐANG SỬ DỤNG: " +
                    _speech.Voice.Culture);

                Console.WriteLine("====================================");
                _speech.Volume = 100;
                _speech.Rate = -2;

                var vietnameseVoices =
                    _speech.GetInstalledVoices(
                        new CultureInfo("vi-VN"));

                if (vietnameseVoices.Count > 0)
                {
                    _speech.SelectVoice(
                        vietnameseVoices[0].VoiceInfo.Name);

                    Console.WriteLine(
                        "===== ĐÃ CHỌN VOICE TIẾNG VIỆT =====");

                    Console.WriteLine(
                        vietnameseVoices[0].VoiceInfo.Name);

                    Console.WriteLine(
                        vietnameseVoices[0].VoiceInfo.Culture);
                }
                else
                {
                    Console.WriteLine(
                        "===== KHÔNG TÌM THẤY VOICE TIẾNG VIỆT =====");

                    Console.WriteLine(
                        "Đang sử dụng voice mặc định: " +
                        _speech.Voice.Name);
                }
            }

        // =====================================================
        // KHỞI ĐỘNG SIGNALR
        // =====================================================
        private bool _initialized = false;

        private async void MainWindow_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            if (_initialized)
            {
                Console.WriteLine("===== MAINWINDOW ALREADY INITIALIZED - BỎ QUA =====");
                return;
            }

            _initialized = true;

            Console.WriteLine("================================");
            Console.WriteLine("===== MAINWINDOW LOADED =====");
            Console.WriteLine("================================");

            try
            {
                Console.WriteLine("===== CREATING SIGNALR SERVICE =====");

                _signalRService = new SignalRService(
                   "https://parentcontrol-8h0v.onrender.com/notificationHub",
                   LayDeviceId()
                );
                _signalRService.WebRtcOfferReceived +=
    OnWebRtcOfferReceived;
                Console.WriteLine("===== SIGNALR SERVICE CREATED =====");

                _signalRService.AlertReceived += OnAlertReceived;
                _signalRService.VoiceAlertReceived += OnVoiceAlertReceived;

                Console.WriteLine("===== SIGNALR EVENT REGISTERED =====");

                Console.WriteLine("===== CALLING SIGNALR START =====");

                await _signalRService.StartAsync();

                Console.WriteLine("===== SIGNALR STARTED SUCCESSFULLY =====");

                Console.WriteLine("===== CALLING START BROWSER MONITORING =====");

                StartBrowserMonitoring();

                Console.WriteLine("===== BROWSER MONITOR CALLED =====");

                Console.WriteLine("================================");
                Console.WriteLine("ParentControl Agent đã kết nối.");
              Console.WriteLine("DeviceId: " + LayDeviceId());
                Console.WriteLine("Đang chờ cảnh báo...");
                Console.WriteLine("================================");
            }
            catch (Exception ex)
            {
                _initialized = false;

                Console.WriteLine("================================");
                Console.WriteLine("===== MAINWINDOW LOAD ERROR =====");
                Console.WriteLine(ex.ToString());
                Console.WriteLine("================================");

                MessageBox.Show(
                    "Không thể khởi động ParentControl Agent:\n\n" +
                    ex.Message,
                    "ParentControl Agent",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
        private void OnAlertReceived(
string title,
string body,
int durationMinutes)
        {
            Dispatcher.Invoke(() =>
            {
                ShowAlert(
                    title,
                    body,
                    true,
                    durationMinutes);
            });
        }
        // =====================================================
        // WEBRTC - AGENT NHẬN OFFER TỪ WEB
        // =====================================================
private static string LayDeviceId()
{
    var dir = Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData), "ParentControl.Agent");
    var file = Path.Combine(dir, "device-id.txt");
    if (File.Exists(file))
    {
        var cu = File.ReadAllText(file).Trim();
        if (cu.Length > 0) return cu;
    }
    Directory.CreateDirectory(dir);
    var id = Guid.NewGuid().ToString();
    File.WriteAllText(file, id);
    return id;
}
        private void OnWebRtcOfferReceived(
            string deviceId,
            string offerJson)
        {
            try
            {
                AgentLogger.Log(
                    "====================================");

                AgentLogger.Log(
                    "📹 AGENT NHẬN WEBRTC OFFER");

                AgentLogger.Log(
                    "DeviceId = " + deviceId);

                AgentLogger.Log(
                    "OfferJson = " + offerJson);

                AgentLogger.Log(
                    "====================================");

                Dispatcher.BeginInvoke(
                    new Action(() =>
                    {
                        try
                        {
                            // Hiện tại CHƯA tạo Answer.
                            // Chỉ xác nhận Agent đã nhận Offer.

                            AgentLogger.Log(
                                "===== WEBRTC OFFER ĐÃ ĐẾN MAINWINDOW =====");

                            AgentLogger.Log(
                                "DeviceId = " + deviceId);

                            AgentLogger.Log(
                                "===== CHƯA BẬT CAMERA AGENT Ở BƯỚC NÀY =====");
                        }
                        catch (Exception ex)
                        {
                            AgentLogger.Log(
                                "===== WEBRTC MAINWINDOW ERROR =====");

                            AgentLogger.Log(
                                ex.ToString());
                        }
                    }));
            }
            catch (Exception ex)
            {
                AgentLogger.Log(
                    "===== WEBRTC OFFER HANDLER ERROR =====");

                AgentLogger.Log(
                    ex.ToString());
            }
        }

        // =====================================================
        // HIỂN THỊ CẢNH BÁO
        // =====================================================
        private async void OnVoiceAlertReceived(
    string title,
    string body,
    string soundId,
    int durationMinutes)
        {
            try
            {
                // ← THÊM DÒNG NÀY
                Dispatcher.Invoke(ResetAlertUI);
                Console.WriteLine("====================================");
                Console.WriteLine("===== VOICE ALERT RECEIVED =====");
                Console.WriteLine("Title = " + title);
                Console.WriteLine("Body = " + body);
                Console.WriteLine("SoundId = " + soundId);
                Console.WriteLine("DurationMinutes = " + durationMinutes);
                Console.WriteLine("====================================");

                // TEST: nếu chạy tới đây thì popup chắc chắn phải hiện
                Dispatcher.Invoke(() =>
                {
                    Console.WriteLine("===== ĐANG GỌI SHOWVOICEPLAYINGALERT =====");

                    ShowVoicePlayingAlert(
                        title,
                        body,
                        durationMinutes);

                    Console.WriteLine("===== SHOWVOICEPLAYINGALERT ĐÃ CHẠY XONG =====");
                });

                Console.WriteLine("===== BẮT ĐẦU PLAY WAV =====");

                bool success = await _voicePlayer.PlayAsync(soundId);

                Console.WriteLine("===== VOICE PLAY FINISHED =====");
                Console.WriteLine("Success = " + success);

                // ==========================================
                // SAU KHI WAV PHÁT XONG -> MỞ CAMERA
                // ==========================================
                if (success)
                {
                    Dispatcher.Invoke(() =>
                    {
                        Console.WriteLine("===== BẮT ĐẦU MỞ CAMERA SAU KHI PHÁT WAV =====");

                       

                        Console.WriteLine("===== ĐÃ GỌI START CAMERA =====");
                    });
                }

                Dispatcher.Invoke(() =>
                {
                    ShowVoicePlayedAlert(
                        title,
                        body,
                        success);
                });

                if (success && durationMinutes > 0)
                {
                    Dispatcher.Invoke(() =>
                    {
                        _voiceAlertFinished = true;

                        StartCountdown(durationMinutes);

                        btnClose.Visibility = Visibility.Collapsed;
                    });

                    Console.WriteLine("===== BẮT ĐẦU ĐẾM NGƯỢC =====");
                }

                if (_signalRService != null)
                {
                    await _signalRService.SendVoiceAcknowledgementAsync(
                        soundId,
                        success);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("====================================");
                Console.WriteLine("===== VOICE ALERT ERROR =====");
                Console.WriteLine(ex.ToString());
                Console.WriteLine("====================================");
            }
        }
        private void ShowAlert(
    string title,
    string body,
    bool readText = true,
    int durationMinutes = 0)
        {
            // ==========================================
            // MẶC ĐỊNH
            // ==========================================

            if (string.IsNullOrWhiteSpace(title))
            {
                title = "THÔNG BÁO";
            }

            if (string.IsNullOrWhiteSpace(body))
            {
                body = "Bạn có một cảnh báo mới.";
            }


            // ==========================================
            // LƯU NỘI DUNG
            // ==========================================

            _currentTitle = title;
            _currentBody = body;


            // ==========================================
            // HIỂN THỊ
            // ==========================================

            txtTitle.Text = title;
            txtBody.Text = body;


            Console.WriteLine(
                "===== HIỂN THỊ CẢNH BÁO =====");

            Console.WriteLine(
                "TITLE = " + title);

            Console.WriteLine(
                "BODY = " + body);

            Console.WriteLine(
                "DurationMinutes = " + durationMinutes);


            // ==========================================
            // HIỆN CỬA SỔ
            // ==========================================

            Show();

            WindowState =
                WindowState.Maximized;

            Topmost = true;

            Activate();
            Focus();


            // ==========================================
            // XỬ LÝ ĐẾM NGƯỢC
            // ==========================================

            StartCountdown(durationMinutes);
            if (durationMinutes > 0)
            {
                btnClose.Visibility = Visibility.Collapsed;
            }
            else
            {
                btnClose.Visibility = Visibility.Visible;
            }

            // ==========================================
            // ĐỌC THÔNG BÁO
            // ==========================================

            if (readText)
            {
                ReadNotification();
            }
        }


        // =====================================================
        // ĐỌC THÔNG BÁO
        // =====================================================
        private void StartCountdown(int durationMinutes)
        {
            _countdownTimer?.Stop();
            _countdownTimer = null;

            _remainingSeconds = 0;
            _lastSpokenSeconds = -1;
            _countdownSpeechStarted = false;
               // ResetAlertUI();   // ← thêm dòng này
            if (durationMinutes <= 0)
            {
                txtCountdown.Visibility = Visibility.Collapsed;
                return;
            }

            _remainingSeconds = durationMinutes * 60;

            txtCountdown.Visibility = Visibility.Visible;
            txtCountdown.Text = FormatCountdown(_remainingSeconds);

            _countdownTimer = new System.Windows.Threading.DispatcherTimer();
            _countdownTimer.Interval = TimeSpan.FromSeconds(1);
            _countdownTimer.Tick += CountdownTimer_Tick;
            _countdownTimer.Start();

            Console.WriteLine("===== COUNTDOWN STARTED =====");
            Console.WriteLine("Remaining seconds = " + _remainingSeconds);
        }

        // =====================================================
        // MỖI 1 GIÂY GIẢM 1
        // =====================================================

        private void CountdownTimer_Tick(
    object sender,
    EventArgs e)
        {
            if (_remainingSeconds <= 0)
            {
                StopCountdown();
                OnCountdownFinished();
                return;
            }

            // ==============================
            // ĐỌC ĐẾM NGƯỢC
            // ==============================

            if (_remainingSeconds % 3 == 0 ||
    _remainingSeconds <= 9)
            {
                SpeakCountdown(
                    _remainingSeconds.ToString());
            }

            // ==============================
            // GIẢM 1 GIÂY
            // ==============================

            _remainingSeconds--;

            txtCountdown.Text =
                FormatCountdown(_remainingSeconds);
            // ← THÊM DÒNG NÀY
            Console.WriteLine($"Countdown UI: Visibility={txtCountdown.Visibility}, Text={txtCountdown.Text}, VideoVisible={videoPlayer.Visibility}");
            Console.WriteLine(
                "Countdown = " + _remainingSeconds);

            // ==============================
            // HẾT GIỜ
            // ==============================

            if (_remainingSeconds <= 0)
            {
                StopCountdown();
                OnCountdownFinished();
            }
        }
        private void SpeakCountdown(string text)
        {
            try
            {
                Console.WriteLine("====================================");
                Console.WriteLine("===== ĐỌC ĐẾM NGƯỢC =====");
                Console.WriteLine("TEXT = " + text);
                Console.WriteLine(
                    "VOICE = " + _countdownSpeech.Voice.Name);
                Console.WriteLine(
                    "CULTURE = " +
                    _countdownSpeech.Voice.Culture.Name);
                Console.WriteLine("====================================");

                _countdownSpeech.SpeakAsyncCancelAll();

                _countdownSpeech.SpeakAsync(text);
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    "===== COUNTDOWN SPEECH ERROR =====");

                Console.WriteLine(ex.ToString());
            }
        }

        // =====================================================
        // FORMAT 180 → 03:00
        // =====================================================

        private string FormatCountdown(int totalSeconds)
        {
            int minutes =
                totalSeconds / 60;

            int seconds =
                totalSeconds % 60;

            return $"{minutes:00}:{seconds:00}";
        }


        // =====================================================
        // DỪNG ĐẾM
        // =====================================================

        private void StopCountdown()
        {
            if (_countdownTimer != null)
            {
                _countdownTimer.Stop();

                _countdownTimer.Tick -=
                    CountdownTimer_Tick;

                _countdownTimer = null;
            }

            _remainingSeconds = 0;

            txtCountdown.Text = "00:00";
        }

        private void ResetAlertUI()
        {
            // Dừng mọi thứ cũ
            _countdownTimer?.Stop();
            _countdownTimer = null;
            _remainingSeconds = 0;
            _lastSpokenSeconds = -1;

            // Reset video
            try
            {
                videoPlayer.Stop();
                videoPlayer.Source = null;
                videoPlayer.Visibility = Visibility.Collapsed;
                videoPlayer.Position = TimeSpan.Zero;
            }
            catch { }

            // Reset countdown text
            txtCountdown.Text = "";
            txtCountdown.Visibility = Visibility.Collapsed;

            // Hiện lại cửa sổ sạch
            Show();
            WindowState = WindowState.Maximized;
            Topmost = true;
            Activate();
            Focus();
        }
        // =====================================================
        // HẾT GIỜ
        // =====================================================

        private void OnCountdownFinished()
        {
            try
            {
                Console.WriteLine(
                    "===== COUNTDOWN ĐÃ VỀ 0 =====");

                StopCountdown();

                // Dừng Camera trước khi chuyển sang Video
                StopCamera();

                // Cho phép đóng sau khi countdown kết thúc
                btnClose.Visibility = Visibility.Visible;

                Console.WriteLine(
                    "===== BẮT ĐẦU PHÁT VIDEO =====");

                PlayWarningVideo();
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    "===== VIDEO START ERROR =====");

                Console.WriteLine(ex.ToString());

                btnClose.Visibility = Visibility.Visible;
            }
        }
        private void ReadNotification()
            {
                try
                {
                    _speech.SpeakAsyncCancelAll();

                    string textToRead = _currentBody;

                    if (string.IsNullOrWhiteSpace(textToRead))
                        return;

                    // Làm câu đọc tự nhiên hơn
                    textToRead = textToRead
                        .Replace(".", ". ")
                        .Replace(",", ", ")
                        .Replace("!", "! ")
                        .Replace("?", "? ");

                    Console.WriteLine(
                        "===== BẮT ĐẦU ĐỌC =====");

                    Console.WriteLine(
                        "VOICE = " + _speech.Voice.Name);

                    Console.WriteLine(
                        "RATE = " + _speech.Rate);

                    Console.WriteLine(
                        "TEXT = " + textToRead);

                    _speech.SpeakAsync(textToRead);
                }
                catch (Exception ex)
                {
                    Console.WriteLine(
                        "SPEECH ERROR: " + ex);
                }
            }


            // =====================================================
            // NÚT ĐỌC LẠI
            // =====================================================

            private void BtnRead_Click(
                object sender,
                RoutedEventArgs e)
            {
                ReadNotification();
            }


            // =====================================================
            // NÚT DỪNG ĐỌC
            // =====================================================

            private void BtnStop_Click(
                object sender,
                RoutedEventArgs e)
            {
                try
                {
                    _speech.SpeakAsyncCancelAll();

                    Console.WriteLine(
                        "===== ĐÃ DỪNG ĐỌC =====");
                }
                catch (Exception ex)
                {
                    Console.WriteLine(
                        "STOP SPEECH ERROR: " +
                        ex);
                }
            }


            // =====================================================
            // NÚT ĐÓNG
            // =====================================================

            private void BtnClose_Click(
                object sender,
                RoutedEventArgs e)
            {
                // Dừng đọc
                _speech.SpeakAsyncCancelAll();
           
                // Ẩn cảnh báo
                Hide();
            }


            // =====================================================
            // GIẢI PHÓNG SPEECH
            // =====================================================

            protected override void OnClosed(
                EventArgs e)
            {
                try
                {
                    _speech.SpeakAsyncCancelAll();
                    _speech.Dispose();
                }
                catch
                {
                }

                base.OnClosed(e);
            }
            private void StartBrowserMonitoring()
            {
                Console.WriteLine(
                    "===== ENTER StartBrowserMonitoring =====");

                AgentLogger.Log(
                    "===== ENTER StartBrowserMonitoring =====");

                _browserTimer =
                    new Timer(1000);

                Console.WriteLine(
                    "===== TIMER CREATED =====");

                _browserTimer.AutoReset = true;

                _browserTimer.Elapsed +=
                    BrowserTimer_Elapsed;

                Console.WriteLine(
                    "===== TIMER EVENT REGISTERED =====");

                _browserTimer.Start();

                Console.WriteLine(
                    "===== TIMER STARTED =====");

                AgentLogger.Log(
                    "===== BROWSER MONITOR STARTED =====");
            }
            private async void BrowserTimer_Elapsed(
        object sender,
        ElapsedEventArgs e)
    {
        // Không cho nhiều lần gửi chạy cùng lúc
        if (_isSendingActivity)
            return;

        _isSendingActivity = true;

        try
        {
            BrowserActivityResult activity =
                _browserActivityService.GetCurrentActivity();

            // ==========================================
            // 1. ĐANG DÙNG TRÌNH DUYỆT
            // ==========================================

            if (activity.IsBrowserActive)
            {
                _usageSeconds++;

                _lastBrowserActive = true;
                _lastBrowserName =
                    activity.BrowserName;

                AgentLogger.Log(
                    "===== BROWSER ACTIVE =====");

                AgentLogger.Log(
                    "Browser = " +
                    activity.BrowserName);

                AgentLogger.Log(
                    "Application = " +
                    activity.ApplicationName);

                AgentLogger.Log(
                    "Title = " +
                    activity.WindowTitle);

                AgentLogger.Log(
                    "UsageSeconds = " +
                    _usageSeconds);
            }

            // ==========================================
            // 2. KHÔNG DÙNG TRÌNH DUYỆT
            // ==========================================

            else
            {
                if (_lastBrowserActive)
                {
                    AgentLogger.Log(
                        "===== BROWSER PAUSED =====");
                }

                _lastBrowserActive = false;
                _lastBrowserName = "";
            }

            // ==========================================
            // 3. GỬI ACTIVITY LÊN SERVER
            // ==========================================

            if (_signalRService != null)
            {
                await _signalRService.SendActivityAsync(
                    activity.IsBrowserActive,
                    activity.BrowserName ?? "",
                    activity.ApplicationName ?? "",
                    activity.WindowTitle ?? "",
                    _usageSeconds);
            }
        }
        catch (Exception ex)
        {
            AgentLogger.Log(
                "===== BROWSER TIMER ERROR =====");

            AgentLogger.Log(
                ex.ToString());
        }
        finally
        {
            _isSendingActivity = false;
        }
    }
            private async Task SendActivityToServer(
        BrowserActivityResult activity)
            {
                try
                {
                    if (_signalRService == null)
                        return;

                    await _signalRService.SendActivityAsync(
                        activity.IsBrowserActive,
                        activity.BrowserName,
                        activity.ApplicationName,
                        activity.WindowTitle,
                        _usageSeconds);
                }
                catch (Exception ex)
                {
                    AgentLogger.Log(
                        "===== SEND ACTIVITY ERROR =====");

                    AgentLogger.Log(
                        ex.ToString());
                }
            }
            private void ShowVoiceAlert(
    string title,
    string body,
    string audioUrl)
            {
                if (string.IsNullOrWhiteSpace(title))
                    title = "THÔNG BÁO";

                if (string.IsNullOrWhiteSpace(body))
                    body = "Bạn có một thông báo.";

                txtTitle.Text = title;
                txtBody.Text = body;

                Show();

                WindowState =
                    WindowState.Maximized;

                Topmost = true;

                Activate();
                Focus();

                Console.WriteLine(
                    "===== PHÁT GIỌNG NÓI =====");

                Console.WriteLine(
                    "AudioUrl = " + audioUrl);

                try
                {
                    _speech.SpeakAsyncCancelAll();
                }
                catch (Exception ex)
                {
                    Console.WriteLine(
                        "VOICE PLAY ERROR = " +
                        ex);
                }
            }
        private void ShowVoicePlayingAlert(
    string title,
    string body,
    int durationMinutes)
        {
            if (string.IsNullOrWhiteSpace(title))
                title = "🔊 CẢNH BÁO ÂM THANH";

            if (string.IsNullOrWhiteSpace(body))
                body = "Bạn có một cảnh báo âm thanh.";

            _currentTitle = title;
            _currentBody = body;

            txtTitle.Text = title;

            txtBody.Text =
                body +
                "\n\n🔊 ĐANG PHÁT ÂM THANH...";

            Show();

            WindowState = WindowState.Maximized;
            Topmost = true;
            Activate();
            Focus();

            // Chưa đếm ngược ở đây.
            // Phải chờ WAV phát xong.

            if (durationMinutes > 0)
            {
                btnClose.Visibility =
                    Visibility.Collapsed;
            }
            else
            {
                btnClose.Visibility =
                    Visibility.Visible;
            }

            Console.WriteLine(
                "===== ĐANG PHÁT ÂM THANH =====");
        }
        private void ShowVoicePlayedAlert(
        string title,
        string body,
        bool success)
            {
                if (success)
                {
                    txtTitle.Text =
                        "✅ ĐÃ PHÁT ÂM THANH";

                    txtBody.Text =
                        body +
                        "\n\n🔊 Âm thanh đã được phát xong.";
                }
                else
                {
                    txtTitle.Text =
                        "❌ KHÔNG PHÁT ĐƯỢC ÂM THANH";

                    txtBody.Text =
                        body +
                        "\n\nKhông tìm thấy hoặc không phát được file âm thanh.";
                }


                Show();

                WindowState =
                    WindowState.Maximized;

                Topmost = true;

                Activate();
                Focus();


                Console.WriteLine(
                    success
                        ? "===== ĐÃ PHÁT XONG ====="
                        : "===== PHÁT ÂM THANH THẤT BẠI =====");
            }
        private void PlayWarningVideo()
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string videoPath = Path.Combine(baseDir, "Videos", "Vuive.mp4");

                string logFile = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "ParentControl.Agent",
                    "video_test.log");

                Directory.CreateDirectory(Path.GetDirectoryName(logFile));

                void Log(string message)
                {
                    File.AppendAllText(
                        logFile,
                        $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} | {message}{Environment.NewLine}");
                }

                Log("");
                Log("========================================");
                Log("========== VIDEO TEST START ============");
                Log("========================================");
                Log("BaseDirectory = " + baseDir);
                Log("VideoPath = " + videoPath);

                bool exists = File.Exists(videoPath);
                Log("File.Exists = " + exists);

                if (!exists)
                {
                    Log("ERROR: KHÔNG TÌM THẤY FILE VIDEO");
                    return;
                }

                FileInfo fi = new FileInfo(videoPath);
                Log("File.Length = " + fi.Length);
                Log("File.LastWriteTime = " + fi.LastWriteTime);

                // ==========================================
                // RESET VIDEO CŨ
                // ==========================================
                Log("Before Stop");
                videoPlayer.Stop();
                Log("After Stop");
                videoPlayer.Source = null;
                Log("Source = null");
                videoPlayer.Position = TimeSpan.Zero;
                Log("Position reset");

                // ==========================================
                // BUỘC VIDEO LÊN TRÊN CÙNG (QUAN TRỌNG)
                // ==========================================
                Panel.SetZIndex(videoPlayer, 9999);          // ← buộc lên trên cùng
                videoPlayer.Visibility = Visibility.Visible;
                videoPlayer.Opacity = 1.0;
                videoPlayer.HorizontalAlignment = HorizontalAlignment.Stretch;
                videoPlayer.VerticalAlignment = VerticalAlignment.Stretch;
                videoPlayer.Margin = new Thickness(0);

                // Ẩn text để khỏi che video
                txtTitle.Visibility = Visibility.Collapsed;
                txtBody.Visibility = Visibility.Collapsed;
                txtCountdown.Visibility = Visibility.Collapsed;
                btnClose.Visibility = Visibility.Collapsed;

                // Hiện cửa sổ
                Show();
                WindowState = WindowState.Maximized;
                Topmost = true;
                Activate();
                Focus();

                Log("Video Visibility = Visible");
                Log("ZIndex = 9999");

                // ==========================================
                // GÁN VIDEO MỚI + PHÁT
                // ==========================================
                Uri videoUri = new Uri(videoPath, UriKind.Absolute);
                Log("URI = " + videoUri.AbsoluteUri);

                videoPlayer.Source = videoUri;
                Log("After videoPlayer.Source");
                Log("Current Source = " + videoPlayer.Source);

                videoPlayer.Volume = 1.0;
                Log("Volume = " + videoPlayer.Volume);

                videoPlayer.Play();
                Log("After videoPlayer.Play()");
                Log("========== VIDEO TEST END ============");
            }
            catch (Exception ex)
            {
                try
                {
                    string logFile = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "ParentControl.Agent",
                        "video_test.log");

                    Directory.CreateDirectory(Path.GetDirectoryName(logFile));
                    File.AppendAllText(
                        logFile,
                        $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} | VIDEO ERROR: {ex}{Environment.NewLine}");
                }
                catch { }

                Console.WriteLine("===== VIDEO ERROR =====");
                Console.WriteLine(ex.ToString());
            }
        }
        private void VideoPlayer_MediaOpened(
    object sender,
    RoutedEventArgs e)
        {
            try
            {
                Console.WriteLine("====================================");
                Console.WriteLine("===== MEDIA OPENED =====");

                Console.WriteLine(
                    "Source = " +
                    videoPlayer.Source);

                Console.WriteLine(
                    "NaturalWidth = " +
                    videoPlayer.NaturalVideoWidth);

                Console.WriteLine(
                    "NaturalHeight = " +
                    videoPlayer.NaturalVideoHeight);

                Console.WriteLine(
                    "Volume BEFORE = " +
                    videoPlayer.Volume);

                videoPlayer.Volume = 1.0;

                Console.WriteLine(
                    "Volume AFTER = " +
                    videoPlayer.Volume);

                videoPlayer.Play();

                Console.WriteLine(
                    "===== MEDIA PLAY CALLED =====");

                Console.WriteLine("====================================");
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    "===== MEDIA OPENED ERROR =====");

                Console.WriteLine(
                    ex.ToString());
            }
        }

        private void VideoPlayer_MediaFailed(
    object sender,
    ExceptionRoutedEventArgs e)
        {
            try
            {
                Console.WriteLine("====================================");
                Console.WriteLine("===== MEDIA FAILED =====");

                Console.WriteLine(
                    "Source = " +
                    videoPlayer.Source);

                Console.WriteLine(
                    "Error = " +
                    e.ErrorException);

                if (e.ErrorException != null)
                {
                    Console.WriteLine(
                        "Message = " +
                        e.ErrorException.Message);

                    Console.WriteLine(
                        "Type = " +
                        e.ErrorException.GetType().FullName);

                    Console.WriteLine(
                        "StackTrace = " +
                        e.ErrorException.StackTrace);
                }

                Console.WriteLine("====================================");
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    "MEDIA FAILED LOG ERROR = " +
                    ex);
            }
        }
        private void VideoPlayer_MediaEnded(object sender, RoutedEventArgs e)
        {
            try
            {
                Console.WriteLine("===== VIDEO ĐÃ PHÁT XONG =====");

                videoPlayer.Stop();
                videoPlayer.Source = null;
                videoPlayer.Visibility = Visibility.Collapsed;

                videoPanel.Visibility = Visibility.Collapsed;

                txtTitle.Visibility = Visibility.Collapsed;
                txtBody.Visibility = Visibility.Collapsed;
                txtCountdown.Visibility = Visibility.Collapsed;

                Show();
                WindowState = WindowState.Maximized;
                Topmost = true;
                Activate();
                Focus();

                // Mở camera
                StartCamera();
            }
            catch (Exception ex)
            {
                Console.WriteLine("===== VIDEO END ERROR =====");
                Console.WriteLine(ex.ToString());
            }
        }
        private void StartCamera()
        {
            try
            {
                if (_cameraRunning)
                    return;

                _cameraDevices = new FilterInfoCollection(
                    FilterCategory.VideoInputDevice);

                if (_cameraDevices.Count == 0)
                {
                    MessageBox.Show(
                        "Không tìm thấy Camera trên máy.",
                        "ParentControl Agent",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    return;
                }

                // Lấy camera đầu tiên
                string monikerString =
                    _cameraDevices[0].MonikerString;

                _cameraDevice =
                    new VideoCaptureDevice(monikerString);

                _cameraDevice.NewFrame += CameraDevice_NewFrame;

                _cameraDevice.Start();

                _cameraRunning = true;

                LogVideoTest("===== CAMERA START =====");
                LogVideoTest("Camera: " + _cameraDevices[0].Name);
                LogVideoTest("Camera IsRunning = " + _cameraDevice.IsRunning);

                cameraPanel.Visibility = Visibility.Visible;
                cameraPanel.Opacity = 1.0;

                btnEndCamera.Visibility = Visibility.Visible;
                btnEndCamera.IsEnabled = true;

                webRtcControls.Visibility = Visibility.Visible;
                txtWebRtcStatus.Text = "📹 Camera đang hoạt động";

                Panel.SetZIndex(cameraPanel, 10000);
                Panel.SetZIndex(btnEndCamera, 10001);

                cameraPanel.BringIntoView();

                this.Show();
                this.WindowState = WindowState.Maximized;
                this.Topmost = true;
                this.Activate();

                LogVideoTest("CameraPanel Visibility = " + cameraPanel.Visibility);
                LogVideoTest("CameraPanel ZIndex = 10000");
            }
            catch (Exception ex)
            {
                LogVideoTest(
                    "CAMERA START ERROR: " +
                    ex);

                MessageBox.Show(
                    "Không thể bật Camera:\n" +
                    ex.Message,
                    "ParentControl Agent",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
        private void CameraDevice_NewFrame(
    object sender,
    NewFrameEventArgs eventArgs)
        {
            try
            {
                using (Bitmap bitmap =
                       (Bitmap)eventArgs.Frame.Clone())
                {
                    BitmapSource imageSource =
                        BitmapToImageSource(bitmap);

                    imageSource.Freeze();

                    Dispatcher.BeginInvoke(
                        new Action(() =>
                        {
                            if (!_cameraRunning)
                                return;

                            cameraImage.Source = imageSource;
                        }));
                }
            }
            catch (Exception ex)
            {
                LogVideoTest(
                    "CAMERA FRAME ERROR: " +
                    ex.Message);
            }
        }
        private BitmapSource BitmapToImageSource(Bitmap bitmap)
        {
            IntPtr hBitmap = bitmap.GetHbitmap();

            try
            {
                BitmapSource bitmapSource =
                    Imaging.CreateBitmapSourceFromHBitmap(
                        hBitmap,
                        IntPtr.Zero,
                        System.Windows.Int32Rect.Empty,
                        BitmapSizeOptions.FromEmptyOptions());

                return bitmapSource;
            }
            finally
            {
                DeleteObject(hBitmap);
            }
        }
        private void StopCamera()
        {
            try
            {
                _cameraRunning = false;

                if (_cameraDevice != null)
                {
                    if (_cameraDevice.IsRunning)
                    {
                        _cameraDevice.SignalToStop();
                        _cameraDevice.WaitForStop();
                    }

                    _cameraDevice.NewFrame -=
                        CameraDevice_NewFrame;

                    _cameraDevice = null;
                }

                Dispatcher.BeginInvoke(
    new Action(() =>
    {
        cameraImage.Source = null;

        cameraPanel.Visibility = Visibility.Collapsed;

        btnEndCamera.Visibility = Visibility.Collapsed;

        // Hiện lại nút X của popup
        btnClose.Visibility = Visibility.Visible;
        Panel.SetZIndex(btnClose, 100);
    }));

                LogVideoTest(
                    "===== CAMERA STOP =====");
            }
            catch (Exception ex)
            {
                LogVideoTest(
                    "CAMERA STOP ERROR: " +
                    ex.Message);
            }
        }
        private void BtnEndCamera_Click(
    object sender,
    RoutedEventArgs e)
        {
            try
            {
                StopCamera();

                // Hiện lại popup
                Show();
                WindowState = WindowState.Maximized;
                Topmost = true;
                Activate();
                Focus();

                // Hiện nút X góc trái
                btnClose.Visibility = Visibility.Visible;
                Panel.SetZIndex(btnClose, 100);

                Console.WriteLine(
                    "===== USER ĐÃ KẾT THÚC CAMERA =====");

                Console.WriteLine(
                    "===== ĐÃ HIỆN LẠI NÚT X =====");
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    "===== END CAMERA ERROR =====");

                Console.WriteLine(ex.ToString());
            }
        }
        private void Speech_SpeakCompleted(
    object sender,
    SpeakCompletedEventArgs e)
        {
            try
            {
                Dispatcher.BeginInvoke(
                    new Action(() =>
                    {
                        // Chỉ mở Camera khi phần đọc
                        // thông báo đã hoàn tất

                      
                    }));
            }
            catch (Exception ex)
            {
                LogVideoTest(
                    "SPEECH COMPLETED ERROR: " +
                    ex.Message);
            }
        }
        private void LogVideoTest(string message)
        {
            try
            {
                string logFile = Path.Combine(
                    Environment.GetFolderPath(
                        Environment.SpecialFolder.LocalApplicationData),
                    "ParentControl.Agent",
                    "video_test.log");

                string directory =
                    Path.GetDirectoryName(logFile);

                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.AppendAllText(
                    logFile,
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} | {message}{Environment.NewLine}");
            }
            catch
            {
                // Không để lỗi log làm Agent bị dừng
            }
        }
        


        
    }

    }
