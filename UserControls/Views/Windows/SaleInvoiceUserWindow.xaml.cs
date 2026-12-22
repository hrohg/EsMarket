using ES.Common.Utilits;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using UserControls.ViewModels.Invoices;

namespace UserControls.Views.Windows
{
    /// <summary>
    /// Interaction logic for SaleInvoiceUserWindow.xaml
    /// </summary>
    public partial class SaleInvoiceUserWindow : Window
    {
        public SaleInvoiceUserWindow(OutputOrderViewModel vm, MonitorInfo screen)
        {
            DataContext = vm;
            InitializeComponent();
            Initialize(screen);
        }

        private void Initialize(MonitorInfo screen)
        {
            
            if (screen == null) return;

            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = screen.Bounds.Left;
            Top = screen.Bounds.Top;
            Width = screen.Bounds.Width;
            Height = screen.Bounds.Height;            
        }
    }
}
