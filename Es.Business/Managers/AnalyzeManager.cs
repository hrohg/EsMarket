using ES.Common.Helpers;
using ES.Data.Models.Analysis;
using ES.Data.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using ES.Common.Managers;
using System.IO;
using ES.Data.Models.Products;
using ES.Business.Models.Products;
using System.Windows.Input;
using ES.Business.Helpers;
using ES.DataAccess.Models;
using System.Diagnostics;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;

namespace ES.Business.Managers
{
    public class AnalyseManager
    {
        private readonly string _activeProductsPath = Path.Combine(PathHelper.GetTempAppPath(), string.Format("ActiveProductsData_{0}.xml", ApplicationManager.Instance.GetMember.Id));
        private readonly string _analysisProductDataPath = Path.Combine(PathHelper.GetTempAppPath(), string.Format("AnalysisProductData_{0}.xml", ApplicationManager.Instance.GetMember.Id));
        private readonly string _estimatesProductsDataPath = Path.Combine(PathHelper.GetTempAppPath(), string.Format("EstimatesProductData_{0}.xml", ApplicationManager.Instance.GetMember.Id));
        private static readonly Lazy<AnalyseManager> _lazy = new Lazy<AnalyseManager>(() => new AnalyseManager());
        private readonly object _lockActiveProducts = new object();
        private readonly object _lockAnalisesProducts = new object();
        private readonly object _lockProductsThread = new object();

        private int _maxCoreCount;
        private Thread _processingProductDataThread;
        private Dictionary<Guid, Thread> _processingProductsThreads;
        private Dictionary<Guid, Task> _processingAnalysesProductsThreads;

        protected List<ActiveProductDataModel> _activeProductDatas;
        protected List<AnalysisProductDataModel> _analysisProductDatas;
        protected Dictionary<Guid, ProductsEstimatedPIDs> _estimatedProductDatas;

        public static AnalyseManager Instance { get { return _lazy.Value; } }
        private AnalyseManager()
        {
            _maxCoreCount = 32;
            _processingProductsThreads = new Dictionary<Guid, Thread>();
            _processingAnalysesProductsThreads = new Dictionary<Guid, Task>();
            _estimatedProductDatas = new Dictionary<Guid, ProductsEstimatedPIDs>();
            LoadActiveProductDatas();
            LoadAnalysisProductDatas();
        }
        public void ProcessingProductDataAsync()
        {
            if (_processingProductDataThread != null) _processingProductDataThread.Abort();

            _processingProductDataThread = new Thread(() =>
            {
                ProcessingProductData();
            });
            _processingProductDataThread.Start();
        }
        public void ProcessingProductProvidersAsync()
        {
            new Thread(() =>
            {
                List<ActiveProductDataModel> activeProductDatas = GetActiveProductDatas().Where(s => s.ProviderId == null).ToList();
                int productsCount = activeProductDatas.Count;
                for (int i = 0; i < productsCount; i++)
                {
                    ApplicationManager.Instance.SetProgressValue("activeProductsProviders", i * 100 / productsCount);
                    ActiveProductDataModel activeProductData = activeProductDatas[i];
                    Guid activeProductId = activeProductData.PId;
                    Guid? providerId = InvoicesManager.GetProviderForProduct(activeProductId, activeProductData.Date);
                    activeProductData.ProviderId = providerId;
                }
                ApplicationManager.Instance.RemoveProgressValue("activeProductsProviders");
                SaveActiveProductsAsync();
            }).Start();
        }

