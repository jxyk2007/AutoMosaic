// 版本号：v1.3
using System;
using System.IO;
using System.Text.Json;
using System.Timers;
using AutoMosaic.Models;

namespace AutoMosaic.Services
{
    // 配置热加载服务：配置文件变更后自动重新读取并通知，无需重启程序
    public sealed class ConfigService : IDisposable
    {
        private readonly string _configPath;
        private readonly FileSystemWatcher _watcher;
        private readonly Timer _pollTimer;
        private readonly object _lock = new();
        private DateTime _lastWriteUtc;
        private bool _suppress;
        private AppConfig _current;

        public event Action<AppConfig>? ConfigChanged;

        public AppConfig Current
        {
            get { lock (_lock) return _current; }
        }

        public ConfigService(string configPath)
        {
            _configPath = configPath;
            _current = ReadConfigCore();
            _lastWriteUtc = GetLastWriteUtc();

            string dir = Path.GetDirectoryName(_configPath) ?? AppDomain.CurrentDomain.BaseDirectory;
            string file = Path.GetFileName(_configPath);
            _watcher = new FileSystemWatcher(dir, file)
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.CreationTime
            };
            _watcher.Changed += OnFileEvent;
            _watcher.Created += OnFileEvent;
            _watcher.Renamed += OnFileRenamed;
            _watcher.EnableRaisingEvents = true;

            _pollTimer = new Timer(1500);
            _pollTimer.Elapsed += OnPoll;
            _pollTimer.AutoReset = true;
            _pollTimer.Start();

            Logger.Instance.Log("配置服务启动，配置文件: " + _configPath);
        }

        private void OnFileEvent(object sender, FileSystemEventArgs e) => TryReload("文件事件");
        private void OnFileRenamed(object sender, RenamedEventArgs e) => TryReload("文件重命名");

        private void OnPoll(object? sender, ElapsedEventArgs e)
        {
            if (_suppress) return;
            if (GetLastWriteUtc() != _lastWriteUtc) TryReload("轮询检测");
        }

        private void TryReload(string reason)
        {
            if (_suppress) return;
            try
            {
                System.Threading.Thread.Sleep(120);
                var cfg = ReadConfigCore();
                bool changed = !JsonSerializer.Serialize(cfg).Equals(JsonSerializer.Serialize(_current));
                _lastWriteUtc = GetLastWriteUtc();
                if (!changed) return;
                lock (_lock) _current = cfg;
                Logger.Instance.Log("配置热加载完成，触发源: " + reason);
                ConfigChanged?.Invoke(cfg);
            }
            catch (Exception ex)
            {
                Logger.Instance.Log("配置热加载失败: " + ex.Message);
            }
        }

        public void Save(AppConfig cfg)
        {
            try
            {
                _suppress = true;
                string json = JsonSerializer.Serialize(cfg, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_configPath, json);
                lock (_lock) _current = cfg;
                _lastWriteUtc = GetLastWriteUtc();
            }
            catch (Exception ex)
            {
                Logger.Instance.Log("配置保存失败: " + ex.Message);
            }
            finally
            {
                System.Threading.Thread.Sleep(80);
                _suppress = false;
            }
        }

        private AppConfig ReadConfigCore()
        {
            try
            {
                if (!File.Exists(_configPath))
                {
                    var def = new AppConfig();
                    File.WriteAllText(_configPath, JsonSerializer.Serialize(def, new JsonSerializerOptions { WriteIndented = true }));
                    return def;
                }
                string json = ReadAllWithRetry();
                return JsonSerializer.Deserialize<AppConfig>(json) ?? new AppConfig();
            }
            catch (Exception ex)
            {
                Logger.Instance.Log("配置读取失败: " + ex.Message);
                return new AppConfig();
            }
        }

        private string ReadAllWithRetry()
        {
            Exception? last = null;
            for (int i = 0; i < 5; i++)
            {
                try { return File.ReadAllText(_configPath); }
                catch (Exception ex) { last = ex; System.Threading.Thread.Sleep(80); }
            }
            throw last ?? new IOException("配置文件读取超时");
        }

        private DateTime GetLastWriteUtc()
        {
            try { return File.Exists(_configPath) ? File.GetLastWriteTimeUtc(_configPath) : DateTime.MinValue; }
            catch { return DateTime.MinValue; }
        }

        public void Dispose()
        {
            _pollTimer.Stop();
            _pollTimer.Dispose();
            _watcher.Dispose();
        }
    }
}
