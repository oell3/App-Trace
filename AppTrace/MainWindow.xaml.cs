using AppTrace.Helpers;
using AppTrace.Models;
using AppTrace.Themes;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using System.Windows;
using System.Windows.Controls;
using Wpf.Ui.Appearance;

namespace AppTrace
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow
    {
        private readonly ListViewSort _listView;
        private readonly InstalledAppsCache _appsCache = new();
        private ObservableCollection<AppInfo>? _apps;
        private ProcessWatcher? _processWatcher;
        private bool _cacheWarningShown;
        private readonly System.Windows.Forms.NotifyIcon _trayIcon;
        private readonly System.Drawing.Icon _trayIconImage;
        private bool _allowClose;

        public MainWindow()
        {
            InitializeComponent();

            _trayIconImage = System.Drawing.Icon.ExtractAssociatedIcon(
                Environment.ProcessPath ?? throw new InvalidOperationException("The application path is unavailable."))
                ?? throw new InvalidOperationException("The application icon could not be loaded.");

            var trayMenu = new System.Windows.Forms.ContextMenuStrip();
            trayMenu.Items.Add("AppTrace öffnen", null, (_, _) => ShowMainWindow());
            trayMenu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
            trayMenu.Items.Add("Beenden", null, (_, _) =>
            {
                _allowClose = true;
                Application.Current.Shutdown();
            });

            _trayIcon = new System.Windows.Forms.NotifyIcon
            {
                Icon = _trayIconImage,
                Text = "AppTrace",
                ContextMenuStrip = trayMenu,
                Visible = true
            };
            _trayIcon.MouseClick += TrayIcon_MouseClick;

            _listView = new ListViewSort(InstalledPrograms);

            LoadSettings();
            SetTheme(Properties.Settings.Default.IsDarkMode);

            Loaded += MainWindow_Loaded;
            Closing += MainWindow_Closing;
            Closed += MainWindow_Closed;
        }

        private void TrayIcon_MouseClick(object? sender, System.Windows.Forms.MouseEventArgs e)
        {
            if (e.Button == System.Windows.Forms.MouseButtons.Left)
                ShowMainWindow();
        }

        private void ShowMainWindow()
        {
            Show();
            if (WindowState == WindowState.Minimized)
                WindowState = WindowState.Normal;
            Activate();
        }

        private void MainWindow_Closing(object? sender, CancelEventArgs e)
        {
            if (!_allowClose)
            {
                e.Cancel = true;
                Hide();
                return;
            }

            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            _trayIconImage.Dispose();
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            var cachedApps = await Task.Run(_appsCache.Load);
            if (cachedApps.Count > 0)
                SetApps(cachedApps);

            List<AppInfo> installedApps;
            try
            {
                var reader = new InstalledAppsReader();
                installedApps = await Task.Run(() => reader.GetInstalledApps());
            }
            catch (Exception exception) when (IsInventoryRefreshException(exception))
            {
                Trace.TraceError("The installed-program list could not be refreshed: {0}", exception);
                MessageBox.Show(
                    this,
                    "Die installierten Programme konnten nicht aktualisiert werden. Die gespeicherte Liste bleibt erhalten.",
                    "AppTrace",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                if (cachedApps.Count > 0)
                    StartProcessWatcher(cachedApps);
                return;
            }

            RestoreLastStartTimes(installedApps, cachedApps);
            SetApps(installedApps);
            await SaveAppsCacheAsync();
            StartProcessWatcher(installedApps);
        }

        public static void SetTheme(bool isDarkMode)
        {
            ThemeManager.ApplyTheme(isDarkMode ? "DarkTheme.xaml" : "LightTheme.xaml");
            ApplicationThemeManager.Apply(isDarkMode ? ApplicationTheme.Dark : ApplicationTheme.Light);
        }

        private static bool IsInventoryRefreshException(Exception exception) =>
            exception is IOException or UnauthorizedAccessException or SecurityException or
                Win32Exception or COMException or InvalidOperationException or ArgumentException;

        private static void RestoreLastStartTimes(IEnumerable<AppInfo> installedApps, IEnumerable<AppInfo> cachedApps)
        {
            var cachedByIdentity = cachedApps
                .GroupBy(GetAppIdentity, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);

            foreach (var app in installedApps)
            {
                if (cachedByIdentity.TryGetValue(GetAppIdentity(app), out var cachedApp) &&
                    cachedApp.LastStartUp is DateTime lastStartUp && lastStartUp > DateTime.MinValue)
                {
                    app.LastStartUp = lastStartUp;
                }
            }
        }

        private static string GetAppIdentity(AppInfo app)
        {
            if (!string.IsNullOrWhiteSpace(app.RegistryKeyPath))
                return $"registry:{app.RegistryKeyPath.Trim()}";

            return $"fallback:{app.Name.Trim()}|{app.Publisher.Trim()}|{app.InstallationPath.Trim()}";
        }

        private void SetApps(IEnumerable<AppInfo> apps)
        {
            _apps = new ObservableCollection<AppInfo>(apps);
            InstalledPrograms.ItemsSource = _apps;
            ProgramCountLabel.Content = _apps.Count.ToString();
        }

        private void StartProcessWatcher(IEnumerable<AppInfo> apps)
        {
            var executablesByPath = new GetExe().FindExeByApp(apps);
            _processWatcher = new ProcessWatcher(executablesByPath.Keys, TimeSpan.FromSeconds(5));
            _processWatcher.StatusChanged += (executablePath, isRunning) =>
            {
                if (!isRunning || !executablesByPath.TryGetValue(executablePath, out var affectedApps))
                    return;

                var startTime = DateTime.Now;
                Dispatcher.BeginInvoke(() =>
                {
                    foreach (var app in affectedApps)
                        app.LastStartUp = startTime;

                    _ = SaveAppsCacheAsync();
                });
            };

            _processWatcher.Start();
        }

        private async Task SaveAppsCacheAsync()
        {
            if (_apps is null)
                return;

            }
        }
            try
            {
                await _appsCache.SaveAsync(_apps.ToArray());
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException)
            {
                Trace.TraceError("The installed-program cache could not be saved: {0}", exception);
                if (!_cacheWarningShown)
                {
                    _cacheWarningShown = true;
                    MessageBox.Show(
                        this,
                        "Die Programmliste konnte nicht im Cache gespeichert werden. Änderungen bleiben bis zum Beenden verfügbar.",
                        "AppTrace",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }
            }
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        private async void MainWindow_Closed(object? sender, EventArgs e)
        {
            var settingwindow = new SettingsWindow(
                    (IconColumn, nameof(Properties.Settings.Default.Listview_Icon), nameof(Properties.Settings.Default.Listview_Icon_Order)),
                    (NameColumn, nameof(Properties.Settings.Default.Listview_Name), nameof(Properties.Settings.Default.Listview_Name_Order)),
                    (PublisherColumn, nameof(Properties.Settings.Default.Listview_Publisher), nameof(Properties.Settings.Default.Listview_Publisher_Order)),
                    (VersionColumn, nameof(Properties.Settings.Default.Listview_Version), nameof(Properties.Settings.Default.Listview_Version_Order)),
                    (SizeColumn, nameof(Properties.Settings.Default.Listview_SizeinMB), nameof(Properties.Settings.Default.Listview_SizeinMB_Order)),
                    (RegistryKeyPathColumn, nameof(Properties.Settings.Default.Listview_RegistryKeyPath), nameof(Properties.Settings.Default.Listview_RegistryKeyPath_Order)),
                    (RegistrySizeColumn, nameof(Properties.Settings.Default.Listview_RegistrySize), nameof(Properties.Settings.Default.Listview_RegistrySize_Order)),
                    (InstallationDateColumn, nameof(Properties.Settings.Default.Listview_InstallationDate), nameof(Properties.Settings.Default.Listview_InstallationDate_Order)),
                    (InstallationPathColumn, nameof(Properties.Settings.Default.Listview_InstallationPath), nameof(Properties.Settings.Default.Listview_InstallationPath_Order)),
                    (UninstallPathColumn, nameof(Properties.Settings.Default.Listview_UninstallPath), nameof(Properties.Settings.Default.Listview_UninstallPath_Order)),
                    (LastStartUpColumn, nameof(Properties.Settings.Default.Listview_LastStartUp), nameof(Properties.Settings.Default.Listview_LastStartUp_Order))
                )
            {
                Owner = this
            };
            settingwindow.ShowDialog();
            if (_processWatcher is not null)
                await _processWatcher.DisposeAsync();

            await SaveAppsCacheAsync();
        }

        public void LoadSettings()
        {
            GridViewSettings.LoadGridViewSettings(GridInstalledPrograms.Columns,
              (NameColumn, Properties.Settings.Default.Listview_Name, Properties.Settings.Default.Listview_Name_Order),
              (PublisherColumn, Properties.Settings.Default.Listview_Publisher, Properties.Settings.Default.Listview_Publisher_Order),
              (VersionColumn, Properties.Settings.Default.Listview_Version, Properties.Settings.Default.Listview_Version_Order),
              (SizeColumn, Properties.Settings.Default.Listview_SizeinMB, Properties.Settings.Default.Listview_SizeinMB_Order),
              (RegistryKeyPathColumn, Properties.Settings.Default.Listview_RegistryKeyPath, Properties.Settings.Default.Listview_RegistryKeyPath_Order),
              (LastStartUpColumn, Properties.Settings.Default.Listview_LastStartUp, Properties.Settings.Default.Listview_LastStartUp_Order),
              (IconColumn, Properties.Settings.Default.Listview_Icon, Properties.Settings.Default.Listview_Icon_Order),
              (InstallationDateColumn, Properties.Settings.Default.Listview_InstallationDate, Properties.Settings.Default.Listview_InstallationDate_Order),
                (InstallationPathColumn, Properties.Settings.Default.Listview_InstallationPath, Properties.Settings.Default.Listview_InstallationPath_Order),
                (UninstallPathColumn, Properties.Settings.Default.Listview_UninstallPath, Properties.Settings.Default.Listview_UninstallPath_Order),
                (RegistrySizeColumn, Properties.Settings.Default.Listview_RegistrySize, Properties.Settings.Default.Listview_RegistrySize_Order)
                );

            foreach (var column in GridInstalledPrograms.Columns)
            {


                column.Width = double.NaN; // Set the width to auto-size

            }
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            var settingwindow = new SettingsWindow(
                    (IconColumn, nameof(Properties.Settings.Default.Listview_Icon), nameof(Properties.Settings.Default.Listview_Icon_Order)),
                    (NameColumn, nameof(Properties.Settings.Default.Listview_Name), nameof(Properties.Settings.Default.Listview_Name_Order)),
                    (PublisherColumn, nameof(Properties.Settings.Default.Listview_Publisher), nameof(Properties.Settings.Default.Listview_Publisher_Order)),
                    (VersionColumn, nameof(Properties.Settings.Default.Listview_Version), nameof(Properties.Settings.Default.Listview_Version_Order)),
                    (SizeColumn, nameof(Properties.Settings.Default.Listview_SizeinMB), nameof(Properties.Settings.Default.Listview_SizeinMB_Order)),
                    (RegistryKeyPathColumn, nameof(Properties.Settings.Default.Listview_RegistryKeyPath), nameof(Properties.Settings.Default.Listview_RegistryKeyPath_Order)),
                    (RegistrySizeColumn, nameof(Properties.Settings.Default.Listview_RegistrySize), nameof(Properties.Settings.Default.Listview_RegistrySize_Order)),
                    (InstallationDateColumn, nameof(Properties.Settings.Default.Listview_InstallationDate), nameof(Properties.Settings.Default.Listview_InstallationDate_Order)),
                    (InstallationPathColumn, nameof(Properties.Settings.Default.Listview_InstallationPath), nameof(Properties.Settings.Default.Listview_InstallationPath_Order)),
                    (UninstallPathColumn, nameof(Properties.Settings.Default.Listview_UninstallPath), nameof(Properties.Settings.Default.Listview_UninstallPath_Order)),
                    (LastStartUpColumn, nameof(Properties.Settings.Default.Listview_LastStartUp), nameof(Properties.Settings.Default.Listview_LastStartUp_Order))
                )
            {
                Owner = this
            };
            settingwindow.ShowDialog();
        }

        private void DeinstallierenButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { Tag: string tag } || string.IsNullOrWhiteSpace(tag))
            {
                Debug.WriteLine("Button or Tag is null.");
                return;
            }

            string[] command = tag.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            var result = Uninstall.UninstallProgram(command[0], command[1..]);

            if (result == 0 && InstalledPrograms.SelectedItem is AppInfo selectedApp)
            {
                RemoveApp(selectedApp);
            }
        }

        private void SearchBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            if (_apps == null)
                return;

            var searchText = Program_SearchBox.Text?.Trim() ?? string.Empty;

            var properties = typeof(AppInfo)
                .GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
                .Where(property => property.CanRead && property.GetIndexParameters().Length == 0)
                .ToArray();

            var filteredApps = _apps
                .Where(app => string.IsNullOrEmpty(searchText) ||
                              properties.Any(property =>
                              {
                                  var value = property.GetValue(app);
                                  return value?.ToString()?.Contains(
                                      searchText,
                                      StringComparison.OrdinalIgnoreCase) == true;
                              }))
                .ToList();

            InstalledPrograms.ItemsSource = new ObservableCollection<AppInfo>(filteredApps);
        }

        private void RemoveApp(AppInfo appToRemove)
        {
            if (_apps is not null && _apps.Remove(appToRemove))
            {
                // UI-Liste aktualisiert sich automatisch, nur das Label neu setzen:
                ProgramCountLabel.Content = _apps.Count.ToString();
            }
        }
    }
}