// 版本号：v1.3
using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace AutoMosaic
{
    // 独立遮挡块窗口：无边框、可置顶、任意拖拽、右下角自由缩放、随机鸡汤、弹性归位动画
    public partial class BlockWindow : Window
    {
        private const double MinBlockWidth = 40;
        private const double MinBlockHeight = 30;

        private bool _dragging;
        private bool _resizing;
        private Point _lastScreen;
        private double _resizeStartW;
        private double _resizeStartH;
        private Point _resizeStartScreen;
        private readonly ScaleTransform _scale = new ScaleTransform();

        public BlockWindow(double x, double y, double width, double height, int number)
        {
            InitializeComponent();
            Left = x;
            Top = y;
            Width = Math.Max(MinBlockWidth, width);
            Height = Math.Max(MinBlockHeight, height);
            NumberText.Text = number.ToString();
            RootBorder.RenderTransform = _scale;
            RootBorder.RenderTransformOrigin = new Point(0.5, 0.5);
        }

        public void ApplyConfig(double opacity, bool topmost, Color color)
        {
            Opacity = Math.Max(0.05, Math.Min(1, opacity));
            Topmost = topmost;
            RootBorder.Background = new SolidColorBrush(color);
        }

        public void SetQuote(string quote)
        {
            QuoteText.Text = "这是一块马赛克：" + quote;
        }

        public string GetQuote() => QuoteText.Text;

        private void RootBorder_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _dragging = true;
            _lastScreen = PointToScreen(e.GetPosition(this));
            RootBorder.CaptureMouse();
        }

        private void RootBorder_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_dragging) return;
            Point screen = PointToScreen(e.GetPosition(this));
            Left += screen.X - _lastScreen.X;
            Top += screen.Y - _lastScreen.Y;
            _lastScreen = screen;
        }

        private void RootBorder_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            _dragging = false;
            RootBorder.ReleaseMouseCapture();
        }

        private void ResizeHandle_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _resizing = true;
            _resizeStartW = Width;
            _resizeStartH = Height;
            _resizeStartScreen = PointToScreen(e.GetPosition(this));
            ResizeHandle.CaptureMouse();
            e.Handled = true;
        }

        private void ResizeHandle_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_resizing) return;
            Point screen = PointToScreen(e.GetPosition(this));
            Width = Math.Max(MinBlockWidth, _resizeStartW + (screen.X - _resizeStartScreen.X));
            Height = Math.Max(MinBlockHeight, _resizeStartH + (screen.Y - _resizeStartScreen.Y));
            e.Handled = true;
        }

        private void ResizeHandle_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            _resizing = false;
            ResizeHandle.ReleaseMouseCapture();
            e.Handled = true;
        }

        // 归位动画：延迟错开 + 弹性回弹 + 缩放脉冲
        public void AnimateTo(double targetX, double targetY, int delayMs)
        {
            double startX = Left;
            double startY = Top;
            int elapsed = 0;
            const int duration = 700;
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
            timer.Tick += (s, e) =>
            {
                elapsed += 16;
                if (elapsed < delayMs) return;
                double t = Math.Min(1.0, (elapsed - delayMs) / (double)duration);
                double k = EaseOutElastic(t);
                Left = startX + (targetX - startX) * k;
                Top = startY + (targetY - startY) * k;
                double pulse = 1 + 0.35 * Math.Sin(t * Math.PI);
                _scale.ScaleX = pulse;
                _scale.ScaleY = pulse;
                if (t >= 1)
                {
                    timer.Stop();
                    _scale.ScaleX = 1;
                    _scale.ScaleY = 1;
                    Left = targetX;
                    Top = targetY;
                }
            };
            timer.Start();
        }

        private static double EaseOutElastic(double t)
        {
            if (t <= 0) return 0;
            if (t >= 1) return 1;
            double c4 = (2 * Math.PI) / 3;
            return Math.Pow(2, -10 * t) * Math.Sin((t * 10 - 0.75) * c4) + 1;
        }
    }
}
