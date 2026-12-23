using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using CashReg.Helper;
using CashReg.Interfaces;
using ES.Business.Managers;
using ES.Common.Helpers;
using ES.Common.Managers;
using ES.Data.Models;
using UserControls.ViewModels.Invoices;
using MessageBox = System.Windows.MessageBox;
using EcrServer = Ecr.Manager.Managers.EcrManager;
using Ecr.Manager.Interfaces;
using ES.Common.Models;
using ES.Common.Enumerations;

namespace UserControls.Helpers
{
    public class EcrManager
    {
        #region Private properties
        private static IEcrManager _ecrServer;
        //private string _ecrServerIp = "217.113.7.68";
        //private int _ecrServerPort = 9999;
        //private string _ecrPass = "HS0FBZZZ";
        //private string _cashierCrn;
        //private int _cashierId = 3;
        //private string _cashierPas = "3";
        
        #endregion

        public static IEcrManager EcrServer
        {
            get
            {
                if (_ecrServer == null)
                {
                    ApplyLogSettings(ApplicationManager.Settings.SettingsContainer.MemberSettings.IsEcrLogEnabled, ApplicationManager.Settings.SettingsContainer.MemberSettings.EcrLogDirectory);
                    _ecrServer = new EcrServer(ApplicationManager.Settings.SettingsContainer.MemberSettings.EcrConfig);
                    _ecrServer.OnMessageEvent += delegate(string message) { MessageManager.OnMessage(message); };
                    _ecrServer.OnErrorEvent += delegate(Exception ex) { MessageManager.OnMessage(ex.ToString()); };
                }
                return _ecrServer;
            }
        }

        
        #region Public Methods
        /// <summary>The ECR answered successfully, but its list of payment systems is empty</summary>
        public const string NoPaymentSystemsMessage = "ՀԴՄ-ի հետ կապը հաջող է, սակայն ՀԴՄ սարքում անկանխիկ (քարտային) վճարման ոչ մի վճարային համակարգ գրանցված չէ: Վճարային համակարգ ավելացնելու համար դիմեք ՀԴՄ սպասարկողին:";

        public static IEcrManager GetEcrServer(EcrConfig config)
        {
            return new EcrServer(config);
        }

        /// <summary>Folder of the ECR log files when no other folder is set: %localappdata%\ESS\EsMarket\Temp\Logs\ECR</summary>
        public static string DefaultEcrLogDirectory
        {
            get { return PathHelper.EcrLogPath; }
        }

        /// <summary>
        /// Checks a log folder entered by the user. Environment variables (%TEMP%) are allowed. A folder that does not exist yet
        /// is accepted when its drive or share exists; <see cref="PrepareLogDirectory"/> creates it.
        /// </summary>
        /// <returns>null if the folder can be used, otherwise the reason</returns>
        public static string CheckLogDirectory(string path, out string fullPath)
        {
            fullPath = null;
            try
            {
                var expanded = Environment.ExpandEnvironmentVariables(path.Trim().Trim('"'));
                var isFull = expanded.StartsWith(@"\\") || expanded.Length >= 3 && char.IsLetter(expanded[0]) && expanded[1] == ':' && (expanded[2] == '\\' || expanded[2] == '/');
                if (!isFull) return @"Գրեք պանակի ամբողջական հասցեն, օրինակ՝ D:\Logs\ECR";
                expanded = Path.GetFullPath(expanded);
                if (File.Exists(expanded)) return "Նշված հասցեն ֆայլ է, ոչ թե պանակ";
                var root = Path.GetPathRoot(expanded);
                if (!Directory.Exists(root)) return string.Format("{0} սկավառակը կամ ցանցային հասցեն հասանելի չէ", root);
                if (Directory.Exists(expanded)) CheckWriteAccess(expanded);
                fullPath = expanded;
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                return "Այս պանակում ֆայլ գրանցելու իրավունք չկա";
            }
            catch (ArgumentException)
            {
                return "Հասցեն պարունակում է անթույլատրելի նշաններ";
            }
            catch (NotSupportedException)
            {
                return "Հասցեն պարունակում է անթույլատրելի նշաններ";
            }
            catch (Exception ex)
            {
                return "Պանակի հասցեն սխալ է: " + ex.Message;
            }
        }

