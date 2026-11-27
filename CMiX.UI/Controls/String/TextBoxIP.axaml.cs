// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Parts;

namespace CMiX.UI.Controls.String
{
    public partial class TextBoxIP : UserControlCaptioned
    {
        public TextBoxIP()
        {
            InitializeComponent();
        }

        public static readonly StyledProperty<string> IPAddressProperty =
            AvaloniaProperty.Register<TextBoxIP, string>(nameof(IPAddress));
        public string IPAddress
        {
            get => GetValue(IPAddressProperty);
            set => SetValue(IPAddressProperty, value);
        }

        static TextBoxIP()
        {
            IPAddressProperty.Changed.AddClassHandler<TextBoxIP>(OnIPAddressChanged);
            CaptionProperty.OverrideDefaultValue<TextBoxIP>("IP Address");
        }

        private static void OnIPAddressChanged(TextBoxIP userControl, AvaloniaPropertyChangedEventArgs args)
        {
            if (userControl.textBoxAddress != null)
                userControl.textBoxAddress.Text = args.NewValue as string;
        }

        // A full address goes to IPAddress at once.
        private void TextBoxAddress_TextChanged(object? sender, TextChangedEventArgs e)
        {
            var text = textBoxAddress.Text ?? string.Empty;
            if (IpAddressRules.IsComplete(text))
                IPAddress = text;
        }

        // An address that is not full is refused: the box shows the last full address again.
        private void TextBoxAddress_LostFocus(object? sender, RoutedEventArgs e)
        {
            if (!IpAddressRules.IsComplete(textBoxAddress.Text ?? string.Empty))
                textBoxAddress.Text = IPAddress;
        }
    }
}
