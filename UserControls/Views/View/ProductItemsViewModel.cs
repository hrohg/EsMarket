using ES.Business.ExcelManager;
using ES.Business.Managers;
using ES.Common.Helpers;
using ES.Common.ViewModels.Base;
using ES.Data.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using UserControls.ControlPanel.Controls;
using UserControls.Helpers;
using Binding = System.Windows.Data.Binding;
using DataGrid = System.Windows.Controls.DataGrid;
using Timer = System.Threading.Timer;
using UserControl = System.Windows.Controls.UserControl;
using System.Collections;

namespace UserControls.Views.View
{
    internal sealed class StockProductsComparer : IComparer
    {
        private readonly short _stockId;
        private readonly ListSortDirection _direction;

        public StockProductsComparer(
            short stockId,
            ListSortDirection direction)
        {
            _stockId = stockId;
            _direction = direction;
        }

        public int Compare(object x, object y)
        {
            var a = (ProductOrderModel)x;
            var b = (ProductOrderModel)y;

            var aq = a.StockProducts
                .FirstOrDefault(p => p.Stock.Id == _stockId)?.Quantity ?? 0;

            var bq = b.StockProducts
                .FirstOrDefault(p => p.Stock.Id == _stockId)?.Quantity ?? 0;

            var result = aq.CompareTo(bq);

            return _direction == ListSortDirection.Ascending
                ? result
                : -result;
        }
    }

    public class ProductItemsViewModel : DocumentViewModel
    {
        #region Internal Properties
        private string _filterText = string.Empty;
        Timer _timer = null;
        private List<ProductItemModel> _productItems;
        //private List<ProductOrderModel> _items;
        private List<StockModel> _stocks;
        #endregion

        #region External properties
        public string FilterText
        {
            get
            {
                return _filterText;
            }
            set
            {
                _filterText = value;
                RaisePropertyChanged("FilterText");
                DisposeTimer();
                _timer = new Timer(TimerElapsed, null, 300, 300);
            }
        }
        public decimal Count { get { return GetViewItems().GroupBy(s => s.Code).Count(); } }
        public decimal Quantity { get { return GetViewItems().Sum(s => s.ExistingQuantity); } }
        public decimal CostPrice { get { return GetViewItems().Sum(s => s.ExistingQuantity * (s.Product.CostPrice ?? 0)); } }
        public decimal Price { get { return GetViewItems().Sum(s => s.ExistingQuantity * (s.Product.Price ?? 0)); } }

        public CollectionViewSource ItemsView { get; set; }
        private ObservableCollection<ProductOrderModel> Items { get; set; }
        public List<StockModel> Stocks { get { return _stocks ?? new List<StockModel>(); } }
        public ObservableCollection<Controls.ProductDataGridColumnHeaderMetadata> ColumnHeaderMetadatas { get; protected set; }
        #endregion

        #region Constructors

        public ProductItemsViewModel()
        {
            Initialize();
        }
        public ProductItemsViewModel(List<StockModel> stocks)
            : this()
        {
            _stocks = stocks;
            OnUpdate(null);
        }
        #endregion

        #region Internal methods

        private void Initialize()
        {
            Items = new ObservableCollection<ProductOrderModel>();
            //Items.CollectionChanged += OnItemsChanged;
            ItemsView = new CollectionViewSource { Source = Items };
            ColumnHeaderMetadatas = new ObservableCollection<Controls.ProductDataGridColumnHeaderMetadata>();

            ItemsView.View.Filter = Filter;
            Title = "Ապրանքների դիտում ըստ պահեստների";
            var tooltip = string.Empty;
            foreach (var stockModel in Stocks)
            {
                tooltip += string.IsNullOrEmpty(tooltip) ? "" : ", " + stockModel.FullName;
            }
            Tooltip = string.Format("Պահեստներ ({0})", tooltip);
        }

