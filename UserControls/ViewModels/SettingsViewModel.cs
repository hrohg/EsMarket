using CashReg.Helper;
using CashReg.Interfaces;
using ES.Business.Helpers;
using ES.Business.Managers;
using ES.Common.Enumerations;
using ES.Common.Helpers;
using ES.Common.Managers;
using ES.Common.Models;
using ES.Common.Utilits;
using ES.Common.ViewModels.Base;
using ES.Data.Models;
using Shared.Helpers;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Management;
using System.Threading;
using System.Windows;
using System.Windows.Input;
using System.Xml.Serialization;
using UserControls.Helpers;
using static ES.Business.Helpers.ItemsForChoose;

namespace UserControls.ViewModels
{
    public class SettingsViewModel : DocumentViewModel
    {
        #region Internal properties

        #region Settings
        private SettingsContainer _settings;
        private SettingsContainer Settings
        {
            get
            {
                return _settings ?? (_settings = new SettingsContainer());
            }
        }

        #endregion Settings

        #endregion Internal properties
        private List<ItemsForChoose> _secondaryScreens;

        #region External properties

        #region IsInProgress
        private bool _isInProgress;
        public bool IsInProgress
        {
            get { return _isInProgress; }
            set { if (_isInProgress == value) return; _isInProgress = value; RaisePropertyChanged("IsInProgress"); }
        }
        #endregion IsIngrogress

        public bool HasBankAccounts { get { return ApplicationManager.CashManager.GetBankAccounts.Any(); } }

        #region Member settings

        #region General

        #region Barcode printer
        private List<ItemsForChoose> _lablePrinters;
        public List<ItemsForChoose> LablePrinters
        {
            get { return _lablePrinters ?? new List<ItemsForChoose>(); }
            set
            {
                _lablePrinters = value;
            }
        }
        #endregion Barcode printers

        #region Is work in offline mode
        public bool LocalMode { get { return _settings.MemberSettings.IsOfflineMode; } set { _settings.MemberSettings.IsOfflineMode = value; RaisePropertyChanged("OfflineMode"); } }
        #endregion Is work in offline mode

        #region Serial ports

        private List<ItemsForChoose> _cashDeskPrinters;
        public List<ItemsForChoose> CashDeskPrinters
        {
            get
            {
                return _cashDeskPrinters ?? (_cashDeskPrinters = new List<ItemsForChoose>());
            }
            set { _cashDeskPrinters = value; }
        }

        public List<string> ActiveSerialPorts
        {
            get
            {
                var serialPorts = new List<string>() { "" };
                
                var portNames = SerialPort.GetPortNames().ToList();                
                serialPorts.AddRange(portNames);

                //if (!portNames.Any())
                //{
                //    ScannerPort = string.Empty;
                //}

                return serialPorts;
            }
        }
        public string ScannerPort
        {
            get { return _settings.MemberSettings.ScannerPort; }
            set
            {
                _settings.MemberSettings.ScannerPort = value;
                RaisePropertyChanged(() => ScannerPort);
            }
        }
        public string CashDeskPort
        {
            get { return _settings.MemberSettings.CashDeskPort; }
            set
            {
                _settings.MemberSettings.CashDeskPort = value;
                RaisePropertyChanged(() => CashDeskPort);
            }
        }
        #endregion Serial ports

        public bool EnableAI
        {
            get
            {
                return false;
            }
            set
            {
                if (value == true)
                    MessageBox.Show("Ողջու՛յն, Ես Էմին եմ: \nԻնձ ակտիվացնելու համար հարկավոր է բաժանորդագրվել:", "Հաղորդագրություն Էմիից", MessageBoxButton.OK, MessageBoxImage.Asterisk);
            }
        }

        public bool NotifyAboutIncomingInvoices { get { return _settings.MemberSettings.NotifyAboutIncomingInvoices; } set { _settings.MemberSettings.NotifyAboutIncomingInvoices = value; RaisePropertyChanged("NotifyAboutIncomingInvoices"); } }
        public bool UseUnicCode { get { return _settings.MemberSettings.UseUnicCode; } set { _settings.MemberSettings.UseUnicCode = value; RaisePropertyChanged("UseShortCode"); } }

        #region Font size
        public List<KeyValuePair<ApplicationFontSize, string>> FontSizes
        {
            get
            {
                return new List<KeyValuePair<ApplicationFontSize, string>>
                {
                    new KeyValuePair<ApplicationFontSize, string>(ApplicationFontSize.Small, "Փոքր"),
                    new KeyValuePair<ApplicationFontSize, string>(ApplicationFontSize.Standard, "Ստանդարտ"),
                    new KeyValuePair<ApplicationFontSize, string>(ApplicationFontSize.Large, "Մեծ")
                };
            }
        }
        public ApplicationFontSize FontSize { get { return _settings.MemberSettings.FontSize; } set { _settings.MemberSettings.FontSize = value; RaisePropertyChanged("FontSize"); } }
        #endregion Font size

        #region Brunch settings
        public ObservableCollection<BranchModel> Branches { get; set; }

        public BranchModel SelectedBranch
        {
            get { return _selectedBranch ?? (_selectedBranch = new BranchModel(ApplicationManager.Member.Id)); }
            set { _selectedBranch = value; RaisePropertyChanged("SelectedBranch"); }
        }
        public BranchModel BranchSettings
        {
            get
            {
                BranchModel branchModel = Settings.MemberSettings.BranchSettings;
                if (branchModel != null && branchModel.BankAccount == null) branchModel.BankAccount = new EsMarket.SharedData.Models.BankAccount();
                return branchModel;
            }
        }
        #endregion Brunch settings
        #endregion General

        #region Sale

        #region Sale stocks
        private List<ItemsForChoose> _saleStocks;
        public List<ItemsForChoose> SaleStocks
        {
            get
            {
                return _saleStocks ?? (_saleStocks = ApplicationManager.CashManager.GetStocks.Select(s => new ItemsForChoose { Data = s.Name, Value = s.Id, IsChecked = (Settings.MemberSettings.ActiveSaleStocks.Contains(s.Id)) }).ToList());
            }
        }
        #endregion Sale stocks

        #region Sale cash desks
        private List<ItemsForChoose> _saleCashDesks;
        public List<ItemsForChoose> SaleCashDesks
        {
            get { return _saleCashDesks ?? (_saleCashDesks = ApplicationManager.CashManager.GetCashDesk.Select(s => new ItemsForChoose { Data = s.Name, Value = s.Id, IsChecked = (Settings.MemberSettings.SaleCashDesks.Contains(s.Id)) }).ToList()); }
        }
        #endregion Sale cash desks

        #region Sale bank accounts
        private List<ItemsForChoose> _saleBankAccounts;
        public List<ItemsForChoose> SaleBankAccounts
        {
            get { return _saleBankAccounts ?? (_saleBankAccounts = ApplicationManager.CashManager.GetBankAccounts.Select(s => new ItemsForChoose { Data = s.Name, Value = s.Id, IsChecked = (Settings.MemberSettings.SaleBankAccounts.Contains(s.Id)) }).ToList()); }
        }
        #endregion Sale bank accounts

