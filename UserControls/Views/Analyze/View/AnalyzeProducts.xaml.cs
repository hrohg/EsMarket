using UserControls.Views.Analyze.ViewModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace UserControls.Views.Analyze.View
{
    /// <summary>
    /// Interaction logic for AnalyzeProducts.xaml
    /// </summary>
    public partial class AnalyzeProducts : Window
    {
        public AnalyzeProducts()
        {
            InitializeComponent();
            DataContext = new AnalyzeProductsViewModel();
        }
    }
}