        private List<ProductOrderModel> GetViewItems()
        {
            return ItemsView.View.OfType<ProductOrderModel>().ToList();
        }
        private void TimerElapsed(object obj)
        {
            DispatcherWrapper.Instance.BeginInvoke(DispatcherPriority.Send, () =>
            {
                ItemsView.View.Refresh();
                RaisePropertyChanged("Count");
                RaisePropertyChanged("Quantity");
                RaisePropertyChanged("CostPrice");
                RaisePropertyChanged("Price");
            });
            DisposeTimer();

        }
        private void DisposeTimer()
        {
            if (_timer != null)
            {
                _timer.Dispose();
                _timer = null;
            }
        }
        protected bool Filter(object item)
        {
            var product = item as ProductOrderModel;
            if (product == null) return false;
            return product.HasKey(FilterText);
        }
        //private void OnItemsChanged(object sender, NotifyCollectionChangedEventArgs e)
        //{
        //    DispatcherWrapper.Instance.BeginInvoke(DispatcherPriority.Send, () =>
        //    {
        //        RaisePropertyChanged("Count");
        //        RaisePropertyChanged("Quantity");
        //        RaisePropertyChanged("CostPrice");
        //        RaisePropertyChanged("Price");
        //        RaisePropertyChanged("ItemsView");
        //    });
        //}
        private void Update(object o)
        {
            if (_stocks == null || !_stocks.Any() || IsLoading) return;
            IsLoading = true;

            //Items.CollectionChanged -= OnItemsChanged;
            ColumnHeaderMetadatas.Clear();

            ColumnHeaderMetadatas.Add(new Controls.ProductDataGridColumnHeaderMetadata { Header = "Կոդ", BindingText = "Code", CanSort = true, SortKey = "Կոդ" });
            ColumnHeaderMetadatas.Add(new Controls.ProductDataGridColumnHeaderMetadata { Header = "ԱՏԳԴ", BindingText = "HCDCS", CanSort = true, SortKey = "ԱՏԳԴ" });
            ColumnHeaderMetadatas.Add(new Controls.ProductDataGridColumnHeaderMetadata { Header = "Անվանում", BindingText = "Description", CanSort = true, SortKey = "Անվանում" });
            ColumnHeaderMetadatas.Add(new Controls.ProductDataGridColumnHeaderMetadata { Header = "Չմ", BindingText = "Mu", CanSort = true, SortKey = "Չմ" });
            ColumnHeaderMetadatas.Add(new Controls.ProductDataGridColumnHeaderMetadata { Header = "Մին քանակ", BindingText = "MinQuantity", StringFormat = "N0", CanSort = true, SortKey = "Մին քանակ" });
            ColumnHeaderMetadatas.Add(new Controls.ProductDataGridColumnHeaderMetadata { Header = "Առկա", BindingText = "ExistingQuantity", StringFormat = "N", CanSort = true, SortKey = "Առկա" });
            ColumnHeaderMetadatas.Add(new Controls.ProductDataGridColumnHeaderMetadata { Header = "Գին", BindingText = "Price", StringFormat = "N0", CanSort = true, SortKey = "Գին" });
            ColumnHeaderMetadatas.Add(new Controls.ProductDataGridColumnHeaderMetadata { Header = "Գումար", BindingText = "Amount", StringFormat = "N0", CanSort = true, SortKey = "Գումար" });

            foreach (var stock in Stocks)
            {
                ColumnHeaderMetadatas.Add(new Controls.ProductDataGridColumnHeaderMetadata
                {
                    Header = stock.Name,
                    BindingText = "StockProducts",
                    StringFormat = "N",
                    CanSort = true,
                    SortKey = stock.Id.ToString(),

                    CustomSort = new Controls.StockProductsCustomSort() { Key = stock.Id.ToString() },
                    ConverterParameter = stock.Name,
                    Converter = new Controls.StockProductsConverter(),
                    SortCommand = new RelayCommand<ListSortDirection>(direction => SortByStock(stock.Id, direction))
                });
            }

            string productKey = null;
            DispatcherWrapper.Instance.Invoke(DispatcherPriority.Send, () =>
            {
                Items.Clear();
                //    var inputBox = new InputBox("Input product key", true);
                //    var inputBoxResult = inputBox.ShowDialog();
                //    if (inputBoxResult != null && (bool)inputBoxResult)
                //    {
                //        productKey = inputBox.InputValue;
                //    }
            });

            _productItems = ProductsManager.GetProductItemsByStocks(_stocks.Select(s => s.Id).ToList(), productKey);
            //_productItems = _productItems.Where(pi => pi.StockId != null && _stocks.Select(s => s.Id).ToList().Contains((short)pi.StockId)).ToList();
            var items = (from item in _productItems
                         group item by new { item.ProductId, item.CostPrice }
                             into product
                         where product != null
                         select product).ToList();

            foreach (var productItem in items)
            {
                var firstItem = productItem.First();
                if (firstItem == null || firstItem.Product == null) continue;
                var productOrderModel = new ProductOrderModel
                {
                    Product = productItem.First().Product,
                    Code = productItem.First().Product.Code,
                    HCDCS = productItem.First().Product.HcdCs,
                    Description = productItem.First().Product.Description,
                    Mu = productItem.First().Product.Mu,
                    MinQuantity = productItem.First().Product.MinQuantity,
                    CostPrice = productItem.First().CostPrice,
                    Price = productItem.First().Product.Price,
                    ExistingQuantity = productItem.Sum(s => s.Quantity)
                };
                foreach (var stockModel in _stocks)
                {
                    productOrderModel.StockProducts.Add(
                        new StockProducts
                        {
                            Product = productItem.First(),
                            Stock = stockModel,
                            Quantity = productItem.Where(s => s.StockId == stockModel.Id).Sum(s => s.Quantity)
                        });
                }
                DispatcherWrapper.Instance.BeginInvoke(DispatcherPriority.Send, () =>
                {
                    Items.Add(productOrderModel);
                });
            }

            //Items.CollectionChanged += OnItemsChanged;
            DispatcherWrapper.Instance.BeginInvoke(DispatcherPriority.Send, () =>
            {
                RaisePropertyChanged("Count");
                RaisePropertyChanged("Quantity");
                RaisePropertyChanged("CostPrice");
                RaisePropertyChanged("Price");
                RaisePropertyChanged("ItemsView");
            });

            IsLoading = false;

        }
        private void SortByStock(short stockId, ListSortDirection direction)
        {
            var view = ItemsView.View;

            if (view is ListCollectionView listView)
            {
                listView.CustomSort = new StockProductsComparer(stockId, direction);
            }
        }
        private void OnUpdate(object o)
        {
            var td = new Thread(() => Update(o));
            td.Start();
        }
        private bool CanExport(object o)
        {
            return GetViewItems().Any();
        }
        private bool CanPrint(object o)
        {
            return GetViewItems().Any();
        }
        private void OnExport(object o)
        {
            if (!CanExport(o)) { return; }
            ExcelExportManager.ExportProducts(ColumnHeaderMetadatas.Select(s => new Tuple<string, string>(s.Header, s.BindingText)).ToList(), GetViewItems());
        }

