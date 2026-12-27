// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Media;

namespace CMiX.Studio.Avalonia.Shell.Themes;

// The fonts of the Studio. Without this fallback, Windows can give a Japanese font to a Chinese letter.
public static class StudioFonts
{
    private const string ChineseFonts = "Microsoft YaHei UI, Microsoft YaHei";
    private const string ChineseLetters = "U+2E80-303F, U+3400-9FFF, U+F900-FAFF, U+FF00-FFEF";

    public static FontManagerOptions Options()
    {
        return new FontManagerOptions
        {
            FontFallbacks =
            [
                new FontFallback
                {
                    FontFamily = new FontFamily(ChineseFonts),
                    UnicodeRange = UnicodeRange.Parse(ChineseLetters)
                }
            ]
        };
    }
}
