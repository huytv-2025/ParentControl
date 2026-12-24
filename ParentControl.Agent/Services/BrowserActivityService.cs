using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace ParentControl.Agent.Services
{
    public class BrowserActivityService
    {
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(
            IntPtr hWnd,
            out uint processId);

        [DllImport("user32.dll")]
        private static extern int GetWindowText(
            IntPtr hWnd,
            StringBuilder text,
            int count);

        public BrowserActivityResult GetCurrentActivity()
        {
            BrowserActivityResult result =
                new BrowserActivityResult();

            IntPtr hwnd = GetForegroundWindow();

            if (hwnd == IntPtr.Zero)
                return result;

            uint processId;
            GetWindowThreadProcessId(hwnd, out processId);

            try
            {
                Process process =
                    Process.GetProcessById((int)processId);

                result.ProcessName =
                    process.ProcessName;

                result.WindowTitle =
                    process.MainWindowTitle;

                string name =
    process.ProcessName.ToLower();

                if (name.Contains("chrome"))
                {
                    result.IsBrowserActive = true;
                    result.BrowserName = "Chrome";
                    result.ApplicationName = "Google Chrome";
                }
                else if (name.Contains("msedge"))
                {
                    result.IsBrowserActive = true;
                    result.BrowserName = "Edge";
                    result.ApplicationName = "Microsoft Edge";
                }
                else if (name.Contains("firefox"))
                {
                    result.IsBrowserActive = true;
                    result.BrowserName = "Firefox";
                    result.ApplicationName = "Mozilla Firefox";
                }
                else if (name.Contains("winword"))
                {
                    result.IsBrowserActive = false;
                    result.ApplicationName = "Microsoft Word";
                }
                else if (name.Contains("excel"))
                {
                    result.IsBrowserActive = false;
                    result.ApplicationName = "Microsoft Excel";
                }
                else if (name.Contains("powerpnt"))
                {
                    result.IsBrowserActive = false;
                    result.ApplicationName = "Microsoft PowerPoint";
                }
                else
                {
                    result.IsBrowserActive = false;
                    result.ApplicationName = process.ProcessName;
                }

                Console.WriteLine(
                    $"Foreground: {process.ProcessName} | {process.MainWindowTitle}");
            }
            catch
            {
            }

            return result;
        }

        private string GetWindowTitle(
            IntPtr hwnd)
        {
            StringBuilder builder =
                new StringBuilder(512);

            GetWindowText(
                hwnd,
                builder,
                builder.Capacity);

            return builder.ToString();
        }
    }

    public class BrowserActivityResult
    {
        public bool IsBrowserActive { get; set; }

        public string BrowserName { get; set; }

        public string WindowTitle { get; set; }

        public string ProcessName { get; set; }

        public string ApplicationName { get; set; }

        public static BrowserActivityResult Browser(
            string browserName,
            string windowTitle)
        {
            return new BrowserActivityResult
            {
                IsBrowserActive = true,
                BrowserName = browserName,
                WindowTitle = windowTitle,
                ApplicationName = browserName
            };
        }

        public static BrowserActivityResult NotBrowser()
        {
            return new BrowserActivityResult
            {
                IsBrowserActive = false,
                BrowserName = null,
                WindowTitle = null,
                ProcessName = null,
                ApplicationName = null
            };
        }
    }
}