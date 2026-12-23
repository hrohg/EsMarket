using System;
using System.ComponentModel;
using System.Configuration;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ES.Business.Helpers;
using ES.Business.Managers;
using ES.Common;
using ES.Common.Enumerations;
using ES.Common.Helpers;
using ES.Common.Managers;
using ES.Common.Models;
using ES.Data.Models;
using ES.Login;
using ES.Market.Config;
using ES.Market.ViewModels;
using UserControls.Controls;
using UserControls.ViewModels;

namespace ES.Market
{
    public partial class App : Application
    {

        #region Internal fields

        private ObservableMruCollection<string> _logins;
        #endregion Internal fields

        #region Internal properties
        #region LoginWindow
        private LoginWindow _loginWindow;
        private LoginWindow LoginWindow
        {
            get
            {
                if (_loginWindow != null)
                {
                    return _loginWindow;
                }
                _logins = new ObservableMruCollection<string>(GeneralSettings.LoadGeneralSettings().LastLogins, 10);
                var loginVm = new LoginViewModel(_logins.FirstOrDefault(), _logins.ToList());

                loginVm.LoginEvent += OnLogining;
                loginVm.OnLogin += OnLogin;
                loginVm.OnClosed += OnClosed;
                loginVm.OnRemoveUser += OnRemoveUser;
                loginVm.OnServerSettings += OnServerSettings;

                return _loginWindow = new LoginWindow(loginVm);
            }
        }

        #endregion LoginWindow

        #region Mrket window

        private ShellViewModel _shellVm;
        private ShellViewModel ShellVm
        {
            get
            {
                if (_shellVm == null)
                {
                    _shellVm = new ShellViewModel();
                    _shellVm.OnLogOut += OnLogOut;
                }
                return _shellVm;
            }
        }

        private MarketShell _market;
        private MarketShell Market
        {
            get
            {
                if (_market == null)
                {
                    _market = new MarketShell(ShellVm);
                    Market.Closing += OnClosing;
                    Market.Closed += OnMarketClosed;
                }
                return _market;
            }
        }

        private void OnClosing(object sender, CancelEventArgs e)
        {
            var dataContext = ((Window)sender).DataContext as ShellViewModel;
            if (dataContext == null) return;
            if (!dataContext.Close())
            {
                e.Cancel = true;
                return;
            }
        }

        #endregion Market window

        #endregion Internal properties

        #region Constructos
        public App()
        {
            System.Windows.FrameworkCompatibilityPreferences.KeepTextBoxDisplaySynchronizedWithTextProperty = false;
        }
        #endregion Constructors

        #region Internal methods
        protected override void OnStartup(StartupEventArgs e)
        {
            try
            {
                //if(BeginTest()) return;
                base.OnStartup(e);

                // Use event handler signature for Activated status
                this.Activated += (sender, args) => { };
                this.Deactivated += (sender, args) => { };

                this.DispatcherUnhandledException += Application_DispatcherUnhandledException;
            }
            catch (ApplicationException ex)
            {
                MessageManager.ShowMessage(ex.Message, "Application error", MessageBoxImage.Error);
                if (Application.Current != null) Current.Shutdown();
            }
            catch
            {
                MessageManager.ShowMessage("Unknown exception.", "Application error", MessageBoxImage.Error);
                if (Application.Current != null) Current.Shutdown();
            }
        }

        private bool BeginTest()
        {

            return InvoicesManager.BeginTest();
        }

        private void Application_Startup(object sender, StartupEventArgs e)
        {

            /*Clearing Resources and adding resource directly (without merging), needed for keeping the custom styles and for not inherit windows style across themes (theme independence)*/
            Application.Current.Resources.MergedDictionaries.Clear();
            var dictionary = new ResourceDictionary { Source = new Uri("/ResourceLibrary;component/Resources/Resources.xaml", UriKind.Relative) };
            Application.Current.Resources.MergedDictionaries.Add(dictionary);
            dictionary = new ResourceDictionary { Source = new Uri("/UserControls;component/Views/Generic.xaml", UriKind.Relative) };
            Application.Current.Resources.MergedDictionaries.Add(dictionary);

            //Task.Run(() =>
            //{
            //    const int hugeChars = 536870912; // ~1GB UTF-16 string
            //    string str = new string('A', hugeChars);
            //}
            //);

            try
            {
                //ApplicationManager.Instance.SetDataServer(null);

                if (CheckData() && EnsureDataServer()) OnTryLogin();

                if (Application.Current != null) Application.Current.Shutdown();

            }
            catch (Exception ex)
            {
                var messageBox = EsExceptionBox.Instance;
                messageBox.OnException(ex);
                // The box is hidden, not closed: the process would stay running without a window
                if (Application.Current != null) Application.Current.Shutdown();
            }
        }

