// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    public class StackPanelPositionedTests
    {
        [AvaloniaFact]
        public void Show_InTheTheme_HasTheGapOfJoinedFields()
        {
            var panel = new StackPanelPositioned { Children = { new Border(), new Border() } };
            TestWindow.Show(panel, 200, 200);

            Assert.Equal(Tokens.Get<double>("SpacingItem"), panel.Spacing);
        }
    }
}
