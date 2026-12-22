using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using ES.Common.Models;

namespace UserControls.Controls
{
    /// <summary>
    /// Text-editor-like editor of ECR receipt header/footer lines: one text box per receipt line,
    /// the line is shown with its own format (alignment, bold, font size) and a toolbar changes the format of the current line.
    /// Keys: Enter splits the line (new line), Delete on an empty line removes it, Backspace/Delete join lines, Up/Down move between lines,
    /// Ctrl+B bold, Ctrl+L/E/R align, Ctrl+Up/Down font size.
    /// </summary>
    public partial class EcrReceiptEditor : UserControl
    {
        private readonly ObservableCollection<EcrReceiptLine> _items = new ObservableCollection<EcrReceiptLine>();
        private bool _isSyncing;

        public EcrReceiptEditor()
        {
            InitializeComponent();
            _items.CollectionChanged += OnItemsChanged;
        }

        #region Properties

        /// <summary>Lines being edited (the list of the model). The editor keeps it in step with <see cref="Items"/>.</summary>
        public static readonly DependencyProperty LinesProperty = DependencyProperty.Register(
            "Lines", typeof(IList<EcrReceiptLine>), typeof(EcrReceiptEditor), new PropertyMetadata(null, OnLinesPropertyChanged));

        public IList<EcrReceiptLine> Lines
        {
            get { return (IList<EcrReceiptLine>)GetValue(LinesProperty); }
            set { SetValue(LinesProperty, value); }
        }

        public static readonly DependencyProperty SelectedLineProperty = DependencyProperty.Register(
            "SelectedLine", typeof(EcrReceiptLine), typeof(EcrReceiptEditor), new PropertyMetadata(null, OnSelectedLinePropertyChanged));

        public EcrReceiptLine SelectedLine
        {
            get { return (EcrReceiptLine)GetValue(SelectedLineProperty); }
            set { SetValue(SelectedLineProperty, value); }
        }

        private static readonly DependencyPropertyKey HasSelectedLinePropertyKey = DependencyProperty.RegisterReadOnly(
            "HasSelectedLine", typeof(bool), typeof(EcrReceiptEditor), new PropertyMetadata(false));

        public static readonly DependencyProperty HasSelectedLineProperty = HasSelectedLinePropertyKey.DependencyProperty;

        public bool HasSelectedLine
        {
            get { return (bool)GetValue(HasSelectedLineProperty); }
        }

        public ObservableCollection<EcrReceiptLine> Items { get { return _items; } }

        #endregion Properties

        #region Synchronization

        private static void OnLinesPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((EcrReceiptEditor)d).LoadLines();
        }

