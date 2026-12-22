using CashReg.Managers;
using ES.Business.ExcelManager;
using ES.Business.Managers;
using ES.Business.Models.Products;
using ES.Common.Enumerations;
using ES.Common.Helpers;
using ES.Common.ViewModels.Base;
using ES.Data.Models;
using ES.Data.Models.Analysis;
using ES.Data.Models.Products;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows.Input;
using UserControls.Helpers;
using CashManager = ES.Business.Managers.CashManager;

namespace UserControls.Views.Analyze.ViewModel
{
    public class AnalyzeProductsViewModel : AvalonBasedViewModelBase
    {
        public AnalyzeProductsViewModel()
        {
            ProcessingActiveProductsDataCommand = new RelayCommand(() => { AnalyseManager.Instance.ProcessingProductDataAsync(); });
            ProcessingProductsDataCommand = new RelayCommand(() => { AnalyseManager.Instance.ProcessProductDataPeriodicalyAsync(); });
            ProcessingProductsDataPerProductCommand = new RelayCommand(() => { AnalyseManager.Instance.ProcessProductDataPerProduct(); });
            ProcessingProductsDataByProviderCommand = new RelayCommand(() => { AnalyseManager.Instance.ProcessProductDataByProvider(); });
            ProcessingProductsProvidersCommand = new RelayCommand(OnProcessProductsProviders);

            ViewActiveProductsDataCommand = new RelayCommand(OnViewActiveProductsData);
            ViewAnalysisProductsDataCommand = new RelayCommand(OnViewAnalysisProductsData);

            ExportProcessingProductDataCommand = new RelayCommand<ViewInvoicesEnum>(OnExportProcessingProductData);
        }

