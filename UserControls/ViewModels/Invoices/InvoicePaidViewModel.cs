using Ecr.Manager.ViewModels;
using ES.Business.Helpers;
using ES.Business.Managers;
using ES.Common.Helpers;
using ES.Common.Managers;
using ES.Data.Models;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;

namespace UserControls.ViewModels.Invoices
{
    public class InvoicePaidViewModel : ViewModelBase
    {
        private string _compensationsFilePath = $"{PathHelper.GetTempAppPath()}\\Compensations_{ApplicationManager.Member.Id}.xml";
        private Action<bool> _closeCallback;
        private decimal? paidValue;

        private bool isCash;
        private bool isByCheck;
        private bool isDebit;
        private bool isCredit;
        private bool isCompensation;

        public bool IsCash
        {
            get => isCash;
            set
            {
                isCash = value;
                if (value) paidValue = InvoicePaid.Paid;
                RaisePropertyChanged(() => IsCash);
                RaisePropertyChanged(() => PaidValue);
                RaisePropertyChanged(() => PaidDescription);
            }
        }
        public bool IsByCheck
        {
            get => isByCheck;
            set
            {
                isByCheck = value; if (value) paidValue = InvoicePaid.ByCheck;
                RaisePropertyChanged(() => IsByCheck);
                RaisePropertyChanged(() => PaidValue);
                RaisePropertyChanged(() => PaidDescription);
            }
        }
        public bool IsDebit
        {
            get => isDebit;
            set
            {
                isDebit = value; if (value) paidValue = InvoicePaid.ReceivedPrepayment;
                RaisePropertyChanged(() => IsDebit);
                RaisePropertyChanged(() => PaidValue);
                RaisePropertyChanged(() => PaidDescription);
            }
        }
        public bool IsCredit
        {
            get => isCredit;
            set
            {
                isCredit = value; if (value) paidValue = InvoicePaid.AccountsReceivable;
                RaisePropertyChanged(() => IsCredit);
                RaisePropertyChanged(() => PaidValue);
                RaisePropertyChanged(() => PaidDescription);
            }
        }
        public bool IsCompensation
        {
            get => isCompensation;
            set
            {
                isCompensation = value; if (value) paidValue = InvoicePaid.Compensation;
                RaisePropertyChanged(() => IsCompensation);
                RaisePropertyChanged(() => PaidValue);
                RaisePropertyChanged(() => PaidDescription);
            }
        }

        public decimal? PaidValue
        {
            get => paidValue;
            set
            {
                paidValue = value;
                if (IsCash)
                {
                    InvoicePaid.Paid = value;
                }
                else if (IsByCheck)
                {
                    InvoicePaid.ByCheck = value;
                }
                else if (IsCredit)
                {
                    InvoicePaid.AccountsReceivable = value;
                }
                else if (IsDebit)
                {
                    InvoicePaid.ReceivedPrepayment = value;
                }
                else if (IsCompensation)
                {
                    InvoicePaid.Compensation = value;
                    InvoicePaid.CompensationDescription = CompensationDescription;
                }

                RaisePropertyChanged(() => PaidValue);
                RaisePropertyChanged(() => PaidDescription);
            }
        }
        public string PaidDescription
        {
            get
            {
                string description = $"Ընդամենը: {InvoicePaid.Total} \n որից";
                if (InvoicePaid.Paid > 0) description += $"\n Կանխիկ: {InvoicePaid.Paid.Value.ToString("#,#.##")}";
                if (InvoicePaid.ByCheck > 0) description += $"\n Անկանխիկ: {InvoicePaid.ByCheck.Value.ToString("#,#.##")}";
                if (InvoicePaid.ReceivedPrepayment > 0) description += $"\n Դեբետ: {InvoicePaid.ReceivedPrepayment.Value.ToString("#,#.##")}";
                if (InvoicePaid.AccountsReceivable > 0) description += $"\n Կրեդիտ: {InvoicePaid.AccountsReceivable.Value.ToString("#,#.##")}";
                if (InvoicePaid.Compensation > 0) description += $"\n որից փոխհատուցում: {InvoicePaid.Compensation.Value.ToString("#,#.##")}";
                description += $"\n\n Մանր: {InvoicePaid.Change.Value.ToString("#,0.##")}";

                return description;
            }
        }

        public ObservableCollection<string> CompensationDescriptions { get; private set; } = new ObservableCollection<string>();
        public string CompensationDescription { get; set; }
        public InvoicePaid InvoicePaid { get; private set; }
        public bool HasKeyboardFocus { get; set; }

        public ICommand OkButtonCommand { get; private set; }
        public ICommand KeyPadButtonCommand { get; private set; }

        public InvoicePaidViewModel(InvoicePaid invoicePaid, Action<bool> closeCallback)
        {
            InvoicePaid = invoicePaid;
            IsCash = true;
            _closeCallback = closeCallback;
            
            if (_compensationsFilePath != null && System.IO.File.Exists(_compensationsFilePath))
            {
                var compensations = XmlManager.DeserializeListFromXmlFile(_compensationsFilePath);
                foreach (var comp in compensations)
                {
                    CompensationDescriptions.Add(comp);
                }
            }

            InitCommands();
        }

        private void InitCommands()
        {
            OkButtonCommand = new RelayCommand(OnOk);
            KeyPadButtonCommand = new RelayCommand<Key>(OnKeyPadButtonPressed);
        }

        private void OnKeyPadButtonPressed(Key key)
        {
            SetKeyboardFocus();

            switch (key)
            {
                case Key.Delete:
                    PaidValue = null;
                    break;
                default:
                    VirtualKeySimulator.SimulateKeyPress(key);
                    break;
            }
        }

        private void SetKeyboardFocus()
        {
            HasKeyboardFocus = false;
            RaisePropertyChanged(() => HasKeyboardFocus);
            HasKeyboardFocus = true;
            RaisePropertyChanged(() => HasKeyboardFocus);
        }

        private void OnOk(object obj)
        {
            if (!string.IsNullOrEmpty(CompensationDescription) && !CompensationDescriptions.Any(s => s.Equals(CompensationDescription, StringComparison.CurrentCultureIgnoreCase)))
            {
                CompensationDescriptions.Add(CompensationDescription);
            }
            InvoicePaid.CompensationDescription = CompensationDescription;

            var handler = _closeCallback;
            if (handler != null)
            {
                handler(true);
            }

            XmlManager.SerializeListToXmlFile(CompensationDescriptions.ToList(), _compensationsFilePath);
        }
    }
}
