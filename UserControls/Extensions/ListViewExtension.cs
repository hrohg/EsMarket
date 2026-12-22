using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;

namespace UserControls.Extensions
{
    public static class ListViewExtensions
    {
        public static readonly DependencyProperty AutoScrollProperty =
            DependencyProperty.RegisterAttached(
                "AutoScroll",
                typeof(bool),
                typeof(ListViewExtensions),
                new PropertyMetadata(false, OnAutoScrollChanged));

        public static bool GetAutoScroll(DependencyObject obj) => (bool)obj.GetValue(AutoScrollProperty);
        public static void SetAutoScroll(DependencyObject obj, bool value) => obj.SetValue(AutoScrollProperty, value);

        private static void OnAutoScrollChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var listView = d as ListView;
            if (listView == null) return;

            if ((bool)e.NewValue)
            {
                if (listView.ItemsSource is INotifyCollectionChanged collection)
                {
                    collection.CollectionChanged += (s, ev) =>
                    {
                        if (ev.Action == NotifyCollectionChangedAction.Add)
                        {
                            var lastItem = ev.NewItems[0];
                            listView.Dispatcher.Invoke(() =>
                            {
                                listView.ScrollIntoView(lastItem);
                            });
                        }
                    };
                }
            }
        }
    }
}
