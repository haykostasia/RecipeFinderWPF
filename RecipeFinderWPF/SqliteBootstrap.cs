using System;
using System.IO;

namespace RecipeFinderWPF
{
    /// <summary>
    /// Инициализация нативной e_sqlite3 для .NET Framework (копируется MSBuild-таргетом в output).
    /// </summary>
    internal static class SqliteBootstrap
    {
        private static bool _initialized;
        private static readonly object Sync = new object();

        public static void EnsureInitialized()
        {
            if (_initialized)
            {
                return;
            }

            lock (Sync)
            {
                if (_initialized)
                {
                    return;
                }

                TryRegisterNativeSearchPaths();
                SQLitePCL.Batteries.Init();
                _initialized = true;
            }
        }

        private static void TryRegisterNativeSearchPaths()
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var arch = Environment.Is64BitProcess ? "win-x64" : "win-x86";

            var candidates = new[]
            {
                Path.Combine(baseDir, "runtimes", arch, "native"),
                Path.Combine(baseDir, "runtimes", "win-x64", "native"),
                Path.Combine(baseDir, "runtimes", "win-x86", "native"),
                baseDir
            };

            foreach (var dir in candidates)
            {
                if (!Directory.Exists(dir))
                {
                    continue;
                }

                var dll = Path.Combine(dir, "e_sqlite3.dll");
                if (!File.Exists(dll))
                {
                    continue;
                }

                if (!dir.Equals(baseDir, StringComparison.OrdinalIgnoreCase))
                {
                    var rootDll = Path.Combine(baseDir, "e_sqlite3.dll");
                    if (!File.Exists(rootDll))
                    {
                        try
                        {
                            File.Copy(dll, rootDll, false);
                        }
                        catch
                        {
                            // ignore — Batteries.Init попробует runtimes/
                        }
                    }
                }

                return;
            }
        }
    }
}
