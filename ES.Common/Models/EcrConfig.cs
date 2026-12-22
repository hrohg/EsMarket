using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Formatters.Binary;
using System.Xml.Serialization;
using CashReg.Helper;
using CashReg.Interfaces;


namespace ES.Common.Models
{
    /// <summary>
    /// One line of the ECR receipt header or footer (HDM integration manual v0.73, 4.6.3):
    /// align: 1 - left, 2 - center, 3 - right (default 1); fsize: 1-5 (default 2); bold (default false); text is required.
    /// </summary>
    [Serializable]
    public class EcrReceiptLine : INotifyPropertyChanged
    {
        public const int AlignLeft = 1;
        public const int AlignCenter = 2;
        public const int AlignRight = 3;
        public const int MinFontSize = 1;
        public const int MaxFontSize = 5;
        public const int DefaultFontSize = 2;

        [field: NonSerialized]
        public event PropertyChangedEventHandler PropertyChanged;
        private void RaisePropertyChanged(string propertyName)
        {
            if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs(propertyName));
        }

        private string _text;
        private int _align = AlignLeft;
        private bool _bold;
        private int _fontSize = DefaultFontSize;

        public string Text { get { return _text; } set { _text = value; RaisePropertyChanged("Text"); } }

        /// <summary>1 - left, 2 - center, 3 - right. An out-of-range value is read as left.</summary>
        public int Align
        {
            get { return _align >= AlignLeft && _align <= AlignRight ? _align : AlignLeft; }
            set { _align = value; RaisePropertyChanged("Align"); }
        }

        public bool Bold { get { return _bold; } set { _bold = value; RaisePropertyChanged("Bold"); } }

        /// <summary>1-5. An out-of-range value is read as the default (2).</summary>
        public int FontSize
        {
            get { return _fontSize >= MinFontSize && _fontSize <= MaxFontSize ? _fontSize : DefaultFontSize; }
            set { _fontSize = value; RaisePropertyChanged("FontSize"); }
        }

        public static List<KeyValuePair<int, string>> AlignOptions
        {
            get
            {
                return new List<KeyValuePair<int, string>>
                {
                    new KeyValuePair<int, string>(AlignLeft, "Ձախ"),
                    new KeyValuePair<int, string>(AlignCenter, "Կենտրոն"),
                    new KeyValuePair<int, string>(AlignRight, "Աջ")
                };
            }
        }

        public static List<int> FontSizeOptions
        {
            get { return Enumerable.Range(MinFontSize, MaxFontSize - MinFontSize + 1).ToList(); }
        }