        private void SetActiveProductsData(ActiveProductDataModel activeProductData, ProductModel product, Guid processId)
        {
            DateTime? productCreationDate = ProductsManager.GetProductsCreationDate(activeProductData.PId, activeProductData.Date);
            DateTime? lastPurchaseDate = InvoicesManager.GetLastPurchaseDate(product.Id);
            if (productCreationDate != null)
            {
                activeProductData.Date = productCreationDate;
                activeProductData.IsSlowMoving = lastPurchaseDate != null && lastPurchaseDate < DateTime.Now.AddYears(-1);
            }
            else
            {

            }
            Guid? providerId = InvoicesManager.GetProviderForProduct(product.Id, activeProductData.Date);
            activeProductData.ProviderId = providerId;

            lock (_lockProductsThread) { if (_processingProductsThreads.ContainsKey(processId)) _processingProductsThreads.Remove(processId); }
        }
        private void ProcessingProductData()
        {
            ApplicationManager.Instance.SetProgressValue("activeProductsData", 0);

            var products = CashManager.Instance.GetProducts().Where(s => s.IsEnabled && s.MinQuantity != 0).ToList();
            if (!products.Any())
            {
                ApplicationManager.Instance.SetProgressValue("activeProductsData", 100);
                return;
            }

            var activeProductDatas = GetActiveProductDatas();
            activeProductDatas = activeProductDatas.Where(s => products.Any(t => t.Id == s.PId)).ToList();
            SaveActiveProducts(activeProductDatas);
            //activeProductDatas = activeProductDatas.Where(s => !expectedData.Contains(s.PId)).ToList();
            int productsCount = products.Count;
            for (int i = 0; i < productsCount; i++)
            {
                ApplicationManager.Instance.SetProgressValue("activeProductsData", (i + 1) * 100 / productsCount);
                ProductModel product = products[i];
                ActiveProductDataModel activeProductData = CreateOrGetActiveProductData(product.Id);

                decimal? existingQuantity = ProductsManager.GetProductItemQuantity(product.Id);
                if (existingQuantity.HasValue) activeProductData.IsOverStock = existingQuantity.Value == 0;
                if (product.LastModifiedDate <= activeProductData.Date) continue;

                if (_processingProductsThreads.Count < _maxCoreCount - 1)
                {
                    Guid processId = Guid.NewGuid();
                    Thread thread = new Thread(() => { SetActiveProductsData(activeProductData, product, processId); });
                    lock (_lockProductsThread) { _processingProductsThreads.Add(processId, thread); }
                    thread.Start();
                }
                else
                {
                    SetActiveProductsData(activeProductData, product, Guid.Empty);
                }
            }
            OnActiveProductsProcessingDone();
        }
        private void OnActiveProductsProcessingDone()
        {
            SaveActiveProductsAsync();
            ApplicationManager.Instance.SetProgressValue("activeProductsData", 100);

            //ProcessProductDataPeriodicalyAsync();

            //new Thread(ProcessProductDataMontlyAsync).Start();
        }
        public void ProcessProductDataPeriodicalyAsync(List<ActiveProductDataModel> activeProductDatas = null)
        {
            new Thread(async () =>
            {
                MessageManager.OnMessage("Պատվերի մշակում");
                if (activeProductDatas == null) activeProductDatas = GetActiveProductDatas();

                //string pid = "Guid.Empty";
                //OnAnalyseProductData(activeProductDatas.FirstOrDefault(s => s.PId == new Guid(pid)), Guid.Empty);
                //return;

                int productsCount = activeProductDatas.Count;
                for (int i = 0; i < productsCount; i++)
                {
                    ActiveProductDataModel activeProductData = activeProductDatas[i];
                    ApplicationManager.Instance.SetProgressValue("analysesProductsData", i * 100 / productsCount);
                    Task task = null;
                    if (_processingAnalysesProductsThreads.Count < _maxCoreCount)
                    {
                        Guid processId = Guid.NewGuid();
                        task = new Task(() => { OnAnalyseProductData(activeProductData, processId); });
                        lock (_lockProductsThread) { _processingAnalysesProductsThreads.Add(processId, task); }
                        task.Start();
                    }
                    else
                    {
                        OnAnalyseProductData(activeProductData, Guid.Empty);
                    }

                    if (_processingAnalysesProductsThreads.Count == _maxCoreCount)
                    {
                        await task;
                        await SaveAnalysisProductsAsync();
                    }

                    if (i % 100 == 0) SaveAnalysisProductsAsync();
                    MessageManager.OnMessage($"Մշակվել է թվով {i} ապրանք", Common.Enumerations.MessageTypeEnum.Information, false);
                }
                ApplicationManager.Instance.RemoveProgressValue("analysesProductsData");
                MessageManager.OnMessage("Պատվերի մշակման բարեհաջող ավարտ:");
            }).Start();

            //new Thread(ProcessProductDataMontlyAsync).Start();
        }
        public void ProcessProductDataPerProduct()
        {
            var selectedItems = SelectItemsManager.SelectProduct();
            if (selectedItems == null || selectedItems.Count == 0) return;
            List<ActiveProductDataModel> activeProductDatas = GetActiveProductDatas().Where(s => selectedItems.Any(p => s.PId == p.Id)).ToList();
            selectedItems = selectedItems.Where(s => activeProductDatas.All(p => p.PId != s.Id)).ToList();
            if (selectedItems.Any()) activeProductDatas.AddRange(selectedItems.Select(s => CreateOrGetActiveProductData(s.Id)).ToList());
            foreach (var activeProductData in activeProductDatas)
            {
                if (activeProductData.ProviderId != null) continue;
                Guid? providerId = InvoicesManager.GetProviderForProduct(activeProductData.PId, activeProductData.Date);
                activeProductData.ProviderId = providerId;
            }
            ProcessProductDataPeriodicalyAsync(activeProductDatas);
        }
        public void ProcessProductDataByProvider()
        {
            var selectedItems = SelectItemsManager.SelectPartners();
            if (selectedItems == null || selectedItems.Count == 0) return;

            List<ActiveProductDataModel> activeProductDatas = GetActiveProductDatas().Where(s => selectedItems.Any(p => s.ProviderId == p.Id)).ToList();
            ProcessProductDataPeriodicalyAsync(activeProductDatas);
        }
        /// <summary>

