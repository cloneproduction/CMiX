// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Panels;

// The title is in the middle of the bar while there is room, and the two sides are never cut for it.
public class PanelTitleBarTests
{
    private const double Spacing = 10;

    private static Rect TitleSlot(double start, double title, double end)
    {
        var part = new TextBlock { Width = title };
        var bar = new PanelTitleBar
        {
            Spacing = Spacing,
            Children = { new Border { Width = start }, part, new Border { Width = end } },
        };
        TestWindow.Show(bar, 1000, 100);
        return LayoutInformation.GetPreviousArrangeBounds(part)!.Value;
    }

    [AvaloniaFact]
    public void Arrange_AShortTitle_IsInTheMiddleOfTheBar()
    {
        Assert.Equal(new Rect(400, 0, 200, 100), TitleSlot(100, 200, 300));
    }

    [AvaloniaFact]
    public void Arrange_AWideEnd_MovesTheTitleAside()
    {
        Assert.Equal(new Rect(1000 - 600 - Spacing - 200, 0, 200, 100), TitleSlot(100, 200, 600));
    }

    [AvaloniaFact]
    public void Arrange_ALongTitle_IsCutBetweenTheSides()
    {
        Assert.Equal(new Rect(100 + Spacing, 0, 1000 - 400 - 2 * Spacing, 100), TitleSlot(100, 900, 300));
    }
}
