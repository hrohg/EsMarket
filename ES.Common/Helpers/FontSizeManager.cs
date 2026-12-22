using System;
using System.Collections.Generic;
using System.Windows;

namespace ES.Common.Helpers
{
    public enum ApplicationFontSize
    {
        Standard = 0,
        Small = 1,
        Large = 2
    }

    public static class FontSizeManager
    {
        #region Resource keys
        public const string TextBlockFontSizeKey = "TextBlockFontSize";
        public const string TextBoxFontSizeKey = "TextBoxFontSize";
        public const string ControlFontSizeKey = "ControlFontSize";
        public const string HeaderFontSizeKey = "HeaderFontSize";
        public const string MenuFontSizeKey = "MenuFontSize";
        public const string TabHeaderFontSizeKey = "TabHeaderFontSize";
        public const string ListItemFontSizeKey = "ListItemFontSize";
        #endregion Resource keys

        //Standard font sizes, must match the defaults in ResourceLibrary Resources.xaml
        private static readonly Dictionary<string, double> StandardFontSizes = new Dictionary<string, double>
        {
            { TextBlockFontSizeKey, 10 },
            { TextBoxFontSizeKey, 16 },
            { ControlFontSizeKey, 12 },
            { HeaderFontSizeKey, 16 },
            { MenuFontSizeKey, 11 },
            { TabHeaderFontSizeKey, 10 },
            { ListItemFontSizeKey, 12 }
        };

        public static ApplicationFontSize Current { get; private set; }

        private static double GetScale(ApplicationFontSize fontSize)
        {
            switch (fontSize)
            {
                case ApplicationFontSize.Small:
                    return 0.9;
                case ApplicationFontSize.Large:
                    return 1.3;
                default:
                    return 1;
            }
        }

        public static void Apply(ApplicationFontSize fontSize)
        {
            var application = Application.Current;
            if (application == null) return;
            if (!application.Dispatcher.CheckAccess())
            {
                application.Dispatcher.Invoke(() => Apply(fontSize));
                return;
            }

            var scale = GetScale(fontSize);
            foreach (var standardFontSize in StandardFontSizes)
            {
                //Round to half points to keep text crisp
                application.Resources[standardFontSize.Key] = Math.Round(standardFontSize.Value * scale * 2) / 2;
            }
            Current = fontSize;
        }
    }
}
