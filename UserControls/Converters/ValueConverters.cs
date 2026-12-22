using System;
using System.Globalization;
using System.Windows.Data;

namespace UserControls.Converters
{
    public class DecimalConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is decimal d)
                return d.ToString("#,0.###", culture);
            return "0";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            try
            {
                if (value is decimal d)
                    return value;
                else if (value is string)
                    return ES.Common.Helpers.ExpressionSolver.Evaluate(value as string).ToString("#,0.###", culture);
                return null;
            }
            catch
            {
                return null;
            }
        }
    }
}
