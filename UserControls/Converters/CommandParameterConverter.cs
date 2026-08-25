using System;
using System.Linq;
using System.Windows.Data;
using ES.Business.Managers;

namespace UserControls.Converters
{
    public class GetInvoiceParameterConverter : IMultiValueConverter
    {

        public object Convert(object[] values, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            InvoiceTypeEnum type = InvoiceTypeEnum.None;
            InvoiceState state = InvoiceState.All;
            MaxInvoiceCount count = MaxInvoiceCount.All;
            if (values.Length > 0)
            { type = (InvoiceTypeEnum)values[0]; }
            else
            {
                return new Tuple<InvoiceTypeEnum, InvoiceState, MaxInvoiceCount>(type, state, count);
            }

            if (values.Length > 1)
            {
                state = (InvoiceState)values[1];
            }
            else
            {
                return new Tuple<InvoiceTypeEnum>(type);
            }

            if (values.Length > 2)
            {
                count = (MaxInvoiceCount)values[2];
            }
            else
            {
                return new Tuple<InvoiceTypeEnum, InvoiceState>(type, state);
            }

            return new Tuple<InvoiceTypeEnum, InvoiceState, MaxInvoiceCount>(type, state, count);
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class GetInvocieByConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            return new Tuple<InvoiceTypeEnum, InvoiceState, MaxInvoiceCount, OrderInvoiceBy>((InvoiceTypeEnum)values[0], (InvoiceState)values[1], (MaxInvoiceCount)values[2], (OrderInvoiceBy)values[3]);
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
