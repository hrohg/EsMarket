using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Configuration;
using System.Linq;
using System.Windows.Input;
using System.Xml.Serialization;
using ES.Business.ExcelManager;
using ES.Business.Managers;
using ES.Common.Helpers;
using ES.Common.ViewModels.Base;
using ES.Data.Models;
using Shared.Helpers;
using UserControls.Interfaces;

namespace UserControls.ViewModels.Invoices
{
    [Serializable]
    [SettingsSerializeAs(SettingsSerializeAs.Xml)]
    public abstract class InvoiceViewModelBase
        : DocumentViewModel, IInvoiceViewModel
    {
        #region Internal fields
        private ObservableCollection<InvoiceItemsModel> _invoiceItems = new ObservableCollection<InvoiceItemsModel>();
        private readonly List<InvoiceItemsModel> _trackedItems = new List<InvoiceItemsModel>();
        #endregion Internal fields

        #region Internal properties

        protected EsMemberModel Member
        {
            get { return ApplicationManager.Instance.GetMember; }
        }

        protected EsUserModel User
        {
            get { return ApplicationManager.GetEsUser; }
        }

        protected bool IsInvoiceValid
        {
            get { return Invoice != null && InvoiceItems != null && InvoiceItems.Count > 0; }
        }

        #endregion Internal properties

        #region External properties

        #region Invoice

        private InvoiceModel _invoice;

        public InvoiceModel Invoice
        {
            get { return _invoice; }
            set
            {
                if (value == null) return;
                _invoice = value;
                RaisePropertyChanged(() => Invoice);
            }
        }

        public ObservableCollection<InvoiceItemsModel> InvoiceItems
        {
            get { return _invoiceItems; }
            set
            {
                if (ReferenceEquals(_invoiceItems, value)) return;
                if (_invoiceItems != null) _invoiceItems.CollectionChanged -= OnInvoiceItemsChanged;

                UntrackAll();

                _invoiceItems = value;
                if (_invoiceItems != null)
                {
                    _invoiceItems.CollectionChanged += OnInvoiceItemsChanged;
                    foreach (var item in _invoiceItems) TrackItem(item);
                }
                RaisePropertyChanged(() => InvoiceItems);
                RaisePropertyChanged(FilteredInvoiceItemsProperty);
            }
        }

        #endregion Invoice

        #region Filter

        private const string FilteredInvoiceItemsProperty = "FilteredInvoiceItems";

        [XmlIgnore]
        public string Filter { get; set; }

        [XmlIgnore]
        public ObservableCollection<InvoiceItemsModel> FilteredInvoiceItems
        {
            get
            {
                if (InvoiceItems == null) return new ObservableCollection<InvoiceItemsModel>();
                if (string.IsNullOrEmpty(Filter)) return new ObservableCollection<InvoiceItemsModel>(InvoiceItems);
                return new ObservableCollection<InvoiceItemsModel>(InvoiceItems.Where(s => Matches(s.Code) || Matches(s.Description) || s.Price.ToString().Contains(Filter)));
            }
        }
        private bool Matches(string value)
        {
            return value != null && value.IndexOf(Filter, StringComparison.OrdinalIgnoreCase) >= 0;
        }
        #endregion Filter

        #region Stocks

        protected List<StockModel> FromStocks { get; set; }
        private StockModel _fromStock;

        public virtual StockModel FromStock
        {
            get { return _fromStock; }
            set
            {
                _fromStock = value;
                Invoice.FromStockId = value != null ? value.Id : (short?)null;
                //Invoice.ProviderName = value != null ? value.FullName : string.Empty;
                if (value != null) FromStocks = new List<StockModel> { value };
                RaisePropertyChanged(() => FromStock);
                RaisePropertyChanged(() => Description);
                IsModified = true;
            }
        }

        private StockModel _toStock;

        public virtual StockModel ToStock
        {
            get { return _toStock; }
            set
            {
                _toStock = value;
                Invoice.ToStockId = value != null ? value.Id : (short?)null;
                //Invoice.RecipientName = value != null ? value.FullName : string.Empty;
                RaisePropertyChanged(() => ToStock);
                RaisePropertyChanged(() => Description);
                IsModified = true;
            }
        }

        #endregion Stocks

        #region Partner

        private PartnerModel _partner;

        public PartnerModel Partner
        {
            get { return _partner; }
            set
            {
                _partner = value;
                OnPartnerChanged();
            }
        }
        public bool HasPartnerPrepayment
        {
            get
            {
                if (Partner == null || Invoice == null) return false;
                switch ((InvoiceType)Invoice.InvoiceTypeId)
                {
                    case InvoiceType.PurchaseInvoice:
                        break;
                    case InvoiceType.SaleInvoice:
                        return Partner.Credit > 0;
                        break;
                    case InvoiceType.ProductOrder:
                        break;
                    case InvoiceType.MoveInvoice:
                        break;
                    case InvoiceType.InventoryWriteOff:
                        break;
                    case InvoiceType.ReturnFrom:
                        break;
                    case InvoiceType.ReturnTo:
                        break;
                    default:
                        break;
                }
                return false;
            }
        }
        public bool AllowAccountsReceivable
        {
            get 
            {
                if (Partner == null || Invoice == null) return false;
                switch ((InvoiceType)Invoice.InvoiceTypeId)
                {
                    case InvoiceType.PurchaseInvoice:
                        break;
                    case InvoiceType.SaleInvoice:
                        return Partner.MaxDebit > Partner.Debit;
                        break;
                    case InvoiceType.ProductOrder:
                        break;
                    case InvoiceType.MoveInvoice:
                        break;
                    case InvoiceType.InventoryWriteOff:
                        break;
                    case InvoiceType.ReturnFrom:
                        break;
                    case InvoiceType.ReturnTo:
                        break;
                    default:
                        break;
                }
                return false;
            }
        }
        public virtual bool AllowCashReceivable
        {
            get
            {
                return true;
            }
        }
        public virtual bool AllowByCheckReceivable
        {
            get
            {
                return true;
            }
        }
        protected virtual void OnPartnerChanged()
        {
            var partnerId = Partner != null ? Partner.Id : (Guid?)null;
            if (partnerId != Invoice.PartnerId)
            {
                Invoice.PartnerId = partnerId;
                if (InvoiceItems.Any()) IsModified = true;
            }

            RaisePropertyChanged(() => Partner);
            RaisePropertyChanged(() => HasPartnerPrepayment);

            RaisePropertyChanged(() => AllowCashReceivable);
            RaisePropertyChanged(() => AllowByCheckReceivable);
            RaisePropertyChanged(() => AllowAccountsReceivable);
        }
        #endregion Partner

        #endregion External properties

        public override string Description
        {
            get
            {
                return Title; //string.Format("Տեղափոխման ապրանքագիր ({0} -> {1})", FromStock != null ? FromStock.Name : string.Empty, ToStock != null ? ToStock.Name : string.Empty);
            }
        }

        #region Constructors

        public InvoiceViewModelBase()
        {
            Initialize();
        }

        public InvoiceViewModelBase(Guid id)
        {
            _invoice = InvoicesManager.GetInvoice(id);
            Initialize();
        }

        #endregion Constructors

        #region Internal methods

        private void Initialize()
        {
            Title = "Ապրանքագիր";

            InvoiceItems.CollectionChanged -= OnInvoiceItemsChanged; // added: no double subscribe
            InvoiceItems.CollectionChanged += OnInvoiceItemsChanged;

            if (Invoice == null)
            {
                Invoice = new InvoiceModel(ApplicationManager.GetEsUser, ApplicationManager.Instance.GetMember);
            }
            else
            {
                LoadInvoice();
            }
            PrintInvoiceCommand = new RelayCommand<PrintModeEnum>(OnPrintInvoice, CanPrintInvoice);
            PrintPriceTagCommand = new RelayCommand<PrintModeEnum>(OnPrintPriceTag, CanPrintPriceTag);
            ExportInvoiceCommand = new RelayCommand<ExportImportEnum>(OnExportInvoice, CanExportInvoice);
        }

        protected virtual void OnInvoiceItemsChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.Action == NotifyCollectionChangedAction.Reset)
            {
                UntrackAll();
                foreach (var item in InvoiceItems) TrackItem(item);
            }
            else
            {
                if (e.OldItems != null) foreach (InvoiceItemsModel item in e.OldItems) UntrackItem(item);
                if (e.NewItems != null) foreach (InvoiceItemsModel item in e.NewItems) TrackItem(item);
            }
            OnInvoiceItemsPropertyChanged(null, null);
        }

        private void OnInvoiceItemsChanged(InvoiceItemsModel invoiceItem)
        {
            IsModified = true;
            RaisePropertyChanged(FilteredInvoiceItemsProperty);
        }
        protected virtual void OnInvoiceItemsPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            IsModified = true;
            RaisePropertyChanged(FilteredInvoiceItemsProperty);
        }

        protected void LoadInvoice()
        {
            FromStock = _invoice.FromStockId != null ? StockManager.GetStock(_invoice.FromStockId) : null;
            ToStock = _invoice.ToStockId != null ? StockManager.GetStock(_invoice.ToStockId) : null;
            Partner = Invoice.Partner ?? PartnersManager.GetPartner(Invoice.PartnerId);

            InvoiceItems.Clear();
            var invoiceItems = InvoicesManager.GetInvoiceItems(Invoice.Id).OrderBy(s => s.DisplayOrder);
            foreach (var invoiceItem in invoiceItems)
            {
                LoadInvoiceItem(invoiceItem);
            }
            IsModified = false;
        }
        protected virtual void LoadInvoiceItem(InvoiceItemsModel invoiceItem)
        {
            InvoiceItems.Add(invoiceItem);
        }

        private void TrackItem(InvoiceItemsModel item)
        {
            if (item == null) return;
            item.InvoiceItemChanged -= OnInvoiceItemsChanged;
            item.InvoiceItemChanged += OnInvoiceItemsChanged;

            item.PropertyChanged -= OnInvoiceItemsPropertyChanged;
            item.PropertyChanged += OnInvoiceItemsPropertyChanged;

            _trackedItems.Add(item);
        }        

        private void UntrackItem(InvoiceItemsModel item)
        {
            if (item == null) return;
            item.PropertyChanged -= OnInvoiceItemsPropertyChanged;
            _trackedItems.Remove(item);
        }

        private void UntrackAll()
        {
            foreach (var item in _trackedItems) item.PropertyChanged -= OnInvoiceItemsPropertyChanged;
            _trackedItems.Clear();
        }
        #endregion Internal methods

        #region External methods

        #endregion External methods

        #region Command methods

        #region Print invoice

        protected virtual bool CanPrintInvoice(PrintModeEnum printSize)
        {
            return IsInvoiceValid;
        }

        protected virtual void OnPrintInvoice(PrintModeEnum printSize)
        {
            //if (!CanPrintInvoice(printSize)) { return; }
            //var list = CollectionViewSource.GetDefaultView(InvoiceItems).Cast<InvoiceItemsModel>().ToList();
            //var ctrl = new InvoicePreview(new ReceiptTicketViewModel(new ResponseReceiptModel()));
            //PrintManager.PrintPreview(ctrl, "Print invoice", true);
            //PrintManager.PrintOnActivePrinter(new ReceiptTicketSmall(new ReceiptTicketViewModel(new ResponceReceiptModel()){Invocie = Invoice, InvoiceItems = InvoiceItems.ToList(), InvoicePaid = InvoicePaid}), ApplicationManager.ActivePrinter);

        }

        protected virtual bool CanPrintPriceTag(PrintModeEnum obj)
        {
            return false;
        }

        protected virtual void OnPrintPriceTag(PrintModeEnum obj)
        {

        }

        protected void SetDefaultPartner(PartnerModel partner)
        {
            Invoice.PartnerId = partner != null ? partner.Id : (Guid?)null;
            Invoice.Partner = _partner = partner;
        }
        #endregion



        #region Export

        protected virtual bool CanExportInvoice(ExportImportEnum exportTo)
        {
            return IsInvoiceValid;
        }

        protected virtual void OnExportInvoice(ExportImportEnum exportTo)
        {
            switch (exportTo)
            {
                case ExportImportEnum.AccDocXml:
                    break;
                case ExportImportEnum.Xml:
                    InvoicesManager.ExportInvoiceToXml(Invoice, InvoiceItems.ToList());
                    break;
                case ExportImportEnum.Excel:
                    ExcelExportManager.ExportInvoice(Invoice, InvoiceItems);
                    break;
                default:
                    throw new ArgumentOutOfRangeException("exportTo", exportTo, null);
            }

        }

        #endregion Export

        #endregion Command methods

        #region Commands

        [XmlIgnore]
        public ICommand PrintInvoiceCommand { get; private set; }
        [XmlIgnore]
        public ICommand PrintPriceTagCommand { get; private set; }
        [XmlIgnore]
        public ICommand ExportInvoiceCommand { get; private set; }

        #endregion Commands
    }

}