        public ReceiptHeader ToReceiptHeader()
        {
            return new ReceiptHeader { text = Text ?? string.Empty, align = Align, bold = Bold, fsize = FontSize };
        }
    }

    [Serializable]
    public class EcrServiceSettings
    {
        #region Internal properties
        private int _port;
        #endregion Internal proerpties

        #region External properties
        public string Ip { get; set; }

        public int Port
        {
            get
            {
                return _port;
            }
            set
            {
                if (_port == value) return;
                if (value < 0)
                {
                    _port = 0;
                }
                else
                {
                    _port = value;
                }
            }
        }
        public bool IsActive { get; set; }

        #endregion //External properties

        #region Constructors
        public EcrServiceSettings()
        {
            Initialize();
        }
        //public EcrServiceSettings(string ip, int port, bool isActive = false): this()
        //{
        //    Ip = ip;
        //    Port = port;
        //    IsActive = isActive;
        //}
        #endregion Constructors

        #region Internal methods
        private void Initialize() { }
        #endregion Internal methods
    }

    /// <summary>
    /// Payment system choice in the ECR settings. Code null: not selected, the DLL asks when the ECR has more than one.
    /// </summary>
    public class EcrPaymentSystemOption
    {
        public static readonly EcrPaymentSystemOption AskEveryTime = new EcrPaymentSystemOption(null, "Լռելյայն");

        public EcrPaymentSystemOption(int? code, string name)
        {
            Code = code;
            Name = name;
        }

        public int? Code { get; private set; }
        public string Name { get; private set; }
        public string DisplayName { get { return Code == null ? Name : string.Format("{0} ({1})", string.IsNullOrEmpty(Name) ? "?" : Name, Code); } }
        public override string ToString() { return DisplayName; }
    }

    [Serializable]
    public class EcrConfig : IEcrSettings, INotifyPropertyChanged
    {
        protected virtual void RaisePropertyChanged(string propertyName)
        {
            if (PropertyChanged != null)
                PropertyChanged(this, new PropertyChangedEventArgs(propertyName));
        }
        [field: NonSerialized]
        public event PropertyChangedEventHandler PropertyChanged;

        #region Internal properties
        private string _ip;
        private int _port;
        private string _password;
        private string _crn;
        private EcrCashier _ecrCashier;
        private List<Department> _typeOfOperatorDeps;
        private Department _cashierDepartment;
        private bool _useExternalPrinter;
        private string _applicationIp;
        private bool _useExtPos;
        private bool _isActive;
        private bool _isDefault;
        private int _typeOfTaxesId;
        #endregion Internal properties

        #region External properties
        public string Ip
        {
            get { return _ip; }
            set
            {
                _ip = value;
                RaisePropertyChanged("Ip");
            }
        }

        public int Port
        {
            get { return _port; }
            set
            {
                _port = value;
                RaisePropertyChanged("Port");
            }
        }

        public string Password
        {
            get { return _password; }
            set { _password = value; }
        }

        public string Crn
        {
            get { return _crn; }
            set { _crn = value; }
        }
        public EcrCashier EcrCashier
        {
            get { return _ecrCashier ?? (_ecrCashier = new EcrCashier()); }
            set { _ecrCashier = value; }
        }

        public List<Department> TypeOfOperatorDeps
        {
            get { return _typeOfOperatorDeps; }
            set { _typeOfOperatorDeps = value; RaisePropertyChanged("TypeOfOperatorDeps"); }
        }

        [XmlIgnore]
        public int SelectedDepartmentId
        {
            get { return CashierDepartment != null ? CashierDepartment.Id : -1; }
            set
            {
                _cashierDepartment = TypeOfOperatorDeps.Any()
                    ? TypeOfOperatorDeps.SingleOrDefault(s => s.Id == value)
                    : null;
                RaisePropertyChanged("SelectedDepartmentId");
            }
        }
        public Department CashierDepartment
        {
            get { return _cashierDepartment != null && TypeOfOperatorDeps.Any() ? TypeOfOperatorDeps.SingleOrDefault(s => s.Id == _cashierDepartment.Id) : null; }
            set
            {
                if (value == null) { return; }
                _cashierDepartment = value;
                RaisePropertyChanged("CashierDepartment");
            }
        }
        [XmlIgnore]
        public List<IEcrDepartment> TypesOfTaxes { get; private set; }
        public int TypeOfTaxesId { get { return _typeOfTaxesId; } set { _typeOfTaxesId = value; RaisePropertyChanged("TypeOfTaxesId"); } }
        [XmlIgnore]
        public IEcrDepartment TypeOfTaxes { get { return TypesOfTaxes?.SingleOrDefault(s=>s.Id==TypeOfTaxesId); } }
        public bool UseExternalPrinter
        {
            get { return _useExternalPrinter; }
            set
            {
                _useExternalPrinter = value;
                RaisePropertyChanged("UseExternalPrinter");
            }
        }

        public string ApplicationIp
        {
            get { return _applicationIp; }
            set
            {
                _applicationIp = value;
                RaisePropertyChanged("ApplicationIp");
            }
        }

        /// <summary>No longer used: the address of the ECR service is entered as Ip and Port. Kept for the format of the settings file</summary>
        public EcrServiceSettings EcrServiceSettings { get; set; }

        public bool IsActive
        {
            get { return _isActive; }
            set
            {
                _isActive = value;
                RaisePropertyChanged("IsActive");
                RaisePropertyChanged("ActivityDescription");
            }
        }

        public string ActivityDescription { get { return IsActive ? "Ակտիվ" : "Պասիվ"; } }

        public bool IsDefault
        {
            get { return _isDefault; }
            set
            {
                _isDefault = value;
                RaisePropertyChanged("IsDefault");
                RaisePropertyChanged("DefaultStageDescription");
            }
        }

        public string DefaultStageDescription { get { return IsDefault ? "Հիմնական" : "Լրացուցիչ"; } }

        public string ExcelFilePath { get; set; }

        public bool UseExtPos
        {
            get { return _useExtPos; }
            set { _useExtPos = value; }
        }

        // Receipt header/footer and logo were stored per ECR; now they are common for all ECRs (MemberSettings.EcrReceipt*).
        // Kept only to take over the values already saved here. [OptionalField]: null in older settings.
        [OptionalField]
        private List<EcrReceiptLine> _receiptHeaders;
        [OptionalField]
        private List<EcrReceiptLine> _receiptFooters;
        [OptionalField]
        private string _receiptLogoPath;

        [XmlIgnore]
        public List<EcrReceiptLine> ReceiptHeaders
        {
            get { return _receiptHeaders ?? (_receiptHeaders = new List<EcrReceiptLine>()); }
            set { _receiptHeaders = value; RaisePropertyChanged("ReceiptHeaders"); }
        }

        [XmlIgnore]
        public List<EcrReceiptLine> ReceiptFooters
        {
            get { return _receiptFooters ?? (_receiptFooters = new List<EcrReceiptLine>()); }
            set { _receiptFooters = value; RaisePropertyChanged("ReceiptFooters"); }
        }

        [XmlIgnore]
        public string ReceiptLogoPath
        {
            get { return _receiptLogoPath; }
            set { _receiptLogoPath = value; RaisePropertyChanged("ReceiptLogoPath"); }
        }

        // Default payment system (manual 4.5.4 PaymentSystem) for card payments through the ECR's own POS.
        // null: ask every time (the DLL shows its selection when the ECR has more than one payment system).
        [OptionalField]
        private int? _defaultPaymentSystem;
        [OptionalField]
        private string _defaultPaymentSystemName;
        // Options for the settings screen: not saved, rebuilt from the saved value or loaded from the ECR
        [NonSerialized]
        private List<EcrPaymentSystemOption> _paymentSystemOptions;

        public int? DefaultPaymentSystem
        {
            get { return _defaultPaymentSystem; }
            set { _defaultPaymentSystem = value; RaisePropertyChanged("DefaultPaymentSystem"); }
        }

        public string DefaultPaymentSystemName
        {
            get { return _defaultPaymentSystemName; }
            set { _defaultPaymentSystemName = value; RaisePropertyChanged("DefaultPaymentSystemName"); }
        }

        [XmlIgnore]
        public List<EcrPaymentSystemOption> PaymentSystemOptions
        {
            get
            {
                if (_paymentSystemOptions == null)
                {
                    _paymentSystemOptions = new List<EcrPaymentSystemOption> { EcrPaymentSystemOption.AskEveryTime };
                    if (DefaultPaymentSystem != null)
                        _paymentSystemOptions.Add(new EcrPaymentSystemOption(DefaultPaymentSystem, DefaultPaymentSystemName));
                }
                return _paymentSystemOptions;
            }
        }

        [XmlIgnore]
        public EcrPaymentSystemOption SelectedPaymentSystemOption
        {
            get { return PaymentSystemOptions.FirstOrDefault(s => s.Code == DefaultPaymentSystem) ?? PaymentSystemOptions.First(); }
            set
            {
                DefaultPaymentSystem = value != null ? value.Code : null;
                DefaultPaymentSystemName = value != null && value.Code != null ? value.Name : null;
                RaisePropertyChanged("SelectedPaymentSystemOption");
            }
        }

        /// <summary>
        /// Fills the options with the payment systems received from the ECR (4.8). The saved default is kept
        /// even if the ECR no longer has it, so that it stays visible and can be changed.
        /// </summary>
        public void SetPaymentSystems(IEnumerable<PaymentSystem> paymentSystems)
        {
            var options = new List<EcrPaymentSystemOption> { EcrPaymentSystemOption.AskEveryTime };
            if (paymentSystems != null)
                options.AddRange(paymentSystems.Where(s => s != null).Select(s => new EcrPaymentSystemOption(s.code, s.name)));
            if (DefaultPaymentSystem != null && options.All(s => s.Code != DefaultPaymentSystem))
                options.Add(new EcrPaymentSystemOption(DefaultPaymentSystem, DefaultPaymentSystemName));
            else if (DefaultPaymentSystem != null)
                DefaultPaymentSystemName = options.First(s => s.Code == DefaultPaymentSystem).Name;
            _paymentSystemOptions = options;
            RaisePropertyChanged("PaymentSystemOptions");
            RaisePropertyChanged("SelectedPaymentSystemOption");
        }

        #endregion External properties

        #region Constructors
        public EcrConfig()
        {
            Initialize();
        }
        #endregion Constructors

        #region Internal methods

        private void Initialize()
        {
            EcrServiceSettings = new EcrServiceSettings();
            TypesOfTaxes = CashReg.Helper.Enumerations.GetEcrDepartments();
            TypesOfTaxes.Insert(0, new Department { Id = -1, Name = "Ընտրել հարկման տեսակը", Type = -1 });
        }
        #endregion Internal methods

        #region External methods

        /// <summary>The saved data as bytes: to copy the settings and to see whether they were changed</summary>
        public byte[] GetData()
        {
            using (var stream = new MemoryStream())
            {
                new BinaryFormatter().Serialize(stream, this);
                return stream.ToArray();
            }
        }

        /// <summary>Independent copy, for editing</summary>
        public EcrConfig Clone()
        {
            using (var stream = new MemoryStream(GetData()))
            {
                return (EcrConfig)new BinaryFormatter().Deserialize(stream);
            }
        }

        /// <summary>
        /// Takes over all saved data of the other settings. The object itself stays the same, because it is
        /// also referenced as the active ECR (MemberSettings.EcrConfig).
        /// </summary>
        public void CopyFrom(EcrConfig source)
        {
            var copy = source.Clone();
            var members = FormatterServices.GetSerializableMembers(typeof(EcrConfig));
            FormatterServices.PopulateObjectMembers(this, members, FormatterServices.GetObjectData(copy, members));
            _paymentSystemOptions = source._paymentSystemOptions;
            RaisePropertyChanged(string.Empty); // all properties
        }

        public static EcrSettings Convert(EcrConfig config)
        {
            return new EcrSettings
            {
                Ip = config.Ip,
                Password = config.Password,
                Port = config.Port,
                CashierDepartment = config.CashierDepartment,
                ApplicationIp = config.ApplicationIp,
                Crn = config.Crn,
                EcrCashier = config.EcrCashier,
                TypeOfOperatorDeps = config.TypeOfOperatorDeps,
                UseExternalPrinter = config.UseExternalPrinter
            };
        }
        public EcrSettings Convert()
        {
            return new EcrSettings
            {
                Ip = Ip,
                Password = Password,
                Port = Port,
                CashierDepartment = CashierDepartment,
                ApplicationIp = ApplicationIp,
                Crn = Crn,
                EcrCashier = EcrCashier,
                TypeOfOperatorDeps = TypeOfOperatorDeps,
                UseExternalPrinter = UseExternalPrinter
            };
        }
        public static EcrConfig Convert(EcrSettings config)
        {
            return new EcrConfig
            {
                Ip = config.Ip,
                Password = config.Password,
                Port = config.Port,
                CashierDepartment = config.CashierDepartment,
                ApplicationIp = config.ApplicationIp,
                Crn = config.Crn,
                EcrCashier = config.EcrCashier,
                TypeOfOperatorDeps = config.TypeOfOperatorDeps,
                UseExternalPrinter = config.UseExternalPrinter
            };
        }
        #endregion External methods


    }
}
