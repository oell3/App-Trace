using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace AppTrace.Drag_and_Drop
{
    internal class DragandDrop
    {
        private sealed class DragPayload
        {
            public DragPayload(ListView source, object item)
            {
                Source = source;
                Item = item;
            }

            public ListView Source { get; }
            public object Item { get; }
        }

        public static void StartDrag(ListView listView)
        {
            var selectedItem = listView.SelectedItem;
            if (selectedItem == null)
                return;

            var payload = new DragPayload(listView, selectedItem);
            var data = new DataObject(typeof(DragPayload), payload);
            DragDrop.DoDragDrop(listView, data, DragDropEffects.Move);
        }

        public static void HandleDrop(ListView targetList, DragEventArgs e)
        {
            if (!TryGetPayload(e, out var payload))
            {
                e.Effects = DragDropEffects.None;
                e.Handled = true;
                return;
            }

            if (payload.Source != targetList)
            {
                int insertionIndex = GetInsertionIndex(targetList, e.GetPosition(targetList));
                payload.Source.Items.Remove(payload.Item);
                targetList.Items.Insert(insertionIndex, payload.Item);
                targetList.SelectedItem = payload.Item;
            }

            e.Effects = DragDropEffects.Move;
            e.Handled = true;
        }

        public static void DragOverHandler(ListView targetList, DragEventArgs e)
        {
            if (!TryGetPayload(e, out var payload))
            {
                e.Effects = DragDropEffects.None;
                e.Handled = true;
                return;
            }

            if (payload.Source == targetList)
            {
                int sourceIndex = targetList.Items.IndexOf(payload.Item);
                int insertionIndex = GetInsertionIndex(targetList, e.GetPosition(targetList));
                if (sourceIndex >= 0)
                {
                    if (sourceIndex < insertionIndex)
                        insertionIndex--;

                    if (sourceIndex != insertionIndex)
                    {
                        targetList.Items.RemoveAt(sourceIndex);
                        targetList.Items.Insert(insertionIndex, payload.Item);
                        targetList.SelectedItem = payload.Item;
                    }
                }
            }

            e.Effects = DragDropEffects.Move;
            e.Handled = true;
        }

        private static int GetInsertionIndex(ListView listView, Point pointerPosition)
        {
            for (int i = 0; i < listView.Items.Count; i++)
            {
                if (listView.ItemContainerGenerator.ContainerFromIndex(i) is not ListViewItem itemContainer)
                    continue;

                double itemMiddle = itemContainer.TranslatePoint(new Point(0, 0), listView).Y
                    + itemContainer.ActualHeight / 2;
                if (pointerPosition.Y < itemMiddle)
                    return i;
            }

            return listView.Items.Count;
        }

        private static bool TryGetPayload(DragEventArgs e, out DragPayload payload)
        {
            payload = null;
            if (!e.Data.GetDataPresent(typeof(DragPayload)))
                return false;

            payload = e.Data.GetData(typeof(DragPayload)) as DragPayload;
            return payload != null;
        }

        public static void DragEnterHandler(object sender, DragEventArgs e)
        {
            e.Effects = e.Data.GetDataPresent(typeof(DragPayload))
                ? DragDropEffects.Move
                : DragDropEffects.None;
            e.Handled = true;
        }

        public static void PreviewDropHandler(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(typeof(DragPayload)))
                e.Effects = DragDropEffects.None;
        }

        public static void MouseMoveHandler(object sender, MouseEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed && sender is ListView listView)
                StartDrag(listView);
        }
    }
}
