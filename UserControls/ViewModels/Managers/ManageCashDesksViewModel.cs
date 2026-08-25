using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using ES.Business.Managers;
using ES.Common.Helpers;
using ES.Common.Managers;
using ES.Common.ViewModels.Base;
using ES.DataAccess.Models;

namespace UserControls.ViewModels.Managers
{
    public class ManageCashDesksViewModel : DocumentViewModel
    {
        #region Internal properties
        private CashDesk _selectedItem;
        private string _filterText;

        #endregion Internal properties

        #region External properties
        public ObservableCollection<CashDesk> Items { get; set; }

        public CashDesk SelectedItem
        {
            get { return _selectedItem; }
            set { _selectedItem = value; RaisePropertyChanged("SelectedItem"); }
        }

        public string FilterText
        {
            get { return _filterText; }
            set { _filterText = value; }
        }
        #endregion External properties

        #region Contructors
        public ManageCashDesksViewModel()
        {
            Items = new ObservableCollection<CashDesk>();
            Initialize();
        }

        #endregion Constructors

        #region Internal methods
        private void Initialize()
        {
            Title = "Դրամարկղերի խմբագրում";

            Update();

            CleanCommand = new RelayCommand(OnClean, () => { return Items != null && Items.Any(s => s.Id == SelectedItem.Id) && SelectedItem != null; });
        }

        private void Update()
        {
            var cashDasks = CashDeskManager.GetAllCashDesks();
            foreach (var item in cashDasks)
            {
                if (Items.Any(s => s.Id == item.Id)) continue;
                Items.Add(item);
            }            
            SelectedItem = new CashDesk { MemberId = ApplicationManager.Member.Id, Id = Guid.NewGuid() };
        }
        private void OnClean()
        {
            MessageBoxResult result = MessageBox.Show($"Դուք իսկապե՞ս ցանկանում եք մաքրել '{SelectedItem.Name}' դրամարկղը:", "Դրամարկղի մաքրում", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result != MessageBoxResult.Yes) return;

            if (!CashDeskManager.CleanCashDesk(SelectedItem.Id)) return;
            SelectedItem.Total = 0;
            Update();
            MessageManager.OnMessage("Դրամարկղի խմբագրումն իրականացել է հաջողությամբ:");
        }

        #endregion Internal methods

        #region Commands

        private ICommand _newCommand;
        public ICommand NewCommand { get { return _newCommand ?? (_newCommand = new RelayCommand(OnNew, CanNew)); } }

        private bool CanNew(object obj)
        {
            return Items.Any(s => s.Id == SelectedItem.Id);
        }

        private void OnNew(object obj)
        {
            SelectedItem = new CashDesk { Id = Guid.NewGuid(), MemberId = ApplicationManager.Member.Id };
        }

        private ICommand _addCommand;
        public ICommand AddCommand { get { return _addCommand ?? (_addCommand = new RelayCommand(OnAdd, CanAdd)); } }

        private bool CanAdd(object obj)
        {
            return Items.All(s => s.Id != SelectedItem.Id);
        }

        private void OnAdd(object obj)
        {
            if (!CashDeskManager.ManageCashDesk(SelectedItem)) return;
            Update();
            MessageManager.OnMessage("Դրամարկղի ավելացումն իրականացել է հաջողությամբ:");
        }
        private ICommand _editCommand;
        public ICommand EditCommand { get { return _editCommand ?? (_editCommand = new RelayCommand(OnEdit, CanEdit)); } }

        private bool CanEdit(object obj)
        {
            return Items.Any(s => s.Id == SelectedItem.Id);
        }

        private void OnEdit(object obj)
        {
            if (!CashDeskManager.ManageCashDesk(SelectedItem)) return;
            Update();
            MessageManager.OnMessage("Դրամարկղի խմբագրումն իրականացել է հաջողությամբ:");
        }
        public ICommand CleanCommand { get; private set; }
        #endregion
    }
}
