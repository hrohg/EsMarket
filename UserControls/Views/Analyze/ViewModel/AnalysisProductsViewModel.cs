using ES.Business.Managers;
using ES.Business.Models.Products;
using ES.Common.Helpers;
using ES.Common.ViewModels.Base;
using ES.Data.Models.Analysis;
using ES.Data.Models.Products;
using ES.DataAccess.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using UserControls.Helpers;

namespace UserControls.Views.Analyze.ViewModel
{
    public class AnalysisProductsViewModel : DocumentViewModelBase
    {
        public ObservableCollection<AnalysisProductOrderItemModel> Items { get; set; }
        public AnalysisProductsViewModel()
        {
            Title = "Շրջանառություն";
            Description = "Ակտիվ ապրանքների շրջանառություն";
            Items = new ObservableCollection<AnalysisProductOrderItemModel>();
            Initialize();
        }

        private void Initialize()
        {
            int period = SelectItemsManager.GetDays(7) ?? 0;
            if (period == 0) return;

            new Thread(() =>
            {
                List<AnalysisProductDataModel> analysisProductDatas = AnalyseManager.Instance.GetAnalysisProductDatas();
                List<ProductsByStockModel> productQuantityItems = ProductsManager.GetProductsQuantity();

                List<ActiveProductDataModel> activeProductDatas = AnalyseManager.Instance.GetActiveProductDatas();

                List<ProductModel> products = CashManager.Instance.GetProducts();

                //products = products.Where(s => s.MinQuantity > 0).ToList();
                List<AnalysisProductOrderItemModel> productOrders = new List<AnalysisProductOrderItemModel>();
                foreach (var product in products)
                {
                    var exQuantity = productQuantityItems.Where(pq => pq.ProductId == product.Id).Sum(pq => pq.Quantity);
                    var datas = analysisProductDatas.Where(ap => ap.PId == product.Id && ap.Type == (short)AnalysisProductTypeEnum.Sale).ToList();
                    //var sold = datas.Any() ? datas.Max(ap => period * (ap.Key == (short)AnalysisProductKeysEnum.LastMonth ? ap.Value / 30 : ap.Value)) : 0;
                    var data = datas.SingleOrDefault(ap => ap.Key == (short)AnalysisProductKeysEnum.Periodicaly);
                    if (data == null) continue;
                    int soldPeriod = (data.Date - data.StartDate).Days;
                    var sold = data != null && data.Value > 0 && soldPeriod > 0 ? data.Value / soldPeriod : 0;

                    var estimatedMontlyData = datas.SingleOrDefault(ap => ap.Key == (short)AnalysisProductKeysEnum.LastMonth);
                    var EstimatedWeeklyData = datas.SingleOrDefault(ap => ap.Key == (short)AnalysisProductKeysEnum.LastWeek);

                    //datas = analysisProductDatas.Where(ap => ap.PId == product.Id && ap.Type == (short)AnalysisProductTypeEnum.Purchase).ToList();
                    //var purchase = datas.Any() ? datas.Max(ap => period * (ap.Key == (short)AnalysisProductKeysEnum.LastMonth ? ap.Value / 30 : ap.Value)) : 0;
                    Guid? providerId = activeProductDatas.Where(s => s.PId == product.Id).Select(ap => ap.ProviderId).FirstOrDefault();

                    AnalysisProductOrderItemModel productOrderItem = new AnalysisProductOrderItemModel
                    {
                        StartDate = data.StartDate,
                        Date = data.Date,
                        PId = product.Id,
                        ProviderId = providerId,
                        Existing = exQuantity,
                        EstimatedPeriodicaly = (int)(period * sold),
                        EstimatedMontly = (int)(period * (estimatedMontlyData?.Value ?? 0) / 30),
                        EstimatedWeekly = (int)(period * (EstimatedWeeklyData?.Value ?? 0) / 14),
                        //Sold = (int)(sold),
                        //Purchase = (int)(purchase),
                        Period = period,
                    };
                    if (productOrderItem.Estimated <= 0 || (!productOrderItem.MinQuantity.HasValue && productOrderItem.EstimatedMontly == 0)) continue;
                    DispatcherWrapper.Instance.BeginInvoke(DispatcherPriority.Send, () =>
                    {
                        Items.Add(productOrderItem);
                    });
                }
            }).Start();
        }
    }
}