        private void OnPrint(object o)
        {
            var model = (from item in GetViewItems()
                         select
                             new
                             {
                                 Կոդ = item.Code,
                                 ԱՏԳԴ = item.HCDCS,
                                 Անվանում = item.Description,
                                 Չմ = item.Mu,
                                 Քանակ = item.ExistingQuantity.ToString("# ##0.###"),
                                 Գին = item.Product != null && item.Product.Price != null ? ((decimal)item.Product.Price).ToString("# ##0.##") : "0",
                                 Գումար = item.Amount.ToString("# ##0.##")
                                 //Պահեստ = _stocks.FirstOrDefault(t=>t.Id==product.Select(s=>s.StockId).FirstOrDefault()).FullName
                             }).ToList();
            var columns = model.Count > 0 ? model.First().GetType().GetProperties() : new PropertyInfo[0];
            var dgCtrl = new DataGrid { AutoGenerateColumns = false };
            foreach (var column in columns.Select(item => new DataGridTextColumn
            {
                Header = item.Name,
                Binding = new Binding(item.Name) { Mode = BindingMode.OneWay }
            }))
            {
                dgCtrl.Columns.Add(column);
            }
            dgCtrl.ItemsSource = model;
            //new UiPrintPreview(dgCtrl).Show();
            var ctrl = new UserControl();
            ctrl.Content = dgCtrl;
            PrintManager.PrintPreview(ctrl, "Print product list", true);
        }