        #region Sale printer
        private List<ItemsForChoose> _salePrinters;
        public List<ItemsForChoose> SalePrinters
        {
            get
            {
                return _salePrinters ?? (_salePrinters = new List<ItemsForChoose>());
            }
            set { _salePrinters = value; }
        }
        #endregion Sale printer

        public bool SaleBySingle { get { return Settings.MemberSettings.SaleBySingle; } set { Settings.MemberSettings.SaleBySingle = value; RaisePropertyChanged("SaleBySingle"); } }
        public bool IsPrintSaleTicket { get { return Settings.MemberSettings.IsPrintSaleTicket; } set { Settings.MemberSettings.IsPrintSaleTicket = value; RaisePropertyChanged("IsPrintSaleTicket"); } }

        public List<ItemsForChoose> SecondaryScreens
        {
            get
            {
                if (_secondaryScreens == null || _secondaryScreens.Count == 0)
                {
                    OnChecked onCheckedCallback = (e) =>
                    {
                        if (_secondaryScreens != null)
                            Settings.MemberSettings.SecondaryScreenName = _secondaryScreens.Where(ss => ss.IsChecked).Select(ss => (string)ss.Value).SingleOrDefault();
                    };

                    List<MonitorInfo> secondaryMonitors = ScreenUtilits.GetSecondaryScreens();
                    _secondaryScreens = secondaryMonitors.Select(s =>
                                                                    new ItemsForChoose(onCheckedCallback)
                                                                    {
                                                                        Data = s,
                                                                        IsChecked = s.DisplayName == Settings.MemberSettings.SecondaryScreenName,
                                                                        Value = s.DisplayName
                                                                    }).ToList();
                }
                return _secondaryScreens;
            }
        }
        public bool HasSecondaryScreen => SecondaryScreens.Count > 0;

        [XmlIgnore]
        public bool IsEcrActivated { get { return Settings.MemberSettings.IsEcrActivated; } set { Settings.MemberSettings.IsEcrActivated = value; RaisePropertyChanged("IsEcrActivated"); } }

        /// <summary>Receipt header, footer and logo: common for all ECRs, sent to the selected ECR on save</summary>
        [XmlIgnore]
        public List<EcrReceiptLine> EcrReceiptHeaders { get { return Settings.MemberSettings.EcrReceiptHeaders; } }
        [XmlIgnore]
        public List<EcrReceiptLine> EcrReceiptFooters { get { return Settings.MemberSettings.EcrReceiptFooters; } }
        [XmlIgnore]
        public string EcrReceiptLogoPath
        {
            get { return Settings.MemberSettings.EcrReceiptLogoPath; }
            set { Settings.MemberSettings.EcrReceiptLogoPath = value; RaisePropertyChanged("EcrReceiptLogoPath"); }
        }

        /// <summary>ECR log on/off; applied after the settings are saved.</summary>
        [XmlIgnore]
        public bool IsEcrLogEnabled { get { return Settings.MemberSettings.IsEcrLogEnabled; } set { Settings.MemberSettings.IsEcrLogEnabled = value; RaisePropertyChanged("IsEcrLogEnabled"); } }

        private string _invalidEcrLogDirectory;
        private string _ecrLogDirectoryError;

        /// <summary>
        /// Folder of the ECR log files. A wrong path stays in the text box with <see cref="EcrLogDirectoryError"/> and is not
        /// taken into the settings; an empty text returns to the default folder.
        /// </summary>
        [XmlIgnore]
        public string EcrLogDirectory
        {
            get
            {
                if (_invalidEcrLogDirectory != null) return _invalidEcrLogDirectory;
                return string.IsNullOrEmpty(Settings.MemberSettings.EcrLogDirectory) ? EcrManager.DefaultEcrLogDirectory : Settings.MemberSettings.EcrLogDirectory;
            }
            set
            {
                string directory = null;
                var error = string.IsNullOrWhiteSpace(value) ? null : EcrManager.CheckLogDirectory(value, out directory);
                _invalidEcrLogDirectory = error != null ? value : null;
                if (error == null)
                    Settings.MemberSettings.EcrLogDirectory = string.Equals(directory, EcrManager.DefaultEcrLogDirectory, StringComparison.OrdinalIgnoreCase) ? null : directory;
                EcrLogDirectoryError = error;
                RaisePropertyChanged("EcrLogDirectory");
            }
        }

        [XmlIgnore]
        public string EcrLogDirectoryError
        {
            get { return _ecrLogDirectoryError; }
            private set { _ecrLogDirectoryError = value; RaisePropertyChanged("EcrLogDirectoryError"); }
        }

        #endregion Sale

        #region Purchase

        #region Purchase strocks
        private List<ItemsForChoose> _purchaseStocks;
        public List<ItemsForChoose> PurchaseStocks
        {
            get
            {
                return _purchaseStocks ?? (_purchaseStocks = ApplicationManager.CashManager.GetStocks.Select(s => new ItemsForChoose { Data = s.Name, Value = s.Id, IsChecked = (Settings.MemberSettings.ActivePurchaseStocks.Contains(s.Id)) }).ToList());
            }
        }
        #endregion Purchase stocks

        #region Purchase cash desks
        private List<ItemsForChoose> _purchaseCashDesks;
        public List<ItemsForChoose> PurchaseCashDesks
        {
            get { return _purchaseCashDesks ?? (_purchaseCashDesks = ApplicationManager.CashManager.GetCashDesk.Select(s => new ItemsForChoose { Data = s.Name, Value = s.Id, IsChecked = (Settings.MemberSettings.PurchaseCashDesks.Contains(s.Id)) }).ToList()); }
        }
        #endregion Purchase cash desks

        #region Purchase bank accounts
        private List<ItemsForChoose> _purchaseBankAccounts;
        public List<ItemsForChoose> PurchaseBankAccounts
        {
            get { return _purchaseBankAccounts ?? (_purchaseBankAccounts = ApplicationManager.CashManager.GetBankAccounts.Select(s => new ItemsForChoose { Data = s.Name, Value = s.Id, IsChecked = (Settings.MemberSettings.PurchaseBankAccounts.Contains(s.Id)) }).ToList()); }
        }
        #endregion Purchase bank accounts

        public bool PurchaseBySingle { get { return Settings.MemberSettings.PurchaseBySingle; } set { Settings.MemberSettings.PurchaseBySingle = value; RaisePropertyChanged("PurchaseBySingle"); } }
        public bool IsPrintPurchaseInvoice
        {
            get { return Settings.MemberSettings.IsPrintPurchaseInvoice; }
            set
            {
                Settings.MemberSettings.IsPrintPurchaseInvoice = value; RaisePropertyChanged("IsPrintPurchaseInvoice");
            }
        }
        #endregion Purchase

        #region ECR settings
        public List<IEcrDepartment> EcrDepartments { get; private set; }

        public ObservableCollection<EcrConfig> EcrSettings
        {
            get
            {
                return new ObservableCollection<EcrConfig>(Settings.MemberSettings.EcrConfigs);
            }
        }

        private EcrConfig _selectedEcr;
        private bool _isEcrEditing;
        private bool _isEcrListRefreshing;
        private byte[] _ecrDataBeforeEditing;

