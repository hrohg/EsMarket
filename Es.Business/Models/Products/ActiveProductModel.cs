using ES.Business.Managers;
using ES.Data.Models;
using ES.Data.Models.Analysis;
using ES.Data.Models.Products;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ES.Business.Models.Products
{
    public class ActiveProductModel : ActiveProductDataModel
    {
        public PartnerModel Provider => CashManager.GetPartner(ProviderId);
        public string ProviderDescription => Provider?.Description;
        public ProductModel Product => CashManager.GetProduct(PId);
        public string Description => Product?.Description;
        public string Code => Product?.Code;

        public ActiveProductModel() { }
    }
}
