// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using CMiX.Studio.Avalonia.Tree.Layout;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Tree.Layout
{
    public class TreeSizesTests
    {
        [AvaloniaFact]
        public void Default_EntryHeight_IsTheTokenControlHeightMD()
        {
            Assert.Equal((double)Application.Current!.FindResource("ControlHeightMD")!, TreeSizes.Default.EntryHeight);
        }

        [AvaloniaFact]
        public void Default_Gap_IsTheTokenTreeEntryGap()
        {
            Assert.Equal((double)Application.Current!.FindResource("TreeEntryGap")!, TreeSizes.Default.Gap);
        }

        [AvaloniaFact]
        public void Default_Indent_IsTheTokenTreeIndent()
        {
            Assert.Equal((double)Application.Current!.FindResource("TreeIndent")!, TreeSizes.Default.Indent);
        }
    }
}