        /// <summary>The ECR selected in the list; null: nothing is selected or a new one is being created</summary>
        [XmlIgnore]
        public EcrConfig SelectedEcr
        {
            get { return _selectedEcr; }
            set
            {
                if (_isEcrListRefreshing || value == _selectedEcr) return;
                CompleteEcrEditing();
                ShowEcr(value);
            }
        }

        /// <summary>
        /// The form works with a copy of the ECR (or with a new one) and is enabled. The changes get into the list with
        /// the button of the form.
        /// </summary>
        [XmlIgnore]
        public bool IsEcrEditing
        {
            get { return _isEcrEditing; }
            private set { _isEcrEditing = value; RaisePropertyChanged("IsEcrEditing"); }
        }

        public string ApplyEcrButtonContent { get { return SelectedEcr != null ? "Խմբագրել" : "Ստեղծել"; } }

        private bool HasEcrChanges { get { return IsEcrEditing && !SelectedEcrSettings.GetData().SequenceEqual(_ecrDataBeforeEditing); } }
        private bool CanApplyEcr { get { return IsEcrEditing && HasAddress(SelectedEcrSettings); } }

        /// <summary>Shows the ECR of the list in the form, read only</summary>
        private void ShowEcr(EcrConfig ecr)
        {
            IsEcrEditing = false;
            _selectedEcr = ecr;
            RaisePropertyChanged("SelectedEcr");
            RaisePropertyChanged("ApplyEcrButtonContent");
            SelectedEcrSettings = ecr ?? new EcrConfig();
        }

        private void StartEcrEditing(EcrConfig copy)
        {
            // The getter creates the cashier when there is none: that is not a change made by the user
            var cashier = copy.EcrCashier;
            _ecrDataBeforeEditing = copy.GetData();
            SelectedEcrSettings = copy;
            IsEcrEditing = true;
        }

        /// <summary>Continues the editing after the settings were reloaded</summary>
        /// <param name="edited"></param>
        /// <param name="index">Index in the list; -1: a new ECR</param>
        private void ResumeEcrEditing(EcrConfig edited, int index)
        {
            var ecrs = Settings.MemberSettings.EcrConfigs;
            var dataBeforeEditing = _ecrDataBeforeEditing;
            ShowEcr(index >= 0 && index < ecrs.Count ? ecrs[index] : null);
            StartEcrEditing(edited);
            _ecrDataBeforeEditing = dataBeforeEditing;
            MessageManager.OnMessage("Խմբագրվող ՀԴՄ-ի տվյալները չեն պահվել, քանի որ սերվերի IP-ն կամ Port-ը լրացված չէ:", MessageTypeEnum.Warning);
        }

        /// <summary>Puts the edited data into the list</summary>
        private void ApplyEcr()
        {
            var edited = SelectedEcrSettings;
            if (edited.IsDefault)
                foreach (var ecr in Settings.MemberSettings.EcrConfigs.Where(s => s != SelectedEcr)) ecr.IsDefault = false;
            if (SelectedEcr != null)
            {
                SelectedEcr.CopyFrom(edited);
                ShowEcr(SelectedEcr);
                return;
            }
            Settings.MemberSettings.EcrConfigs.Add(edited);
            RefreshEcrList();
            ShowEcr(edited);
        }

