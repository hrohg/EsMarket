using System.Windows;
using System.Windows.Controls;

namespace UserControls.Extensions
{
    public static class ScrollSyncBehavior
    {
        public static readonly DependencyProperty SyncTargetProperty =
            DependencyProperty.RegisterAttached(
                "SyncTarget",
                typeof(TextBox),
                typeof(ScrollSyncBehavior),
                new PropertyMetadata(null, OnAttached));

        private static void OnAttached(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            TextBox source = d as TextBox;
            if (source == null)
                return;

            source.Loaded += delegate
            {
                ScrollViewer sourceViewer = VisualTreeHelpers.FindChild<ScrollViewer>(source);

                TextBox target = GetSyncTarget(source);
                if (target == null)
                    return;

                ScrollViewer targetViewer = VisualTreeHelpers.FindChild<ScrollViewer>(target);

                if (sourceViewer == null || targetViewer == null)
                    return;

                sourceViewer.ScrollChanged += delegate (object sender, ScrollChangedEventArgs ev)
                {
                    // sync scroll
                    targetViewer.ScrollToVerticalOffset(ev.VerticalOffset);
                    
                    // auto-scroll
                    SetIsAutoScrollEnabled(source, true);
                    return;

                    // detect bottom & pause / resume auto-scroll
                    bool atBottom = ev.VerticalOffset + ev.ViewportHeight >= ev.ExtentHeight - 1;

                    if (atBottom)
                    {
                        // User scrolled to bottom → resume auto-scroll
                        SetIsAutoScrollEnabled(source, true);
                    }
                    else
                    {
                        // User scrolled up → pause auto-scroll
                        SetIsAutoScrollEnabled(source, false);
                    }
                };
            };
        }

        // ---------------- AutoScroll flag ----------------

        public static readonly DependencyProperty IsAutoScrollEnabledProperty =
            DependencyProperty.RegisterAttached(
                "IsAutoScrollEnabled",
                typeof(bool),
                typeof(ScrollSyncBehavior),
                new PropertyMetadata(true));

        public static void SetIsAutoScrollEnabled(DependencyObject d, bool value)
        {
            d.SetValue(IsAutoScrollEnabledProperty, value);
        }

        public static bool GetIsAutoScrollEnabled(DependencyObject d)
        {
            return (bool)d.GetValue(IsAutoScrollEnabledProperty);
        }

        // ---------------- SyncTarget ----------------

        public static void SetSyncTarget(DependencyObject d, TextBox value)
        {
            d.SetValue(SyncTargetProperty, value);
        }

        public static TextBox GetSyncTarget(DependencyObject d)
        {
            return (TextBox)d.GetValue(SyncTargetProperty);
        }
    }
}