        /// <summary>Creates the log folder if needed and checks that files can be written there.</summary>
        /// <returns>null on success, otherwise the reason</returns>
        public static string PrepareLogDirectory(string directory)
        {
            try
            {
                Directory.CreateDirectory(directory);
                CheckWriteAccess(directory);
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                return "Պանակը ստեղծելու կամ այնտեղ ֆայլ գրանցելու իրավունք չկա";
            }
            catch (Exception ex)
            {
                return "Պանակը հնարավոր չէ օգտագործել: " + ex.Message;
            }
        }

        private static void CheckWriteAccess(string directory)
        {
            using (new FileStream(Path.Combine(directory, Guid.NewGuid().ToString("N") + ".tmp"), FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose)) { }
        }

        /// <summary>Enables or disables the CashReg log (it is global for all ECR managers).</summary>
        /// <param name="isEnabled"></param>
        /// <param name="directory">Folder of the log files; null or empty: the default folder</param>
        public static void ApplyLogSettings(bool isEnabled, string directory)
        {
            try
            {
                if (!isEnabled)
                {
                    EcrLogger.Disable();
                    return;
                }
                if (string.IsNullOrEmpty(directory)) directory = DefaultEcrLogDirectory;
                Directory.CreateDirectory(directory);
                EcrLogger.Enable(Path.Combine(directory, string.Format("ecr_{0:yyyyMMdd}.log", DateTime.Today)));
            }
            catch (Exception ex)
            {
                MessageManager.OnMessage("ՀԴՄ log-ի կարգավորումը ձախողվել է: " + ex.Message, MessageTypeEnum.Warning);
            }
        }
        public bool ConnectionCheck()
        {
            
            if (_ecrServer.TryConnection())
            {
                MessageManager.ShowMessage(
                    "Հսկիչ դրամարկղային մեքենայի կապի ստուգումն իրականացվել է հաջողությամբ։ \n",
                    "Տեղեկացում", MessageBoxImage.Information);
                return true;
            }
            else
            {
                MessageBox.Show(
                    "Հսկիչ դրամարկղային մեքենայի կապի ստուգումը ձախողվել է։ \n",
                    "Տեղեկացում",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                    return false;
            }
        }
        public bool OperatorLogin()
        {
            if (_ecrServer.TryOperatorLogin())
            {
                MessageBox.Show(
                    "Հսկիչ դրամարկղային մեքենայի օպերատորի մուտքի ստուգումն իրականացվել է հաջողությամբ։ \n",
                    "Տեղեկացում",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return true;
            }
            else
            {
                MessageManager.ShowMessage(
                    "Հսկիչ դրամարկղային մեքենայի օպերատորի մուտքի ստուգումը ձախողվել է։ Հնարավոր է կապի խափանում։ \nՍտուգեք կապը և փորձեք ևս մեկ անգամ։ Կրկնվելու դեպքում դիմել ցանցային ադմինիստրատորին կամ ՀԴՄ սպասարկողին։ \n",
                    "Տեղեկացում",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                    return false;
            }
        }
        public bool PrintReceiptFromExcel(EsUserModel user, EsMemberModel member, long memberId)
        {
            var model = new SaleInvoiceViewModel();
            if (!model.PrintReceiptFromExcel())
            {
                MessageManager.ShowMessage("Գործողությունն ընդհատված է։ \nՏվյալները կարդալու ժամանակ տեղի է ունեցել սխալ։ Տվյալները թերի են կամ ոչ Լիարժեք։", "Գործողության ընդհատում", MessageBoxButton.OK);
                return false;
            }
            if (MessageManager.ShowMessage("Տվյալները կարդացվել են հաջողությամբ։ \n Դուք ցանկանու՞մ եք տպել " +
                    (Math.Round((model.Invoice.Total + 4) / 10) * 10).ToString("0,###") + " դրամի հսկիչ դրամարկղային կտրոն", "Հարցում",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                //Print ECR Receipt
                var pr = _ecrServer.PrintReceiptTicket(model.InvoiceItems.Select(s =>(IEcrProduct) new EcrProduct(s.Code,s.Description, s.Mu )
                    {
                        qty = s.Quantity??0,
                        price = s.Price??0,
                        //Dep = 1
                    }).ToList(), new EcrPaid { PaidAmount = (int)(Math.Round((model.Invoice.Total + 5) / 10) * 10) }, null);
                if (_ecrServer.Result.Code == EcrResponse.ResponseCodes.Ok)
                {
                    MessageManager.ShowMessage("Հսկիչ դրամարկղային կտրոնի տպումն իրականացվել է հաջողությամբ։ \n Խնդրում ենք վերցնել հսկիչ դրամարկղային կտրոնը։", "Տեղեկացում",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    return true;
                }
                else
                {
                    if (MessageManager.ShowMessage(
                        "Հսկիչ դրամարկղային կտրոնի տպումն ընդհատվել է։ Հնարավոր է կապի խափանում։ \nՍտուգեք կապը և փորձեք տպել ևս մեկ անգամ։ Կրկնվելու դեպքում դիմել ցանցային ադմինիստրատորին կամ ՀԴՄ սպասարկողին։ \nՏպե՞լ ևս մի անգամ։",
                        "Տեղեկացում",
                        MessageBoxButton.YesNoCancel, MessageBoxImage.Question) != MessageBoxResult.Yes)
                    {return false;}
                    return false;
                }
            }
            else
            {
                return false;
            }
        }
        public bool PrintReceiptFromExcel(EsUserModel user, EsMemberModel member)
        {
            var model = new SaleInvoiceViewModel();
            if (!model.PrintReceiptFromExcel())
            {
                MessageManager.ShowMessage("Գործողությունն ընդհատված է։ \nՏվյալները կարդալու ժամանակ տեղի է ունեցել սխալ։ Տվյալները թերի են կամ ոչ Լիարժեք։", "Գործողության ընդհատում", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            if (MessageManager.ShowMessage("Տվյալները կարդացվել են հաջողությամբ։ \n Դուք ցանկանու՞մ եք տպել " +
                    (Math.Round((model.Invoice.Total + 4) / 10) * 10).ToString("0,###") + " դրամի հսկիչ դրամարկղային կտրոն", "Հարցում",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                //Print ECR Receipt
                var pr = _ecrServer.PrintReceiptTicket(model.InvoiceItems.Select(s =>(IEcrProduct) new EcrProduct(s.Code, s.Description, s.Mu)
                    {
                        qty = s.Quantity??0,
                        price = s.Price??0,
                        //Dep = 1
                    }).ToList(), (IEcrPaid)new EcrPaid { PaidAmount = (int)(Math.Round((model.Invoice.Total + 5) / 10) * 10) }, null);
                if (_ecrServer.Result.Code == EcrResponse.ResponseCodes.Ok)
                {
                    MessageManager.ShowMessage("Հսկիչ դրամարկղային կտրոնի տպումն իրականացվել է հաջողությամբ։ \n Խնդրում ենք վերցնել հսկիչ դրամարկղային կտրոնը։", "Տեղեկացում",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    return true;
                }
                else
                {
                    if (MessageManager.ShowMessage(
                        "Հսկիչ դրամարկղային կտրոնի տպումն ընդհատվել է։ Հնարավոր է կապի խափանում։ \nՍտուգեք կապը և փորձեք տպել ևս մեկ անգամ։ Կրկնվելու դեպքում դիմել ցանցային ադմինիստրատորին կամ ՀԴՄ սպասարկողին։ \nՏպե՞լ ևս մի անգամ։",
                        "Տեղեկացում",
                        MessageBoxButton.YesNoCancel, MessageBoxImage.Question) != MessageBoxResult.Yes)
                    { return false; }
                    return false;
                }
            }
            else
            {
                return false;
            }
        }
        private bool PrintReceiptLatestCopy(object sender, EventArgs e)
        {
           //Print ECR Receiptr
            if (_ecrServer.PrintReceiptLatestCopy())
            {
                MessageManager.ShowMessage(
                    "Հսկիչ դրամարկղային կտրոնի կրկնօրինակի տպումն իրականացվել է հաջողությամբ։ \nԽնդրում ենք վերցնել հսկիչ դրամարկղային կտրոնը։",
                    "Տեղեկացում",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return true;
            }
            else
            {
                if (MessageManager.ShowMessage(
                    "Հսկիչ դրամարկղային կտրոնի կրկնօրինակի տպումն ընդհատվել է։ Հնարավոր է կապի խափանում։ \nՍտուգեք կապը և փորձեք տպել ևս մեկ անգամ։ Կրկնվելու դեպքում դիմել ցանցային ադմինիստրատորին կամ ՀԴՄ սպասարկողին։ \nՏպե՞լ ևս մեկ անգամ։",
                    "Տեղեկացում",
                    MessageBoxButton.YesNoCancel, MessageBoxImage.Question) != MessageBoxResult.Yes)
                {return false;}
                return false;
            }
        }
        private bool PrintReturnTicket()
        {
            while (true)
            {
                ////Print ECR Receipt
                //var returnTicket = new InputBox("Մուտքագրել ՀԴ կտրոնի համարը");
                //returnTicket.ShowDialog();
                //if (returnTicket.DialogResult!= DialogResult.OK || string.IsNullOrEmpty(returnTicket.InputValue))
                //{
                //    MessageManager.ShowMessage("Հսկիչ դրամարկղային վերադարձի կտրոնի տպումն ընդհատվել է օգտագործողի կողմից։", "Տեղեկացում",
                //        MessageBoxButton.OK, MessageBoxImage.Information);
                //    return false;
                //}
                //if (_ecrServer.GetReturnReceipt( HgConvert.ToInt32(returnTicket.InputValue)))
                //{
                //    MessageManager.ShowMessage(
                //        "Հսկիչ դրամարկղային վերադարձի կտրոնի տպումն իրականացվել է հաջողությամբ։ \nԽնդրում ենք վերցնել հսկիչ դրամարկղային կտրոնը։",
                //        "Տեղեկացում",
                //        MessageBoxButton.OK, MessageBoxImage.Information);
                //    return true;
                //}
                //else
                //{
                //    if (MessageManager.ShowMessage(
                //        "Հսկիչ դրամարկղային վերադարձի կտրոնի տպումն ընդհատվել է։ Հնարավոր է կապի խափանում։ \nՍտուգեք կապը և փորձեք տպել ևս մեկ անգամ։ Կրկնվելու դեպքում դիմել ցանցային ադմինիստրատորին կամ ՀԴՄ սպասարկողին։ \nՏպե՞լ ևս մեկ անգամ։",
                //        "Տեղեկացում",
                //        MessageBoxButton.YesNoCancel, MessageBoxImage.Question) != MessageBoxResult.Yes)
                //    { return false; }
                //}
            }

        }
        #endregion
        public void PrintReceipt()
        {
            
        }
        public void ReceivedInAdvance(double amount, string fullName)
        {
            new Thread(() => EcrServer.SetCashReceipt(amount, fullName)).Start();
        }

        public static void RepaymentOfDebts(double amount, string fullName)
        {
            new Thread(() => SetCashOut(amount, fullName)).Start();
        }

        /// <summary>Registers cash in on ECR; shows a warning when ECR fails.</summary>
        public static bool SetCashIn(double amount, string description)
        {
            var server = EcrServer;
            if (server.SetCashReceipt(amount, description)) return true;
            MessageManager.OnMessage(string.Format("ՀԴՄ կանխիկ մուտքի ({0}) գրանցումը ձախողվել է: {1} ({2})", amount, server.Result.Description, server.Result.Code), MessageTypeEnum.Warning);
            return false;
        }

        /// <summary>Registers cash withdrawal on ECR; shows a warning when ECR fails.</summary>
        public static bool SetCashOut(double amount, string description)
        {
            var server = EcrServer;
            if (server.SetCashWithdrawal(amount, description)) return true;
            MessageManager.OnMessage(string.Format("ՀԴՄ կանխիկ ելքի ({0}) գրանցումը ձախողվել է: {1} ({2})", amount, server.Result.Description, server.Result.Code), MessageTypeEnum.Warning);
            return false;
        }

        /// <summary>
        /// ՀԴՄ-ն թույլ չի տալիս ՀՎՀՀ ունեցող գնորդից կանխիկ կանխավճար: Ստուգել նախքան բազայում գրանցելը:
        /// </summary>
        public static bool CanRegisterPrepayment(decimal cashAmount, string partnerTin)
        {
            if (cashAmount <= 0 || string.IsNullOrWhiteSpace(partnerTin)) return true;
            MessageManager.ShowMessage(string.Format("Գնորդն ունի ՀՎՀՀ ({0}): Իրավաբանական անձանցից կանխիկ վճարումն արգելված է: Գործողությունն ընդհատված է:", partnerTin), "Կանխավճար", MessageBoxImage.Warning);
            return false;
        }

        /// <summary>Prints the ECR prepayment receipt (mode 3); shows a warning when ECR fails.</summary>
        public static bool PrintPrepayment(decimal cashAmount, decimal cardAmount, string partnerTin, bool useExtPos, int? paymentSystem)
        {
            // Zero amounts would open the DLL prepayment window
            if (cashAmount + cardAmount <= 0) return true;
            string error;
            try
            {
                var server = EcrServer;
                var previousResult = server.Result;
                var response = server.PrintPrepaymentTicket(new EcrPaid
                {
                    PaidAmount = (double)cashAmount,
                    PaidAmountCard = (double)cardAmount,
                    UseExtPos = useExtPos,
                    PaymentSystem = paymentSystem
                }, string.IsNullOrWhiteSpace(partnerTin) ? null : partnerTin.Trim());
                if (response != null)
                {
                    MessageManager.OnMessage(string.Format("ՀԴՄ կանխավճարի կտրոնի տպումն իրականացել է հաջողությամբ: {0}", response.Rseq), MessageTypeEnum.Success);
                    return true;
                }
                // Result is not updated when the DLL stops before sending the request
                var result = server.Result;
                error = result != null && !ReferenceEquals(result, previousResult) && result.Code != EcrResponse.ResponseCodes.Ok
                    ? string.Format("{0} ({1})", result.Description, result.Code)
                    : "տպումը դադարեցվել է";
            }
            catch (Exception ex)
            {
                error = ex.Message;
            }
            var message = string.Format("ՀԴՄ կանխավճարի կտրոնի ({0:N}) տպումը ձախողվել է: {1}", cashAmount + cardAmount, error);
            MessageManager.OnMessage(message, MessageTypeEnum.Warning);
            return false;
        }

        /// <summary>Prints the prepayment receipt with the default payment system from the ECR settings.</summary>
        public static bool PrintPrepayment(decimal amount, bool isCash, string partnerTin, bool useExtPos)
        {
            var config = ApplicationManager.Settings.SettingsContainer.MemberSettings.EcrConfig;
            return PrintPrepayment(isCash ? amount : 0, isCash ? 0 : amount, partnerTin, useExtPos, useExtPos ? null : config.DefaultPaymentSystem);
        }

        internal static string GetBarcode(string text)
        {
            return Ecr.Manager.Helpers.MarkHelper.GetBarcode(text);
        }
    }
}
