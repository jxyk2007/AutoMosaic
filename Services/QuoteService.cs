// 版本号：v1.3
using System;
using System.IO;
using System.Text;
using System.Timers;

namespace AutoMosaic.Services
{
    // 心灵鸡汤服务：exe 目录下 quotes.txt 每行一条，支持运行时热加载
    public sealed class QuoteService : IDisposable
    {
        private const string FileName = "quotes.txt";

        private static readonly string[] BuiltInQuotes =
        {
            "生活原本沉闷，但跑起来就有风。",
            "你只管努力，剩下的交给时间。",
            "心若向阳，无谓悲伤。",
            "越努力，越幸运。",
            "星光不问赶路人，时光不负有心人。",
            "不为失败找借口，只为成功找方法。",
            "今天的努力，是明天的底气。",
            "慢慢来，谁还没有一个努力的过程。",
            "只有极其努力，才能看起来毫不费力。",
            "愿你经历再多，都不忘初心。",
            "别让怯弱否定自己，别让懒惰误了年华。",
            "每一个不曾起舞的日子，都是对生命的辜负。",
            "既然选择了远方，便只顾风雨兼程。",
            "将来的你，一定会感谢现在拼命的自己。",
            "生活明朗，万物可爱，人间值得，未来可期。",
            "与其抱怨黑暗，不如提灯前行。",
            "温柔要有，但不是妥协。",
            "你若盛开，蝴蝶自来。",
            "种一棵树最好的时间是十年前，其次是现在。",
            "允许一切发生，然后勇敢面对。"
        };

        private static readonly Lazy<QuoteService> LazyInstance = new(() => new QuoteService());
        public static QuoteService Instance => LazyInstance.Value;

        private readonly string _path;
        private readonly FileSystemWatcher _watcher;
        private readonly Timer _pollTimer;
        private readonly object _lock = new();
        private readonly Random _random = new Random();
        private string[] _quotes;
        private DateTime _lastWriteUtc;

        public event Action? QuotesChanged;

        public int Count
        {
            get { lock (_lock) return _quotes.Length; }
        }

        private QuoteService()
        {
            _path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, FileName);
            if (!File.Exists(_path))
            {
                try
                {
                    File.WriteAllLines(_path, BuiltInQuotes, new UTF8Encoding(false));
                    Logger.Instance.Log("已生成默认鸡汤库 quotes.txt");
                }
                catch (Exception ex)
                {
                    Logger.Instance.Log("默认鸡汤库生成失败: " + ex.Message);
                }
            }

            _quotes = ReadQuotes();
            _lastWriteUtc = GetLastWriteUtc();

            string dir = Path.GetDirectoryName(_path) ?? AppDomain.CurrentDomain.BaseDirectory;
            string file = Path.GetFileName(_path);
            _watcher = new FileSystemWatcher(dir, file)
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.CreationTime
            };
            _watcher.Changed += (s, e) => TryReload("文件事件");
            _watcher.Created += (s, e) => TryReload("文件事件");
            _watcher.Renamed += (s, e) => TryReload("文件重命名");
            _watcher.EnableRaisingEvents = true;

            _pollTimer = new Timer(1500);
            _pollTimer.Elapsed += OnPoll;
            _pollTimer.AutoReset = true;
            _pollTimer.Start();

            Logger.Instance.Log("鸡汤服务启动，条目数: " + _quotes.Length);
        }

        private void OnPoll(object? sender, ElapsedEventArgs e)
        {
            if (GetLastWriteUtc() != _lastWriteUtc) TryReload("轮询检测");
        }

        private void TryReload(string reason)
        {
            try
            {
                System.Threading.Thread.Sleep(120);
                string[] quotes = ReadQuotes();
                lock (_lock) _quotes = quotes;
                _lastWriteUtc = GetLastWriteUtc();
                Logger.Instance.Log("鸡汤库热加载完成，触发源: " + reason + "，条目数: " + quotes.Length);
                QuotesChanged?.Invoke();
            }
            catch (Exception ex)
            {
                Logger.Instance.Log("鸡汤库热加载失败: " + ex.Message);
            }
        }

        public string Next()
        {
            lock (_lock)
            {
                if (_quotes.Length == 0) return "今天也要加油。";
                return _quotes[_random.Next(_quotes.Length)];
            }
        }

        private string[] ReadQuotes()
        {
            try
            {
                for (int i = 0; i < 5; i++)
                {
                    try
                    {
                        string[] lines = File.ReadAllLines(_path, Encoding.UTF8);
                        var list = new System.Collections.Generic.List<string>();
                        foreach (string line in lines)
                        {
                            string trimmed = line.Trim();
                            if (trimmed.Length > 0) list.Add(trimmed);
                        }
                        if (list.Count > 0) return list.ToArray();
                        break;
                    }
                    catch
                    {
                        System.Threading.Thread.Sleep(80);
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Instance.Log("鸡汤库读取失败: " + ex.Message);
            }
            return BuiltInQuotes;
        }

        private DateTime GetLastWriteUtc()
        {
            try { return File.Exists(_path) ? File.GetLastWriteTimeUtc(_path) : DateTime.MinValue; }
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
