using ES.Business.Helpers;
using ES.Business.Managers;
using ES.Data.Models.Analysis;
using ES.Data.Models.Products;
using System;
using System.Xml.Serialization;

namespace ES.Business.Models.Products
{
    public class AnalysisProductsModel : AnalysisProductDataModel
    {
        public ProductModel Product => CashManager.GetProduct(PId);
        public string Description => Product?.Description;
        public string Code => Product?.Code;
        public decimal? Price => Product?.Price;
        public decimal? MinQuantity => Product?.MinQuantity;
        public decimal Existing { get; set; }
        public decimal Estimated { get; set; }
        public decimal EstimatedPeriodicaly { get; set; }
        public decimal EstimatedMontly { get; set; }
        public decimal EstimatedWeekly { get; set; }
    }

    [Serializable]
    public class AnalysisProductOrderItemModel
    {
        private ProductModel Product => CashManager.GetProduct(PId);
        [XmlIgnore]
        public Guid PId { get; set; }
        [GridHeader(Title = "Սկիզբ")]
        public DateTime StartDate { get; set; }
        [GridHeader(Title = "Ավարտ")]
        public DateTime Date { get; set; }
        [GridHeader(Title = "Անվանում")]
        public string Description => Product?.Description;
        [GridHeader(Title = "Կոդ")]
        public string Code => Product?.Code;
        [GridHeader(Title = "Մինիմալ քանակ")]
        public decimal? MinQuantity => Product?.MinQuantity;
        [GridHeader(Title = "Առկա")]
        public decimal Existing { get; set; }
        [GridHeader(Title = "Պահանջարկ")]
        //public int Estimated => (int)((MinQuantity ?? 0) + (EstimatedMontly + EstimatedWeekly) / 2 - Existing); 
        public int Estimated
        {
            get
            {

                int portions = EstimatedPeriodicaly > 0 ? 1 : 0;
                if (EstimatedMontly > 0) portions += 4;
                if (EstimatedWeekly > 0) portions += 13;

                return (int)Math.Ceiling((double)(EstimatedPeriodicaly + 4 * EstimatedMontly + 13 * EstimatedWeekly) / portions - (double)Existing);
            }
        }
        [GridHeader(Title = "Գին")]
        public decimal? Price => Product?.CostPrice;
        [GridHeader(Title = "Գումար")]
        public decimal Amount { get { return Estimated * (Price ?? 0); } }
        [GridHeader(Title = "Ժամանակահատված")]
        public int Period { get; set; }
        [GridHeader(Title = "Վաճառք")]
        public int EstimatedPeriodicaly { get; set; }
        [GridHeader(Title = "Ամսական")]
        public int EstimatedMontly { get; set; }
        [GridHeader(Title = "Շաբաթական")]
        public int EstimatedWeekly { get; set; }

        //public double Sold { get; set; }
        //public double Purchase { get; set; }
        [XmlIgnore]
        public Guid? ProviderId { get; set; }
        [GridHeader(Title = "Մատակարար")]
        public string Provider => CashManager.GetPartner(ProviderId)?.FullName;
    }
}
