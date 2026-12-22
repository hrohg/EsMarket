using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interactivity;
using System.Windows.Media;

namespace ES.Common.Behaviors
{
    public class MouseDoubleClickBehavior : Behavior<TreeView>
    {
        public static readonly DependencyProperty CommandProperty =
            DependencyProperty.Register(
                nameof(Command),
                typeof(ICommand),
                typeof(MouseDoubleClickBehavior));

        public ICommand Command
        {
            get => (ICommand)GetValue(CommandProperty);
            set => SetValue(CommandProperty, value);
        }

        protected override void OnAttached()
        {
            base.OnAttached();

            AssociatedObject.AddHandler(
                TreeViewItem.MouseDoubleClickEvent,
                new MouseButtonEventHandler(OnTreeViewItemDoubleClick));
        }

        protected override void OnDetaching()
        {
            AssociatedObject.RemoveHandler(
                TreeViewItem.MouseDoubleClickEvent,
                new MouseButtonEventHandler(OnTreeViewItemDoubleClick));

            base.OnDetaching();
        }

        private void OnTreeViewItemDoubleClick(
            object sender,
            MouseButtonEventArgs e)
        {
            var source = e.OriginalSource as DependencyObject;
            if (source == null)
                return;

            var item = FindTreeViewItem(source);

            if (item == null)
                return;

            var parameter = item.DataContext;

            if (Command?.CanExecute(parameter) == true)
            {
                Command.Execute(parameter);
                e.Handled = true;
            }
        }

        private static TreeViewItem FindTreeViewItem(
            DependencyObject source)
        {
            while (source != null)
            {
                if (source is TreeViewItem item)
                    return item;

                source = VisualTreeHelper.GetParent(source);
            }

            return null;
        }
    }
}
