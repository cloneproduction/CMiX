// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using CMiX.UI.Controls.Number;
using CMiX.UI.Tests.Support;
using CMiX.UI.Values;
using Xunit;

namespace CMiX.UI.Tests.Values;

public class ControlTitleTests
{
    private static readonly Dictionary<string, string> Chinese = new() { ["Light"] = "灯光", ["Position"] = "位置" };

    [AvaloniaFact]
    public void Of_ACaption_IsInTheLanguageOfTheUser()
    {
        var drag = new DragValue { Caption = "Position X" };

        Assert.Equal("Position X", ControlTitle.Of(drag));
        LanguageScope.Run(Chinese, () => Assert.Equal("位置 X", ControlTitle.Of(drag)));
        Assert.Equal("Position X", ControlTitle.Of(drag));
    }

    [AvaloniaFact]
    public void Of_ATextThatIsAWordOfTheTable_KeepsTheText()
    {
        var drag = new DragValue { Caption = "Position" };
        ControlTitle.SetText(drag, " Light ");

        LanguageScope.Run(Chinese, () => Assert.Equal("Light", ControlTitle.Of(drag)));
    }

    [AvaloniaFact]
    public void Of_NoTextAndNoCaption_IsEmpty()
    {
        LanguageScope.Run(Chinese, () =>
        {
            Assert.Equal("", ControlTitle.Of(new DragValue()));
            Assert.Equal("", ControlTitle.Of(new Border()));
        });
    }
}
