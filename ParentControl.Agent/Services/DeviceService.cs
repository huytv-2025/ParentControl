using System;
using System.IO;

namespace ParentControl.Agent.Services
{
    public static class DeviceIdService
    {
        private static readonly string FilePath =
            Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "device-id.txt");

        public static string GetDeviceId()
        {
            // Nếu đã có DeviceId thì dùng lại
            if (File.Exists(FilePath))
            {
                var deviceId =
                    File.ReadAllText(FilePath).Trim();

                if (!string.IsNullOrWhiteSpace(deviceId))
                    return deviceId;
            }

            // Chưa có -> tạo mới
            var newDeviceId =
                Guid.NewGuid().ToString();

            File.WriteAllText(
                FilePath,
                newDeviceId);

            return newDeviceId;
        }
    }
}