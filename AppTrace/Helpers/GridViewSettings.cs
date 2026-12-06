using System.Windows.Controls;

namespace AppTrace.Helpers
{
    class GridViewSettings
    {

        public static void LoadGridViewHeader(GridViewColumnCollection gridView)
        {

        }

        public static void LoadGridViewSettings(

            GridViewColumnCollection gridView,
            params (GridViewColumn Column, bool IsVisible, int Order)[] columns)
        {
            foreach (var (column, isVisible, order) in columns)
            {


                if (isVisible && !gridView.Contains(column))
                {
                    gridView.Add(column);

                }
                else if (!isVisible && gridView.Contains(column))
                {
                    gridView.Remove(column);
                }

                if (gridView.Contains(column))
                {
                    gridView.Move(gridView.IndexOf(column), order);
                }

            }
        }

        public static void SortGridView(GridViewColumnCollection gridView, params (GridViewColumn Column, int Order)[] columns)
        {
            var sortedColumns = columns.OrderBy(c => c.Order).Select(c => c.Column).ToList();
            foreach (var column in sortedColumns)
            {
                if (gridView.Contains(column))
                {
                    gridView.Remove(column);
                }
                gridView.Add(column);
            }
        }
    }
}