        /// <summary>Before the form shows another ECR: asks what to do with changes that are not in the list yet</summary>
        private void CompleteEcrEditing()
        {
            if (!HasEcrChanges) return;
            if (!CanApplyEcr)
            {
                MessageManager.OnMessage("ՀԴՄ կարգաբերումների փոփոխությունները չեղարկվել են, քանի որ սերվերի IP-ն կամ Port-ը լրացված չէ:", MessageTypeEnum.Warning);
                return;
            }
            if (MessageBox.Show(string.Format("ՀԴՄ ({0}) կարգաբերումները փոփոխվել են: Պահպանե՞լ փոփոխությունները:", SelectedEcrSettings.Ip), "ՀԴՄ կարգաբերումներ",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes) ApplyEcr();
        }

        private void RefreshEcrList()
        {
            // The list control drops its selection when it gets a new list
            _isEcrListRefreshing = true;
            try { RaisePropertyChanged("EcrSettings"); }
            finally { _isEcrListRefreshing = false; }
        }

        /// <summary>Port of the ECR in the form; an emptied text box clears it (an int property would keep the old value)</summary>
        [XmlIgnore]
        public int? EcrPort
        {
            get { return SelectedEcrSettings.Port > 0 ? SelectedEcrSettings.Port : (int?)null; }
            set { SelectedEcrSettings.Port = value ?? 0; RaisePropertyChanged("EcrPort"); }
        }

        /// <summary>Operator number of the ECR in the form; 0 (not set) is shown as an empty text box</summary>
        [XmlIgnore]
        public int? EcrOperator
        {
            get { return SelectedEcrSettings.EcrCashier.Cashier > 0 ? SelectedEcrSettings.EcrCashier.Cashier : (int?)null; }
            set { SelectedEcrSettings.EcrCashier.Cashier = value ?? 0; RaisePropertyChanged("EcrOperator"); RaisePropertyChanged("HasEcrOperator"); }
        }

        [XmlIgnore]
        public string EcrOperatorPin
        {
            get { return SelectedEcrSettings.EcrCashier.Pin; }
            set { SelectedEcrSettings.EcrCashier.Pin = value; RaisePropertyChanged("EcrOperatorPin"); RaisePropertyChanged("HasEcrOperator"); }
        }

        /// <summary>The operator and the PIN are filled in: the fields that depend on them can be edited</summary>
        public bool HasEcrOperator { get { return HasOperator(SelectedEcrSettings); } }

        /// <summary>The ECR shown in the form: of the list, or its copy while editing</summary>
        public EcrConfig SelectedEcrSettings
        {
            get { return _selectedEcrSettings ?? (_selectedEcrSettings = new EcrConfig()); }
            set
            {
                _selectedEcrSettings = value; RaisePropertyChanged("SelectedEcrSettings");
                RaisePropertyChanged("EcrPort");
                RaisePropertyChanged("EcrOperator");
                RaisePropertyChanged("EcrOperatorPin");
                RaisePropertyChanged("HasEcrOperator");
                RaisePropertyChanged("OnExecuteEcrAction");
                RaisePropertyChanged("ManageButtonContent");
            }
        }

        public bool IsSelectedBranchDefault
        {
            get
            {
                return SelectedEcrSettings.IsDefault;
            }
            set
            {
                if (value && EcrSettings.Any(s => s == SelectedEcrSettings))
                {
                    foreach (var ecrSetting in EcrSettings)
                    {
                        ecrSetting.IsDefault = false;
                    }
                }
                SelectedEcrSettings.IsDefault = value;
            }
        }

        //public string EcrSettingsIp
        //{
        //    get { return SelectedEcrSettings.Ip; }
        //    set
        //    {
        //        SelectedEcrSettings.Ip = value;
        //        RaisePropertyChanged("EcrSettingsIp");
        //        RaisePropertyChanged("ExecuteEcrActionCommand");
        //    }
        //}
        //public int? EcrSettingsPort
        //{
        //    get { return EcrSettings.Port>0?EcrSettings.Port:(int?)null; }
        //    set
        //    {
        //        EcrSettings.Port = value??0;
        //        RaisePropertyChanged("EcrSettingsPort");
        //        RaisePropertyChanged("ExecuteEcrActionCommand");
        //    }
        //}
        //public int EcrCashier
        //{
        //    get { return EcrSettings.EcrCashier.Cashier; }
        //    set
        //    {
        //        EcrSettings.EcrCashier.Cashier = value;
        //        RaisePropertyChanged("EcrCashier");
        //        RaisePropertyChanged("ExecuteEcrActionCommand");
        //    }
        //}
        //public string EcrCashierPin
        //{
        //    get { return EcrSettings.EcrCashier.Pin; }
        //    set
        //    {
        //        EcrSettings.EcrCashier.Pin = value;
        //        RaisePropertyChanged("EcrCashierPin");
        //        RaisePropertyChanged("ExecuteEcrActionCommand");
        //    }
        //}
        public bool CanActivateEcr
        {
            get
            {
                var canActivateEcr = EcrSettings != null && !string.IsNullOrEmpty(SelectedEcrSettings.Ip) && SelectedEcrSettings.Port > 0 &&
                       !string.IsNullOrEmpty(SelectedEcrSettings.Password) &&
                       SelectedEcrSettings.EcrCashier != null && SelectedEcrSettings.EcrCashier.Cashier > 0 && !string.IsNullOrEmpty(SelectedEcrSettings.EcrCashier.Pin) &&
                       SelectedEcrSettings.CashierDepartment != null;
                if (!canActivateEcr && EcrSettings != null)
                {
                    SelectedEcrSettings.IsActive = false;
                    RaisePropertyChanged("IsEcrActive");

                }
                return canActivateEcr;
            }
        }
        #endregion ECR settings

        #region Server tab
        public DataServer Server { get; set; }
        #endregion Server tab
        #endregion Member Settings

        #region General settings


        #endregion Destop settings

        #region Ecr settings

        public string ManageButtonContent { get { return EcrSettings.Any(s => s == SelectedEcrSettings) ? "Հեռացնել" : "Ավելացնել"; } }
        #endregion Ecr settings

        #region Member settings

        #endregion MemberSettings

        #region Branch Properties
        public bool IsLocalBranch { get { return BranchSettings != null && BranchSettings.Id == SelectedBranch.Id; } }
        public string SetAsLocalBranchButtonText { get { return IsLocalBranch ? "Ակտիվ" : "Պասիվ"; } }
        #endregion Branch properties

        public ServerSettings ServerSettings { get; set; }

        #endregion External properties

        #region Constructors
        public SettingsViewModel()
        {
            Initialize();
        }
        #endregion Constructors

        #region Internal methods

        private void Initialize()
        {
            Title = "Կարգաբերումներ";
            EcrDepartments = CashReg.Helper.Enumerations.GetEcrDepartments();
            LoadProperties();

            BrowseBackupPathCommand = new RelayCommand(OnBrowseBackupPath);
            BackupCommand = new RelayCommand(OnBackup, CanBackup);
        }
        #region Settings
        #endregion
        private void LoadProperties()
        {
            Settings.MemberSettings = MemberSettings.GetSettings(ApplicationManager.Member.Id);


            Branches = new ObservableCollection<BranchModel>(BranchManager.GetBranches());
            //Branches.SingleOrDefault(s=>s.Id == Settings.MemberSettings.BranchId);

            //Ecr Settings
            //var ecrConfig = ConfigSettings.GetEcrConfig();
            //EcrModel = ApplicationManager.Settings.MemberSettings.EcrModel; //ecrConfig ?? new EcrConfig();
            //EcrSettings.IsActive = ecrConfig != null && ecrConfig.IsActive ApplicationManager.Settings.MemberSettings.IsEcrActivated;
            //Printers                       

            LablePrinters = new List<ItemsForChoose>();
            SalePrinters = new List<ItemsForChoose>();
            CashDeskPrinters = new List<ItemsForChoose>();

            try
            {
                var printerQuery = new ManagementObjectSearcher("SELECT * from Win32_Printer");
                foreach (var printer in printerQuery.Get())
                {
                    var name = printer.GetPropertyValue("Name");
                    var status = printer.GetPropertyValue("Status");
                    var isDefault = printer.GetPropertyValue("Default");
                    //var isNetworkPrinter = printer.GetPropertyValue("Network");
                    SalePrinters.Add(new ItemsForChoose
                    {
                        Data = string.Format("{0} Status:{1}{2}", name, status, isDefault is bool && (bool)isDefault ? " (Default)" : ""),
                        Value = name,
                        IsChecked = string.Equals(name, Settings.MemberSettings.ActiveSalePrinter)
                    });
                    CashDeskPrinters.Add(new ItemsForChoose
                    {
                        Data = string.Format("{0} Status:{1}{2}", name, status, isDefault is bool && (bool)isDefault ? " (Default)" : ""),
                        Value = name,
                        IsChecked = string.Equals(name, Settings.MemberSettings.ActiveCashDeskPrinter)
                    });
                    LablePrinters.Add(new ItemsForChoose
                    {
                        Data = string.Format("{0} Status:{1}{2}", name, status, isDefault is bool && (bool)isDefault ? " (Default)" : ""),
                        Value = name,
                        IsChecked = string.Equals(name, Settings.MemberSettings.ActiveLablePrinter)
                    });
                }
            }
            catch (Exception ex)
            {
                ApplicationManager.Instance.AddMessageToLog(new MessageModel(ex.Message, MessageTypeEnum.Warning));
            }

            SelectedBranch = BranchSettings;
            ServerSettings = _settings.MemberSettings.ServerSettings ?? (_settings.MemberSettings.ServerSettings = new ServerSettings());
            ServerSettings.InitializeProperties(ApplicationManager.Instance.GetServerName(), ApplicationManager.Instance.IsServerValid, ApplicationManager.Instance.IsServerLocal);
        }

        private void OnBrowseBackupPath()
        {
            string dir = string.Empty;
            BrowseFolderDialog folderBrowserDialog = new BrowseFolderDialog { InitialDirectory = ServerSettings.BackupDir };
            if (!folderBrowserDialog.Show()) return;

            dir = folderBrowserDialog.SelectedPath;

            ServerSettings.BackupDir = dir;
            RaisePropertyChanged(() => ServerSettings);
        }

        private bool CanBackup(object obj)
        {
            return !string.IsNullOrEmpty(ServerSettings.BackupDir) && ApplicationManager.Instance.IsServerValid;
        }
        private void OnBackup(object obj)
        {
            DatabaseManager.BackupDatabase(ServerSettings.BackupDir);            
        }
        #endregion Internal methods

        #region External methods

        #endregion External methods

        #region Commands

        #region Admin
        public ICommand BrowseBackupPathCommand { get; private set; }
        public ICommand BackupCommand { get; private set; }
        #endregion Admin

        #region Save command
        private ICommand _saveCommand;
        private EcrConfig _selectedEcrSettings;
        public ICommand SaveCommand { get { return _saveCommand ?? (_saveCommand = new RelayCommand(OnSave)); } }
        private void OnSave(object obj)
        {
            if (_invalidEcrLogDirectory == null) EcrLogDirectoryError = IsEcrLogEnabled ? EcrManager.PrepareLogDirectory(EcrLogDirectory) : null;
            if (EcrLogDirectoryError != null)
            {
                MessageManager.OnMessage(string.Format("Կարգավորումները չեն գրանցվել: Ուղղեք ՀԴՄ սխալների գրանցամատյանի պանակի հասցեն ({0}): {1}", EcrLogDirectory, EcrLogDirectoryError), MessageTypeEnum.Warning);
                return;
            }

            //General
            _settings.MemberSettings.ActiveLablePrinter = LablePrinters.Where(s => s.IsChecked).Select(s => (string)s.Value).SingleOrDefault();
            _settings.MemberSettings.ActiveCashDeskPrinter = CashDeskPrinters.Where(s => s.IsChecked).Select(s => (string)s.Value).SingleOrDefault();
            //Sale
            _settings.MemberSettings.ActiveSaleStocks = SaleStocks.Where(s => s.IsChecked).Select(s => (short)s.Value).ToList();
            _settings.MemberSettings.SaleCashDesks = SaleCashDesks.Where(s => s.IsChecked).Select(s => (Guid)s.Value).ToList();
            _settings.MemberSettings.SaleBankAccounts = SaleBankAccounts.Where(s => s.IsChecked).Select(s => (Guid)s.Value).ToList();
            _settings.MemberSettings.ActiveSalePrinter = SalePrinters.Where(s => s.IsChecked).Select(s => (string)s.Value).SingleOrDefault();
            //Purchase
            _settings.MemberSettings.ActivePurchaseStocks = PurchaseStocks.Where(s => s.IsChecked).Select(s => (short)s.Value).ToList();
            _settings.MemberSettings.PurchaseCashDesks = PurchaseCashDesks.Where(s => s.IsChecked).Select(s => (Guid)s.Value).ToList();
            _settings.MemberSettings.PurchaseBankAccounts = PurchaseBankAccounts.Where(s => s.IsChecked).Select(s => (Guid)s.Value).ToList();

            //Logins

            //Ecr


            //Branch
            _settings.MemberSettings.BranchSettings = SelectedBranch;


            //Server
            _settings.MemberSettings.ServerSettings = ServerSettings;

            RaisePropertyChanged(()=> BackupCommand);

            // Unfinished ECR data (no IP or port) does not hold up the other settings: it is not saved and stays open in the form
            EcrConfig unfinishedEcr = null;
            var unfinishedEcrIndex = -1;
            if (HasEcrChanges)
            {
                if (CanApplyEcr) ApplyEcr();
                else
                {
                    unfinishedEcr = SelectedEcrSettings;
                    unfinishedEcrIndex = Settings.MemberSettings.EcrConfigs.IndexOf(SelectedEcr);
                }
            }

            // Saving reloads the settings and resets the selection
            var selectedEcr = SelectedSavedEcr;
            if (Settings.Save())
            {
                Settings.LoadMemberSettings();
                ApplicationManager.Settings.Reload();
                EcrManager.ApplyLogSettings(_settings.MemberSettings.IsEcrLogEnabled, _settings.MemberSettings.EcrLogDirectory);
                RefreshEcrList();
                RaisePropertyChanged("EcrReceiptHeaders");
                RaisePropertyChanged("EcrReceiptFooters");
                RaisePropertyChanged("EcrReceiptLogoPath");
                ShowEcr(null);
                if (unfinishedEcr != null) ResumeEcrEditing(unfinishedEcr, unfinishedEcrIndex);
                MessageManager.OnMessage("Կարգավորումների գրանցումն իրականացել է հաջողությամբ:");
                if (selectedEcr != null) SendReceiptLayout(selectedEcr);
            }
            else
            {
                MessageManager.OnMessage("Կարգավորումների գրանցումը ձախողվել է:", MessageTypeEnum.Warning);
            }

        }
        #endregion Save command

        #region Ecr commands
        public ICommand ExecuteEcrActionCommand { get { return new RelayCommand<EcrExecuiteActions>(OnExecuteEcrAction, CanExecuteEcrAction); } }
        private bool CanExecuteEcrAction(EcrExecuiteActions actionMode)
        {
            // Without the address no action is possible
            if (!HasAddress(SelectedEcrSettings)) return false;
            switch (actionMode)
            {
                case EcrExecuiteActions.CheckConnection:
                    return EcrSettings != null && !string.IsNullOrEmpty(SelectedEcrSettings.Ip) && SelectedEcrSettings.Port > 0;
                case EcrExecuiteActions.OperatorLogin:
                    return HasEcrLoginData;
                case EcrExecuiteActions.GetOperatorsList:
                    // The list of operators needs only the ECR password (manual 4.5.1)
                    return !string.IsNullOrEmpty(SelectedEcrSettings.Password);
                case EcrExecuiteActions.GetDepsList:
                case EcrExecuiteActions.GetPaymentSystems:
                    return HasEcrLoginData;
                case EcrExecuiteActions.GetOperatorsAndDepList:
                    return EcrSettings != null && !string.IsNullOrEmpty(SelectedEcrSettings.Ip) && SelectedEcrSettings.Port > 0;
                case EcrExecuiteActions.Zero:
                    break;
                case EcrExecuiteActions.LogoutOperator:
                    break;
                case EcrExecuiteActions.PrintReceiptTicket:
                    break;
                case EcrExecuiteActions.PrintLatestTicket:
                    break;
                case EcrExecuiteActions.PrintReturnTicket:
                    break;
                case EcrExecuiteActions.PrintEcrReport:
                    break;
                case EcrExecuiteActions.PrintReportX:
                    break;
                case EcrExecuiteActions.PrintReportZ:
                    break;
                case EcrExecuiteActions.ManageHeaderAndFooter:
                    break;
                case EcrExecuiteActions.ManageLogo:
                    break;
                case EcrExecuiteActions.GetReceiptData:
                    break;
                case EcrExecuiteActions.CashWithdrawal:
                    break;
                case EcrExecuiteActions.PrintCash:
                    break;
                case EcrExecuiteActions.CashIn:
                    break;
                default:
                    return false;
            }
            return false;
        }

        private static bool HasAddress(EcrConfig ecr)
        {
            return !string.IsNullOrWhiteSpace(ecr.Ip) && ecr.Port > 0;
        }

        private static bool HasOperator(EcrConfig ecr)
        {
            return ecr.EcrCashier.Cashier > 0 && !string.IsNullOrEmpty(ecr.EcrCashier.Pin);
        }

        /// <summary>Everything needed for the operator login on the ECR</summary>
        private static bool HasLoginData(EcrConfig ecr)
        {
            return HasAddress(ecr) && !string.IsNullOrEmpty(ecr.Password) && HasOperator(ecr);
        }

        private bool HasEcrLoginData
        {
            get
            {
                return EcrSettings != null && HasLoginData(SelectedEcrSettings);
            }
        }

        private ICommand _browseEcrLogoCommand;
        public ICommand BrowseEcrLogoCommand { get { return _browseEcrLogoCommand ?? (_browseEcrLogoCommand = new RelayCommand(OnBrowseEcrLogo)); } }
        private void OnBrowseEcrLogo(object o)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "ՀԴՄ կտրոնի լոգո",
                Filter = "BMP (16 գույն)|*.bmp",
                CheckFileExists = true
            };
            if (!string.IsNullOrEmpty(EcrReceiptLogoPath))
            {
                var dir = Path.GetDirectoryName(EcrReceiptLogoPath);
                if (Directory.Exists(dir)) dialog.InitialDirectory = dir;
            }
            if (dialog.ShowDialog() != true) return;
            EcrReceiptLogoPath = dialog.FileName;
        }

