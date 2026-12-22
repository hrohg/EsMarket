using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace ES.Business.Models.Products
{
    public class ProductsEstimatedPIDs
    {
        public Guid PId { get; set; }
        /// <summary>
        /// The proportional (P) component 
        /// Մինիմալ քանակ ըստ գնման պարբերականության
        /// Գծային գործակից
        /// 
        /// </summary>
        public decimal EstimatedPc { get; set; }
        /// <summary>
        /// Գնման ու վաճառքի տարբերություն
        /// </summary>
        public decimal EstimatedIc { get; set; }
        /// <summary>
        /// Վաճառքի փոփոխման արագություն
        /// </summary>
        public decimal EstimatedDc { get; set; }
        public int? PurchasePeriod { get; set; }

        /// <summary>
        /// Growth rate: GR = (Latest Period Value−Previous Period Value)/Previous Period Value (%)
        /// </summary>
        public decimal Gr { get; set; }
        /// <summary>
        /// Current Estimate for next period: CE = Latest Period Value × (1+Gr)
        /// </summary>
        [XmlIgnore]
        public decimal Ce => EstimatedPc * (1 + Gr);
    }
}
