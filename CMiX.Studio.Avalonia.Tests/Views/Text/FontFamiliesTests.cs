// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using Avalonia.Media;
using CMiX.Studio.Avalonia.Views.Text;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Text
{
    public class FontFamiliesTests
    {
        [AvaloniaFact]
        public void SortedByName_SystemFonts_AreInNameOrder()
        {
            var expected = FontManager.Current.SystemFonts.Select(f => f.Name).OrderBy(n => n).ToArray();

            Assert.NotEmpty(FontFamilies.SortedByName);
            Assert.Equal(expected, FontFamilies.SortedByName.Select(f => f.Name));
        }
    }
}
