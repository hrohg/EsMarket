using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using ES.Business.Managers;
using ES.Common.Helpers;
using ES.Common.Managers;
using ES.Common.ViewModels.Base;

namespace UserControls.ViewModels.Invoices
{
    /// <summary>
    /// List of the local invoices that are not saved yet: they can be opened or deleted, one by one or together
    /// </summary>
    public class InvoiceDraftsViewModel : ViewModelBase
    {
        #region Internal fields
        private readonly Func<InvoiceDraft, string> _open;
        private string _message;
        #endregion Internal fields

        #region External properties
        public ObservableCollection<InvoiceDraftItem> Items { get; private set; }

        /// <summary>null: only some of them are selected</summary>
        public bool? IsAllSelected
        {
            get
            {
                var items = Items.Where(s => s.CanSelect).ToList();
                if (!items.Any(s => s.IsSelected)) return false;
                return items.All(s => s.IsSelected) ? true : (bool?)null;
            }
            set
            {
                foreach (var item in Items.Where(s => s.CanSelect)) item.IsSelected = value == true;
            }
        }
        public bool HasItems { get { return Items.Any(); } }
        public string Message { get { return _message; } private set { _message = value; RaisePropertyChanged("Message"); } }
        #endregion External properties

        #region Constructors
        /// <param name="open">Opens the draft. Returns null if it is opened, otherwise the reason why it is not.</param>
        public InvoiceDraftsViewModel(Func<InvoiceDraft, string> open)
        {
            _open = open;
            Items = new ObservableCollection<InvoiceDraftItem>();
            OpenCommand = new RelayCommand(o => Open(GetSelected()), o => GetSelected().Any(s => s.CanOpen));
            OpenItemCommand = new RelayCommand<InvoiceDraftItem>(o => Open(new List<InvoiceDraftItem> { o }), o => o != null && o.CanOpen);
            DeleteCommand = new RelayCommand(o => Delete(GetSelected()), o => InvoiceDraftsManager.CanDiscard && GetSelected().Any());
            CloseCommand = new RelayCommand(OnClosing);
            Load();
        }
        #endregion Constructors

        #region Internal methods
        private void Load()
        {
            foreach (var item in Items) item.PropertyChanged -= OnItemChanged;
            Items.Clear();
            foreach (var draft in InvoiceDraftsManager.GetDrafts())
            {
                var item = new InvoiceDraftItem(draft);
                item.PropertyChanged += OnItemChanged;
                Items.Add(item);
            }
            RaisePropertyChanged("HasItems");
            RaisePropertyChanged("IsAllSelected");
        }

        private void OnItemChanged(object sender, PropertyChangedEventArgs e)
        {
            RaisePropertyChanged("IsAllSelected");
        }

        private List<InvoiceDraftItem> GetSelected()
        {
            return Items.Where(s => s.IsSelected).ToList();
        }

        private void Open(List<InvoiceDraftItem> items)
        {
            var errors = new List<string>();
            foreach (var item in items)
            {
                var error = item.CanOpen ? _open(item.Draft) : item.State;
                if (error != null) errors.Add(string.Format("{0} {1}. {2}", item.Type, item.Number, error));
            }
            if (!errors.Any())
            {
                OnClosing();
                return;
            }
            Load();
            Message = string.Join("\n", errors);
        }

        private void Delete(List<InvoiceDraftItem> items)
        {
            Message = null;
            if (!items.Any()) return;
            var question = items.Count == 1
                ? string.Format("Հեռացնե՞լ ընտրված սևագիրը ({0} {1})։", items[0].Type, items[0].Number)
                : string.Format("Հեռացնե՞լ ընտրված {0} սևագրերը։", items.Count);
            if (MessageManager.ShowMessage(question + "\n\nՀեռացված սևագիրը հնարավոր չէ վերականգնել։", "Սևագրերի հեռացում", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

            var failed = 0;
            foreach (var item in items)
            {
                // It can have been opened in another copy of the program after the list was loaded
                using (var draftLock = InvoiceDraftsManager.TryLock(item.Draft.Id))
                {
                    if (draftLock == null || !InvoiceDraftsManager.Remove(item.Draft.Id)) failed++;
                }
            }
            Load();
            if (failed > 0) Message = string.Format("{0} սևագիր չհեռացվեց, քանի որ բաց է կամ զբաղված։", failed);
        }

        private void OnClosing()
        {
            var handler = ClosingEvent;
            if (handler != null) handler(this, EventArgs.Empty);
        }
        #endregion Internal methods

        #region External methods
        public event EventHandler ClosingEvent;
        #endregion External methods

        #region Commands
        public ICommand OpenCommand { get; private set; }
        public ICommand OpenItemCommand { get; private set; }
        public ICommand DeleteCommand { get; private set; }
        public ICommand CloseCommand { get; private set; }
        #endregion Commands
    }

    public class InvoiceDraftItem : INotifyPropertyChanged
    {
        private bool _isSelected;

        public event PropertyChangedEventHandler PropertyChanged;
        public InvoiceDraft Draft { get; private set; }
        public bool IsSelected
        {
            get { return _isSelected; }
            set
            {
                if (_isSelected == value) return;
                _isSelected = value;
                var handler = PropertyChanged;
                if (handler != null) handler(this, new PropertyChangedEventArgs("IsSelected"));
            }
        }
        /// <summary>A draft that is open can be neither opened again nor deleted</summary>
        public bool CanSelect { get { return !Draft.IsOpen; } }
        public bool CanOpen { get { return !Draft.IsOpen && Draft.Content != null; } }

        public string Type { get; private set; }
        public string Number { get; private set; }
        public string Partner { get; private set; }
        public string Notes { get; private set; }
        public DateTime ModifiedDate { get { return Draft.ModifiedDate; } }
        public int? Count { get; private set; }
        public decimal? Total { get; private set; }
        public string State
        {
            get { return Draft.IsOpen ? "Բաց է" : Draft.Content == null ? "Չի կարդացվում" : null; }
        }

        public InvoiceDraftItem(InvoiceDraft draft)
        {
            Draft = draft;
            Type = "Անհայտ";
            if (draft.Content == null) return;
            var invoice = draft.Content.Invoice;
            Type = GetTypeName((InvoiceType)invoice.InvoiceTypeId);
            Number = invoice.InvoiceNumber;
            Partner = (InvoiceType)invoice.InvoiceTypeId == InvoiceType.PurchaseInvoice ? invoice.ProviderName : invoice.RecipientName;
            Notes = invoice.Notes;
            Count = draft.Content.InvoiceItems.Count;
            Total = draft.Content.InvoiceItems.Sum(s => s.Amount);
        }

        private static string GetTypeName(InvoiceType type)
        {
            switch (type)
            {
                case InvoiceType.PurchaseInvoice:
                    return "Գնում";
                case InvoiceType.SaleInvoice:
                    return "Վաճառք";
                case InvoiceType.ProductOrder:
                    return "Պատվեր";
                case InvoiceType.MoveInvoice:
                    return "Տեղափոխություն";
                case InvoiceType.InventoryWriteOff:
                    return "Դուրսգրում";
                case InvoiceType.ReturnFrom:
                    return "Ետ վերադարձ";
                case InvoiceType.ReturnTo:
                    return "Վերադարձ մատակարարին";
                default:
                    return "Անհայտ";
            }
        }
    }
}