        /// 
        /// </summary>
        /// <param name="activeProductData"></param>
        /// <param name="processId"></param>
        /// <param name="pId"></param>
        private void OnAnalyseProductData(ActiveProductDataModel activeProductData, Guid processId)
        {
            OnAnalyseProductData(activeProductData);
            lock (_lockProductsThread)
            {
                if (_processingAnalysesProductsThreads.ContainsKey(processId)) _processingAnalysesProductsThreads.Remove(processId);
            }
        }
        long swT1, swT2, swT3;
        int analysesProductCount = 0;
        private void OnAnalyseProductData(ActiveProductDataModel activeProductData)
        {
            if (activeProductData == null || activeProductData.IsSlowMoving) return;

            Stopwatch stopwatch = Stopwatch.StartNew();
            DateTime endPeriodDate = DateTime.Now;

            Stopwatch swCreateData = Stopwatch.StartNew();

            AnalysisProductDataModel analysisSaleProductData = CreateOrGetAnalysesProductData(activeProductData, AnalysisProductKeysEnum.Periodicaly, AnalysisProductTypeEnum.Sale);
            AnalysisProductDataModel analysisPurchaseProductData = CreateOrGetAnalysesProductData(activeProductData, AnalysisProductKeysEnum.Periodicaly, AnalysisProductTypeEnum.Purchase);

            if (analysisSaleProductData.Value > 0 && analysisSaleProductData.Date < endPeriodDate.AddYears(-1)) return;

            AnalysisProductDataModel analysisSaleProductDataPerMonth = CreateOrGetAnalysesProductData(activeProductData, AnalysisProductKeysEnum.LastMonth, AnalysisProductTypeEnum.Sale);
            AnalysisProductDataModel analysisPurchaseProductDataPerMonth = CreateOrGetAnalysesProductData(activeProductData, AnalysisProductKeysEnum.LastMonth, AnalysisProductTypeEnum.Purchase);

            AnalysisProductDataModel analysisSaleProductDataPerWeek = CreateOrGetAnalysesProductData(activeProductData, AnalysisProductKeysEnum.LastWeek, AnalysisProductTypeEnum.Sale);
            AnalysisProductDataModel analysisPurchaseProductDataPerWeek = CreateOrGetAnalysesProductData(activeProductData, AnalysisProductKeysEnum.LastWeek, AnalysisProductTypeEnum.Purchase);

            ProductsEstimatedPIDs productsEstimated = GetOrCreateProductsEstimatedPIDs(activeProductData.PId);

            swCreateData.Stop();
            if (swT1 < swCreateData.ElapsedMilliseconds) swT1 = swCreateData.ElapsedMilliseconds;

            Stopwatch swAnalyze = Stopwatch.StartNew();

            var analysisProductDatas = GetAnalysisProductDatas().Where(s => s.PId == activeProductData.PId);
            DateTime startPeriod = analysisProductDatas.Min(s => s.Date);

            double period = (endPeriodDate - startPeriod).TotalDays;

            //if (period < 7) return;

            List<InvoiceItemsModel> invoiceItems = InvoicesManager.GetInvoiceItemsForAnalyse(activeProductData.PId, startPeriod, endPeriodDate);
            if (invoiceItems == null) return;

            if (activeProductData.Date == null && invoiceItems.Any()) activeProductData.Date = invoiceItems.Select(s => s.Invoice.ApproveDate).Min();
            //if (startPeriod < activeProductData.Date.Value) startPeriod = activeProductData.Date.Value;

            var saleInvoices = invoiceItems.Where(s => s.Invoice.InvoiceTypeId == (int)InvoiceTypeEnum.SaleInvoice).ToList();
            if (saleInvoices.Count == 0) return;

            DateTime saleEndDate = invoiceItems.Any() ? invoiceItems.Select(s => (DateTime)s.Invoice.ApproveDate).Max() : startPeriod;

            Stopwatch swP = Stopwatch.StartNew();
            //Sale Periodicaly
            if (analysisSaleProductData.StartDate < activeProductData.Date.Value)
            {
                analysisSaleProductData.StartDate = analysisSaleProductData.Date = invoiceItems.Any() ? invoiceItems.Select(s => (DateTime)s.Invoice.ApproveDate).Min() : endPeriodDate;
                analysisSaleProductData.Value = 0;
            }
            int lastPeriod = (int)(analysisSaleProductData.Date - analysisSaleProductData.StartDate).TotalDays;
            int currentPeriod = (int)(endPeriodDate - analysisSaleProductData.Date).TotalDays;

            decimal saleForPeriod = saleInvoices.Where(s => s.Invoice.ApproveDate >= analysisSaleProductData.Date).Sum(s => s.Quantity ?? 0);
            analysisSaleProductData.Value = analysisSaleProductData.Value + saleForPeriod;
            analysisSaleProductData.Date = endPeriodDate;
            swP.Stop();

            Stopwatch swM = Stopwatch.StartNew();
            // Montly
            startPeriod = endPeriodDate.AddMonths(-3) > analysisSaleProductDataPerMonth.Date ? endPeriodDate.AddMonths(-3) : analysisSaleProductDataPerMonth.Date;
            if (endPeriodDate != startPeriod)
            {
                saleInvoices = saleInvoices.Where((s) => s.Invoice.ApproveDate >= startPeriod).ToList();

                if (analysisSaleProductDataPerMonth.StartDate < activeProductData.Date.Value)
                {
                    analysisSaleProductDataPerMonth.StartDate = analysisSaleProductDataPerMonth.Date = saleInvoices.Any() ? saleInvoices.Select(s => (DateTime)s.Invoice.ApproveDate).Min() : endPeriodDate;
                    analysisSaleProductDataPerMonth.Value = 0;
                }

                lastPeriod = (int)(analysisSaleProductDataPerMonth.Date - analysisSaleProductDataPerMonth.StartDate).TotalDays;
                currentPeriod = (int)(endPeriodDate - startPeriod).TotalDays;

                saleForPeriod = saleInvoices.Sum(s => s.Quantity ?? 0);
                if (currentPeriod != 0 && (saleForPeriod > 0 || !activeProductData.IsOverStock))
                {
                    // For slow motion add 1 pcs.
                    decimal minSaleValue = saleForPeriod > 0 ? 1 : 0;
                    analysisSaleProductDataPerMonth.Value = Math.Max(minSaleValue, 30 * (analysisSaleProductDataPerMonth.Value * lastPeriod / 30 + saleForPeriod) / (lastPeriod + currentPeriod));

                    analysisSaleProductDataPerMonth.StartDate = activeProductData.Date > endPeriodDate.AddMonths(-3) ? activeProductData.Date.Value : endPeriodDate.AddMonths(-3);
                    analysisSaleProductDataPerMonth.Date = endPeriodDate;
                }
            }
            swM.Stop();

            Stopwatch swW = Stopwatch.StartNew();
            // Weekly
            decimal estimatedPc = 0;
            //The begin of period
            DateTime startPeriodDate = endPeriodDate.AddDays(-14) > analysisSaleProductDataPerWeek.Date ? endPeriodDate.AddDays(-14) : analysisSaleProductDataPerWeek.Date;
            if (endPeriodDate != startPeriodDate)
            {
                List<InvoiceItemsModel> invoiceItemForPeriod = saleInvoices.Where((s) => s.Invoice.ApproveDate >= startPeriodDate).ToList();

                if (analysisSaleProductDataPerWeek.StartDate < activeProductData.Date.Value)
                {
                    //Set start date and reset data the data
                    analysisSaleProductDataPerWeek.StartDate = analysisSaleProductDataPerWeek.Date = activeProductData.Date.Value;
                    analysisSaleProductDataPerWeek.Value = 0;
                    lastPeriod = 0;
                }
                else
                {
                    lastPeriod = (int)(analysisSaleProductDataPerWeek.Date - analysisSaleProductDataPerWeek.StartDate).TotalDays;
                }

                saleForPeriod = invoiceItemForPeriod.Sum(s => s.Quantity ?? 0);
                currentPeriod = (int)(endPeriodDate - startPeriodDate).TotalDays;
                if (currentPeriod != 0 && (saleForPeriod > 0 || !activeProductData.IsOverStock))
                {
                    decimal wS = saleForPeriod;

                    // Ignore for period if not found.
                    if (wS > 0)
                    {
                        // For slow motion add 1 pcs.
                        analysisSaleProductDataPerWeek.Value = Math.Max(1, 14 * (analysisSaleProductDataPerWeek.Value * lastPeriod / 14 + wS) / (lastPeriod + currentPeriod));

                        analysisSaleProductDataPerWeek.StartDate = activeProductData.Date > endPeriodDate.AddDays(-14) ? activeProductData.Date.Value : endPeriodDate.AddDays(-14);
                        analysisSaleProductDataPerWeek.Date = endPeriodDate;
                    }
                    int curPeriod = (saleEndDate - startPeriodDate).Days;
                    estimatedPc = curPeriod != 0 ? wS / curPeriod : 0;
                }
                swW.Stop();

                //Purchase Periodicaly
                var purchaseInvoices = invoiceItems.Where(s => s.Invoice.InvoiceTypeId == (int)InvoiceTypeEnum.PurchaseInvoice).ToList();

                if (analysisPurchaseProductData.Date == DateTime.MinValue) analysisPurchaseProductData.Date = purchaseInvoices.Any() && purchaseInvoices.Select(s => s.Invoice.CreateDate).Min() > startPeriod ? purchaseInvoices.Select(s => s.Invoice.CreateDate).Min() : startPeriod;

                lastPeriod = (int)(analysisPurchaseProductData.Date - activeProductData.Date.Value).TotalDays;
                currentPeriod = (int)(endPeriodDate - analysisPurchaseProductData.Date).TotalDays;

                //analysisPurchaseProductData.Value = (analysisSaleProductData.Value * (decimal)lastPeriod + purchaseInvoices.Where(s => s.Invoice.ApproveDate >= analysisPurchaseProductData.Date).Sum(s => s.Quantity ?? 0)) / (decimal)(lastPeriod + currentPeriod);
                //analysisPurchaseProductData.Date = endPeriod;

                // Montly
                startPeriod = endPeriodDate.AddMonths(-3) > analysisPurchaseProductDataPerMonth.Date ? endPeriodDate.AddMonths(-3) : analysisPurchaseProductDataPerMonth.Date;
                purchaseInvoices = purchaseInvoices.Where((s) => s.Invoice.CreateDate >= startPeriod).ToList();

                if (analysisPurchaseProductDataPerMonth.StartDate < activeProductData.Date.Value)
                {
                    analysisPurchaseProductDataPerMonth.StartDate = analysisPurchaseProductDataPerMonth.Date = purchaseInvoices.Any() ? purchaseInvoices.Select(s => s.Invoice.CreateDate).Min() : endPeriodDate;
                    analysisPurchaseProductDataPerMonth.Value = 0;
                }

                lastPeriod = 90;
                currentPeriod = (int)(endPeriodDate - startPeriod).TotalDays;

                analysisPurchaseProductDataPerMonth.Value = lastPeriod * (analysisPurchaseProductDataPerMonth.Value + purchaseInvoices.Sum(s => s.Quantity ?? 0)) / (lastPeriod + currentPeriod);
                analysisPurchaseProductDataPerMonth.Date = endPeriodDate;

                decimal estimatedIc = (analysisSaleProductData.Value + analysisSaleProductDataPerMonth.Value / 30 + analysisSaleProductDataPerWeek.Value / 14) / 3;
                if (productsEstimated.EstimatedPc > 0) productsEstimated.Gr = (estimatedIc - productsEstimated.EstimatedPc) / productsEstimated.EstimatedPc;
                productsEstimated.EstimatedPc = estimatedPc;
                productsEstimated.EstimatedIc = estimatedIc;
                productsEstimated.EstimatedDc = analysisSaleProductDataPerWeek.Value > 0 ? (analysisSaleProductDataPerMonth.Value * 14 / 30 - analysisSaleProductDataPerWeek.Value) / analysisSaleProductDataPerWeek.Value : 0;
            }

            swAnalyze.Stop();

            stopwatch.Stop();

            if (swT3 < stopwatch.ElapsedMilliseconds) swT3 = stopwatch.ElapsedMilliseconds;
            long elapsedTime = stopwatch.ElapsedMilliseconds;

            analysesProductCount++;
        }
        //private void ProcessProductDataMontlyAsync()
        //{
        //    string sourcePath = Path.Combine(PathHelper.GetTempAppPath(), string.Format("AnalysisProductData_{0}.xml", ApplicationManager.Instance.GetMember.Id));
        //    List<AnalysisProductDataModel> analysisProductDatas = XmlHelper.Load<List<AnalysisProductDataModel>>(sourcePath) ?? new List<AnalysisProductDataModel>();

