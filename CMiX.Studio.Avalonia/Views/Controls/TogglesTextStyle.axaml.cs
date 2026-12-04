// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Windows.Input;
using Avalonia;
using Avalonia.Data;
using CMiX.Core.Texturing.Sources;
using CMiX.UI.Controls.Parts;

namespace CMiX.Studio.Avalonia.Views.Controls
{
    // The style of a text as two toggles, Bold and Italic. A right click on a toggle opens the Reset menu of the value.
    public partial class TogglesTextStyle : UserControlCaptioned
    {
        public static readonly StyledProperty<TextStyle> ValueProperty =
            AvaloniaProperty.Register<TogglesTextStyle, TextStyle>(nameof(Value), defaultBindingMode: BindingMode.TwoWay);

        public static readonly StyledProperty<ICommand?> ResetCommandProperty =
            AvaloniaProperty.Register<TogglesTextStyle, ICommand?>(nameof(ResetCommand));

        private bool isShowingValue;

        public TextStyle Value
        {
            get => GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }

        public ICommand? ResetCommand
        {
            get => GetValue(ResetCommandProperty);
            set => SetValue(ResetCommandProperty, value);
        }

        public TogglesTextStyle()
        {
            InitializeComponent();
            ShowValue();
            toggleBold.IsCheckedChanged += OnToggleChanged;
            toggleItalic.IsCheckedChanged += OnToggleChanged;
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == ValueProperty)
                ShowValue();
        }

        private void ShowValue()
        {
            isShowingValue = true;
            toggleBold.IsChecked = TextStyleRules.IsBold(Value);
            toggleItalic.IsChecked = TextStyleRules.IsItalic(Value);
            isShowingValue = false;
        }

        private void OnToggleChanged(object? sender, EventArgs e)
        {
            if (isShowingValue)
                return;
            Value = TextStyleRules.Combine(toggleBold.IsChecked == true, toggleItalic.IsChecked == true);
        }
    }
}
