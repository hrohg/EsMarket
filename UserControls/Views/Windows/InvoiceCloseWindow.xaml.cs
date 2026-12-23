using System.Windows;
using ES.Business.Managers;
using UserControls.ViewModels.Invoices;

namespace UserControls.Views.Windows
{
    public enum InvoiceCloseAction
    {
        /// <summary>The invoice stays open</summary>
        Cancel,
        Save,
        KeepDraft,
        Discard
    }

    /// <summary>
    /// Asks what to do with an invoice that is not saved when it is being closed
    /// </summary>
    public partial class InvoiceCloseWindow : Window
    {
        private InvoiceCloseAction _action = InvoiceCloseAction.Cancel;

        private InvoiceCloseWindow(InvoiceViewModel invoice)
        {
            InitializeComponent();
            var name = invoice.Title ?? string.Empty;
            var number = invoice.Invoice.InvoiceNumber;
            if (!string.IsNullOrEmpty(number) && !name.Contains(number)) name = string.Format("{0} {1}", name, number);
            Question.Text = string.Format("Պահպանե՞լ փոփոխությունները։ {0}", name.Trim());
            DiscardButton.IsEnabled = InvoiceDraftsManager.CanDiscard;
            if (!DiscardButton.IsEnabled) DiscardButton.ToolTip = "Դուք իրավունք չունեք հրաժարվել ապրանքագրից։";
        }

        /// <summary>Closing the window in any other way means Cancel</summary>
        public static InvoiceCloseAction Show(InvoiceViewModel invoice)
        {
            var owner = Application.Current != null ? Application.Current.MainWindow : null;
            var window = new InvoiceCloseWindow(invoice);
            if (owner != null && owner.IsVisible) window.Owner = owner;
            else window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            window.ShowDialog();
            return window._action;
        }

        private void OnSave(object sender, RoutedEventArgs e)
        {
            Close(InvoiceCloseAction.Save);
        }

        private void OnKeepDraft(object sender, RoutedEventArgs e)
        {
            Close(InvoiceCloseAction.KeepDraft);
        }

        private void OnDiscard(object sender, RoutedEventArgs e)
        {
            Close(InvoiceCloseAction.Discard);
        }

        private void Close(InvoiceCloseAction action)
        {
            _action = action;
            Close();
        }
    }
}
