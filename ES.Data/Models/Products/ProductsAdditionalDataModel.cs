using CashReg.Enums;
using System.Xml.Serialization;

namespace ES.Data.Models.Products
{
    public partial class ProductModel
    {
        [XmlIgnore]
        public TypeOfTaxes TypeOfTaxes
        {
            get
            {
                return (TypeOfTaxes)TypeOfTaxesValue;
            }
        }

        [XmlIgnore]
        public int TypeOfTaxesValue { get; set; }
        //Product.TypeOfTaxes, Converter={StaticResource IntToEnumConverter}, ConverterParameter={x:Type helper:TypeOfTaxes
    }
}
