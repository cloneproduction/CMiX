// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Panels
{
    // The sections of a view are SpacingMD apart.
    public class StackPanelSectionsTests
    {
        [AvaloniaFact]
        public void Show_TwoSections_AreSpacingMDApart()
        {
            var first = new Border { Height = 20 };
            var second = new Border { Height = 20 };
            var panel = new StackPanelSections { Children = { first, second } };
            TestWindow.Show(panel, 200, 100);

            Assert.Equal(Tokens.Get<double>("SpacingMD"), second.Bounds.Y - first.Bounds.Bottom);
        }
    }
}
