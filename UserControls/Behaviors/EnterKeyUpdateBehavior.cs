using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace UserControls.Behaviors
{
    public static class EnterKeyUpdateBehavior
    {
        public static bool GetUpdateOnEnter(DependencyObject obj)
            => (bool)obj.GetValue(UpdateOnEnterProperty);

        public static void SetUpdateOnEnter(DependencyObject obj, bool value)
            => obj.SetValue(UpdateOnEnterProperty, value);

        public static readonly DependencyProperty UpdateOnEnterProperty =
            DependencyProperty.RegisterAttached(
                "UpdateOnEnter",
                typeof(bool),
                typeof(EnterKeyUpdateBehavior),
                new PropertyMetadata(false, OnChanged));

        private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is TextBox tb)
            {
                if ((bool)e.NewValue)
                    tb.KeyDown += Tb_KeyDown;
                else
                    tb.KeyDown -= Tb_KeyDown;
            }
        }

        private static void Tb_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                var tb = sender as TextBox;
                tb.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();

                //tb.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
            }
        }
    }
}
