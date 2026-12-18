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

        // For the tests: the clear button, or null.
        internal Button? ClearButton => clear;

        private void UpdateClear()
        {
            if (PART_Search is null)
                return;

            if (ShowsClear && clear is null)
                clear = CreateClear();

            if (clear is not null)
            {
                clear.IsVisible = ShowsClear && !string.IsNullOrEmpty(Text);
                clear.IsEnabled = !IsReadOnly;
            }

            // The clear button is a part of the field only while it shows, so a hidden button takes its gap with it.
            if (clear is not null && clear.IsVisible)
                PART_Search.InnerRightContent = clear;
            else
                PART_Search.InnerRightContent = null;
        }

        // The button is a flat icon button with the hit area of a button in a field: it has no fill. It takes no focus, and is disabled while the field is read only.
        private Button CreateClear()
        {
            var button = new ButtonIcon
            {
                IconKey = "Close",
                Name = ClearPartName,
                Focusable = false,
            };
            button.Bind(ThemeProperty, button.GetResourceObservable("ButtonIconInField"));
            ToolTip.SetTip(button, "Clear");
            button.Click += OnClearClick;
            return button;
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

        public static readonly StyledProperty<string> PlaceholderTextProperty =
            AvaloniaProperty.Register<TextBoxSearch, string>(nameof(PlaceholderText), "Search");

        public string PlaceholderText
        {
            get => GetValue(PlaceholderTextProperty);
            set => SetValue(PlaceholderTextProperty, value);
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
