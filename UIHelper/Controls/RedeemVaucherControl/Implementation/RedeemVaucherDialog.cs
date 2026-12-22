using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UIHelper.Core.Primitives;
using UIHelper.Controls.RedeemVaucherControl.ViewModel;

namespace UIHelper.Controls.RedeemVaucherControl.Implementation
{
    public class RedeemVaucherDialog : Core.Primitives.WindowControl
    {
      public RedeemVaucherDialog()
        {
            DataContext = new RedeemVaucherViewModel();
        }
    }
}