        #endregion

        #region External methods
        #endregion

        #region Commands
        public ICommand UpdateCommand { get { return new RelayCommand(OnUpdate); } }
        public ICommand ExportCommand { get { return new RelayCommand(OnExport, CanExport); } }
        public ICommand PrintCommand { get { return new RelayCommand(OnPrint, CanPrint); } }
        #endregion

    }

    public class ProductItemsViewByDetileViewModel : DocumentViewModel
    {
        #region Internal Properties
        private string _filterText = string.Empty;
        Timer _timer = null;
        private List<ProductItemModel> _productItems;
        private ObservableCollection<StockProducts> Items;
        private List<StockModel> _stocks;

        #endregion

        #region External properties
        public string FilterText
        {
            get
            {
                return _filterText;
            }
            set
            {
                _filterText = value;
                RaisePropertyChanged("FilterText");
                DisposeTimer();
                _timer = new Timer(TimerElapsed, null, 300, 300);
            }
        }
        public decimal Quantity { get { return GetViewItems().Sum(s => s.Quantity); } }
        public decimal CostPrice { get { return GetViewItems().Sum(s => s.Quantity * (s.ProductModel.CostPrice ?? 0)); } }
        public decimal Price { get { return GetViewItems().Sum(s => s.Quantity * s.ProductModel.Price ?? 0); } }
        public decimal Count { get { return GetViewItems().GroupBy(s => s.ProductModel.Code).Count(); } }

        public CollectionViewSource ItemsView { get; private set; }
        public ObservableCollection<StockModel> Stocks { get { return new ObservableCollection<StockModel>(_stocks ?? new List<StockModel>()); } }
        #endregion

        #region Constructors

        public ProductItemsViewByDetileViewModel()
        {
            Initialize();
        }
        public ProductItemsViewByDetileViewModel(List<StockModel> stocks)
            : this()
        {
            _stocks = stocks;
            Initialize();
        }
        #endregion

        #region Internal methods

        private void Initialize()
        {
            Items = new ObservableCollection<StockProducts>();
            Items.CollectionChanged += OnItemsChanged;
            ItemsView = new CollectionViewSource { Source = Items };
            ItemsView.View.Filter = Filter;
            Title = "Ապրանքների դիտում մանրամասն";
            var tooltip = string.Empty;
            foreach (var stockModel in Stocks)
            {
                tooltip += string.IsNullOrEmpty(tooltip) ? "" : ", " + stockModel.FullName;
            }
            Tooltip = string.Format("Պահեստներ ({0})", tooltip);

            OnUpdate(null);
        }

        protected List<StockProducts> GetViewItems()
        {
            return ItemsView.View.OfType<StockProducts>().ToList();
        }
        private void OnItemsChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            RaisePropertyChanged("Count");
            RaisePropertyChanged("Quantity");
            RaisePropertyChanged("CostPrice");
            RaisePropertyChanged("Price");
            RaisePropertyChanged("ItemsView");
        }
        private void TimerElapsed(object obj)
        {
            DispatcherWrapper.Instance.BeginInvoke(DispatcherPriority.Send, () =>
            {
                ItemsView.View.Refresh();
                RaisePropertyChanged("Count");
                RaisePropertyChanged("Quantity");
                RaisePropertyChanged("CostPrice");
                RaisePropertyChanged("Price");
            });
            DisposeTimer();
        }
        private void DisposeTimer()
        {
            if (_timer != null)
            {
                _timer.Dispose();
                _timer = null;
            }
        }

