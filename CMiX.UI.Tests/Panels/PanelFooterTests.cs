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

// The footer puts the hints at the start and centers the entry in the zone at their right.
public class PanelFooterTests
{
    private const double Spacing = 10;
    private const double EntryMinWidth = 300;

    private static PanelFooter FooterOf(Control hints, Control entry) => new()
    {
        Spacing = Spacing,
        EntryMinWidth = EntryMinWidth,
        Children = { hints, entry },
    };

    private static Rect SlotOf(Control child) => LayoutInformation.GetPreviousArrangeBounds(child)!.Value;

    [AvaloniaFact]
    public void Arrange_AShortEntry_CentersItInTheRest()
    {
        var hints = new Border { Width = 400 };
        var entry = new Border { Width = 100 };
        TestWindow.Show(FooterOf(hints, entry), 1000, 100);

        Assert.Equal(new Rect(0, 0, 400, 100), SlotOf(hints));
        Assert.Equal(410 + (590 - 100) / 2.0, SlotOf(entry).X);
        Assert.Equal(100, SlotOf(entry).Width);
    }

    [AvaloniaFact]
    public void Arrange_LongHints_KeepsTheMinimumWidthOfTheEntry()
    {
        var hints = new Border { Width = 900 };
        var entry = new Border { Width = 500 };
        TestWindow.Show(FooterOf(hints, entry), 1000, 100);

        Assert.Equal(1000 - EntryMinWidth - Spacing, SlotOf(hints).Width);
        Assert.Equal(new Rect(1000 - EntryMinWidth, 0, EntryMinWidth, 100), SlotOf(entry));
    }

    [AvaloniaFact]
    public void Arrange_HiddenHints_CentersTheEntryInTheWholeWidth()
    {
        var hints = new Border { Width = 400, IsVisible = false };
        var entry = new Border { Width = 100 };
        TestWindow.Show(FooterOf(hints, entry), 1000, 100);

        Assert.Equal((1000 - 100) / 2.0, SlotOf(entry).X);
    }

    [AvaloniaFact]
    public void Arrange_EmptyHints_KeepsTheLastZone()
    {
        var hints = new Border { Width = 400 };
        var entry = new Border { Width = 100 };
        TestWindow.Show(FooterOf(hints, entry), 1000, 100);
        var before = SlotOf(entry);

        hints.Width = 0;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(0, hints.DesiredSize.Width);
        Assert.Equal(before, SlotOf(entry));
    }

    [AvaloniaFact]
    public void Arrange_NoEntry_GivesTheHintsTheWholeWidth()
    {
        var hints = new Border { Width = 400 };
        var entry = new Border { Width = 100, IsVisible = false };
        TestWindow.Show(FooterOf(hints, entry), 1000, 100);

        Assert.Equal(new Rect(0, 0, 1000, 100), SlotOf(hints));
    }

    [AvaloniaFact]
    public void Arrange_AWidthUnderTheMinimum_GivesTheEntryTheWholeWidth()
    {
        var hints = new Border { Width = 400 };
        var entry = new Border { Width = 500 };
        TestWindow.Show(FooterOf(hints, entry), 200, 100);

        Assert.Equal(0, SlotOf(hints).Width);
        Assert.Equal(new Rect(0, 0, 200, 100), SlotOf(entry));
    }

    [AvaloniaFact]
    public void Measure_ANarrowZone_CutsTheTextOfTheEntry()
    {
        var hints = new Border { Width = 900 };
        var entry = new TextBlock
        {
            Text = "The project file cannot be read: the format of the file is not known to this version of the Studio.",
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        TestWindow.Show(FooterOf(hints, entry), 1000, 100);

        Assert.Equal(EntryMinWidth, entry.Bounds.Width);
        Assert.Contains(entry.TextLayout.TextLines, line => line.HasCollapsed);
    }

    [AvaloniaFact]
    public void Measure_AnEntryAfterAnEmptyMeasure_GivesItItsZone()
    {
        var hints = new Border { Width = 400 };
        var entry = new Border();
        TestWindow.Show(FooterOf(hints, entry), 1000, 100);
        Assert.Equal(new Rect(0, 0, 1000, 100), SlotOf(hints));

        entry.Width = 100;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(400, SlotOf(hints).Width);
        Assert.Equal(new Rect(410 + (590 - 100) / 2.0, 0, 100, 100), SlotOf(entry));
    }

    [AvaloniaFact]
    public void Measure_ALongerEntryAfterAShortOne_WidensTheZone()
    {
        var hints = new Border { Width = 900 };
        var entry = new Border { Width = 100 };
        TestWindow.Show(FooterOf(hints, entry), 1000, 100);
        Assert.Equal(100, SlotOf(entry).Width);

        entry.Width = 500;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(1000 - EntryMinWidth - Spacing, SlotOf(hints).Width);
        Assert.Equal(new Rect(1000 - EntryMinWidth, 0, EntryMinWidth, 100), SlotOf(entry));
    }
}