        //    string activeProductDatasSourcePath = Path.Combine(PathHelper.GetTempAppPath(), string.Format("ActiveProductsData_{0}.xml", ApplicationManager.Instance.GetMember.Id));
        //    List<ActiveProductDataModel> activeProductDatas = XmlHelper.Load<List<ActiveProductDataModel>>(activeProductDatasSourcePath) ?? new List<ActiveProductDataModel>();
        //    var expectedData = analysisProductDatas.Select(s => s.PId).Except(activeProductDatas.Select(p => p.PId)).ToList();
        //    analysisProductDatas.RemoveAll(s => expectedData.Contains(s.PId));

        //    for (int i = 0; i < activeProductDatas.Count; i++)
        //    {
        //        ActiveProductDataModel activeProductData = activeProductDatas[i];
        //        ApplicationManager.Instance.SetProgressValue("analising", (i + 1) * 100 / activeProductDatas.Count);
        //        AnalysisProductDataModel analysisSaleProductData = analysisProductDatas.SingleOrDefault(s => s.PId == activeProductData.PId && s.Key == (short)AnalysisProductKeysEnum.LastMonth && s.Type == (short)AnalysisProductTypeEnum.Sale);
        //        AnalysisProductDataModel analysisPurchaseProductData = analysisProductDatas.SingleOrDefault(s => s.PId == activeProductData.PId && s.Key == (short)AnalysisProductKeysEnum.LastMonth && s.Type == (short)AnalysisProductTypeEnum.Purchase);

