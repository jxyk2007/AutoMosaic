// 版本号：v1.3
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;
using AutoMosaic.Models;
using AutoMosaic.Services;

namespace AutoMosaic
{
    // 控制面板：管理遮挡块的生成、配置应用与归位动画
    public partial class MainWindow : Window
    {
        private readonly ConfigService _configService;
        private readonly QuoteService _quoteService = QuoteService.Instance;
        private readonly List<BlockWindow> _blocks = new List<BlockWindow>();
        private readonly List<Point> _homes = new List<Point>();
        private AppConfig _config;
        private bool _ready;
        private bool _syncing;
        private bool _visible = true;

        public MainWindow()
        {
            InitializeComponent();
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.json");
            _configService = new ConfigService(path);
            _config = _configService.Current;
            _configService.ConfigChanged += OnConfigChanged;
            _quoteService.QuotesChanged += OnQuotesChanged;

            _syncing = true;
            ChkTopmost.IsChecked = _config.Topmost;
            SldOpacity.Value = ClampOpacity(_config.Opacity);
            TxtCount.Text = _config.BlockCount.ToString();
            LblOpacity.Text = ((int)(SldOpacity.Value * 100)) + "%";
            _syncing = false;

            RebuildBlocks();
            _ready = true;
            Logger.Instance.Log("主界面就绪，遮挡块数量: " + _config.BlockCount + "，鸡汤条目: " + _quoteService.Count);
            Closed += OnClosed;
        }

        private static double ClampOpacity(double v) => Math.Max(0.05, Math.Min(1, v));

        private void OnClosed(object? sender, EventArgs e)
        {
            _configService.ConfigChanged -= OnConfigChanged;
            _quoteService.QuotesChanged -= OnQuotesChanged;
            foreach (var block in _blocks) block.Close();
            _configService.Dispose();
            _quoteService.Dispose();
            Logger.Instance.Log("主界面关闭，已释放全部遮挡块");
        }

        private void OnConfigChanged(AppConfig cfg)
        {
            Dispatcher.Invoke(() =>
            {
                bool needRebuild = cfg.BlockCount != _config.BlockCount
                                || cfg.BlockWidth != _config.BlockWidth
                                || cfg.BlockHeight != _config.BlockHeight;
                _config = cfg;

                _syncing = true;
                ChkTopmost.IsChecked = cfg.Topmost;
                SldOpacity.Value = ClampOpacity(cfg.Opacity);
                TxtCount.Text = cfg.BlockCount.ToString();
                LblOpacity.Text = ((int)(SldOpacity.Value * 100)) + "%";
                _syncing = false;

                if (needRebuild) RebuildBlocks();
                else ApplyConfig();
                TxtStatus.Text = "状态：配置已热加载";
            });
        }

        private void OnQuotesChanged()
        {
            Dispatcher.Invoke(() =>
            {
                RefreshQuotes();
                TxtStatus.Text = "状态：鸡汤库已热加载，共 " + _quoteService.Count + " 条";
            });
        }

        private void ApplyConfig()
        {
            Color color = ParseColor(_config.BlockColor);
            foreach (var block in _blocks) block.ApplyConfig(_config.Opacity, _config.Topmost, color);
        }

        private void RefreshQuotes()
        {
            foreach (var block in _blocks) block.SetQuote(_quoteService.Next());
        }

        private static Color ParseColor(string hex)
        {
            try { return (Color)ColorConverter.ConvertFromString(hex); }
            catch { return Color.FromRgb(43, 43, 43); }
        }

        private void RebuildBlocks()
        {
            foreach (var block in _blocks) block.Close();
            _blocks.Clear();
            _homes.Clear();

            int count = Math.Max(1, Math.Min(40, _config.BlockCount));
            Rect work = SystemParameters.WorkArea;
            int cols = (int)Math.Ceiling(Math.Sqrt(count));
            int rows = (int)Math.Ceiling(count / (double)cols);
            double margin = 40;
            double cellW = Math.Max(_config.BlockWidth + 20, (work.Width - margin * 2) / cols);
            double cellH = Math.Max(_config.BlockHeight + 20, (work.Height - margin * 2) / rows);
            Color color = ParseColor(_config.BlockColor);

            for (int i = 0; i < count; i++)
            {
                int r = i / cols;
                int c = i % cols;
                double x = work.Left + margin + c * cellW + (cellW - _config.BlockWidth) / 2;
                double y = work.Top + margin + r * cellH + (cellH - _config.BlockHeight) / 2;

                var block = new BlockWindow(x, y, _config.BlockWidth, _config.BlockHeight, i + 1);
                block.ApplyConfig(_config.Opacity, _config.Topmost, color);
                block.SetQuote(_quoteService.Next());
                block.Show();
                _blocks.Add(block);
                _homes.Add(new Point(x, y));
            }

            _visible = true;
            BtnToggle.Content = "隐藏全部";
            Logger.Instance.Log("遮挡块重建完成，数量: " + count);
        }

        private void ChkTopmost_Click(object sender, RoutedEventArgs e)
        {
            if (!_ready || _syncing) return;
            _config.Topmost = ChkTopmost.IsChecked == true;
            ApplyConfig();
            _configService.Save(_config);
            TxtStatus.Text = "状态：置顶已" + (_config.Topmost ? "开启" : "关闭");
        }

        private void SldOpacity_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_ready || _syncing) return;
            _config.Opacity = SldOpacity.Value;
            LblOpacity.Text = ((int)(SldOpacity.Value * 100)) + "%";
            ApplyConfig();
            _configService.Save(_config);
            TxtStatus.Text = "状态：透明度已更新";
        }

        private void BtnRebuild_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(TxtCount.Text.Trim(), out int n))
            {
                TxtStatus.Text = "状态：请输入 1-40 之间的整数";
                return;
            }
            _config.BlockCount = Math.Max(1, Math.Min(40, n));
            TxtCount.Text = _config.BlockCount.ToString();
            _configService.Save(_config);
            RebuildBlocks();
            TxtStatus.Text = "状态：已生成 " + _config.BlockCount + " 块";
        }

        private void BtnQuote_Click(object sender, RoutedEventArgs e)
        {
            RefreshQuotes();
            TxtStatus.Text = "状态：已换一批鸡汤，库中共 " + _quoteService.Count + " 条";
            Logger.Instance.Log("手动刷新鸡汤，块数量: " + _blocks.Count);
        }

        private void BtnHome_Click(object sender, RoutedEventArgs e)
        {
            if (!_visible)
            {
                foreach (var block in _blocks) block.Show();
                _visible = true;
                BtnToggle.Content = "隐藏全部";
            }
            for (int i = 0; i < _blocks.Count; i++)
                _blocks[i].AnimateTo(_homes[i].X, _homes[i].Y, i * 70);
            TxtStatus.Text = "状态：归位动画进行中";
            Logger.Instance.Log("触发一键归位，块数量: " + _blocks.Count);
        }

        private void BtnToggle_Click(object sender, RoutedEventArgs e)
        {
            _visible = !_visible;
            foreach (var block in _blocks)
            {
                if (_visible) block.Show();
                else block.Hide();
            }
            BtnToggle.Content = _visible ? "隐藏全部" : "显示全部";
            Logger.Instance.Log("遮挡块" + (_visible ? "全部显示" : "全部隐藏"));
        }
    }
}