        private ICommand _browseEcrLogDirectoryCommand;
        public ICommand BrowseEcrLogDirectoryCommand { get { return _browseEcrLogDirectoryCommand ?? (_browseEcrLogDirectoryCommand = new RelayCommand(OnBrowseEcrLogDirectory)); } }
        private void OnBrowseEcrLogDirectory(object o)
        {
            var dialog = new BrowseFolderDialog { Title = "ՀԴՄ սխալների գրանցամատյանի պանակը" };
            if (Directory.Exists(EcrLogDirectory)) dialog.InitialDirectory = EcrLogDirectory;
            if (dialog.Show()) EcrLogDirectory = dialog.SelectedPath;
        }

        private ICommand _openEcrLogDirectoryCommand;
        public ICommand OpenEcrLogDirectoryCommand { get { return _openEcrLogDirectoryCommand ?? (_openEcrLogDirectoryCommand = new RelayCommand(OnOpenEcrLogDirectory, o => EcrLogDirectoryError == null)); } }
        private void OnOpenEcrLogDirectory(object o)
        {
            try
            {
                Directory.CreateDirectory(EcrLogDirectory);
                System.Diagnostics.Process.Start(EcrLogDirectory);
            }
            catch (Exception ex)
            {
                MessageManager.OnMessage(ex.Message, MessageTypeEnum.Warning);
            }
        }