        #region Internal methods
        private void OnExportProcessingProductData(ViewInvoicesEnum type)
        {
            List<ActiveProductDataModel> activeProductDatas = AnalyseManager.Instance.GetActiveProductDatas();

            List<PartnerModel> partners = new List<PartnerModel>();

            List<ProductModel> products = CashManager.Instance.GetProducts();
            List<Guid?> partnersIds = activeProductDatas.Where(s => s.ProviderId != null).Select(s => s.ProviderId).Distinct().ToList();
            partners = CashManager.Instance.GetPartners.Where(s => partnersIds.Contains(s.Id)).ToList();
            if (type == ViewInvoicesEnum.ByPartner)
            {
                //todo: if no any partners data                
                DispatcherWrapper.Instance.Invoke(System.Windows.Threading.DispatcherPriority.Send, () =>
                {
                    var items = ControlPanel.Controls.SelectManager.GetSelectedItem(partners.Select(s => new ControlPanel.Controls.ItemsToSelect(s.FullName, s)).ToList());
                    if (items != null) partners = items.Select(s => s.SelectedValue as PartnerModel).ToList();
                });

                if (partners.Count == 0) return;

                partnersIds = partners.Select(s => (Guid?)s.Id).ToList();
                var productIds = activeProductDatas.Where(s => partnersIds.Contains(s.ProviderId)).Select(s => s.PId).ToList();
                products = products.Where(p => productIds.Contains(p.Id) && p.MinQuantity != 0).ToList();
            }

            int period = SelectItemsManager.GetDays(7) ?? 0;
            if (period == 0) return;

            new Thread(() =>
        {
            List<AnalysisProductDataModel> analysisProductDatas = AnalyseManager.Instance.GetAnalysisProductDatas();
            List<ProductsByStockModel> productQuantityItems = ProductsManager.GetProductsQuantity();

            products = products.Where(s => s.MinQuantity > 0).ToList();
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
                ActiveProductDataModel activeProduct = activeProductDatas.Where(s => s.PId == product.Id).FirstOrDefault();
                if (activeProduct == null || partners.All(s => s.Id != activeProduct.ProviderId)) continue;
                var estimatedMontlyData = datas.SingleOrDefault(ap => ap.Key == (short)AnalysisProductKeysEnum.LastMonth);
                var EstimatedWeeklyData = datas.SingleOrDefault(ap => ap.Key == (short)AnalysisProductKeysEnum.LastWeek);

                datas = analysisProductDatas.Where(ap => ap.PId == product.Id && ap.Type == (short)AnalysisProductTypeEnum.Purchase).ToList();
                var purchase = datas.Any() ? datas.Max(ap => period * (ap.Key == (short)AnalysisProductKeysEnum.LastMonth ? ap.Value / 30 : ap.Value)) : 0;

                AnalysisProductOrderItemModel productOrderItem = new AnalysisProductOrderItemModel
                {
                    StartDate = activeProduct.Date ?? DateTime.Today,
                    Date = data.Date,
                    PId = product.Id,
                    ProviderId = activeProduct.ProviderId,
                    Existing = exQuantity,
                    EstimatedPeriodicaly = (int)Math.Ceiling(period * sold),
                    EstimatedMontly = (int)Math.Ceiling(period * (estimatedMontlyData?.Value ?? 0) / 30),
                    EstimatedWeekly = (int)Math.Ceiling(period * (EstimatedWeeklyData?.Value ?? 0) / 14),
                    //Sold = (int)(sold),
                    //Purchase = (int)(purchase),
                    Period = period,
                };
                if (productOrderItem.Estimated <= 0
                || (productOrderItem.EstimatedMontly == 0 && productOrderItem.EstimatedWeekly == 0)
                || (!productOrderItem.MinQuantity.HasValue && productOrderItem.EstimatedMontly == 0)) continue;
                productOrders.Add(productOrderItem);
            }
            if (productOrders.Count == 0)
            {
                MessageManager.ShowMessage("Պատվեր առկա չէ:", "Պատվերի արտահանում");
            }
            else
            {
                ExcelExportManager.ExportList(productOrders);
            }
        }).Start();
        }
        private void OnProcessProductsProviders(object obj)
        {
            AnalyseManager.Instance.ProcessingProductProvidersAsync();
        }
        private void OnViewActiveProductsData(object obj)
        {
            if (!Documents.Any(s => s is ActiveProductsViewModel))
            {
                DocumentViewModelBase vm = new ActiveProductsViewModel();

                lock (Sync)
                {
                    Documents.Add(vm);
                }
                vm.OnClosed += VmOnClosed;
                vm.IsActive = true;
                vm.IsSelected = true;
            }

            ActiveTab = Documents.First(s => s is ActiveProductsViewModel);
        }
        private void OnViewAnalysisProductsData(object obj)
        {
            if (!Documents.Any(s => s is AnalysisProductsViewModel))
            {
                AnalysisProductsViewModel vm = new AnalysisProductsViewModel();
                vm.IsActive = true;
                vm.IsSelected = true;

                lock (Sync)
                {
                    Documents.Add(vm);
                }
                vm.OnClosed += VmOnClosed;
            }

            ActiveTab = Documents.First(s => s is AnalysisProductsViewModel);
        }
        private void VmOnClosed(PaneViewModel vm)
        {
            vm.OnClosed -= VmOnClosed;
            Documents.Remove((DocumentViewModelBase)vm);
        }
        #endregion Internal methods

        #region Commands
        public ICommand ProcessingActiveProductsDataCommand { get; private set; }
        public ICommand ProcessingProductsDataCommand { get; private set; }
        public ICommand ProcessingProductsDataPerProductCommand { get; private set; }
        public ICommand ProcessingProductsDataByProviderCommand { get; private set; }

        public ICommand ViewActiveProductsDataCommand { get; private set; }
        public ICommand ViewAnalysisProductsDataCommand { get; private set; }

        public ICommand ProcessingProductsProvidersCommand { get; }

        public ICommand ExportProcessingProductDataCommand { get; }
        #endregion Commands
    }
}
