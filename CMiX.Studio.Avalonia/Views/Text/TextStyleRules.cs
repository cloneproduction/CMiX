// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Texturing.Sources;

namespace CMiX.Studio.Avalonia.Views
{
    // Splits a TextStyle into Bold and Italic, and joins them again.
    public static class TextStyleRules
    {
        public static bool IsBold(TextStyle style) => style == TextStyle.Bold || style == TextStyle.BoldItalic;

        public static bool IsItalic(TextStyle style) => style == TextStyle.Italic || style == TextStyle.BoldItalic;

        public static TextStyle Combine(bool bold, bool italic)
        {
            if (bold && italic)
                return TextStyle.BoldItalic;
            if (bold)
                return TextStyle.Bold;
            if (italic)
                return TextStyle.Italic;
            return TextStyle.Normal;
        }
    }
}
