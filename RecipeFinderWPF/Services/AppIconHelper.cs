using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RecipeFinderWPF.Services
{
    internal static class AppIconHelper
    {
        private static ImageSource _cachedIcon;

        public static ImageSource LoadIcon()
        {
            if (_cachedIcon != null)
            {
                return _cachedIcon;
            }

            _cachedIcon = TryLoadPackUri() ?? TryLoadFromOutputFolder();
            return _cachedIcon;
        }

        public static void ApplyTo(Window window)
        {
            if (window == null)
            {
                return;
            }

            var icon = LoadIcon();
            if (icon != null)
            {
                window.Icon = icon;
            }
        }

        private static ImageSource TryLoadPackUri()
        {
            return TryBitmapFromPack("Images/icon.ico")
                   ?? TryBitmapFromPack("Images/icon.jpg");
        }

        private static ImageSource TryBitmapFromPack(string relativePackPath)
        {
            try
            {
                var uri = new Uri("pack://application:,,,/" + relativePackPath, UriKind.Absolute);
                var frame = BitmapFrame.Create(uri);
                frame.Freeze();
                return frame;
            }
            catch
            {
                return null;
            }
        }

        private static ImageSource TryLoadFromOutputFolder()
        {
            var dir = AppPaths.ImagesDirectory;
            var ico = Path.Combine(dir, "icon.ico");
            if (File.Exists(ico))
            {
                return TryBitmapFromFile(ico);
            }

            var jpg = Path.Combine(dir, "icon.jpg");
            return File.Exists(jpg) ? TryBitmapFromFile(jpg) : null;
        }

        private static ImageSource TryBitmapFromFile(string path)
        {
            try
            {
                var frame = BitmapFrame.Create(new Uri(path, UriKind.Absolute));
                frame.Freeze();
                return frame;
            }
            catch
            {
                return null;
            }
        }
    }
}
