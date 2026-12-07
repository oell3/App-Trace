using System.Windows.Controls;

namespace AppTrace.Helpers
{
    class GridViewSettings
    {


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
                    int targetIndex = Math.Clamp(order, 0, gridView.Count - 1);
                    int currentIndex = gridView.IndexOf(column);

                    if (currentIndex != targetIndex)
                    {
                        gridView.Move(currentIndex, targetIndex);
                    }
                }

            }
        }

        public static void SortGridView(GridViewColumnCollection gridView, params (GridViewColumn Column, int Order)[] columns)
        {
            var sortedColumns = columns
                .OrderBy(c => c.Order)
                .Select(c => c.Column)
                .ToList();

            for (int i = 0; i < sortedColumns.Count; i++)
            {
                var column = sortedColumns[i];
                if (gridView.Contains(column))
                {
                    int targetIndex = Math.Clamp(i, 0, gridView.Count - 1);
                    int currentIndex = gridView.IndexOf(column);

                    if (currentIndex != targetIndex)
                    {
                        gridView.Move(currentIndex, targetIndex);
                    }
                }
            }
        }
    }
}
