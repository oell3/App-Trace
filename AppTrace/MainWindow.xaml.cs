using AppTrace.Helpers;
using AppTrace.Models;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;
using Wpf.Ui.Controls;

namespace AppTrace
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : FluentWindow
    {
        private readonly ListViewSort _listView;
        private ObservableCollection<AppInfo> _apps;

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {

        }

        public MainWindow()
        {
            InitializeComponent();

            _listView = new ListViewSort(InstalledPrograms);

            GridViewSettings.LoadGridViewSettings(GridInstalledPrograms.Columns,
                (NameColumn, Properties.Settings.Default.Listview_Name, Properties.Settings.Default.Listview_Name_Order),
                (PublisherColumn, Properties.Settings.Default.Listview_Publisher, Properties.Settings.Default.Listview_Publisher_Order),
                (VersionColumn, Properties.Settings.Default.Listview_Version, Properties.Settings.Default.Listview_Version_Order),
                (SizeColumn, Properties.Settings.Default.Listview_SizeinMB, Properties.Settings.Default.Listview_SizeinMB_Order),
                (RegistryKeyPathColumn, Properties.Settings.Default.Listview_RegistryKeyPath, Properties.Settings.Default.Listview_RegistrKeyPath_Order),
                (LastStartUpColumn, Properties.Settings.Default.Listview_LastStartUp, Properties.Settings.Default.Listview_LastStartUp_Order),
                (IconColumn, Properties.Settings.Default.Listview_Icon, Properties.Settings.Default.Listview_Icon_Order));

            Loaded += async (s, e) =>
                    {
                        var reader = new InstalledAppsReader();
                        var apps = await Task.Run(() => reader.GetInstalledApps());
                        _apps = new ObservableCollection<AppInfo>(apps);
                        InstalledPrograms.ItemsSource = _apps;
                        ProgramCountLabel.Content = _apps.Count.ToString();
                    };

            GridInstalledPrograms.Columns[0].Width = double.NaN; // Set the width of the first column to auto-size
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {


            var settingsWindow = new SettingsWindow
            {
                Owner = this // Zentriert das Fenster über dem Hauptfenster
            };

            settingsWindow.ShowDialog();


        }

        private void GridViewOrder_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {

        }


        private void MSIWixBundle_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {

        }

        private void DeinstallierenButton_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as System.Windows.Controls.Button;

            if (button == null || button.Tag == null)
            {
                Debug.WriteLine("Button or Tag is null.");
                return;
            }
            string[] command = button.Tag.ToString().Split(' ');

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

            var searchText = SearchBox.Text?.Trim() ?? string.Empty;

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
            if (_apps != null && _apps.Remove(appToRemove))
            {
                // UI-Liste aktualisiert sich automatisch, nur das Label neu setzen:
                ProgramCountLabel.Content = _apps.Count.ToString();
            }
        }
    }
}