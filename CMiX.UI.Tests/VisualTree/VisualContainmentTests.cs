// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using CMiX.UI.VisualTree;
using Xunit;

namespace CMiX.UI.Tests.VisualTree
{
    public class VisualContainmentTests
    {
        [AvaloniaFact]
        public void Contains_TheSameVisual_IsTrue()
        {
            var part = new Border();

            Assert.True(VisualContainment.Contains(part, part));
        }

        [AvaloniaFact]
        public void Contains_AChild_IsTrue()
        {
            var child = new Border();
            var part = new Border { Child = child };

            Assert.True(VisualContainment.Contains(part, child));
        }

        [AvaloniaFact]
        public void Contains_ASibling_IsFalse()
        {
            var part = new Border();
            var sibling = new Border();
            _ = new StackPanel { Children = { part, sibling } };

            Assert.False(VisualContainment.Contains(part, sibling));
        }
    }
}