        //        if (analysisSaleProductData != null && analysisSaleProductData.Date > DateTime.Today.AddDays(-3) &&
        //            analysisPurchaseProductData != null && analysisPurchaseProductData.Date > DateTime.Today.AddDays(-3)) continue;

        //        DateTime startPeriod = !activeProductData.Date.HasValue || activeProductData.Date < DateTime.Today.AddMonths(-3) ? DateTime.Today.AddMonths(-3) : activeProductData.Date.Value;
        //        DateTime endPeriod = DateTime.Today;

        //        if (analysisSaleProductData == null)
        //        {
        //            analysisSaleProductData = new AnalysisProductDataModel()
        //            {
        //                PId = activeProductData.PId,
        //                Date = endPeriod,
        //                Key = (int)AnalysisProductKeysEnum.LastMonth,
        //                Type = (int)AnalysisProductTypeEnum.Sale,
        //            };
        //            analysisProductDatas.Add(analysisSaleProductData);
        //        }
        //        if (analysisPurchaseProductData == null)
        //        {
        //            analysisPurchaseProductData = new AnalysisProductDataModel()
        //            {
        //                PId = activeProductData.PId,
        //                Date = endPeriod,
        //                Key = (int)AnalysisProductKeysEnum.LastMonth,
        //                Type = (int)AnalysisProductTypeEnum.Purchase,
        //            };
        //            analysisProductDatas.Add(analysisPurchaseProductData);
        //        }

