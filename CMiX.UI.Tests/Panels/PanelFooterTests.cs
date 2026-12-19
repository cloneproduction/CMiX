// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Panels;

// The footer puts the hints at the start and centers the notice in the zone at their right.
public class PanelFooterTests
{
    private const double Spacing = 10;
    private const double NoticeMinWidth = 300;

    private static PanelFooter FooterOf(Control hints, Control notice) => new()
    {
        Spacing = Spacing,
        NoticeMinWidth = NoticeMinWidth,
        Children = { hints, notice },
    };

    private static Rect SlotOf(Control child) => LayoutInformation.GetPreviousArrangeBounds(child)!.Value;

    [AvaloniaFact]
    public void Arrange_AShortNotice_CentersItInTheRest()
    {
        var hints = new Border { Width = 400 };
        var notice = new Border { Width = 100 };
        TestWindow.Show(FooterOf(hints, notice), 1000, 100);

        Assert.Equal(new Rect(0, 0, 400, 100), SlotOf(hints));
        Assert.Equal(410 + (590 - 100) / 2.0, SlotOf(notice).X);
        Assert.Equal(100, SlotOf(notice).Width);
    }

    [AvaloniaFact]
    public void Arrange_LongHints_KeepsTheMinimumWidthOfTheNotice()
    {
        var hints = new Border { Width = 900 };
        var notice = new Border { Width = 500 };
        TestWindow.Show(FooterOf(hints, notice), 1000, 100);

        Assert.Equal(1000 - NoticeMinWidth - Spacing, SlotOf(hints).Width);
        Assert.Equal(new Rect(1000 - NoticeMinWidth, 0, NoticeMinWidth, 100), SlotOf(notice));
    }

    [AvaloniaFact]
    public void Arrange_HiddenHints_CentersTheNoticeInTheWholeWidth()
    {
        var hints = new Border { Width = 400, IsVisible = false };
        var notice = new Border { Width = 100 };
        TestWindow.Show(FooterOf(hints, notice), 1000, 100);

        Assert.Equal((1000 - 100) / 2.0, SlotOf(notice).X);
    }

    [AvaloniaFact]
    public void Arrange_EmptyHints_KeepsTheLastZone()
    {
        var hints = new Border { Width = 400 };
        var notice = new Border { Width = 100 };
        TestWindow.Show(FooterOf(hints, notice), 1000, 100);
        var before = SlotOf(notice);

        hints.Width = 0;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(0, hints.DesiredSize.Width);
        Assert.Equal(before, SlotOf(notice));
    }

    [AvaloniaFact]
    public void Arrange_NoNotice_GivesTheHintsTheWholeWidth()
    {
        var hints = new Border { Width = 400 };
        var notice = new Border { Width = 100, IsVisible = false };
        TestWindow.Show(FooterOf(hints, notice), 1000, 100);

        Assert.Equal(new Rect(0, 0, 1000, 100), SlotOf(hints));
    }

    [AvaloniaFact]
    public void Arrange_AWidthUnderTheMinimum_GivesTheNoticeTheWholeWidth()
    {
        var hints = new Border { Width = 400 };
        var notice = new Border { Width = 500 };
        TestWindow.Show(FooterOf(hints, notice), 200, 100);

        Assert.Equal(0, SlotOf(hints).Width);
        Assert.Equal(new Rect(0, 0, 200, 100), SlotOf(notice));
    }

    [AvaloniaFact]
    public void Measure_ANarrowZone_CutsTheTextOfTheNotice()
    {
        var hints = new Border { Width = 900 };
        var notice = new TextBlock
        {
            Text = "The project file cannot be read: the format of the file is not known to this version of the Studio.",
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        TestWindow.Show(FooterOf(hints, notice), 1000, 100);

        Assert.Equal(NoticeMinWidth, notice.Bounds.Width);
        Assert.Contains(notice.TextLayout.TextLines, line => line.HasCollapsed);
    }

    [AvaloniaFact]
    public void Measure_ANoticeAfterAnEmptyMeasure_GivesItItsZone()
    {
        var hints = new Border { Width = 400 };
        var notice = new Border();
        TestWindow.Show(FooterOf(hints, notice), 1000, 100);
        Assert.Equal(new Rect(0, 0, 1000, 100), SlotOf(hints));

        notice.Width = 100;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(400, SlotOf(hints).Width);
        Assert.Equal(new Rect(410 + (590 - 100) / 2.0, 0, 100, 100), SlotOf(notice));
    }

    [AvaloniaFact]
    public void Measure_ALongerNoticeAfterAShortOne_WidensTheZone()
    {
        var hints = new Border { Width = 900 };
        var notice = new Border { Width = 100 };
        TestWindow.Show(FooterOf(hints, notice), 1000, 100);
        Assert.Equal(100, SlotOf(notice).Width);

        notice.Width = 500;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(1000 - NoticeMinWidth - Spacing, SlotOf(hints).Width);
        Assert.Equal(new Rect(1000 - NoticeMinWidth, 0, NoticeMinWidth, 100), SlotOf(notice));
    }
}
