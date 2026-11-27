// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;

namespace CMiX.UI.Controls.Number
{
    // The rules of an IPv4 address that a text field takes from a key or a paste.
    public static class IpAddressRules
    {
        private const int PartCount = 4;
        private const int PartLength = 3;
        private const int PartMaximum = 255;

        // True when the text can still become an address: digits and dots, at most 4 parts, each part 0 to 255.
        public static bool IsValidWhileTyping(string text)
        {
            if (string.IsNullOrEmpty(text))
                return true;
            if (text.Any(c => c != '.' && !char.IsAsciiDigit(c)))
                return false;
            var parts = text.Split('.');
            return parts.Length <= PartCount && parts.All(IsValidPart);
        }

        // True when the text is a full address: 4 parts, each part has a value from 0 to 255.
        public static bool IsComplete(string text)
        {
            if (!IsValidWhileTyping(text))
                return false;
            var parts = text.Split('.');
            return parts.Length == PartCount && parts.All(part => part.Length > 0);
        }

        // The text after the input replaces the selection from start to end.
        public static string Insert(string text, int selectionStart, int selectionEnd, string input)
        {
            text ??= string.Empty;
            var start = System.Math.Clamp(System.Math.Min(selectionStart, selectionEnd), 0, text.Length);
            var end = System.Math.Clamp(System.Math.Max(selectionStart, selectionEnd), 0, text.Length);
            return text.Substring(0, start) + input + text.Substring(end);
        }

        private static bool IsValidPart(string part)
        {
            if (part.Length == 0)
                return true;
            return part.Length <= PartLength && int.Parse(part) <= PartMaximum;
        }
    }
}
