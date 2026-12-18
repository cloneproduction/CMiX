// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace CMiX.UI.Controls.Texts
{
    // Attached property that refuses a key or a paste that does not keep an IPv4 address in the TextBox.
    public static class IpAddressOnly
    {
        public static readonly AttachedProperty<bool> IsEnabledProperty =
            AvaloniaProperty.RegisterAttached<TextBox, bool>(
                "IsEnabled",
                typeof(IpAddressOnly));

        public static bool GetIsEnabled(TextBox obj) => obj.GetValue(IsEnabledProperty);
        public static void SetIsEnabled(TextBox obj, bool value) => obj.SetValue(IsEnabledProperty, value);

        static IpAddressOnly()
        {
            IsEnabledProperty.Changed.AddClassHandler<TextBox>(IsEnabledPropertyChanged);
        }

        private static void IsEnabledPropertyChanged(TextBox textBox, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.GetNewValue<bool>())
            {
                textBox.AddHandler(InputElement.TextInputEvent, OnTextInput, RoutingStrategies.Tunnel);
                textBox.PastingFromClipboard += OnPaste;
            }
            else
            {
                textBox.RemoveHandler(InputElement.TextInputEvent, OnTextInput);
                textBox.PastingFromClipboard -= OnPaste;
            }
        }

        private static string TextAfter(TextBox textBox, string input) =>
            IpAddressRules.Insert(textBox.Text ?? string.Empty, textBox.SelectionStart, textBox.SelectionEnd, input);

        private static void OnTextInput(object? sender, TextInputEventArgs e)
        {
            var textBox = (TextBox)sender!;
            if (e.Text is not null && !IpAddressRules.IsValidWhileTyping(TextAfter(textBox, e.Text)))
                e.Handled = true;
        }

        // The clipboard answers late, so the paste is always handled here and the text goes in only when it is valid.
        private static async void OnPaste(object? sender, RoutedEventArgs e)
        {
            var textBox = (TextBox)sender!;
            e.Handled = true;
            var clipboard = TopLevel.GetTopLevel(textBox)?.Clipboard;
            if (clipboard is null)
                return;

            var input = (await clipboard.GetTextAsync())?.Trim();
            if (string.IsNullOrEmpty(input))
                return;

            var start = System.Math.Min(textBox.SelectionStart, textBox.SelectionEnd);
            var text = TextAfter(textBox, input);
            if (!IpAddressRules.IsValidWhileTyping(text))
                return;

            textBox.Text = text;
            textBox.CaretIndex = start + input.Length;
        }
    }
}