        protected bool Filter(object item)
        {
            var product = item as StockProducts;
            if (product == null) return false;
            return product.HasKey(FilterText);
        }
        private void Update(object o)
        {

            DispatcherWrapper.Instance.Invoke(DispatcherPriority.Send, () =>
            {
                Items.Clear();
                _stocks = SelectItemsManager.SelectStocks(StockManager.GetStocks(), true);
            });

            if (_stocks == null || !_stocks.Any() || IsLoading) return;

            IsLoading = true;
            Items.CollectionChanged -= OnItemsChanged;

            var tooltip = string.Empty;
            foreach (var stockModel in Stocks)
            {
                tooltip += string.IsNullOrEmpty(tooltip) ? "" : ", " + stockModel.FullName;
            }
            Tooltip = string.Format("Պահեստներ ({0})", tooltip);

            _productItems = ProductsManager.GetProductItems();
            _productItems = _productItems.Where(pi => pi.StockId != null && _stocks.Select(s => s.Id).ToList().Contains((short)pi.StockId)).ToList();
            //var items = (from item in _productItems
            //             group item by item.ProductId
            //                 into product
            //             where product != null
            //             select product);

            foreach (var item in _productItems)
            {
                //var product = item.Product;
                //var productOrderModel = product != null ? new ProductOrderModel
                //{
                //    Product = product,
                //    Code = product.Code,
                //    HCDCS = product.HcdCs,
                //    Description = product.Description,
                //    Mu = product.Mu,
                //    Price = product.Price,
                //} :
                //    new ProductOrderModel
                //    {
                //        Product = product,
                //        Code = item.ProductId.ToString(),
                //    };

                //foreach (var stockModel in _stocks)
                //{

                var stockProducts =
                    new StockProducts
                    {
                        Product = item,
                        ProductModel = item.Product,
                        Quantity = item.Quantity,
                        Stock = Stocks.FirstOrDefault(s => s.Id == item.StockId),
                    };
                //}
                DispatcherWrapper.Instance.BeginInvoke(DispatcherPriority.Send, () => { Items.Add(stockProducts); });
            }

            Items.CollectionChanged += OnItemsChanged;

            RaisePropertyChanged("Count");
            RaisePropertyChanged("Quantity");
            RaisePropertyChanged("CostPrice");
            RaisePropertyChanged("Price");
            RaisePropertyChanged("ItemsView");

            IsLoading = false;
        }
        private void OnUpdate(object o)
        {
            var td = new Thread(() => Update(o));
            td.Start();
        }
        private bool CanExport(object o)
        {

            return GetViewItems().Any();
        }
        private bool CanPrint(object o)
        {
            return GetViewItems().Any();
        }
        private void OnExport(object o)
        {
            if (!CanExport(o)) { return; }
            ExcelExportManager.ExportProducts(GetViewItems());
        }

        private void OnPrint(object o)
        {
            var model = (from item in GetViewItems()
                         select
                             new
                             {
                                 Կոդ = item.ProductModel.Code,
                                 ԱՏԳԴ = item.ProductModel.HcdCs,
                                 Անվանում = item.ProductModel.Description,
                                 Չմ = item.ProductModel.Mu,
                                 Քանակ = item.Quantity.ToString("# ##0.###"),
                                 Գին = item.ProductModel != null && item.ProductModel.Price != null ? ((decimal)item.ProductModel.Price).ToString("# ##0.##") : "0",
                                 Գումար = (item.Quantity * (item.ProductModel != null && item.ProductModel.Price != null ? ((decimal)item.ProductModel.Price) : 0)).ToString("# ##0.##"),
                                 Պահեստ = item.Stock.FullName
                             }).ToList();

            var columns = model.Count > 0 ? model.First().GetType().GetProperties() : new PropertyInfo[0];
            var dgCtrl = new DataGrid { AutoGenerateColumns = false };
            foreach (var column in columns.Select(item => new DataGridTextColumn
            {
                Header = item.Name,
                Binding = new Binding(item.Name) { Mode = BindingMode.OneWay }
            }))
            {
                dgCtrl.Columns.Add(column);
            }
            dgCtrl.ItemsSource = model;
            //new UiPrintPreview(dgCtrl).Show();
            var ctrl = new UserControl();
            ctrl.Content = dgCtrl;
            PrintManager.PrintPreview(ctrl, "Print product list", true);
        }

        #endregion

        #region External methods
        #endregion

        #region Commands
        public ICommand UpdateCommand { get { return new RelayCommand(OnUpdate); } }
        public ICommand ExportCommand { get { return new RelayCommand(OnExport, CanExport); } }
        public ICommand PrintCommand { get { return new RelayCommand(OnPrint, CanPrint); } }
        #endregion

    }
}
