using System.Windows;

namespace AppTrace.Themes
{
    class ThemeManager
    {
        public static void ApplyTheme(string themeFile)
        {

            var dictionaries = Application.Current.Resources.MergedDictionaries;
            var uri = new Uri($"/Themes/{themeFile}", UriKind.Relative);
            var newTheme = new ResourceDictionary { Source = uri };

            if (dictionaries.Count > 0)
                dictionaries[0] = newTheme;
            else
                dictionaries.Add(newTheme);
        }
    }
}