        /// <summary>
        /// Checks if this version of the program can work with the local data, and updates the data if the user agrees.
        /// Nothing is changed without the agreement.
        /// </summary>
        /// <returns>False if the program can not continue.</returns>
        private bool CheckData()
        {
            var data = DataVersionManager.Check();
            var program = Assembly.GetExecutingAssembly();
            if (data.Compatibility == DataCompatibility.Compatible)
            {
                try
                {
                    DataVersionManager.Save(program);
                }
                catch (Exception ex)
                {
                    // Another copy can be writing it now. The data is compatible, so the program can be opened.
                    MessageManager.OnMessage(ex.Message, MessageTypeEnum.Warning);
                }
                AskToDeleteExpiredFiles();
                return true;
            }

            var result = false;
            RunBeforeMainWindow(() =>
            {
                var splash = ShowSplash();
                try
                {
                    result = data.Compatibility == DataCompatibility.NewerData ? OnNewerData(splash, data, program) : UpdateData(splash, data, program);
                }
                finally
                {
                    splash.CloseNow();
                }
            });
            return result;
        }

        private static bool UpdateData(LoadingWindow splash, DataVersionManager data, Assembly program)
        {
            const string update = "Թարմացնել", openPrevious = "Բացել հին տարբերակը", exit = "Փակել";
            var buttons = data.ProgramPath != null ? new[] { update, openPrevious, exit } : new[] { update, exit };
            var answer = splash.Ask("Տվյալների թարմացում",
                string.Format("Այս տարբերակը ({0}) տվյալները պահում է նոր կառուցվածքով, որը համատեղելի չէ նախորդ տարբերակների հետ։\n\n" +
                              "Թարմացնելուց հետո հին ֆայլերը կպահվեն Temp\\{1} պանակում, իսկ հին տարբերակն այլևս չի տեսնի իր կարգավորումները, մինչև դրանք ձեռքով չվերադարձվեն։\n\n" +
                              "Եթե հիմա չեք ուզում թարմացնել, փակեք ծրագիրը և շարունակեք աշխատել հին տարբերակով. ոչինչ չի փոխվի։", program.GetName().Version, data.ProgramVersion),
                buttons);
            if (answer < 0 || buttons[answer] == exit) return false;
            if (buttons[answer] == openPrevious)
            {
                OpenProgram(data.ProgramPath);
                return false;
            }
            return splash.Run(PreviousDataManager.GetUpdateSteps(data.ProgramVersion, GetServerTypes, () => DataVersionManager.Save(program)));
        }

        private static bool OnNewerData(LoadingWindow splash, DataVersionManager data, Assembly program)
        {
            const string open = "Բացել նոր տարբերակը", exit = "Փակել";
            var buttons = data.ProgramPath != null ? new[] { open, exit } : new[] { exit };
            var answer = splash.Ask("Անհամատեղելի տարբերակ",
                string.Format("Տվյալները թարմացվել են ավելի նոր տարբերակով ({0}), և այս տարբերակը ({1}) չի կարող աշխատել դրանց հետ։\n\nՕգտագործեք ծրագրի նոր տարբերակը։",
                    data.ProgramVersion, program.GetName().Version), buttons);
            if (answer >= 0 && buttons[answer] == open) OpenProgram(data.ProgramPath);
            return false;
        }

