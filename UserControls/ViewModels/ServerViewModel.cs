using System;
using System.Collections.Generic;
using System.Linq;
using System.Security;
using System.Threading.Tasks;
using System.Windows.Input;
using ES.Business.Helpers;
using ES.Business.Managers;
using ES.Common.Helpers;
using ES.Common.Enumerations;
using ES.Common.Managers;
using ES.Common.Models;
using ES.Common.ViewModels.Base;

namespace UserControls.ViewModels
{
    public enum ServerConnectionType
    {
        Central,
        Personal,
        Demo
    }

    public class ServerViewModel : ViewModelBase
    {
        #region Internal fields
        // These names use the connection strings built into the program, so they need no login.
        private static readonly string[] BuiltInServers = { "esserver", "default", "local" };

        private ServerConnectionType _connectionType = ServerConnectionType.Personal;
        private DataServer _dataServer;
        private DataServer _selectedServer;
        private string _description;
        private SecureString _password;
        private string _statusMessage;
        private bool _isError;
        private bool _isChecking;
        private bool _isClosed;
        #endregion Internal fields

        #region External properties
        public Dictionary<ServerConnectionType, string> ConnectionTypes { get; private set; }

        public ServerConnectionType ConnectionType
        {
            get { return _connectionType; }
            set
            {
                if (_connectionType == value) return;
                _connectionType = value;
                SetStatus(null);
                RaisePropertyChanged("ConnectionType");
                RaisePropertyChanged("IsCentral");
                RaisePropertyChanged("IsPersonal");
                RaisePropertyChanged("IsDemo");
            }
        }
        public bool IsCentral { get { return ConnectionType == ServerConnectionType.Central; } }
        public bool IsPersonal { get { return ConnectionType == ServerConnectionType.Personal; } }
        public bool IsDemo { get { return ConnectionType == ServerConnectionType.Demo; } }

        /// <summary>
        /// Registered servers.
        /// </summary>
        public List<DataServer> Servers { get; private set; }

        public DataServer SelectedServer
        {
            get { return _selectedServer; }
            set
            {
                _selectedServer = value;
                RaisePropertyChanged("SelectedServer");
                if (value != null) LoadServer(value);
            }
        }

        /// <summary>
        /// Name of the registration. A new name registers a new server.
        /// </summary>
        public string Description
        {
            get { return _description; }
            set { _description = value; RaisePropertyChanged("Description"); }
        }

        public DataServer DataServer
        {
            get { return _dataServer; }
            private set { _dataServer = value; RaisePropertyChanged("DataServer"); }
        }

        public bool IsShowPassword { get { return ApplicationManager.IsInRole(UserRoleEnum.Admin); } }

        public SecureString Password
        {
            get { return _password; }
            set { _password = value; RaisePropertyChanged("Password"); }
        }

        public string StatusMessage { get { return _statusMessage; } }
        public bool IsError { get { return _isError; } }

        public bool IsIdle { get { return !_isChecking; } }
        #endregion External properties

        #region Constructors
        public ServerViewModel()
        {
            ConnectionTypes = new Dictionary<ServerConnectionType, string>
            {
                { ServerConnectionType.Central, "Կենտրոնական սերվեր" },
                { ServerConnectionType.Personal, "Անհատական սերվեր" },
                { ServerConnectionType.Demo, "Դեմո տարբերակ" }
            };
            CheckCommand = new RelayCommand(OnCheck, CanConnect);
            ConnectCommand = new RelayCommand(OnConnect, CanConnect);
            CancelCommand = new RelayCommand(OnCancel);

            DataServer = new DataServer();
            Servers = DataServerSettings.GetDataServers();
            var activeServer = ApplicationManager.Instance.GetServerName();
            SelectedServer = Servers.FirstOrDefault(s => s.Description == activeServer) ?? Servers.FirstOrDefault();
        }
        #endregion Constructors

        #region Internal methods
        private void LoadServer(DataServer server)
        {
            SetStatus(null);
            Description = server.Description;
            Password = server.Password.ToSecureString();
            // A copy, so that a cancelled or failed edit does not change the registered one
            DataServer = Copy(server);
        }

        private static DataServer Copy(DataServer server)
        {
            return new DataServer
            {
                Description = server.Description,
                Name = server.Name,
                Instance = server.Instance,
                Port = server.Port,
                Database = server.Database,
                Login = server.Login,
                Password = server.Password,
                ProviderName = server.ProviderName,
                IntegratedSecurity = server.IntegratedSecurity,
                PersistSecurityInfo = server.PersistSecurityInfo,
                MultipleActiveResultSets = server.MultipleActiveResultSets
            };
        }

        private DataServer GetEditedServer()
        {
            var server = Copy(DataServer);
            server.Description = Description.Trim();
            server.Password = Password.ToUnsecureString();
            return server;
        }

        private void SetStatus(string message, bool isError = false)
        {
            _statusMessage = message;
            _isError = isError;
            RaisePropertyChanged("StatusMessage");
            RaisePropertyChanged("IsError");
        }

        private void SetIsChecking(bool isChecking)
        {
            _isChecking = isChecking;
            RaisePropertyChanged("IsIdle");
            CommandManager.InvalidateRequerySuggested();
        }

        private bool CanConnect(object o)
        {
            // The central server and the demo are not available yet
            if (_isChecking || !IsPersonal || string.IsNullOrWhiteSpace(Description)) return false;
            return !string.IsNullOrEmpty(DataServer.Name) &&
                   !string.IsNullOrEmpty(DataServer.Database) &&
                   (!string.IsNullOrEmpty(DataServer.Login) || BuiltInServers.Contains(Description.Trim().ToLower()));
        }

        private async Task<bool> CheckAsync(DataServer server)
        {
            SetStatus("Կապի ստուգում...");
            SetIsChecking(true);
            string error = null;
            bool isValid;
            try
            {
                isValid = await Task.Run(() => DatabaseManager.CheckConnection(DatabaseManager.CreateConnectionString(server), out error));
            }
            catch (Exception ex)
            {
                isValid = false;
                error = ex.Message;
            }
            finally
            {
                SetIsChecking(false);
            }
            if (isValid) SetStatus("Կապը հաստատված է։");
            else SetStatus("Սերվերն անհասանելի է։ " + error, true);
            return isValid;
        }

        private async void OnCheck(object o)
        {
            await CheckAsync(GetEditedServer());
        }

        private async void OnConnect(object o)
        {
            var server = GetEditedServer();
            if (!await CheckAsync(server) || _isClosed) return;
            if (!DataServerSettings.SetDataServer(new List<DataServer> { server }))
            {
                SetStatus("Գրանցումը ձախողվել է։", true);
                return;
            }
            MessageManager.OnMessage("Գրանցումն իրականացել է հաջողությամբ։", MessageTypeEnum.Success);
            OnClosing();
        }

        private void OnCancel(object o)
        {
            OnClosing();
        }

        private void OnClosing()
        {
            var handler = ClosingEvent;
            if (handler != null) handler(this, EventArgs.Empty);
        }
        #endregion Internal methods

        #region External methods
        public event EventHandler ClosingEvent;

        /// <summary>
        /// The window is closed: a check that is still running must not register the server.
        /// </summary>
        public void OnClosed()
        {
            _isClosed = true;
        }
        #endregion External methods

        #region Commands
        public ICommand CheckCommand { get; private set; }
        public ICommand ConnectCommand { get; private set; }
        public ICommand CancelCommand { get; private set; }
        #endregion Commands
    }
}
