// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using CMiX.UI.Panels;
using CMiX.UI.Positioning;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Support;

// Each planted mistake gives one message. The right view gives none.
public class DrawnGapsTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private static BorderPositioned Row() => new() { Height = 24, BorderBrush = Brushes.Gray, BorderThickness = new Thickness(1) };

    private static ExpanderIndented Section(bool isOpen) => new() { Header = "Transform", Content = Row(), IsExpanded = isOpen };

    private List<string> MistakesIn(Control content)
    {
        var body = new PanelSectionBody { StartsSurface = true, Padding = new Thickness(8), Content = content };
        var window = windows.Add(new Window { Content = new Border { Background = Brushes.Black, Child = body }, Width = 400, Height = 600 });
        window.Show();
        TestServiceProviderFactory.Pump();
        return DrawnGaps.MistakesIn(window);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void MistakesIn_RowsAndSectionsInAStackPanelSections_FindsNone(bool isOpen)
    {
        Assert.Empty(MistakesIn(new StackPanelSections { Children = { Row(), Row(), Section(isOpen), Section(isOpen), Row() } }));
    }

    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(16)]
    public void MistakesIn_TwoRowsWithAWrongGap_FindsIt(double gap)
    {
        Assert.Single(MistakesIn(new StackPanel { Spacing = gap, Children = { Row(), Row() } }));
    }

    [AvaloniaFact]
    public void MistakesIn_TwoBodiesThatEachGiveEight_FindsTheSixteen()
    {
        static Border Box() => new() { Padding = new Thickness(8), Child = Row() };

        Assert.Single(MistakesIn(new StackPanel { Children = { Box(), Box() } }));
    }

    [AvaloniaTheory]
    [InlineData(8, 0)]
    [InlineData(12, 1)]
    public void MistakesIn_TwoBlocks_MeasuresFromTheirEdges(double gap, int mistakes)
    {
        static PanelSectionBody Block() => new() { Classes = { "block" }, Content = Row() };

        Assert.Equal(mistakes, MistakesIn(new StackPanel { Spacing = gap, Children = { Block(), Block() } }).Count);
    }

    [AvaloniaFact]
    public void MistakesIn_ARowThatTouchesTheSurfaceOfAnOpenSection_FindsIt()
    {
        Assert.Single(MistakesIn(new StackPanel { Children = { Section(true), Row() } }));
    }

    [AvaloniaFact]
    public void MistakesIn_FourBetweenARowAndASection_FindsIt()
    {
        Assert.Single(MistakesIn(new StackPanel { Spacing = 4, Children = { Row(), Section(false) } }));
    }

    [AvaloniaFact]
    public void MistakesIn_TwoOpenSectionsThatEndTogether_FindsNone()
    {
        var outer = new ExpanderIndented { Header = "Geometry FX", Content = new StackPanelSections { Children = { Row(), Section(true) } } };

        Assert.Empty(MistakesIn(new StackPanelSections { Children = { outer, Section(false) } }));
    }

    [AvaloniaFact]
    public void MistakesIn_AWrongSpaceBelowTheLastPartOfASection_FindsIt()
    {
        var section = Section(true);
        section.Padding = new Thickness(8, 8, 8, 16);

        Assert.Equal(["ExpanderIndented, then the end of \"Transform\": 16"], MistakesIn(new StackPanelSections { Children = { section } }));
    }

    [AvaloniaFact]
    public void MistakesIn_ASectionInAPartThatClips_FindsTheCutSides()
    {
        var clips = new Border { ClipToBounds = true, Child = Section(false) };

        Assert.Equal(["\"Transform\" is cut at its sides"], MistakesIn(clips));
    }

    [AvaloniaFact]
    public void MistakesIn_ASectionInAList_FindsNone()
    {
        Assert.Empty(MistakesIn(new ItemsControl { ItemsSource = new[] { Section(false) } }));
    }

    [AvaloniaFact]
    public void MistakesIn_TwoEntriesWithAContentThatClips_MeasuresFromTheEntries()
    {
        static ListBoxItem Entry(string name) => new() { Content = new Border { Height = 18, ClipToBounds = true, Child = new TextBlock { Text = name } } };

        Assert.Empty(MistakesIn(new StackPanel { Spacing = 2, Children = { Entry("Center"), Entry("Thirds") } }));
    }

    [AvaloniaFact]
    public void MistakesIn_AnOpenSectionWithAnEmptyList_FindsNone()
    {
        var empty = new ExpanderIndented { Header = "Images", Content = new ListBox() };

        Assert.Empty(MistakesIn(new StackPanelSections { Children = { empty, Section(false) } }));
    }
}
