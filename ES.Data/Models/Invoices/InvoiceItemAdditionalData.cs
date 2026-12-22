using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace ES.Data.Models.Invoices
{
    public delegate void OnDataChanged();

    [Serializable]
    public class InvoiceItemAdditionalData
    {

        public event OnDataChanged DataChanged;
        private ObservableCollection<string> _eMarks;
        public ObservableCollection<string> EMarks
        {
            get { return _eMarks; }
            set
            {
                if (_eMarks != null) _eMarks.CollectionChanged -= OnEMarksCollectionChanged;
                _eMarks = value ?? new ObservableCollection<string>();
                _eMarks.CollectionChanged += OnEMarksCollectionChanged;
                OnDataChanged();
            }
        }

        public InvoiceItemAdditionalData()
        {
            EMarks = new ObservableCollection<string>();
        }
        private void OnEMarksCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            OnDataChanged();
        }
        private void OnDataChanged()
        {
            var handler = DataChanged;
            if (handler != null)
            {
                handler();
            }
        }
    }
}
