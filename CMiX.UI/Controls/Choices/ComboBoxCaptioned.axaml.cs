// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using CMiX.UI.Controls.Parts;

namespace CMiX.UI.Controls.Choices
{
    public partial class ComboBoxCaptioned : SelectorCaptioned
    {
        private ComboBox? _innerComboBox;

        public ComboBoxCaptioned()
        {
            InitializeComponent();
            _innerComboBox = this.FindControl<ComboBox>("innerComboBox");

            _innerComboBox?.AddHandler(PointerPressedEvent, FocusInnerComboBox, RoutingStrategies.Tunnel);
            Follow(_innerComboBox);

            if (_innerComboBox != null)
                _innerComboBox.PropertyChanged += OnInnerComboBoxPropertyChanged;
        }

        // True when the drop-down has a search field (see ComboBoxSearch).
        public static readonly StyledProperty<bool> IsSearchableProperty =
            AvaloniaProperty.Register<ComboBoxCaptioned, bool>(nameof(IsSearchable));
        public bool IsSearchable
        {
            get => GetValue(IsSearchableProperty);
            set => SetValue(IsSearchableProperty, value);
        }

        private void FocusInnerComboBox(object? sender, PointerPressedEventArgs e) => _innerComboBox?.Focus();

        private void OnInnerComboBoxPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == ComboBox.IsDropDownOpenProperty && e.NewValue is false)
                _innerComboBox?.Focus();
        }
    }
}
