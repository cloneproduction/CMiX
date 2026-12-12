// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Threading;
using CMiX.UI.Controls.Buttons;

namespace CMiX.UI.Search
{
    // The search field with a magnifier. The lists with a search (ListGroupedSearch, ListPickerSearch) and the drop-downs with a
    // search (see ComboBoxSearch) use this one control, so every search field looks and works the same. A key of the field
    // goes up to this control as a normal routed event. ShowsClear adds a clear button inside the field.
    public partial class TextBoxSearch : UserControl
    {
        static TextBoxSearch()
        {
            TextProperty.Changed.AddClassHandler<TextBoxSearch>((box, _) => box.UpdateClear());
            ShowsClearProperty.Changed.AddClassHandler<TextBoxSearch>((box, _) => box.UpdateClear());
            IsReadOnlyProperty.Changed.AddClassHandler<TextBoxSearch>((box, _) => box.UpdateClear());
        }

        public TextBoxSearch()
        {
            InitializeComponent();
            UpdateClear();
        }

        // True: a clear button is inside the field, at its right, while the field holds text. False by default.
        public static readonly StyledProperty<bool> ShowsClearProperty =
            AvaloniaProperty.Register<TextBoxSearch, bool>(nameof(ShowsClear));

        public bool ShowsClear
        {
            get => GetValue(ShowsClearProperty);
            set => SetValue(ShowsClearProperty, value);
        }

        // The name of the clear button, so a test or an owner can find it.
        public const string ClearPartName = "PART_Clear";

        // The clear button. It exists only after ShowsClear was set, so a field without it has the same parts as before.
        private Button? clear;

        // The square cell of the clear button. It is the inner content at the right of the field while ShowsClear is true.
        private Panel? clearCell;

        // For the tests: the clear button, or null.
        internal Button? ClearButton => clear;

        private void UpdateClear()
        {
            if (PART_Search == null)
                return;

            if (ShowsClear && clear == null)
            {
                clear = CreateClear();
                clearCell = CreateSquareCell(clear);
            }

            // The cell of the clear button keeps its room while the button is hidden, so the text does not move.
            if (ShowsClear)
                PART_Search.InnerRightContent = clearCell;
            else
                PART_Search.InnerRightContent = null;

            if (clear != null)
            {
                clear.IsVisible = ShowsClear && !string.IsNullOrEmpty(Text);
                clear.IsEnabled = !IsReadOnly;
            }
        }

        // The button is a flat icon button: it has no fill. It takes no focus, and is disabled while the field is read only.
        private Button CreateClear()
        {
            var button = new ButtonIcon
            {
                IconKey = "Close",
                Name = ClearPartName,
                Width = double.NaN,
                Height = double.NaN,
                Focusable = false,
            };
            ToolTip.SetTip(button, "Clear");
            button.Click += OnClearClick;
            return button;
        }

        // A square cell as high as the inside of the frame, as the cell of the magnifier. The content fills it.
        private static Panel CreateSquareCell(Control content)
        {
            var cell = new Panel { Children = { content } };
            cell.Bind(WidthProperty, new Binding(nameof(Bounds) + "." + nameof(Rect.Height)) { RelativeSource = new RelativeSource(RelativeSourceMode.Self) });
            return cell;
        }

        // The clear button empties the field, and the field keeps the focus.
        private void OnClearClick(object? sender, RoutedEventArgs e)
        {
            if (IsReadOnly)
                return;

            Text = string.Empty;
            FocusInput();
        }

        public static readonly StyledProperty<string> TextProperty =
            AvaloniaProperty.Register<TextBoxSearch, string>(nameof(Text), string.Empty, defaultBindingMode: BindingMode.TwoWay);

        public string Text
        {
            get => GetValue(TextProperty);
            set => SetValue(TextProperty, value);
        }

        public static readonly StyledProperty<string> WatermarkProperty =
            AvaloniaProperty.Register<TextBoxSearch, string>(nameof(Watermark), "Search");

        public string Watermark
        {
            get => GetValue(WatermarkProperty);
            set => SetValue(WatermarkProperty, value);
        }

        // True: the field keeps its text and takes no typing.
        public static readonly StyledProperty<bool> IsReadOnlyProperty =
            AvaloniaProperty.Register<TextBoxSearch, bool>(nameof(IsReadOnly));

        public bool IsReadOnly
        {
            get => GetValue(IsReadOnlyProperty);
            set => SetValue(IsReadOnlyProperty, value);
        }

        // Gives the keyboard focus to the field itself.
        public void FocusInput() => PART_Search.Focus();

        public void FocusWhenShown() => Dispatcher.UIThread.Post(FocusInput, DispatcherPriority.Input);

        // Selects the whole text of the field, so the next typing replaces it.
        public void SelectAll() => PART_Search.SelectAll();
    }
}
