using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Shared.Implementations
{
    public partial class Window
    {
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register("CornerRadius", typeof(CornerRadius), typeof(Window));
        public CornerRadius CornerRadius
        {
            get { return (CornerRadius)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        public static readonly DependencyProperty CaptionHeightProperty = DependencyProperty.Register("CaptionHeight", typeof(double), typeof(Window));
        public double CaptionHeight
        {
            get { return (double)GetValue(CaptionHeightProperty); }
            set { SetValue(CaptionHeightProperty, value); }
        }

        public static readonly DependencyProperty LogoProperty = DependencyProperty.Register("Logo", typeof(ImageSource), typeof(Window));

        public ImageSource Logo
        {
            get { return (ImageSource)GetValue(LogoProperty); }
            set { SetValue(LogoProperty, value); }
        }
        public static readonly DependencyProperty AppIconProperty = DependencyProperty.Register("AppIcon", typeof(ImageSource), typeof(Window));

        public ImageSource AppIcon
        {
            get { return (ImageSource)GetValue(AppIconProperty); }
            set { SetValue(AppIconProperty, value); }
        }
        public static readonly DependencyProperty TitleBackgroundBrushProperty = DependencyProperty.Register("TitleBackgroundBrush", typeof(Brush), typeof(Window));
        public Brush TitleBackgroundBrush
        {
            get { return (Brush)GetValue(TitleBackgroundBrushProperty); }
            set { SetValue(TitleBackgroundBrushProperty, value); }
        }

        public static readonly DependencyProperty TitleForegroundBrushProperty = DependencyProperty.Register("TitleForegroundBrush", typeof(Brush), typeof(Window));
        public Brush TitleForegroundBrush
        {
            get { return (Brush)GetValue(TitleForegroundBrushProperty); }
            set { SetValue(TitleForegroundBrushProperty, value); }
        }

        public static readonly DependencyProperty TitleFontSizeProperty = DependencyProperty.Register("TitleFontSize", typeof(double), typeof(Window), new PropertyMetadata(12.00));
        public double TitleFontSize
        {
            get { return (double)GetValue(TitleFontSizeProperty); }
            set { SetValue(TitleFontSizeProperty, value); }
        }

        public static readonly DependencyProperty TitleHorizontalAlignmentProperty = DependencyProperty.Register("TitleHorizontalAlignment", typeof(HorizontalAlignment), typeof(Window), new PropertyMetadata(HorizontalAlignment.Left));
        public HorizontalAlignment TitleHorizontalAlignment
        {
            get { return (HorizontalAlignment)GetValue(TitleHorizontalAlignmentProperty); }
            set { SetValue(TitleHorizontalAlignmentProperty, value); }
        }


        public static readonly DependencyProperty CloseOnEscapeProperty = DependencyProperty.Register("CloseOnEscape", typeof(bool), typeof(Window), new PropertyMetadata(false));
        public bool CloseOnEscape
        {
            get { return (bool)GetValue(CloseOnEscapeProperty); }
            set { SetValue(CloseOnEscapeProperty, value); }
        }

        public static readonly DependencyProperty HideMinButtonProperty = DependencyProperty.Register("HideMinButton", typeof(bool), typeof(Window), new PropertyMetadata(false));
        public bool HideMinButton
        {
            get { return (bool)GetValue(HideMinButtonProperty); }
            set { SetValue(HideMinButtonProperty, value); }
        }

        public static readonly DependencyProperty HideMaxButtonProperty = DependencyProperty.Register("HideMaxButton", typeof(bool), typeof(Window), new PropertyMetadata(false));

        public bool HideMaxButton
        {
            get { return (bool)GetValue(HideMaxButtonProperty); }
            set { SetValue(HideMaxButtonProperty, value); }
        }

        public static readonly DependencyProperty HideCloseButtonProperty = DependencyProperty.Register("HideCloseButton", typeof(bool), typeof(Window), new PropertyMetadata(false));
        public bool HideCloseButton
        {
            get { return (bool)GetValue(HideCloseButtonProperty); }
            set { SetValue(HideCloseButtonProperty, value); }
        }

        public static readonly DependencyProperty PreventWindowCloseProperty = DependencyProperty.Register("PreventWindowClose", typeof(bool), typeof(Window), new PropertyMetadata(false));
        public bool PreventWindowClose
        {
            get { return (bool)GetValue(PreventWindowCloseProperty); }
            set { SetValue(PreventWindowCloseProperty, value); }
        }

        public static readonly DependencyProperty HotKeysCommandProperty = DependencyProperty.Register("HotKeysCommand", typeof(ICommand), typeof(Window), new PropertyMetadata(null));
        public ICommand HotKeysCommand
        {
            get { return (ICommand)GetValue(HotKeysCommandProperty); }
            set { SetValue(HotKeysCommandProperty, value); }
        }
    }
}