        private static void OpenProgram(string path)
        {
            try
            {
                Process.Start(new ProcessStartInfo(path) { WorkingDirectory = Path.GetDirectoryName(path) });
            }
            catch (Exception ex)
            {
                MessageBox.Show(string.Format("Ծրագիրը չհաջողվեց բացել։\n{0}\n{1}", path, ex.Message), "Սխալ", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>Are there registered personal and central servers</summary>
        private static Tuple<bool, bool> GetServerTypes()
        {
            var servers = DataServerSettings.GetDataServers();
            return Tuple.Create(servers.Any(s => !ApplicationManager.IsCentral(s)), servers.Any(ApplicationManager.IsCentral));
        }

        /// <summary>The files of the previous versions are deleted only if the user agrees</summary>
        private static void AskToDeleteExpiredFiles()
        {
            const int days = 30;
            try
            {
                foreach (var folder in PreviousDataManager.GetExpiredTempFolders(TimeSpan.FromDays(days)))
                {
                    if (MessageBox.Show(string.Format("{0} տարբերակի հին ֆայլերը պահվում են արդեն ավելի քան {1} օր։ Հեռացնե՞լ դրանք ընդմիշտ։\n\n{2}\n\nՀեռացնելուց հետո հին տարբերակին վերադառնալ հնարավոր չի լինի։",
                        Path.GetFileName(folder), days, folder), "Հին ֆայլեր", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes)
                    {
                        PreviousDataManager.DeleteTempFolder(folder);
                    }
                    else
                    {
                        PreviousDataManager.KeepTempFolder(folder);
                    }
                }
            }
            catch (Exception ex)
            {
                // The old files must not prevent the program from opening
                MessageManager.OnMessage(ex.Message, MessageTypeEnum.Warning);
            }
        }

        /// <summary>
        /// WPF takes the first created window as the main one, so with OnMainWindowClose
        /// closing a window that is shown before the login would shut the application down.
        /// </summary>
        private void RunBeforeMainWindow(Action action)
        {
            var shutdownMode = ShutdownMode;
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            try
            {
                action();
            }
            finally
            {
                MainWindow = null;
                ShutdownMode = shutdownMode;
            }
        }

        /// <summary>
        /// Asks to register a server when there is none yet.
        /// </summary>
        /// <returns>False if there is still no server to log in to.</returns>
        private bool EnsureDataServer()
        {
            if (DataServerSettings.GetDataServers().Any()) return true;

            RunBeforeMainWindow(() => new ServerConfig(new ServerViewModel()).ShowDialog());
            return DataServerSettings.GetDataServers().Any();
        }

        private bool OnTryLogin()
        {
            bool? result = LoginWindow.ShowDialog() == true;
            return result.HasValue && result.Value;
        }
        private void OnClosed(bool isterminated)
        {
            if (isterminated)
            {
                LoginWindow.Close();
                if (Application.Current != null) Current.Shutdown();
            }
        }

        private void OnLogin(EsUserModel esuser, string login)
        {
            LoadingWindow splash = null;
            try
            {
                if (esuser == null)
                {
                    LoginWindow.ShowDialog();
                }
                else
                {
                    splash = ShowSplash();

                    var generalSettings = GeneralSettings.LoadGeneralSettings();
                    _logins.Add(login);
                    generalSettings.LastLogins = _logins.ToList();
                    GeneralSettings.SaveGeneralSettings(generalSettings);

                    var members = MembersManager.GetMembersByUser(esuser.UserId);
                    if (members == null || members.Count == 0)
                    {
                        splash.CloseNow();
                        MessageBox.Show("Դուք ոչ մի համակարգում ընդգրկված չեք։ Ընդգրկվելու համար խնդրում ենք դիմել տնօրինություն կամ ծրագրային համակարգի ադմինիստրացիա։");
                        LoginWindow.ShowDialog();
                    }
                    else
                    {
                        // The member has to be selected first, the splash must not cover it
                        if (members.Count > 1) splash.CloseNow();
                        members = UserControls.Helpers.SelectItemsManager.SelectEsMembers(members, false, owner: _loginWindow);
                        if (members.Any())
                        {
                            if (!splash.IsVisible) splash = ShowSplash();
                            splash.CloseWhenIdle();

                            ApplicationManager.Instance.SetEsMember = members.Single();
                            EsExceptionBox.Instance.Company = new Reporter() { Company = ApplicationManager.Instance.GetMember.Name, User = String.Format("{0} (mobile:{1} mail:{2})", esuser.FullName, esuser.Mobile, esuser.Email) };


                            MainWindow = Market;
                            PlaceOnLoginScreen(Market);
                            Market.ShowDialog();
                        }
                        else
                        {
                            Shutdown();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                if (splash != null) splash.CloseNow();
                MessageBox.Show($"Մուտքի ձախողում: Խնդրում ենք կապվել սպասարկման թիմի հետ: {ex.Message}", "Սխալ", MessageBoxButton.OK, MessageBoxImage.Error);
                Application.Current.Shutdown();
            }
        }
        /// <summary>
        /// Gets the working area (in WPF units) of the monitor where the login window is (was) shown.
        /// </summary>
        private bool TryGetLoginScreen(out Rect screen, out Matrix fromDevice)
        {
            screen = Rect.Empty;
            fromDevice = Matrix.Identity;

            var source = _loginWindow != null ? PresentationSource.FromVisual(_loginWindow) as HwndSource : null;
            if (source == null || source.CompositionTarget == null) return false;

            // Screen works in device pixels, WPF in device independent units.
            var area = System.Windows.Forms.Screen.FromHandle(source.Handle).WorkingArea;
            fromDevice = source.CompositionTarget.TransformFromDevice;
            screen = new Rect(fromDevice.Transform(new Point(area.Left, area.Top)),
                              fromDevice.Transform(new Point(area.Right, area.Bottom)));
            return true;
        }

        /// <summary>
        /// Shows the splash image on the login window's monitor (before the login: on the primary one).
        /// The WPF SplashScreen class is not used, because it always opens on the primary monitor.
        /// </summary>
        private LoadingWindow ShowSplash()
        {
            Rect screen;
            Matrix fromDevice;
            if (!TryGetLoginScreen(out screen, out fromDevice)) screen = SystemParameters.WorkArea;

            var splash = new LoadingWindow(screen, fromDevice);
            splash.Show();

            // Draw it now: the UI thread is busy loading right after this call.
            Dispatcher.Invoke(() => { }, DispatcherPriority.Render);
            return splash;
        }

        /// <summary>
        /// Opens the window on the monitor where the login window is (was) shown.
        /// </summary>
        private void PlaceOnLoginScreen(Window window)
        {
            Rect screen;
            Matrix fromDevice;
            if (!TryGetLoginScreen(out screen, out fromDevice)) return;

            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Width = Math.Max(window.MinWidth, screen.Width * 0.8);
            window.Height = Math.Max(window.MinHeight, screen.Height * 0.8);
            window.Left = screen.Left + Math.Max(0, (screen.Width - window.Width) / 2);
            window.Top = screen.Top + Math.Max(0, (screen.Height - window.Height) / 2);

            // WPF maximizes an initially maximized window on the primary monitor, ignoring Left/Top,
            // so maximize it once it is placed, but before it becomes visible.
            if (window.WindowState != WindowState.Maximized) return;
            window.WindowState = WindowState.Normal;
            window.SourceInitialized += (s, e) => window.WindowState = WindowState.Maximized;
        }

        private void OnServerSettings()
        {
            new ServerConfig(new ServerViewModel())
            {
                Owner = LoginWindow,
                WindowStartupLocation = WindowStartupLocation.CenterOwner
            }.ShowDialog();
        }

        private void OnRemoveUser(string userName)
        {
            var generalSettings = GeneralSettings.LoadGeneralSettings();
            if (_logins.All(s => s != userName)) return;
            _logins.Remove(userName);
            generalSettings.LastLogins = _logins.ToList();
            GeneralSettings.SaveGeneralSettings(generalSettings);
        }
        private void OnMarketClosed(object sender, EventArgs e)
        {
            Market.Closed -= OnMarketClosed;
            ShellVm.OnLogOut -= OnLogOut;
            ShellVm.Dispose();

            if (Application.Current != null) Application.Current.Shutdown();
        }

        private void OnLogOut()
        {
            Market.Closed -= OnMarketClosed;
            Market.Close();
            ShellVm.OnLogOut -= OnLogOut;
            ShellVm.Dispose();
            _market = null;
            _shellVm = null;
            LoginWindow.ShowDialog();
        }

        private void OnLogining()
        {
            LoginWindow.Hide();
        }

        private bool IsServer()
        {
            return ConfigurationManager.AppSettings["ServerID"] == "127.0.0.1";
        }

        private static void DeleteDatFile()
        {
            try
            {
                File.Delete(Constants.BusinessDatTempFilePath);
            }
            catch { }

        }

        private void ShowError(string message)
        {

        }

        private void Application_DispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            if (Application.Current != null)
                DispatcherWrapper.Instance.BeginInvoke(DispatcherPriority.Send, () => { EsExceptionBox.Instance.OnException(e); });
            e.Handled = true;
        }
        private static void ShutdownApplication()
        {
            DeleteDatFile();
            if (Application.Current != null) Application.Current.Shutdown();
        }
        #endregion Internal methods

        #region External methods

        #endregion External methods
    }
}
