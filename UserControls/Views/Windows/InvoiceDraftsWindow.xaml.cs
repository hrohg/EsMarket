using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using UserControls.ViewModels.Invoices;

namespace UserControls.Views.Windows
{
    /// <summary>
    /// Interaction logic for InvoiceDraftsWindow.xaml
    /// </summary>
    public partial class InvoiceDraftsWindow : Window
    {
        public InvoiceDraftsWindow(InvoiceDraftsViewModel viewModel)
        {
            InitializeComponent();
            viewModel.ClosingEvent += (sender, e) => Close();
            DataContext = viewModel;
        }

        private void OnRowDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var item = ((DataGridRow)sender).DataContext as InvoiceDraftItem;
            var command = ((InvoiceDraftsViewModel)DataContext).OpenItemCommand;
            if (command.CanExecute(item)) command.Execute(item);
        }
    }
}
