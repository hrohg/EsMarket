using System;
using System.Windows;

namespace Xceed.Wpf.AvalonDock.ExtendedAvalonDock.Behaviors
{
    /// <summary>
    /// Request to bring an anchorable into view. Create a new instance for every request.
    /// </summary>
    public class ShowAnchorableRequest
    {
        public ShowAnchorableRequest(object content, bool activate, TimeSpan autoHideDuration)
        {
            Content = content;
            Activate = activate;
            AutoHideDuration = autoHideDuration;
        }

        public object Content { get; private set; }
        /// <summary>
        /// True to select and activate the anchorable, false to only reopen it when it is closed
        /// </summary>
        public bool Activate { get; private set; }
        public TimeSpan AutoHideDuration { get; private set; }
    }

    /// <summary>
    /// Lets a view model show an anchorable of a <seealso cref="DockingManager"/> through a binding.
    /// </summary>
    public static class ShowAnchorableBehavior
    {
        public static readonly DependencyProperty RequestProperty =
            DependencyProperty.RegisterAttached("Request", typeof(ShowAnchorableRequest), typeof(ShowAnchorableBehavior),
                new PropertyMetadata(null, OnRequestChanged));

        public static ShowAnchorableRequest GetRequest(DependencyObject obj)
        {
            return (ShowAnchorableRequest)obj.GetValue(RequestProperty);
        }

        public static void SetRequest(DependencyObject obj, ShowAnchorableRequest value)
        {
            obj.SetValue(RequestProperty, value);
        }

        private static void OnRequestChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var manager = d as DockingManager;
            var request = e.NewValue as ShowAnchorableRequest;
            if (manager == null || request == null)
                return;

            //the request can come while the layout is being changed
            manager.Dispatcher.BeginInvoke(new Action(() => manager.ShowAnchorable(request.Content, request.Activate, request.AutoHideDuration)));
        }
    }
}
