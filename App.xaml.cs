// 版本号：v1.3
using System.Windows;
using AutoMosaic.Services;

namespace AutoMosaic
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            Logger.Instance.Log("自动马赛克启动");
            base.OnStartup(e);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            Logger.Instance.Log("自动马赛克退出");
            base.OnExit(e);
        }
    }
}