        private void OnExecuteEcrAction(EcrExecuiteActions o)
        {
            var td = new Thread(() => ExecuteEcrAction(o));
            td.Start();
        }
        private void ExecuteEcrAction(EcrExecuiteActions actionMode)
        {
            IsInProgress = true;
            var ecrserver = EcrManager.GetEcrServer(SelectedEcrSettings);
            MessageModel message = null;
            UsersAndDepartments operatorDeps;
            switch (actionMode)
            {
                case EcrExecuiteActions.CheckConnection:
                    message = ecrserver.TryConnection() ? new MessageModel("Կապի ստուգումն իրականացել է հաջողությամբ:", MessageTypeEnum.Success) : new MessageModel("ՀԴՄ կապի ստուգումը ձախողվել է:", MessageTypeEnum.Warning);
                    break;
                case EcrExecuiteActions.Zero:
                    break;
                case EcrExecuiteActions.GetOperatorsAndDepList:
                    operatorDeps = ecrserver.GetUsersDepsList();
                    break;
                case EcrExecuiteActions.GetOperatorsList:
                    operatorDeps = ecrserver.GetUsersDepsList();
                    if (operatorDeps == null)
                    {
                        message = new MessageModel("ՀԴՄ օպերատորի բաժինների ստացումը ձախողվել է:" + string.Format(" {0} ({1})", ecrserver.Result.Description, ecrserver.Result.Code), MessageTypeEnum.Warning);
                    }
                    else
                    {
                        SelectedEcrSettings.TypeOfOperatorDeps = operatorDeps.d;
                        SelectedEcrSettings.CashierDepartment = SelectedEcrSettings.TypeOfOperatorDeps.FirstOrDefault();
                        RaisePropertyChanged("SelectedEcrSettings");
                        message = new MessageModel("ՀԴՄ օպերատորի բաժինների ստացումն իրականացել է հաջողությամբ:", MessageTypeEnum.Success);
                        var operators = operatorDeps.c;
                        string operatorsList = "";
                        for (int i = 0; i < operators.Count; i++)
                        {
                            operatorsList += operators[i].Id + " : " + operators[i].Name + "\n";
                        }

                        MessageBox.Show(operatorsList, "Operators list");
                    }
                    break;
                case EcrExecuiteActions.GetPaymentSystems:
                    var paymentSystems = ecrserver.GetPaymentSystems();
                    if (ecrserver.Result == null || ecrserver.Result.Code != CashReg.Helper.EcrResponse.ResponseCodes.Ok)
                    {
                        message = new MessageModel("ՀԴՄ վճարային համակարգերի ստացումը ձախողվել է:" + (ecrserver.Result != null ? string.Format(" {0} ({1})", ecrserver.Result.Description, ecrserver.Result.Code) : string.Empty), MessageTypeEnum.Warning);
                    }
                    else
                    {
                        var ecrSettings = SelectedEcrSettings;
                        DispatcherWrapper.Instance.Invoke(System.Windows.Threading.DispatcherPriority.Normal, new Action(() => ecrSettings.SetPaymentSystems(paymentSystems)));
                        message = paymentSystems.Count == 0
                            ? new MessageModel(EcrManager.NoPaymentSystemsMessage, MessageTypeEnum.Warning)
                            : new MessageModel(string.Format("ՀԴՄ վճարային համակարգերի ստացումն իրականացել է հաջողությամբ: {0} համակարգ:", paymentSystems.Count), MessageTypeEnum.Success);
                    }
                    break;
                case EcrExecuiteActions.GetDepsList:
                    operatorDeps = ecrserver.GetUsersDepsList();
                    if (operatorDeps == null)
                    {
                        message = new MessageModel("ՀԴՄ օպերատորի բաժինների ստացումը ձախողվել է:" + string.Format(" {0} ({1})", ecrserver.Result.Description, ecrserver.Result.Code), MessageTypeEnum.Warning);
                    }
                    else
                    {
                        SelectedEcrSettings.TypeOfOperatorDeps = operatorDeps.d;
                        SelectedEcrSettings.CashierDepartment = SelectedEcrSettings.TypeOfOperatorDeps.FirstOrDefault();
                        RaisePropertyChanged("SelectedEcrSettings");
                        message = new MessageModel("ՀԴՄ օպերատորի բաժինների ստացումն իրականացել է հաջողությամբ:", MessageTypeEnum.Success);
                    }
                    break;
                case EcrExecuiteActions.OperatorLogin:
                    message = ecrserver.TryOperatorLogin() ? new MessageModel("ՀԴՄ օպերատորի ստուգումն իրականացել է հաջողությամբ:", MessageTypeEnum.Success) : new MessageModel("ՀԴՄ օպերատորի ստուգումը ձախողվել է:" + string.Format(" {0} ({1})", ecrserver.Result.Description, ecrserver.Result.Code), MessageTypeEnum.Warning);
                    break;
                case EcrExecuiteActions.LogoutOperator:
                    break;
                case EcrExecuiteActions.PrintReceiptTicket:
                    break;
                case EcrExecuiteActions.PrintLatestTicket:
                    break;
                case EcrExecuiteActions.PrintReturnTicket:
                    break;
                case EcrExecuiteActions.ManageHeaderAndFooter:
                    break;
                case EcrExecuiteActions.ManageLogo:
                    break;
                case EcrExecuiteActions.PrintEcrReport:
                    break;
                case EcrExecuiteActions.PrintReportX:
                    break;
                case EcrExecuiteActions.PrintReportZ:
                    break;
                case EcrExecuiteActions.GetReceiptData:
                    break;
                case EcrExecuiteActions.PrintCash:
                    break;
                case EcrExecuiteActions.CashIn:
                    break;
                case EcrExecuiteActions.CashWithdrawal:
                    break;
                default:
                    throw new ArgumentOutOfRangeException("actionMode", actionMode, null);
            }
            if (message != null)
            {
                if (Application.Current != null)
                {
                    Application.Current.Dispatcher.Invoke(new Action(() => MessageManager.OnMessage(message)));
                }
            }
            IsInProgress = false;
        }

