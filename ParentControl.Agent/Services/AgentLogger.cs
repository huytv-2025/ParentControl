using System;
using System.IO;

namespace ParentControl.Agent.Services
{
    public static class AgentLogger
    {
        private static readonly string LogFile =
            Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "agent.log");

        public static void Log(string message)
        {
            try
            {
                File.AppendAllText(
                    LogFile,
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}"
                    + Environment.NewLine);
            }
            catch
            {
            }
        }
    }
}