// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Windows.Input;
using Avalonia;
using Avalonia.Data;
using CMiX.Core.Texturing.Sources;
using CMiX.UI.Controls.Parts;

namespace CMiX.Studio.Avalonia.Views.Controls
{
    // The style of a text as two toggles, Bold and Italic. A right click on a toggle opens the Reset menu of the value.
    // The toggles bind IsBold and IsItalic, the two parts of Value (see TextStyleRules).
    public partial class TogglesTextStyle : UserControlCaptioned
    {
        public static readonly StyledProperty<TextStyle> ValueProperty =
            AvaloniaProperty.Register<TogglesTextStyle, TextStyle>(nameof(Value), defaultBindingMode: BindingMode.TwoWay);

        public static readonly StyledProperty<ICommand?> ResetCommandProperty =
            AvaloniaProperty.Register<TogglesTextStyle, ICommand?>(nameof(ResetCommand));

        public static readonly DirectProperty<TogglesTextStyle, bool> IsBoldProperty =
            AvaloniaProperty.RegisterDirect<TogglesTextStyle, bool>(nameof(IsBold), toggles => toggles.IsBold, (toggles, value) => toggles.IsBold = value);

        public static readonly DirectProperty<TogglesTextStyle, bool> IsItalicProperty =
            AvaloniaProperty.RegisterDirect<TogglesTextStyle, bool>(nameof(IsItalic), toggles => toggles.IsItalic, (toggles, value) => toggles.IsItalic = value);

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

        public bool IsBold
        {
            get => TextStyleRules.IsBold(Value);
            set => Value = TextStyleRules.Combine(value, IsItalic);
        }

        public bool IsItalic
        {
            get => TextStyleRules.IsItalic(Value);
            set => Value = TextStyleRules.Combine(IsBold, value);
        }

        public TogglesTextStyle()
        {
            InitializeComponent();
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property != ValueProperty)
                return;

            var oldValue = change.GetOldValue<TextStyle>();
            var newValue = change.GetNewValue<TextStyle>();
            RaisePropertyChanged(IsBoldProperty, TextStyleRules.IsBold(oldValue), TextStyleRules.IsBold(newValue));
            RaisePropertyChanged(IsItalicProperty, TextStyleRules.IsItalic(oldValue), TextStyleRules.IsItalic(newValue));
        }
    }
}
