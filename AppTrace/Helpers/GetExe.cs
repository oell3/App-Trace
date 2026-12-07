using AppTrace.Models;
using System.IO;

namespace AppTrace.Helpers
{
    internal sealed class GetExe
    {
        private static readonly string[] ExcludedFilePrefixes = ["setup", "update", "unins"];

        public Dictionary<string, List<AppInfo>> FindExeByApp(IEnumerable<AppInfo> appInfo)
        {
            ArgumentNullException.ThrowIfNull(appInfo);

            var executablesByPath = new Dictionary<string, List<AppInfo>>(StringComparer.OrdinalIgnoreCase);
            var appsByInstallationPath = appInfo
                .Where(app => !string.IsNullOrWhiteSpace(app.InstallationPath) && app.InstallationPath != "-")
                .GroupBy(app => app.InstallationPath.Trim(), StringComparer.OrdinalIgnoreCase);

            foreach (var appsAtPath in appsByInstallationPath)
            {
                foreach (var executable in SearchExecutableFiles(appsAtPath.Key))
                {
                    if (!executablesByPath.TryGetValue(executable, out var apps))
                    {
                        apps = [];
                        executablesByPath.Add(executable, apps);
                    }

                    apps.AddRange(appsAtPath);
                }
            }

            return executablesByPath;
        }

        private static IEnumerable<string> SearchExecutableFiles(string path)
        {
            if (!Directory.Exists(path))
                return [];

            return Directory.EnumerateFiles(path, "*.exe", SearchOption.TopDirectoryOnly)
                .Where(file => !ExcludedFilePrefixes.Any(prefix =>
                    Path.GetFileName(file).StartsWith(prefix, StringComparison.OrdinalIgnoreCase)));
        }
    }
}