        private static void OnSelectedLinePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            d.SetValue(HasSelectedLinePropertyKey, e.NewValue != null);
        }

        private void LoadLines()
        {
            _isSyncing = true;
            try
            {
                _items.Clear();
                if (Lines != null) foreach (var line in Lines) _items.Add(line);
            }
            finally
            {
                _isSyncing = false;
            }
            SelectedLine = _items.FirstOrDefault();
        }

        private void OnItemsChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (_isSyncing || Lines == null) return;
            Lines.Clear();
            foreach (var line in _items) Lines.Add(line);
        }

        #endregion Synchronization

        #region Line operations

        private EcrReceiptLine InsertLine(int index, EcrReceiptLine formatFrom, string text)
        {
            var line = new EcrReceiptLine
            {
                Text = text,
                Align = formatFrom != null ? formatFrom.Align : EcrReceiptLine.AlignLeft,
                Bold = formatFrom != null && formatFrom.Bold,
                FontSize = formatFrom != null ? formatFrom.FontSize : EcrReceiptLine.DefaultFontSize
            };
            _items.Insert(Math.Max(0, Math.Min(index, _items.Count)), line);
            FocusLine(line, 0);
            return line;
        }

        private void RemoveLine(EcrReceiptLine line)
        {
            var index = _items.IndexOf(line);
            if (index < 0) return;
            _items.RemoveAt(index);
            if (_items.Count == 0)
            {
                SelectedLine = null;
                return;
            }
            var next = _items[Math.Min(index, _items.Count - 1)];
            FocusLine(next, -1);
        }

        private void MoveLine(EcrReceiptLine line, int offset)
        {
            var index = _items.IndexOf(line);
            var newIndex = index + offset;
            if (index < 0 || newIndex < 0 || newIndex >= _items.Count) return;
            _items.Move(index, newIndex);
            FocusLine(line, -1);
        }

        private static void ChangeFontSize(EcrReceiptLine line, int delta)
        {
            line.FontSize = Math.Max(EcrReceiptLine.MinFontSize, Math.Min(EcrReceiptLine.MaxFontSize, line.FontSize + delta));
        }

        /// <summary>Selects the line and puts the caret in it (caret &lt; 0 - at the end of the text).</summary>
        private void FocusLine(EcrReceiptLine line, int caret)
        {
            SelectedLine = line;
            Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                var container = LinesItemsControl.ItemContainerGenerator.ContainerFromItem(line) as DependencyObject;
                var textBox = container != null ? FindChild<TextBox>(container) : null;
                if (textBox == null) return;
                textBox.Focus();
                var length = textBox.Text != null ? textBox.Text.Length : 0;
                textBox.CaretIndex = caret < 0 || caret > length ? length : caret;
            }));
        }

        private static T FindChild<T>(DependencyObject parent) where T : DependencyObject
        {
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                var result = child as T ?? FindChild<T>(child);
                if (result != null) return result;
            }
            return null;
        }

        #endregion Line operations

        #region Event handlers

        private void OnLineGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            var line = ((FrameworkElement)sender).DataContext as EcrReceiptLine;
            if (line != null) SelectedLine = line;
        }

        private void OnLinePreviewKeyDown(object sender, KeyEventArgs e)
        {
            var textBox = (TextBox)sender;
            var line = textBox.DataContext as EcrReceiptLine;
            if (line == null) return;
            var index = _items.IndexOf(line);
            var text = textBox.Text ?? string.Empty;
            var caret = textBox.CaretIndex;
            var hasSelection = textBox.SelectionLength > 0;
            var ctrl = (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;

            if (ctrl)
            {
                switch (e.Key)
                {
                    case Key.B: line.Bold = !line.Bold; e.Handled = true; break;
                    case Key.L: line.Align = EcrReceiptLine.AlignLeft; e.Handled = true; break;
                    case Key.E: line.Align = EcrReceiptLine.AlignCenter; e.Handled = true; break;
                    case Key.R: line.Align = EcrReceiptLine.AlignRight; e.Handled = true; break;
                    case Key.Up: ChangeFontSize(line, 1); e.Handled = true; break;
                    case Key.Down: ChangeFontSize(line, -1); e.Handled = true; break;
                }
                return;
            }

            switch (e.Key)
            {
                case Key.Enter:
                    if (hasSelection)
                    {
                        text = text.Remove(textBox.SelectionStart, textBox.SelectionLength);
                        caret = textBox.SelectionStart;
                    }
                    line.Text = text.Substring(0, caret);
                    InsertLine(index + 1, line, text.Substring(caret));
                    e.Handled = true;
                    break;

                case Key.Back:
                    if (hasSelection || caret > 0) break;
                    if (index > 0)
                    {
                        var previous = _items[index - 1];
                        var join = (previous.Text ?? string.Empty).Length;
                        previous.Text = (previous.Text ?? string.Empty) + text;
                        _items.Remove(line);
                        FocusLine(previous, join);
                        e.Handled = true;
                    }
                    else if (text.Length == 0 && _items.Count > 1)
                    {
                        RemoveLine(line);
                        e.Handled = true;
                    }
                    break;

                case Key.Delete:
                    if (!hasSelection && text.Length == 0)
                    {
                        RemoveLine(line);
                        e.Handled = true;
                        break;
                    }
                    if (hasSelection || caret < text.Length || index >= _items.Count - 1) break;
                    var next = _items[index + 1];
                    line.Text = text + (next.Text ?? string.Empty);
                    _items.Remove(next);
                    FocusLine(line, text.Length);
                    e.Handled = true;
                    break;

                case Key.Up:
                    if (index > 0) FocusLine(_items[index - 1], caret);
                    e.Handled = true;
                    break;

                case Key.Down:
                    if (index < _items.Count - 1) FocusLine(_items[index + 1], caret);
                    e.Handled = true;
                    break;
            }
        }

        private void OnPaperMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            // A click on the empty part of the paper: the first line when there is none, otherwise the end of the last line.
            if (_items.Count == 0) InsertLine(0, null, string.Empty);
            else FocusLine(_items[_items.Count - 1], -1);
            e.Handled = true;
        }

        /// <summary>Hides the toolbar overflow grip: all tools always fit.</summary>
        private void OnToolBarLoaded(object sender, RoutedEventArgs e)
        {
            var toolBar = (ToolBar)sender;
            var overflowGrid = toolBar.Template.FindName("OverflowGrid", toolBar) as FrameworkElement;
            if (overflowGrid != null) overflowGrid.Visibility = Visibility.Collapsed;
            var mainPanelBorder = toolBar.Template.FindName("MainPanelBorder", toolBar) as FrameworkElement;
            if (mainPanelBorder != null) mainPanelBorder.Margin = new Thickness(0);
        }

        private void OnMoveUpClick(object sender, RoutedEventArgs e)
        {
            if (SelectedLine != null) MoveLine(SelectedLine, -1);
        }

        private void OnMoveDownClick(object sender, RoutedEventArgs e)
        {
            if (SelectedLine != null) MoveLine(SelectedLine, 1);
        }

        private void OnFontSizeDropDownClosed(object sender, EventArgs e)
        {
            if (SelectedLine != null) FocusLine(SelectedLine, -1);
        }

        #endregion Event handlers
    }

    /// <summary>int value == int parameter (for the alignment toggle buttons); back: checked -> parameter.</summary>
    public class EcrIntEqualsConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value is int && parameter != null && (int)value == int.Parse(parameter.ToString(), CultureInfo.InvariantCulture);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value is bool && (bool)value ? int.Parse(parameter.ToString(), CultureInfo.InvariantCulture) : Binding.DoNothing;
        }
    }

    /// <summary>True when the two values are the same object (marks the current line).</summary>
    public class EcrReferenceEqualsConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            return values != null && values.Length == 2 && values[0] != null && ReferenceEquals(values[0], values[1]);
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
