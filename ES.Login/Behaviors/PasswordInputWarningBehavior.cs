using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ES.Login.Behaviors
{
    /// <summary>
    /// While a PasswordBox has keyboard focus, exposes a warning text when CapsLock is on
    /// or the current keyboard layout is not English.
    /// </summary>
    public static class PasswordInputWarningBehavior
    {
        public static readonly DependencyProperty IsEnabledProperty =
            DependencyProperty.RegisterAttached(
                "IsEnabled",
                typeof(bool),
                typeof(PasswordInputWarningBehavior),
                new PropertyMetadata(false, OnIsEnabledChanged));

        public static bool GetIsEnabled(DependencyObject obj)
        {
            return (bool)obj.GetValue(IsEnabledProperty);
        }

        public static void SetIsEnabled(DependencyObject obj, bool value)
        {
            obj.SetValue(IsEnabledProperty, value);
        }

        public static readonly DependencyProperty WarningProperty =
            DependencyProperty.RegisterAttached(
                "Warning",
                typeof(string),
                typeof(PasswordInputWarningBehavior),
                new PropertyMetadata(string.Empty));

        public static string GetWarning(DependencyObject obj)
        {
            return (string)obj.GetValue(WarningProperty);
        }

        public static void SetWarning(DependencyObject obj, string value)
        {
            obj.SetValue(WarningProperty, value);
        }

        // The box whose warning is currently tracked.
        private static PasswordBox _focused;

        private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var passwordBox = d as PasswordBox;
            if (passwordBox == null) return;

            if ((bool)e.NewValue)
            {
                passwordBox.GotKeyboardFocus += OnGotKeyboardFocus;
                // LostFocus, not LostKeyboardFocus: the latter also fires when the window is deactivated for a moment
                // (e.g. by the Windows language switcher), which made the warning blink.
                passwordBox.LostFocus += OnLostFocus;
                passwordBox.Unloaded += OnLostFocus;
                passwordBox.PreviewKeyDown += OnPreviewKey;
                passwordBox.PreviewKeyUp += OnPreviewKey;
            }
            else
            {
                passwordBox.GotKeyboardFocus -= OnGotKeyboardFocus;
                passwordBox.LostFocus -= OnLostFocus;
                passwordBox.Unloaded -= OnLostFocus;
                passwordBox.PreviewKeyDown -= OnPreviewKey;
                passwordBox.PreviewKeyUp -= OnPreviewKey;
                Stop(passwordBox);
            }
        }

        private static void OnGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            var passwordBox = (PasswordBox)sender;
            if (_focused != null && _focused != passwordBox) Stop(_focused);

            _focused = passwordBox;
            InputLanguageManager.Current.InputLanguageChanged -= OnInputLanguageChanged;
            InputLanguageManager.Current.InputLanguageChanged += OnInputLanguageChanged;
            Update(_focused);
        }

        private static void OnLostFocus(object sender, RoutedEventArgs e)
        {
            Stop((PasswordBox)sender);
        }

        private static void OnPreviewKey(object sender, KeyEventArgs e)
        {
            Update((PasswordBox)sender);
        }

        private static void OnInputLanguageChanged(object sender, InputLanguageEventArgs e)
        {
            if (_focused != null) Update(_focused);
        }

        private static void Stop(PasswordBox passwordBox)
        {
            if (_focused == passwordBox)
            {
                InputLanguageManager.Current.InputLanguageChanged -= OnInputLanguageChanged;
                _focused = null;
            }
            SetWarning(passwordBox, string.Empty);
        }

        private static void Update(PasswordBox passwordBox)
        {
            var warnings = new List<string>();

            if (Keyboard.IsKeyToggled(Key.CapsLock))
                warnings.Add("⚠ Caps Lock-ը միացված է");

            var language = InputLanguageManager.Current.CurrentInputLanguage;
            if (language != null && language.TwoLetterISOLanguageName != "en")
                warnings.Add(string.Format("⚠ Ստեղնաշարն անգլերեն չէ ({0})", language.TwoLetterISOLanguageName.ToUpperInvariant()));

            SetWarning(passwordBox, string.Join("\n", warnings));
        }
    }
}
