using System;
using System.IO;

namespace RecipeFinderWPF
{
    internal static class AppPaths
    {
        public static string DataDirectory =>
            AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        public static string DatabasePath => Path.Combine(DataDirectory, "recipes.db");

        public static string ImagesDirectory => Path.Combine(DataDirectory, "Images");
    }
}
