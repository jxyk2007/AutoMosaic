// 版本号：v1.3
namespace AutoMosaic.Models
{
    public class AppConfig
    {
        public int BlockCount { get; set; } = 6;
        public double Opacity { get; set; } = 0.6;
        public bool Topmost { get; set; } = true;
        public double BlockWidth { get; set; } = 220;
        public double BlockHeight { get; set; } = 140;
        public string BlockColor { get; set; } = "#FF2B2B2B";
    }
}
