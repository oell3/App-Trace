using AppTrace.Drag_and_Drop;
using AppTrace.Themes;
using System.Windows;
using System.Windows.Controls;

namespace AppTrace
{
    /// <summary>
    /// Interaktionslogik für Settings.xaml
    /// </summary>
    public partial class SettingsWindow
    {
        private readonly (GridViewColumn Column, string VisibleSettingName, string OrderSettingName)[] _columnConfigs;

        public SettingsWindow(
            params (GridViewColumn Column, string VisibleSettingName, string OrderSettingName)[] columns)
        {
            InitializeComponent();

            _columnConfigs = columns;
            FillGridViews();

            // Set the initial state of the checkbox based on the saved setting
            DarkModeCheckBox.IsChecked = Properties.Settings.Default.IsDarkMode;

        private void FillGridViews()
        {
            ConfigureDragDropHandlers(ListViewOrder);
            ConfigureDragDropHandlers(ListViewHidden);

            var sortedColumns = _columnConfigs.OrderBy(c => (int)Properties.Settings.Default[c.OrderSettingName]);

            foreach (var config in sortedColumns)
            {
                bool isVisible = (bool)Properties.Settings.Default[config.VisibleSettingName];

                if (isVisible)
                {
                    ListViewOrder.Items.Add(config.Column.Header);

                }
                else
                {
                    ListViewHidden.Items.Add(config.Column.Header);
                }
            }
        }

        private static void ConfigureDragDropHandlers(ListView listView)
        {
            listView.AddHandler(
                UIElement.DropEvent,
                new DragEventHandler((sender, e) => DragandDrop.HandleDrop(listView, e)),
                handledEventsToo: true);
            listView.AddHandler(
                UIElement.DragOverEvent,
                new DragEventHandler((sender, e) => DragandDrop.DragOverHandler(listView, e)),
                handledEventsToo: true);
            listView.AddHandler(
                UIElement.DragEnterEvent,
                new DragEventHandler(DragandDrop.DragEnterHandler),
                handledEventsToo: true);
            listView.AddHandler(
                UIElement.DragLeaveEvent,
                new DragEventHandler((sender, e) => e.Handled = true),
                handledEventsToo: true);
            listView.AddHandler(
                UIElement.PreviewDropEvent,
                new DragEventHandler(DragandDrop.PreviewDropHandler),
                handledEventsToo: true);
        }
        private void FillGridViews()
        {
            ConfigureDragDropHandlers(ListViewOrder);
            ConfigureDragDropHandlers(ListViewHidden);

            var sortedColumns = _columnConfigs.OrderBy(c => (int)Properties.Settings.Default[c.OrderSettingName]);

            foreach (var config in sortedColumns)
            {
                bool isVisible = (bool)Properties.Settings.Default[config.VisibleSettingName];

                if (isVisible)
                {
                    ListViewOrder.Items.Add(config.Column.Header);

                }
                else
                {
                    ListViewHidden.Items.Add(config.Column.Header);
                }
            }
        }

        private static void ConfigureDragDropHandlers(ListView listView)
        {
            listView.AddHandler(
                UIElement.DropEvent,
                new DragEventHandler((sender, e) => DragandDrop.HandleDrop(listView, e)),
                handledEventsToo: true);
            listView.AddHandler(
                UIElement.DragOverEvent,
                new DragEventHandler((sender, e) => DragandDrop.DragOverHandler(listView, e)),
                handledEventsToo: true);
            listView.AddHandler(
                UIElement.DragEnterEvent,
                new DragEventHandler(DragandDrop.DragEnterHandler),
                handledEventsToo: true);
            listView.AddHandler(
                UIElement.DragLeaveEvent,
                new DragEventHandler((sender, e) => e.Handled = true),
                handledEventsToo: true);
            listView.AddHandler(
                UIElement.PreviewDropEvent,
                new DragEventHandler(DragandDrop.PreviewDropHandler),
                handledEventsToo: true);
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            bool isDark = DarkModeCheckBox.IsChecked == true;


            // 1. Dauerhaft speichern

            int currentOrder = 0;

            // 1. Sichtbare Spalten in ihrer neuen Reihenfolge speichern
            foreach (var item in ListViewOrder.Items)
            {
                var config = _columnConfigs.First(c => Equals(c.Column.Header, item));
                Properties.Settings.Default[config.VisibleSettingName] = true;
                Properties.Settings.Default[config.OrderSettingName] = currentOrder++;
            }

            // 2. Versteckte Spalten speichern (damit sie keinen doppelten Order-Wert bekommen)
            foreach (var item in ListViewHidden.Items)
            {
                var config = _columnConfigs.First(c => Equals(c.Column.Header, item));
                Properties.Settings.Default[config.VisibleSettingName] = false;
                Properties.Settings.Default[config.OrderSettingName] = currentOrder++;
            }


            AppTrace.Properties.Settings.Default.IsDarkMode = isDark;

            AppTrace.Properties.Settings.Default.Save();

            ThemeManager.ApplyTheme(isDark ? "DarkTheme.xaml" : "LightTheme.xaml");

            var mainWindow = Application.Current.MainWindow as MainWindow;
            mainWindow.LoadSettings();

            DialogResult = true;
        }

        private void ListView_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            DragandDrop.MouseMoveHandler(sender, e);
        }
    }
}