        /// <summary>The ECR selected in the list, if it can be used; otherwise null</summary>
        private EcrConfig SelectedSavedEcr { get { return SelectedEcr != null && HasLoginData(SelectedEcr) ? SelectedEcr : null; } }

        /// <summary>
        /// After saving asks whether to send the common receipt header/footer, then the logo, to the ECR (two questions, so that
        /// they are not sent on every save). What is not filled in is neither asked nor sent, so that
        /// saving does not erase what is configured on the ECR: the clear commands do that.
        /// </summary>
        private void SendReceiptLayout(EcrConfig ecr)
        {
            var headers = EcrReceiptHeaders.Where(s => !string.IsNullOrWhiteSpace(s.Text)).Select(s => s.ToReceiptHeader()).ToList();
            var footers = EcrReceiptFooters.Where(s => !string.IsNullOrWhiteSpace(s.Text)).Select(s => s.ToReceiptHeader()).ToList();
            var logoPath = EcrReceiptLogoPath;
            var sendHeaderFooter = (headers.Any() || footers.Any()) &&
                ConfirmEcrSend("էջագլուխն ու էջատակը", ecr, !headers.Any() ? "\n\nԷջագլուխը դատարկ է և ՀԴՄ-ում կմաքրվի:" : !footers.Any() ? "\n\nԷջատակը դատարկ է և ՀԴՄ-ում կմաքրվի:" : string.Empty);
            var sendLogo = !string.IsNullOrEmpty(logoPath) && ConfirmEcrSend("լոգոն", ecr, string.Empty);
            if (sendHeaderFooter || sendLogo)
            {
                RunOnEcr(ecr, ecrserver =>
                {
                    if (sendHeaderFooter)
                        ShowEcrResult(ecrserver.ConfigureReceiptHeaderFooter(headers, footers), "էջագլխի և էջատակի կարգավորում", ecr, ecrserver);
                    if (sendLogo)
                        ShowEcrResult(ecrserver.ConfigureReceiptLogo(File.ReadAllBytes(logoPath)), "լոգոյի կարգավորում", ecr, ecrserver);
                });
            }
        }

