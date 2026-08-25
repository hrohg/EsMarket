using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interactivity;

namespace ES.Login.Behaviors
{
    public class FocusNextElementBehaviors : Behavior<UIElement>
    {
        protected override void OnAttached()
        {
            base.OnAttached();
            AssociatedObject.PreviewKeyDown += OnPreviewKeyDown;
        }

        private void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter)
                return;

            e.Handled = true;

            AssociatedObject.Dispatcher.BeginInvoke(new Action(() =>
            {
                var request =
                    new TraversalRequest(FocusNavigationDirection.Next);

                UIElement elementWithFocus =
                    Keyboard.FocusedElement as UIElement;

                elementWithFocus?.MoveFocus(request);
            }));
        }

        protected override void OnDetaching()
        {
            AssociatedObject.PreviewKeyDown -= OnPreviewKeyDown;
            base.OnDetaching();
        }
    }
}
