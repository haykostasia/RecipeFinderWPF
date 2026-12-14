using System.Windows;
using RecipeFinderWPF.Services;

namespace RecipeFinderWPF
{
    public partial class App : Application
    {
        static App()
        {
            SQLitePCL.Batteries_V2.Init();
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            EventManager.RegisterClassHandler(
                typeof(Window),
                Window.LoadedEvent,
                new RoutedEventHandler(OnWindowLoaded));
        }

        private static void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            if (sender is Window window)
            {
                AppIconHelper.ApplyTo(window);
            }
        }
    }
}
