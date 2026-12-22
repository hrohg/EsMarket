using System;
using System.Windows.Input;
using System.Windows.Threading;
using ES.Common.Enumerations;
using ES.Common.Helpers;
using ES.Common.Models;
using ES.Common.ViewModels.Base;

namespace UserControls.ViewModels.Logs
{
    /// <summary>
    /// Small notification about the last received message. Closes by itself.
    /// </summary>
    public class MessageNotificationViewModel : ViewModelBase
    {
        private readonly DispatcherTimer _closeTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };

        public string Title { get; private set; }
        public MessageTypeEnum MessageType { get; private set; }
        public bool IsOpen { get; private set; }

        public ICommand OpenCommand { get; private set; }
        public ICommand CloseCommand { get; private set; }

        public MessageNotificationViewModel(Action onOpen)
        {
            _closeTimer.Tick += (s, e) => Close();
            CloseCommand = new RelayCommand(Close);
            OpenCommand = new RelayCommand(() => { Close(); onOpen(); });
        }

        public void Show(MessageModel message)
        {
            // Most messages have no title, the text is shown instead
            Title = string.IsNullOrWhiteSpace(message.Title) ? message.Message : message.Title;
            MessageType = message.MessageType;
            RaisePropertyChanged(() => Title);
            RaisePropertyChanged(() => MessageType);
            SetIsOpen(true);

            _closeTimer.Stop();
            _closeTimer.Start();
        }

        private void Close()
        {
            _closeTimer.Stop();
            SetIsOpen(false);
        }

        private void SetIsOpen(bool value)
        {
            IsOpen = value;
            RaisePropertyChanged(() => IsOpen);
        }
    }
}
