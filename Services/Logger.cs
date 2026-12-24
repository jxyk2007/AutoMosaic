// 版本号：v1.3
using System;
using System.IO;

namespace AutoMosaic.Services
{
    public sealed class Logger
    {
        public const string Version = "v1.3";
        private static readonly Lazy<Logger> InstanceLazy = new(() => new Logger());
        public static Logger Instance => InstanceLazy.Value;

        private readonly string _logPath;
        private readonly object _lock = new();

        private Logger()
        {
            string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");
            Directory.CreateDirectory(dir);
            _logPath = Path.Combine(dir, "automosaic.log");
        }

        public void Log(string message)
        {
            string line = "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] [" + Version + "] " + message;
            lock (_lock)
            {
                try
                {
                    File.AppendAllText(_logPath, line + Environment.NewLine);
                }
                catch
                {
                    // 日志写入失败不影响主功能
                }
            }
            System.Diagnostics.Debug.WriteLine(line);
        }
    }
}
