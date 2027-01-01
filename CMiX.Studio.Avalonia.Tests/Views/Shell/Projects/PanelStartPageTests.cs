// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Logging;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Projects;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Projects;

public class PanelStartPageTests : IDisposable
{
    private StartPageScreen? screen;

    public void Dispose() => screen?.Dispose();

    private async Task<StartPageScreen> Show(params string[] paths)
    {
        screen = new StartPageScreen(null, paths);
        await screen.ShowAsync();
        return screen;
    }

    [AvaloniaTheory]
    [InlineData(560, 2)]
    [InlineData(1000, 5)]
    [InlineData(1920, 9)]
    public async Task Width_OfThePage_GivesTheColumnsOfTheCards(double width, int columns)
    {
        var shown = await Show(Enumerable.Range(1, 20).Select(number => $@"Y:\{number}.cmix").ToArray());
        shown.Window.Width = width;
        shown.Window.Settle();

        var boxes = shown.Cards.Select(shown.BoxOf).ToList();
        var line = boxes.Where(box => box.Y == boxes[0].Y).ToList();
        Assert.Equal(columns, line.Count);
        Assert.All(boxes, box => Assert.True(box.Width >= 190));
        Assert.Equal(8, line[0].Left);
        Assert.Equal(width - 8, line[^1].Right, 0.5);
    }

    [AvaloniaTheory]
    [InlineData(300, 260)]
    [InlineData(460, 260)]
    [InlineData(1000, 560)]
    public async Task Height_OfThePage_GivesTheHeightOfTheLargePicture(double height, double picture)
    {
        var shown = await Show(@"Y:\first.cmix");
        shown.Window.Height = height;
        shown.Window.Settle();

        var large = shown.Part<PanelStartPicture>("startPicture");
        Assert.Equal(picture, large.Bounds.Height);
        Assert.Equal(shown.Window.Width, large.Bounds.Width);
    }

    [AvaloniaFact]
    public async Task Show_InChineseAndBack_TranslatesEachLine()
    {
        var shown = await Show(@"Y:\first.cmix");
        string? Detail() => StartPageScreen.PartIn<TextBlock>(shown.Cards[0], "detailText").Text;

        LanguageScope.ChangeTwoTimes(
            () => Assert.Equal("2020年12月28日", Detail()),
            () => Assert.Equal("28 December 2020", Detail()));
    }

    [AvaloniaFact]
    public async Task Show_WithAndWithoutCards_LogsNoBindingError()
    {
        var originalSink = Logger.Sink;
        var sink = new RecordingLogSink(null);
        Logger.Sink = sink;
        try
        {
            using (var empty = new StartPageScreen(null))
                await empty.ShowAsync();
            var shown = await Show(@"Y:\first.cmix", @"X:\gone.cmix");
            shown.ProjectFile.ProjectPath = @"Y:\first.cmix";
            shown.Window.Settle();
        }
        finally
        {
            Logger.Sink = originalSink;
        }

        Assert.Empty(sink.Entries.Where(entry => entry.Area == LogArea.Binding && entry.Level >= LogEventLevel.Warning).Select(entry => entry.FlattenedText));
    }
}
