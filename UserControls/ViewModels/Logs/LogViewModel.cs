using ES.Common.Helpers;
using ES.Common.Models;
using ES.Common.ViewModels.Base;
using Microsoft.Win32;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Runtime.Remoting.Contexts;
using System.Text;
using System.Windows;
using System.Windows.Input;
using Xceed.Wpf.AvalonDock.Layout;

namespace UserControls.ViewModels.Logs
{
    public class LogViewModel : ToolsViewModel
    {
        #region Internal properties
        private readonly object _sync = new object();

        private readonly StringBuilder _logBuilder = new StringBuilder();
        private readonly StringBuilder _lineBuilder = new StringBuilder();
        private int _lineCount = 0;
        #endregion Internal properties

        #region External properties
        public ObservableCollection<MessageModel> Logs { get; } = new ObservableCollection<MessageModel>();

        #region Current Log
        private MessageModel _currentLog;
        public MessageModel CurrentLog
        {
            get { return _currentLog; }
            private set
            {
                if (_currentLog == value) return;
                _currentLog = value;
                RaisePropertyChanged("CurrentLog");
            }
        }

        private string _lineNumbers;
        public string LineNumbers
        {
            get => _lineNumbers;
            set { _lineNumbers = value; RaisePropertyChanged(() => LineNumbers); }
        }
        private string _allLogsText;
        public string AllLogsText
        {
            get => _allLogsText;
            set { _allLogsText = value; RaisePropertyChanged(() => AllLogsText); }
        }
        #endregion Current Log

        #endregion External properties

        #region Commands
        public ICommand SaveAllCommand { get; private set; }
        public ICommand SaveSelectedCommand { get; private set; }
        #endregion Commands

        #region Constructors

        public LogViewModel()
        {
            Initialize();
        }
        #endregion Constructors

        #region External methods

        public void AddLog(MessageModel log, bool logMessage = true)
        {
            if (Application.Current != null)
                Application.Current.Dispatcher.Invoke(new Action(() =>
                {
                    lock (_sync)
                    {
                        //if(logMessage) Logs.Insert(0, log);
                        if (logMessage) Logs.Add(log);
                        CurrentLog = log;
                    }

                    AppendToAllLogsText(log);
                }));
        }
        #endregion External methods

        #region Internal methods

        private void Initialize()
        {
            Title = "Ստացված հաղորդագրություններ";
            CanFloat = true;
            IsClosable = false;
            AnchorSide = AnchorSide.Bottom;

            InitializeCommands();
        }

        private void InitializeCommands()
        {
            SaveAllCommand = new RelayCommand(SaveAll, CanSave);
            SaveSelectedCommand = new RelayCommand<string>(SaveSelected, CanSaveSelected);
        }

        private void AppendToAllLogsText(MessageModel log)
        {
            _lineCount++;

            _logBuilder.AppendLine(log.Message);
            _lineBuilder.AppendLine(_lineCount.ToString());

            AllLogsText = _logBuilder.ToString();
            LineNumbers = _lineBuilder.ToString();
        }

        private bool CanSave()
        {
            return Logs.Count > 0;
        }

        private void SaveAll()
        {
            string logText = string.Empty;
            for (int i = 0; i < Logs.Count; ++i)
            {
                MessageModel log = Logs[i];
                logText += $"{i} {log.Date} {log.Message}" + Environment.NewLine;
            }

            SaveToFile(logText);
        }

        private bool CanSaveSelected(string selectedText)
        {
            return !string.IsNullOrEmpty(selectedText);
        }

        private void SaveSelected(string selectedText)
        {
            if (!string.IsNullOrEmpty(selectedText))
                SaveToFile(selectedText);
        }

        private void SaveToFile(string text)
        {
            SaveFileDialog dlg = new SaveFileDialog
            {
                Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*"
            };

            if (dlg.ShowDialog() == true)
            {
                File.WriteAllText(dlg.FileName, text);
            }
        }
        #endregion Internal methods
    }
}
