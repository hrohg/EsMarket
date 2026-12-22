using System;
using System.Windows;
using System.Windows.Interop;

namespace UIHelper.Controls.WindowControl.Implementation
{
    internal static class WindowExtension
    {
        public static void ForWindowFromTemplate(this object templateFrameworkElement, Action<System.Windows.Window> action)
        {
            var window = ((FrameworkElement)templateFrameworkElement).TemplatedParent as System.Windows.Window;
            if (window != null) action(window);
        }

        public static IntPtr GetWindowHandle(this System.Windows.Window window)
        {
            var helper = new WindowInteropHelper(window);
            return helper.Handle;
        }
    }
}
