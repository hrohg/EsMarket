using System.Windows;
using System.Windows.Media;

public static class VisualTreeHelpers
{
    public static T FindChild<T>(DependencyObject parent) where T : DependencyObject
    {
        if (parent == null)
            return null;

        int count = VisualTreeHelper.GetChildrenCount(parent);
        for (int i = 0; i < count; i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(parent, i);

            T typedChild = child as T;
            if (typedChild != null)
                return typedChild;

            T result = FindChild<T>(child);
            if (result != null)
                return result;
        }

        return null;
    }
}
