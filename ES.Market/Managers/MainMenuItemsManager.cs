using ES.Business.Managers;
using ES.Common.Enumerations;
using ES.Common.Helpers;
using ES.Common.Managers;
using ES.Common.Models;
using System;
using System.Windows;
using System.Windows.Input;
using UserControls.Helpers;

namespace ES.Market.Managers
{
    public class MainMenuItemsManager
    {
        // Lazy singleton instance (thread-safe by default)
        private static readonly Lazy<MainMenuItemsManager> _instance = new Lazy<MainMenuItemsManager>(() => new MainMenuItemsManager());

        public static MainMenuItemsManager Instance => _instance.Value;



        private MainMenuItemsManager()
        {

        }
        #region Admin Commands

        public static ICommand GetRemoveStockesCommand()
        {
            return new RelayCommand(Instance.OnRemoveStock, Instance.CanRemoveStock);
        }
        public static ICommand GetRemoveCashDesksCommand()
        {
            return new RelayCommand(Instance.OnRemoveCashDesk, Instance.CanRemoveCashDesk);
        }
        #endregion Admin Commands

        #region Admin Menu Items

        private bool CanRemoveStock()
        {
            return ApplicationManager.IsInRole(UserRoleEnum.Admin);
        }

        private void OnRemoveStock()
        {
            const string progressKey = "remove stocks";
            if (MessageBox.Show("Հաստատե՞լ պահեստի հեռացումը: Պահեստնին առնչվող ողջ տվյալները կհեռացվեն:", "Պահեստի հեռացում", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            {
                return;
            }
            
            ApplicationManager.SetProgress(progressKey, 0);            
            DatabaseManager.RemoveStockes(progressKey);
            ApplicationManager.RemoveProgress(progressKey);
        }

        private bool CanRemoveCashDesk()
        {
            return ApplicationManager.IsInRole(UserRoleEnum.Admin);
        }

        private void OnRemoveCashDesk()
        {
            const string progressKey = "remove ashDesk";
            if (MessageBox.Show("Հաստատե՞լ դրամարկի հեռացումը: Դրամարկղին առնչվող ողջ տվյալները կհեռացվեն:", "Դրամարկղի հեռացում", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            {
                return;
            }
            
            ApplicationManager.SetProgress(progressKey, 0);            
            DatabaseManager.RemoveCashDesk(progressKey);
            ApplicationManager.RemoveProgress(progressKey);
        }

        #endregion  Admin Menu Items
    }
}