        private static bool ConfirmEcrSend(string subject, EcrConfig ecr, string note)
        {
            return MessageBox.Show(string.Format("Ուղարկե՞լ կտրոնի {0} ՀԴՄ-ին ({1}):{2}", subject, ecr.Ip, note), "ՀԴՄ կտրոնի կարգավորում",
                       MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
        }

        private ICommand _clearEcrHeaderFooterCommand;
        public ICommand ClearEcrHeaderFooterCommand { get { return _clearEcrHeaderFooterCommand ?? (_clearEcrHeaderFooterCommand = new RelayCommand(OnClearEcrHeaderFooter, CanClearEcrHeaderFooter)); } }
        private bool CanClearEcrHeaderFooter(object o)
        {
            return SelectedSavedEcr != null || EcrReceiptHeaders.Any() || EcrReceiptFooters.Any();
        }
        private void OnClearEcrHeaderFooter(object o)
        {
            var ecr = SelectedSavedEcr;
            if (!ConfirmEcrClear("էջագլուխն ու էջատակը", ecr)) return;
            // New lists: the editors reload only when the list itself changes
            Settings.MemberSettings.EcrReceiptHeaders = new List<EcrReceiptLine>();
            Settings.MemberSettings.EcrReceiptFooters = new List<EcrReceiptLine>();
            RaisePropertyChanged("EcrReceiptHeaders");
            RaisePropertyChanged("EcrReceiptFooters");
            if (ecr == null) return;
            RunOnEcr(ecr, ecrserver => ShowEcrResult(ecrserver.ConfigureReceiptHeaderFooter(new List<CashReg.Helper.ReceiptHeader>(), new List<CashReg.Helper.ReceiptHeader>()), "էջագլխի և էջատակի մաքրում", ecr, ecrserver));
        }

        private ICommand _clearEcrLogoCommand;
        public ICommand ClearEcrLogoCommand { get { return _clearEcrLogoCommand ?? (_clearEcrLogoCommand = new RelayCommand(OnClearEcrLogo, CanClearEcrLogo)); } }
        private bool CanClearEcrLogo(object o)
        {
            return SelectedSavedEcr != null || !string.IsNullOrEmpty(EcrReceiptLogoPath);
        }
        private void OnClearEcrLogo(object o)
        {
            var ecr = SelectedSavedEcr;
            if (!ConfirmEcrClear("լոգոն", ecr)) return;
            // Empty, not null: null means "not saved yet" and takes the old value over from the ECR settings again
            EcrReceiptLogoPath = string.Empty;
            if (ecr == null) return;
            RunOnEcr(ecr, ecrserver => ShowEcrResult(ecrserver.ConfigureReceiptLogo(CreateBlankLogo()), "լոգոյի մաքրում", ecr, ecrserver));
        }

        private static bool ConfirmEcrClear(string subject, EcrConfig ecr)
        {
            var text = ecr != null
                ? string.Format("Մաքրե՞լ կտրոնի {0} կարգավորումներում և ՀԴՄ-ում ({1}):", subject, ecr.Ip)
                : string.Format("Մաքրե՞լ կտրոնի {0} միայն կարգավորումներում: ՀԴՄ-ում մաքրելու համար նախ ընտրեք այն ցանկում:", subject);
            return MessageBox.Show(text + "\n\nԿարգավորումների փոփոխությունը պահպանելու համար հետո սեղմեք «Հիշել»:", "Մաքրում", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
        }

        /// <summary>White 32x8 one-bit BMP. The protocol (4.6.4) has no way to remove the logo, so it is replaced with a blank one.</summary>
        private static byte[] CreateBlankLogo()
        {
            const int width = 32, height = 8, pixelsOffset = 14 + 40 + 2 * 4, pixelsLength = width / 8 * height;
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write((byte)'B');
                writer.Write((byte)'M');
                writer.Write(pixelsOffset + pixelsLength);
                writer.Write(0);
                writer.Write(pixelsOffset);
                writer.Write(40);
                writer.Write(width);
                writer.Write(height);
                writer.Write((short)1); // planes
                writer.Write((short)1); // bits per pixel
                writer.Write(0); // no compression
                writer.Write(pixelsLength);
                writer.Write(0);
                writer.Write(0);
                writer.Write(2); // colors
                writer.Write(0);
                writer.Write(0x00000000); // black
                writer.Write(0x00FFFFFF); // white
                writer.Write(Enumerable.Repeat((byte)0xFF, pixelsLength).ToArray());
                writer.Flush();
                return stream.ToArray();
            }
        }

        private void RunOnEcr(EcrConfig ecr, Action<Ecr.Manager.Interfaces.IEcrManager> action)
        {
            var td = new Thread(() =>
            {
                IsInProgress = true;
                try
                {
                    var ecrserver = EcrManager.GetEcrServer(ecr);
                    // DLL errors (header/footer and logo validation) come through OnMessageEvent
                    ecrserver.OnMessageEvent += ShowEcrMessage;
                    action(ecrserver);
                }
                catch (Exception ex)
                {
                    ShowEcrMessage(string.Format("ՀԴՄ ({0}) կտրոնի էջագլխի, էջատակի կամ լոգոյի ուղարկումը ձախողվել է: {1}", ecr.Ip, ex.Message));
                }
                finally
                {
                    IsInProgress = false;
                }
            });
            td.Start();
        }

        private static void ShowEcrResult(bool isSuccess, string operation, EcrConfig ecr, Ecr.Manager.Interfaces.IEcrManager ecrserver)
        {
            var message = isSuccess
                ? new MessageModel(string.Format("ՀԴՄ ({0}) կտրոնի {1}ն իրականացել է հաջողությամբ:", ecr.Ip, operation), MessageTypeEnum.Success)
                : new MessageModel(string.Format("ՀԴՄ ({0}) կտրոնի {1}ը ձախողվել է:", ecr.Ip, operation) + (ecrserver.Result != null ? string.Format(" {0} ({1})", ecrserver.Result.Description, ecrserver.Result.Code) : string.Empty), MessageTypeEnum.Warning);
            if (Application.Current != null) Application.Current.Dispatcher.Invoke(new Action(() => MessageManager.OnMessage(message)));
        }

        private static void ShowEcrMessage(string text)
        {
            if (string.IsNullOrEmpty(text) || Application.Current == null) return;
            Application.Current.Dispatcher.Invoke(new Action(() => MessageManager.OnMessage(text, MessageTypeEnum.Warning)));
        }

        private ICommand _newEcrCommand;
        public ICommand NewEcrCommand { get { return _newEcrCommand ?? (_newEcrCommand = new RelayCommand(OnNewEcr)); } }
        private void OnNewEcr(object o)
        {
            CompleteEcrEditing();
            ShowEcr(null);
            StartEcrEditing(new EcrConfig());
        }

        private ICommand _editEcrCommand;
        public ICommand EditEcrCommand { get { return _editEcrCommand ?? (_editEcrCommand = new RelayCommand(OnEditEcr, o => SelectedEcr != null && !IsEcrEditing)); } }
        private void OnEditEcr(object o)
        {
            StartEcrEditing(SelectedEcr.Clone());
        }

        private ICommand _removeEcrCommand;
        public ICommand RemoveEcrCommand { get { return _removeEcrCommand ?? (_removeEcrCommand = new RelayCommand(OnRemoveEcr, o => SelectedEcr != null)); } }
        private void OnRemoveEcr(object o)
        {
            if (MessageBox.Show(string.Format("Հեռացնե՞լ ՀԴՄ-ն ({0}) ցուցակից:", SelectedEcr.Ip), "ՀԴՄ հեռացում",
                    MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            Settings.MemberSettings.EcrConfigs.Remove(SelectedEcr);
            RefreshEcrList();
            ShowEcr(null);
        }

        private ICommand _applyEcrCommand;
        public ICommand ApplyEcrCommand { get { return _applyEcrCommand ?? (_applyEcrCommand = new RelayCommand(OnApplyEcr, o => CanApplyEcr)); } }
        private void OnApplyEcr(object o)
        {
            ApplyEcr();
            MessageManager.OnMessage(string.Format("ՀԴՄ ({0}) կարգաբերումները թարմացվել են: Պահպանելու համար սեղմեք «Հիշել»:", SelectedEcr.Ip));
        }

        private ICommand _cancelEcrEditingCommand;
        public ICommand CancelEcrEditingCommand { get { return _cancelEcrEditingCommand ?? (_cancelEcrEditingCommand = new RelayCommand(o => ShowEcr(SelectedEcr), o => IsEcrEditing)); } }

        private BranchModel _selectedBranch;
        #endregion Ecr commands

        #region Branch commands

        private ICommand _createNewBranchCmmand;
        public ICommand CreateNewBranchCommand { get { return _createNewBranchCmmand ?? (_createNewBranchCmmand = new RelayCommand(OnCreateNewBranch)); } }

        private void OnCreateNewBranch()
        {
            SelectedBranch = new BranchModel(ApplicationManager.Member.Id);
        }

        private ICommand _editBranchCommand;
        public ICommand EditBranchCommand { get { return _editBranchCommand ?? (_editBranchCommand = new RelayCommand(OnEditBranch)); } }

        private void OnEditBranch()
        {
            Branches.Add(SelectedBranch);
        }

        private ICommand _sendTestEmailCommand;
        public ICommand SendTestMailCommand { get { return _sendTestEmailCommand ?? (_sendTestEmailCommand = new RelayCommand(OnSendTestEmail, CanSendTestMail)); } }

        private bool CanSendTestMail(object obj)
        {
            return SelectedBranch.NoReplayMailSettings != null && !string.IsNullOrEmpty(SelectedBranch.Name) && !string.IsNullOrEmpty(SelectedBranch.NoReplayMailSettings.Email) && !string.IsNullOrEmpty(SelectedBranch.NoReplayMailSettings.SmtpServer) && SelectedBranch.NoReplayMailSettings.SmtpPort > 0;
        }

        private void OnSendTestEmail(object obj)
        {
            if (MailSender.SendMessageFromBrunch(SelectedBranch.NoReplayMailSettings.Email, "Թեսթային հաղորդագրություն", string.Format("Ուղարկվել է թեսթային հաղորդագրություն -ի կողմից ({1}): <br/>Եթե ստացել եք այս հաղոդագրությունը նշանակում է տվյալները ճիշտ են մուտքագրված: {0}", ApplicationManager.GetEsUser.FullName, SelectedBranch.Name), SelectedBranch))
            {
                MessageBox.Show("Փորձնական հաղորդագորությունն ուղարկվել է հաջողությամբ:");
            }
        }

        private ICommand _setLocalBranchCommand;
        public ICommand SetLocalBranchCommand { get { return _setLocalBranchCommand ?? (_setLocalBranchCommand = new RelayCommand(OnSetLocalBranch)); } }

        private void OnSetLocalBranch()
        {
            if (!IsLocalBranch)
            {
                Settings.MemberSettings.BranchSettings = SelectedBranch;
            }
            else
            {
                Settings.MemberSettings.BranchSettings = null;
            }
            RaisePropertyChanged("IsLocalBranch");
            RaisePropertyChanged("SendTestMailCommand");
            RaisePropertyChanged("SetAsLocalBranchButtonText");
        }

        #endregion Branch commands

        #endregion Commands
    }
}
