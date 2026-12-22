using System.Windows;

namespace UIHelper.Controls.WindowControl.Interfaces
{
    public interface IChangeWindowstate
    {
        void ChangeWindowState(WindowState state);
        void RestoreWindowState();
    }
}
