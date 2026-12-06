using System.Windows;
using Wpf.Ui.Appearance;

namespace AppTrace
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Gespeicherte Einstellung auslesen und anwenden
            bool isDark = AppTrace.Properties.Settings.Default.IsDarkMode;
            ApplicationThemeManager.Apply(isDark ? ApplicationTheme.Dark : ApplicationTheme.Light);
        }
        public static void SetTheme(bool isDarkMode)
        {
            string themeFile = isDarkMode ? "DarkTheme.xaml" : "LightTheme.xaml";
            var newTheme = new ResourceDictionary { Source = new Uri(themeFile, UriKind.Relative) };

            Application.Current.Resources.MergedDictionaries.Clear();
            Application.Current.Resources.MergedDictionaries.Add(newTheme);
        }
    }
}
