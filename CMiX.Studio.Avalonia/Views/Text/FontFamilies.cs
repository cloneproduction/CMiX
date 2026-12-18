// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia.Media;

namespace CMiX.Studio.Avalonia.Views.Text
{
    public static class FontFamilies
    {
        public static FontFamily[] SortedByName { get; } =
            FontManager.Current.SystemFonts.OrderBy(f => f.Name).ToArray();
    }
}
