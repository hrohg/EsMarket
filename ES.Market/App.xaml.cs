using System;
using System.ComponentModel;
using System.Configuration;
using System.IO;
using System.Linq;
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
                var dataServers = DataServerSettings.GetDataServers();
                if (!dataServers.Any())
                {
                    new ServerConfig(new ServerViewModel(new DataServer())).ShowDialog();
                }
                var loginVm = new LoginViewModel(_logins.FirstOrDefault(), _logins.ToList(), DataServerSettings.GetDataServers());

                loginVm.LoginEvent += OnLogining;
                loginVm.OnLogin += OnLogin;
                loginVm.OnClosed += OnClosed;
                loginVm.OnRemoveUser += OnRemoveUser;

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

                OnTryLogin();

                if (Application.Current != null) Application.Current.Shutdown();

            }
            catch (Exception ex)
            {
                var messageBox = EsExceptionBox.Instance;
                messageBox.OnException(ex);
            }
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
            try
            {
                if (esuser == null)
                {
                    LoginWindow.ShowDialog();
                }
                else
                {
                    ShowSplash();

                    var generalSettings = GeneralSettings.LoadGeneralSettings();
                    _logins.Add(login);
                    generalSettings.LastLogins = _logins.ToList();
                    GeneralSettings.SaveGeneralSettings(generalSettings);

                    var members = MembersManager.GetMembersByUser(esuser.UserId);
                    if (members == null || members.Count == 0)
                    {
                        MessageBox.Show("Դուք ոչ մի համակարգում ընդգրկված չեք։ Ընդգրկվելու համար խնդրում ենք դիմել տնօրինություն կամ ծրագրային համակարգի ադմինիստրացիա։");
                        LoginWindow.ShowDialog();
                    }
                    else
                    {
                        members = UserControls.Helpers.SelectItemsManager.SelectEsMembers(members, false, owner: _loginWindow);
                        if (members.Any())
                        {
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
        /// Shows the splash image on the login window's monitor until the application becomes responsive.
        /// The WPF SplashScreen class is not used, because it always opens on the primary monitor.
        /// </summary>
        private void ShowSplash()
        {
            var image = new BitmapImage(new Uri("pack://application:,,,/ES.Market;component/Application.png"));
            Rect screen;
            Matrix fromDevice;
            var hasScreen = TryGetLoginScreen(out screen, out fromDevice);

            var splash = new Window
            {
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                ResizeMode = ResizeMode.NoResize,
                ShowInTaskbar = false,
                ShowActivated = false,
                IsHitTestVisible = false,
                Width = image.PixelWidth * fromDevice.M11,
                Height = image.PixelHeight * fromDevice.M22,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Content = new Image { Source = image, Stretch = Stretch.Fill }
            };
            if (hasScreen)
            {
                splash.WindowStartupLocation = WindowStartupLocation.Manual;
                splash.Left = screen.Left + (screen.Width - splash.Width) / 2;
                splash.Top = screen.Top + (screen.Height - splash.Height) / 2;
            }
            splash.Show();

            // Draw it now: the UI thread is busy loading right after this call.
            Dispatcher.Invoke(() => { }, DispatcherPriority.Render);
            // Runs when the UI thread is free again, i.e. when the next window has been laid out.
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(splash.Close));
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
