using System;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace UIHelper.Core.Primitives
{
    public class WindowControl : ContentControl
    {
        #region Events
        public EventHandler<RoutedEventArgs> Loaded;
        public EventHandler<CancelEventArgs> CanCloseWindow;
        public event EventHandler Closed;
        #endregion Events

        #region Internal properties
        private Window _window;
        private string _title;
        private bool _keepAlive;
        private bool _showInTaskbar;

        protected Window Owner { get; set; }
        protected Shared.Implementations.EsWindow Container { get { return Parent as Shared.Implementations.EsWindow; } }
        #endregion Internal properties

        #region External properties
        public string Title
        {
            get { return _title; }
            set
            {
                _title = value;
                if (Container != null) Container.Title = _title;
            }
        }
        public bool KeepAlive
        {
            get { return _keepAlive; }
            set { _keepAlive = value; }
        }
        public bool ShowInTaskbar
        {
            get { return _showInTaskbar; }
            set
            {
                _showInTaskbar = value;
                if (Container != null) Container.ShowInTaskbar = _showInTaskbar;
            }
        }
        public Size Size { get; set; }
        #endregion External properties

        #region Dependency properties
        public static readonly DependencyProperty WindowContainerStyleProperty = DependencyProperty.Register("WindowContainerStyle", typeof(Style), typeof(WindowControl), null);
        public Style ContainerWindowStyle
        {
            get { return (Style)GetValue(WindowContainerStyleProperty); }
            set { SetValue(WindowContainerStyleProperty, value); }
        }
        public static readonly DependencyProperty WindowTitleProperty = DependencyProperty.Register("WindowTitle", typeof(string), typeof(WindowControl), new PropertyMetadata(null, OnWindowTitleChanged));
        public string BindeableTitle
        {
            get { return (string)GetValue(WindowTitleProperty); }
            set { SetValue(WindowTitleProperty, value); }
        }

        #endregion Dependency properties

        #region Constants

        #endregion Constants

        #region Constructors
        static WindowControl()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(WindowControl), new FrameworkPropertyMetadata(typeof(WindowControl)));
        }
        #endregion Constructors

        #region INternal methods
        private static Window ComputeOwnerWindow()
        {
            /*we need the last activated window, because last pulled window in avalonDock don't reset previous windows, until clicking on window title*/
            return Application.Current == null ? null : Application.Current.Windows.Cast<Window>().LastOrDefault(w => w.IsActive);
        }
        private Window CreateContainer()
        {
            var newWindow = new Shared.Implementations.EsWindow { AllowsTransparency = true, Background = Brushes.Transparent, Content = this, Owner = Owner ?? ComputeOwnerWindow() };
            if (newWindow.Owner != null && KeepAlive) newWindow.Owner.Closed += OnOwnerClosed;

            newWindow.WindowStartupLocation = newWindow.Owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen;

            newWindow.Owner = Owner ?? ComputeOwnerWindow();
            newWindow.Title = Title ?? "Browse for file";
            newWindow.ShowInTaskbar = ShowInTaskbar;
            newWindow.WindowState = _window != null ? _window.WindowState : WindowState.Normal;
            if (newWindow.WindowState != WindowState.Maximized) newWindow.SizeToContent = SizeToContent.WidthAndHeight;
            //newWindow.ResizeMode = ResizeMode.CanResize;
            newWindow.WindowStyle = WindowStyle.None;
            newWindow.Style = ContainerWindowStyle;
            newWindow.FontSize = FontSize;
            newWindow.Closed += OnContainerClosed;
            newWindow.Closing += OnContainerClosing;
            newWindow.SizeChanged += OnSizeChanged;
            newWindow.CanCloseWindow += CanCloseWindow;
            if (_window != null)
            {
                _window.Closed -= OnContainerClosed;
                _window.Closing -= OnContainerClosing;
                _window.SizeChanged -= OnSizeChanged;
            }
            _window = newWindow;
            ContainerCreated(_window);

            EventManager.RegisterClassHandler(typeof(UIElement), AccessKeyManager.AccessKeyPressedEvent, new AccessKeyPressedEventHandler(OnAccessKeyPressed));

            return newWindow;
        }

        private void OnAccessKeyPressed(object sender, AccessKeyPressedEventArgs e)
        {
            if (!e.Handled && e.Scope == null)
            {
                if ((Keyboard.Modifiers & ModifierKeys.Alt) != ModifierKeys.Alt)
                {
                    e.Handled = true;
                }
            }
        }

        protected virtual void OnSizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (((Shared.Implementations.EsWindow)sender).WindowState == WindowState.Normal) Size = e.NewSize;
        }

        protected virtual void ContainerCreated(Window container)
        {
            if (Size.Width > 0 && Size.Height > 0)
            {
                container.SizeToContent = SizeToContent.Manual;
                container.Width = Size.Width;
                container.Height = Size.Height;
            }
        }
        private void OnOwnerClosed(object sender, EventArgs e)
        {
            KeepAlive = false;
            if (Container != null) Container.Close();
        }

        protected virtual void OnContainerClosing(object sender, CancelEventArgs e)
        {
            if (KeepAlive)
            {
                e.Cancel = true;
                Container.Visibility = Visibility.Collapsed;
            }
            OnClose();
        }

        protected virtual void OnContainerClosed(object sender, EventArgs e)
        {
            Container.Closed -= OnContainerClosed;
            Container.Content = null;
            //var owner = Container!=null ? Container.Owner : null;
            //OnClose(owner);
        }
        protected virtual void OnClosed(EventArgs e)
        {
            if (Closed != null) Closed(this, e);
        }

        private void BringToFront()
        {
            if (Container == null) return;

            if (!Container.IsVisible) Container.Show();
            if (Container.WindowState == WindowState.Minimized) Container.WindowState = WindowState.Normal;
            Container.Activate();
            Container.Topmost = true;  // important
            Container.Topmost = false; // important
            Container.Focus();
        }
        private static void OnWindowTitleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var windowControl = d as WindowControl;
            if (windowControl == null || windowControl.BindeableTitle == null || windowControl._window == null) return;
            windowControl._window.Title = windowControl.BindeableTitle;
        }
        private void OnClose(Window owner = null)
        {
            if (owner != null) owner.Activate();
            else if (Container != null && Container.Owner != null) Container.Owner.Activate();

            OnClosed(EventArgs.Empty);
        }
        #endregion Internal methods

        #region External Methods

        public void UpdateOwnerWindow(Window owner = null)
        {
            if (_window == null) return;
            if (_window.Owner != null && KeepAlive)
                _window.Owner.Closed -= OnOwnerClosed;
            _window.Owner = owner ?? ComputeOwnerWindow();
            if (_window.Owner != null && KeepAlive)
                _window.Owner.Closed += OnOwnerClosed;
        }

        public void MinimizeDialog()
        {
            if (Container == null || Container.WindowState == WindowState.Minimized) return;
            Container.WindowState = WindowState.Minimized;
        }
        public void HideDialog()
        {
            if (Container == null) return;
            if (!KeepAlive)
            {
                Container.Hide();
            }
            else
            {
                Container.Visibility = Visibility.Collapsed;
            }
            OnClose();
        }

        public virtual void ShowDialog(bool isModal)
        {
            if (Container == null)
            {
                if (Container == null || !KeepAlive) CreateContainer();

                if (Container == null) return;
                Container.Loaded += Container_Loaded;

                if (isModal)
                {
                    Container.ShowDialog();
                    return;
                }
                Container.Show();
            }
            else
            {
                Container.Visibility = Visibility.Visible;
            }

            SetPosition();
            BringToFront();
        }

        private void Container_Loaded(object sender, RoutedEventArgs e)
        {
            var handler = Loaded;
            if (handler != null)
            {
                handler(sender, e);
            }
        }

        public FrameworkElement PlacementTarget { get; set; }

        private void SetPosition()
        {
            if (PlacementTarget != null)
            {
                Container.WindowStartupLocation = WindowStartupLocation.Manual;
                var currentPosition = new Point(PlacementTarget.PointToScreen(new Point()).X + PlacementTarget.ActualWidth, PlacementTarget.PointToScreen(new Point()).Y);

                //X position
                if (currentPosition.X + Container.ActualWidth < SystemParameters.FullPrimaryScreenWidth)
                {
                    Container.Left = currentPosition.X;
                }
                else if (currentPosition.X - Container.ActualWidth - PlacementTarget.ActualWidth < 0)
                {
                    Container.Left = SystemParameters.FullPrimaryScreenWidth / 2 - Container.ActualWidth / 2;
                }
                else
                {
                    Container.Left = currentPosition.X - Container.ActualWidth - PlacementTarget.ActualWidth;
                }

                //Y position
                if (currentPosition.Y + Container.ActualHeight < SystemParameters.WorkArea.Height)
                {
                    Container.Top = currentPosition.Y;
                }
                else if (currentPosition.Y - Container.ActualHeight < 0)
                {
                    Container.Top = SystemParameters.WorkArea.Height / 2 - Container.ActualHeight / 2;
                }
                else
                {
                    Container.Top = currentPosition.Y - Container.ActualHeight;
                }
            }
        }

        #endregion //External Methods
    }
}
