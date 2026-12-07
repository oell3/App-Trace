using AppTrace.Helpers.RegistryEntrys;
using AppTrace.Models;
using System.Diagnostics;
using System.IO;
using System.Security;
using System.Text.Json;

namespace AppTrace.Helpers
{
    internal sealed class InstalledAppsCache
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
        private readonly string _cachePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AppTrace",
            "installed-apps.json");
        private readonly SemaphoreSlim _writeLock = new(1, 1);

        public List<AppInfo> Load()
        {
            if (!File.Exists(_cachePath))
                return [];

            try
            {
                using var stream = File.OpenRead(_cachePath);
                var entries = JsonSerializer.Deserialize<List<CacheEntry>>(stream, JsonOptions) ?? [];
                return entries.Select(entry => entry.ToAppInfo()).ToList();
            }
            catch (JsonException exception)
            {
                Trace.TraceWarning("The installed-app cache is invalid and will be rebuilt: {0}", exception.Message);
                return [];
            }
            catch (IOException exception)
            {
                Trace.TraceWarning("The installed-app cache could not be read: {0}", exception.Message);
                return [];
            }
            catch (UnauthorizedAccessException exception)
            {
                Trace.TraceWarning("The installed-app cache could not be accessed: {0}", exception.Message);
                return [];
            }
            catch (SecurityException exception)
            {
                Trace.TraceWarning("Access to the installed-app cache was denied: {0}", exception.Message);
                return [];
            }
        }

        public async Task SaveAsync(IEnumerable<AppInfo> apps, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(apps);
            var entries = apps.Select(CacheEntry.FromAppInfo).ToList();
            var directory = Path.GetDirectoryName(_cachePath)!;
            Directory.CreateDirectory(directory);
            var temporaryPath = _cachePath + ".tmp";

            await _writeLock.WaitAsync(cancellationToken);
            try
            {
                await using (var stream = new FileStream(
                    temporaryPath,
                    FileMode.Create,
                    FileAccess.Write,
                    FileShare.None,
                    4096,
                    FileOptions.Asynchronous))
                {
                    await JsonSerializer.SerializeAsync(stream, entries, JsonOptions, cancellationToken);
                }

                File.Move(temporaryPath, _cachePath, overwrite: true);
            }
            finally
            {
                _writeLock.Release();
            }
        }

        private sealed class CacheEntry
        {
            public string Name { get; set; } = string.Empty;
            public string Publisher { get; set; } = string.Empty;
            public string Version { get; set; } = string.Empty;
            public double SizeinMB { get; set; }
            public DateTime? LastStartUp { get; set; }
            public DateTime? Installationdate { get; set; }
            public string InstallationPath { get; set; } = string.Empty;
            public string UninstallPath { get; set; } = string.Empty;
            public List<InstalledBundlePackage> InstalledBundlePackage { get; set; } = [];
            public string RegistryKeyPath { get; set; } = string.Empty;
            public string RegistrySize { get; set; } = string.Empty;

            public static CacheEntry FromAppInfo(AppInfo app) => new()
            {
                Name = app.Name,
                Publisher = app.Publisher,
                Version = app.Version,
                SizeinMB = app.SizeinMB,
                LastStartUp = app.LastStartUp,
                Installationdate = app.Installationdate,
                InstallationPath = app.InstallationPath,
                UninstallPath = app.UninstallPath,
                InstalledBundlePackage = app.InstalledBundlePackage,
                RegistryKeyPath = app.RegistryKeyPath,
                RegistrySize = app.RegistrySize
            };

            public AppInfo ToAppInfo() => new()
            {
                Name = Name,
                Publisher = Publisher,
                Version = Version,
                SizeinMB = SizeinMB,
                LastStartUp = LastStartUp,
                Installationdate = Installationdate,
                InstallationPath = InstallationPath,
                UninstallPath = UninstallPath,
                InstalledBundlePackage = InstalledBundlePackage,
                RegistryKeyPath = RegistryKeyPath,
                RegistrySize = RegistrySize
            };
        }
    }
}
