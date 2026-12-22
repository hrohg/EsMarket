using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace UserControls.Extensions
{
    public static class AutoScrollTextBoxBehavior
    {
        public static readonly DependencyProperty EnableProperty =
            DependencyProperty.RegisterAttached(
                "Enable",
                typeof(bool),
                typeof(AutoScrollTextBoxBehavior),
                new PropertyMetadata(false, OnEnable));

        private static void OnEnable(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            TextBox tb = d as TextBox;
            if (tb == null)
                return;

            bool enabled = (bool)e.NewValue;
            if (!enabled)
                return;

            tb.TextChanged += delegate
            {
                if (!ScrollSyncBehavior.GetIsAutoScrollEnabled(tb))
                    return;

                tb.Dispatcher.BeginInvoke(
                    DispatcherPriority.Background,
                    new Action(delegate
                    {
                        tb.CaretIndex = tb.Text.Length;
                        tb.ScrollToEnd();
                    }));
            };
        }

        public static void SetEnable(DependencyObject d, bool value)
        {
            d.SetValue(EnableProperty, value);
        }
    }
}
