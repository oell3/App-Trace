using System.Windows;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace AppTrace
{
    /// <summary>
    /// Interaktionslogik für Settings.xaml
    /// </summary>
    public partial class SettingsWindow : FluentWindow
    {
        public SettingsWindow()
        {
            InitializeComponent();

            // Set the initial state of the checkbox based on the saved setting
            DarkModeCheckBox.IsChecked = Properties.Settings.Default.IsDarkMode;
            MsiBundlesCheckBox.IsChecked = Properties.Settings.Default.IsMsiBundlesVisible;
            MicrosoftEntities.IsChecked = Properties.Settings.Default.MicrosoftEntries;
            WindowsEntries.IsChecked = Properties.Settings.Default.WindowsEntries;
            VirusTotalEntries.IsChecked = Properties.Settings.Default.VirusTotalEntries;

        }


        private void Save_Click(object sender, RoutedEventArgs e)
        {
            bool isDark = DarkModeCheckBox.IsChecked == true;
            bool isMsiBundlesVisible = MsiBundlesCheckBox.IsChecked == true;
            bool isMicrosoftEntries = MicrosoftEntities.IsChecked == true;
            bool isWindowsEntries = WindowsEntries.IsChecked == true;
            bool isVirusTotalEntries = VirusTotalEntries.IsChecked == true;


            // 1. Dauerhaft speichern
            AppTrace.Properties.Settings.Default.IsDarkMode = isDark;
            AppTrace.Properties.Settings.Default.IsMsiBundlesVisible = isMsiBundlesVisible;
            AppTrace.Properties.Settings.Default.MicrosoftEntries = isMicrosoftEntries;
            AppTrace.Properties.Settings.Default.WindowsEntries = isWindowsEntries;
            AppTrace.Properties.Settings.Default.VirusTotalEntries = isVirusTotalEntries;

            AppTrace.Properties.Settings.Default.Save();

            // 2. Theme sofort für alle offenen Fenster umschalten
            ApplicationThemeManager.Apply(isDark ? ApplicationTheme.Dark : ApplicationTheme.Light);

            DialogResult = true;
        }

        private void GridViewOrder_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {

        }
    }
}