        //        List<InvoiceItemsModel> invoiceItems = InvoicesManager.GetInvoiceItemsByProduct(activeProductData.PId, startPeriod, endPeriod);
        //        if (invoiceItems.Any())
        //        {
        //            if (activeProductData.Date == null) activeProductData.Date = invoiceItems.Select(s => s.Invoice.CreateDate).Min();
        //            if (startPeriod < activeProductData.Date.Value) startPeriod = activeProductData.Date.Value;
        //            double currentPeriod = (endPeriod - startPeriod).TotalDays;

        //            var saleInvoices = invoiceItems.Where(s => s.Invoice.InvoiceTypeId == (int)InvoiceTypeEnum.SaleInvoice);
        //            analysisSaleProductData.Value = saleInvoices.Where(s => s.Invoice.CreateDate >= startPeriod).Sum(s => s.Quantity ?? 0) * 30 / (decimal)currentPeriod;

        //            var purchaseInvoices = invoiceItems.Where(s => s.Invoice.InvoiceTypeId == (int)InvoiceTypeEnum.PurchaseInvoice);
        //            analysisPurchaseProductData.Value = purchaseInvoices.Where(s => s.Invoice.CreateDate >= startPeriod).Sum(s => s.Quantity ?? 0) * 30 / (decimal)currentPeriod;
        //        }
        //        XmlHelper.Save(analysisProductDatas, sourcePath);
        //    }
        //    ApplicationManager.Instance.SetProgressValue("analysing", 100);
        //    XmlHelper.Save(analysisProductDatas, sourcePath);
        //}
        public List<ActiveProductDataModel> GetActiveProductDatas()
        {
            lock (_lockActiveProducts) { return _activeProductDatas.ToList(); }
        }
        public List<ActiveProductModel> GetActiveProducts()
        {
            lock (_lockActiveProducts) { return _activeProductDatas.Select(s => new ActiveProductModel { Date = s.Date, PId = s.PId, ProviderId = s.ProviderId }).ToList(); }
        }
        public List<AnalysisProductDataModel> GetAnalysisProductDatas()
        {
            lock (_lockAnalisesProducts) { return _analysisProductDatas.ToList(); }
        }
        public List<ProductsEstimatedPIDs> GetEstimatesProductDatas()
        {
            lock (_lockAnalisesProducts) { return _estimatedProductDatas.Values.ToList(); }
        }
        public List<AnalysisProductsModel> GetAnalysisProducts()
        {

            List<AnalysisProductDataModel> list = GetAnalysisProductDatas();

            return list.Select(s =>
            new AnalysisProductsModel
            {
                StartDate = s.StartDate,
                Date = s.Date,
                PId = s.PId,
                Value = s.Value
            }).ToList();
        }
        private void LoadActiveProductDatas()
        {
            lock (_lockActiveProducts)
            {
                _activeProductDatas = XmlHelper.Load<List<ActiveProductDataModel>>(_activeProductsPath) ?? new List<ActiveProductDataModel>();
            }
        }
        private void LoadAnalysisProductDatas()
        {
            List<AnalysisProductDataModel> analysisProductDatas;
            List<ProductsEstimatedPIDs> estimatesProducts;

            lock (_syncSave)
            {
                analysisProductDatas = XmlHelper.Load<List<AnalysisProductDataModel>>(_analysisProductDataPath) ?? new List<AnalysisProductDataModel>();
                estimatesProducts = XmlHelper.Load<List<ProductsEstimatedPIDs>>(_estimatesProductsDataPath) ?? new List<ProductsEstimatedPIDs> { };
            }

            lock (_lockActiveProducts)
            {
                _analysisProductDatas = analysisProductDatas;
                List<ActiveProductDataModel> activeProductDatas = GetActiveProductDatas();
                var expectedData = _analysisProductDatas.Select(s => s.PId).Except(activeProductDatas.Select(p => p.PId)).ToList();
                _analysisProductDatas.RemoveAll(s => expectedData.Contains(s.PId));

                foreach (var productData in estimatesProducts)
                {
                    if (activeProductDatas.Any(s => s.PId != productData.PId)) continue;
                    _estimatedProductDatas.Add(productData.PId, productData);
                }
            }

            SaveAnalysisProductsAsync();
        }
        private void SaveActiveProductsAsync()
        {
            new Thread(() =>
            {
                List<ActiveProductDataModel> activeProductDatas = GetActiveProductDatas();
                try
                {
                    XmlHelper.Save(activeProductDatas, _activeProductsPath);
                }
                catch (Exception ex)
                {
                    //ignore
                }
            }).Start();
        }
        private object _syncSave = new object();
        private void SaveProductsEstimatedAsync()
        {
            new Thread(() =>
            {
                try
                {
                    lock (_syncSave)
                    {
                        XmlHelper.Save(GetEstimatesProductDatas(), _estimatesProductsDataPath);
                    }
                }
                catch (Exception ex)
                {
                    //ignore
                }
            }).Start();
        }
        private async Task SaveAnalysisProductsAsync()
        {
            await Task.Run(() =>
            {
                try
                {
                    lock (_syncSave)
                    {
                        XmlHelper.Save(GetAnalysisProductDatas(), _analysisProductDataPath);
                        XmlHelper.Save(GetEstimatesProductDatas(), _estimatesProductsDataPath);
                    }
                }
                catch (Exception ex)
                {
                    //ignore
                }
            });
        }
        private void SaveActiveProducts(List<ActiveProductDataModel> activeProductDatas)
        {
            lock (_lockActiveProducts)
            {
                _activeProductDatas = activeProductDatas;
            }
            SaveActiveProductsAsync();
        }
        private ActiveProductDataModel CreateOrGetActiveProductData(Guid pId)
        {
            lock (_lockActiveProducts)
            {
                var activeProductData = _activeProductDatas.SingleOrDefault(s => s.PId == pId);
                if (activeProductData == null)
                {
                    activeProductData = new ActiveProductDataModel() { PId = pId };
                    _activeProductDatas.Add(activeProductData);
                    SaveActiveProductsAsync();
                }
                return activeProductData;
            }
        }
        private AnalysisProductDataModel CreateOrGetAnalysesProductData(ActiveProductDataModel activeProductData, AnalysisProductKeysEnum key, AnalysisProductTypeEnum type)
        {
            AnalysisProductDataModel analysisProductData = null;
            Stopwatch sw = null;

            lock (_lockAnalisesProducts)
            {
                sw = Stopwatch.StartNew();
                List<AnalysisProductDataModel> analysisProducts = GetAnalysisProductDatas();

                if (analysisProducts.Where(s => s.PId == activeProductData.PId && s.Key == (short)key && s.Type == (short)type).Count() > 1)
                {
                    var item = analysisProducts.Last(s => s.PId == activeProductData.PId && s.Key == (short)key && s.Type == (short)type);
                    _analysisProductDatas.Remove(item);
                    analysisProducts = GetAnalysisProductDatas();
                }

                analysisProductData = analysisProducts.SingleOrDefault(s => s.PId == activeProductData.PId && s.Key == (short)key && s.Type == (short)type);
                if (analysisProductData == null)
                {
                    analysisProductData = new AnalysisProductDataModel()
                    {
                        PId = activeProductData.PId,
                        Date = activeProductData.Date ?? DateTime.MinValue,
                        Key = (short)key,
                        Type = (short)type,
                    };
                    _analysisProductDatas.Add(analysisProductData);
                }
                sw.Stop();
            }

            return analysisProductData;
        }

        private ProductsEstimatedPIDs GetOrCreateProductsEstimatedPIDs(Guid pId)
        {
            ProductsEstimatedPIDs productData = null;
            lock (_lockAnalisesProducts)
            {
                if (!_estimatedProductDatas.ContainsKey(pId))
                {
                    productData = new ProductsEstimatedPIDs()
                    {
                        PId = pId
                    };
                    _estimatedProductDatas.Add(pId, productData);
                }
                else
                {
                    productData = _estimatedProductDatas[pId];
                }
            }

            SaveProductsEstimatedAsync();
            return productData;
        }
    }
}
