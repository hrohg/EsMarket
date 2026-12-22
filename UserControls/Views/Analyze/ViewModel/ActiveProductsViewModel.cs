using ES.Business.Managers;
using ES.Business.Models.Products;
using ES.Common.ViewModels.Base;
using System.Collections.ObjectModel;

namespace UserControls.Views.Analyze.ViewModel
{
    public class ActiveProductsViewModel : DocumentViewModelBase
    {
        public ObservableCollection<ActiveProductModel> Items { get; set; }
        public ActiveProductsViewModel()
        {
            Title = "Ապրանքներ";
            Description = "Ակտիվ ապրանքներ";
            Items = new ObservableCollection<ActiveProductModel>(AnalyseManager.Instance.GetActiveProducts());
        }
        
    }
}
