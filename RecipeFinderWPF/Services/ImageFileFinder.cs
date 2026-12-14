using System;
using System.IO;
using System.Linq;

namespace RecipeFinderWPF.Services
{
    internal static class ImageFileFinder
    {
        private static readonly string[] DefaultExtensions = { ".png", ".jpg", ".jpeg", ".bmp", ".webp" };

        public static string FindByName(string name, params string[] preferredExtensions)
        {
            var imagesDir = AppPaths.ImagesDirectory;
            if (!Directory.Exists(imagesDir) || string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            var extensions = preferredExtensions != null && preferredExtensions.Length > 0
                ? preferredExtensions
                : DefaultExtensions;

            var trimmed = name.Trim();

            foreach (var ext in extensions)
            {
                var exact = Path.Combine(imagesDir, trimmed + ext);
                if (File.Exists(exact))
                {
                    return exact;
                }
            }

            var exactStem = Directory
                .EnumerateFiles(imagesDir, "*.*", SearchOption.TopDirectoryOnly)
                .FirstOrDefault(f =>
                    string.Equals(
                        Path.GetFileNameWithoutExtension(f),
                        trimmed,
                        StringComparison.OrdinalIgnoreCase));

            if (exactStem != null)
            {
                return exactStem;
            }

            var normalizedTarget = Normalize(trimmed);
            return Directory
                .EnumerateFiles(imagesDir, "*.*", SearchOption.TopDirectoryOnly)
                .FirstOrDefault(f =>
                    Normalize(Path.GetFileNameWithoutExtension(f)) == normalizedTarget);
        }

        private static string Normalize(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "";
            }

            return value
                .Replace("«", "")
                .Replace("»", "")
                .Replace("\"", "")
                .Replace("“", "")
                .Replace("”", "")
                .Trim();
        }
    }
}
