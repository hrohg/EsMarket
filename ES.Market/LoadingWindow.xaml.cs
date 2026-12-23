using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ES.Common.Helpers;

namespace ES.Market
{
    /// <summary>
    /// Splash image that can also run steps and show their progress
    /// </summary>
    public partial class LoadingWindow : Window
    {
        /// <summary>The steps can be done in no time: long enough to read what was done</summary>
        private static readonly TimeSpan MinDuration = TimeSpan.FromSeconds(1);
        private static readonly TimeSpan CloseOthersTimeout = TimeSpan.FromSeconds(30);

        private readonly Rect _screen;
        private DispatcherFrame _questionFrame;
        private int _answer;
        private bool _canClose;

        /// <param name="screen">Working area to be centered in</param>
        /// <param name="fromDevice">Device pixels to WPF units, the image is shown in its own pixels</param>
        public LoadingWindow(Rect screen, Matrix fromDevice)
        {
            InitializeComponent();
            _screen = screen;

            var image = new BitmapImage(new Uri("pack://application:,,,/ES.Market;component/Application.png"));
            Picture.Source = image;
            Picture.Width = image.PixelWidth * fromDevice.M11;
            Picture.Height = image.PixelHeight * fromDevice.M22;

            SizeChanged += (s, e) => MoveToCenter();
        }

        #region External methods
        /// <summary>
        /// Shows a question in the window
        /// </summary>
        /// <returns>Index of the button, -1: the window was closed</returns>
        public int Ask(string title, string message, params string[] buttons)
        {
            var previousTitle = TitleText.Text;
            TitleText.Text = title;
            QuestionText.Text = message;
            ButtonsPanel.Children.Clear();
            for (var i = 0; i < buttons.Length; i++)
            {
                var index = i;
                var button = new Button { Content = buttons[i], Height = 26, Width = double.NaN, MinWidth = 70, Padding = new Thickness(10, 0, 10, 0), Margin = new Thickness(i == 0 ? 0 : 6, 0, 0, 0) };
                button.Click += (s, e) => SetAnswer(index);
                ButtonsPanel.Children.Add(button);
            }
            StepsPanel.Visibility = Visibility.Visible;
            ProgressPanel.Visibility = Visibility.Collapsed;
            QuestionPanel.Visibility = Visibility.Visible;
            ShowInTaskbar = true;
            Activate();

            _answer = -1;
            _questionFrame = new DispatcherFrame();
            Dispatcher.PushFrame(_questionFrame);
            _questionFrame = null;

            ShowInTaskbar = false;
            QuestionPanel.Visibility = Visibility.Collapsed;
            ProgressPanel.Visibility = Visibility.Visible;
            TitleText.Text = previousTitle;
            return _answer;
        }

        /// <summary>
        /// Runs the steps in the background and returns when they are done. The window stays open.
        /// </summary>
        /// <returns>False: the user has chosen to close the program</returns>
        public bool Run(IList<LoadingStep> steps)
        {
            if (steps == null || steps.Count == 0) return true;

            var time = Stopwatch.StartNew();
            StepsPanel.Visibility = Visibility.Visible;
            Progress.Maximum = steps.Count;
            for (var i = 0; i < steps.Count; i++)
            {
                Progress.Value = i;
                StepText.Text = string.Format("{0} ({1}/{2})", steps[i].Name, i + 1, steps.Count);
                if (!Run(steps[i])) return false;
            }
            Progress.Value = steps.Count;
            if (time.Elapsed < MinDuration) Wait(Task.Delay(MinDuration - time.Elapsed));
            return true;
        }

        /// <summary>Closes the window when the UI thread is free again, i.e. when the next window has been laid out</summary>
        public void CloseWhenIdle()
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(CloseNow));
        }

        public void CloseNow()
        {
            if (_canClose) return;
            _canClose = true;
            Close();
        }
        #endregion External methods

        #region Internal methods
        private bool Run(LoadingStep step)
        {
            while (true)
            {
                var othersCount = step.IsExclusive ? GetOthersCount() : 0;
                string message;
                if (othersCount > 0)
                {
                    message = string.Format("Ծրագիրը բաց է ևս {0} օրինակով։\nՏվյալները թարմացնելու համար փակեք ծրագրի բոլոր մյուս օրինակները և նորից փորձեք։", othersCount);
                }
                else
                {
                    var error = Wait(Task.Run(step.Action));
                    if (error == null) return true;
                    message = string.Format("Թարմացումը չհաջողվեց. {0}։\n{1}\n\nՓակեք ծրագրի բոլոր մյուս օրինակները և նորից փորձեք։", step.Name, error.Message);
                }
                const string retry = "Կրկնել", exit = "Փակել ծրագիրը", closeOthers = "Փակել մյուսները և կրկնել";
                var buttons = GetOthersCount() > 0 ? new[] { closeOthers, retry, exit } : new[] { retry, exit };
                var answer = Ask(TitleText.Text, message, buttons);
                if (answer < 0 || buttons[answer] == exit) return false;
                if (buttons[answer] == closeOthers) CloseOthers();
            }
        }

        /// <summary>Waits without freezing the window</summary>
        private Exception Wait(Task task)
        {
            var frame = new DispatcherFrame();
            task.ContinueWith(t => frame.Continue = false, TaskScheduler.Default);
            Dispatcher.PushFrame(frame);
            return task.Exception != null ? task.Exception.GetBaseException() : null;
        }

        private void SetAnswer(int answer)
        {
            if (_questionFrame == null) return;
            _answer = answer;
            _questionFrame.Continue = false;
        }

        /// <summary>
        /// Asks the other copies to close, as if their windows were closed by the user: they still ask about unsaved data and are never killed.
        /// </summary>
        private void CloseOthers()
        {
            var stepText = StepText.Text;
            StepText.Text = "Սպասում ենք մյուս օրինակների փակվելուն…";
            Progress.IsIndeterminate = true;
            Wait(Task.Run(async () =>
            {
                UseOthers(others => others.ForEach(s => s.CloseMainWindow()));
                var time = Stopwatch.StartNew();
                while (time.Elapsed < CloseOthersTimeout && GetOthersCount() > 0) await Task.Delay(300);
            }));
            Progress.IsIndeterminate = false;
            StepText.Text = stepText;
        }

        private static int GetOthersCount()
        {
            var count = 0;
            UseOthers(others => count = others.Count);
            return count;
        }

        /// <summary>Other running copies of the program of the same Windows session</summary>
        private static void UseOthers(Action<List<Process>> action)
        {
            using (var current = Process.GetCurrentProcess())
            {
                var processes = Process.GetProcessesByName(current.ProcessName);
                try
                {
                    action(processes.Where(s => s.Id != current.Id && s.SessionId == current.SessionId).ToList());
                }
                catch (InvalidOperationException)
                {
                    //One of them has just been closed
                }
                finally
                {
                    foreach (var process in processes) process.Dispose();
                }
            }
        }

        private void MoveToCenter()
        {
            Left = _screen.Left + (_screen.Width - ActualWidth) / 2;
            Top = _screen.Top + (_screen.Height - ActualHeight) / 2;
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (!_canClose)
            {
                // Alt+F4: the same as the exit button when there is a question, otherwise a step is running
                e.Cancel = true;
                SetAnswer(-1);
            }
            base.OnClosing(e);
        }

        #endregion Internal methods
    }
}
