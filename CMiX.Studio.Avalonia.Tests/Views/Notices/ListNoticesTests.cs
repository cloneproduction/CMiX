// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Notices;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Notices;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Positioning;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Notices;

// The list of the notices shows every notice of the log, the oldest first, with its full text and a Copy button.
public class ListNoticesTests : IDisposable
{
    private const string LongText =
        "Open Project: Pouet2.cmix: The JSON value could not be converted to CMiX.Core.BaseControls.GenericValueModel. "
        + "Path: $.PresetName | LineNumber: 0 | BytePositionInLine: 1234.";

    private readonly TestWindows windows = new();
    private readonly NoticeLog log = new(new FakeTimeProvider());

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public void Show_ThreeNotices_ShowsThemOldestFirst()
    {
        log.Info("one");
        log.Warning("two");
        log.Error("three");

        var window = Show(400, 300);

        var texts = window.GetVisualDescendants().OfType<TextBlock>()
            .Where(block => block.IsEffectivelyVisible && block.Text is "one" or "two" or "three")
            .OrderBy(block => block.TranslatePoint(default, window)!.Value.Y)
            .Select(block => block.Text);
        Assert.Equal(["one", "two", "three"], texts);
    }

    [AvaloniaFact]
    public void Show_ALongNotice_WrapsItsFullText()
    {
        log.Error(LongText);

        var window = Show(300, 300);

        var text = window.GetVisualDescendants().OfType<TextBlock>().Single(block => block.Text == LongText);
        Assert.Equal(TextWrapping.Wrap, text.TextWrapping);
        Assert.True(text.Bounds.Height > 2 * (double)window.FindResource("IconSize")!, "The full text is not on more than one line.");
        Assert.True(text.TranslatePoint(new Point(text.Bounds.Width, 0), window)!.Value.X <= window.Bounds.Width, "The text goes past the window.");
    }

    [AvaloniaFact]
    public void Open_AFullList_ScrollsToTheNewest()
    {
        for (var i = 0; i < 40; i++)
            log.Info($"Notice {i}");

        var window = Show(300, 200);
        var scroll = window.GetVisualDescendants().OfType<ListNotices>().Single().FindControl<ScrollViewer>("scrollNotices")!;

        Assert.True(scroll.Extent.Height > scroll.Viewport.Height, "The list is not full.");
        Assert.Equal(scroll.Extent.Height - scroll.Viewport.Height, scroll.Offset.Y, 1);

        log.Info("Notice 40");
        window.Settle();

        Assert.Equal(scroll.Extent.Height - scroll.Viewport.Height, scroll.Offset.Y, 1);
        var newest = window.GetVisualDescendants().OfType<TextBlock>().Single(block => block.Text == "Notice 40");
        Assert.True(newest.TranslatePoint(new Point(0, newest.Bounds.Height), scroll)!.Value.Y <= scroll.Viewport.Height + 0.5, "The newest notice is not in view.");
    }

    [AvaloniaFact]
    public async Task Click_Copy_PutsTheFullTextOnTheClipboard()
    {
        log.Info("Saved Pouet.cmix");
        log.Error(LongText);

        var window = Show(400, 300);
        var copy = window.GetVisualDescendants().OfType<ButtonIcon>().Single(button => button.DataContext is Notice { Level: NoticeLevel.Error });

        PopupMouse.Click(window, copy, MouseButton.Left);

        Assert.Equal(LongText, await window.Clipboard!.GetTextAsync());
    }

    [AvaloniaFact]
    public void Show_AnErrorRow_ColorsItsIconInTheColorOfTheLevel()
    {
        log.Error("An error.");

        var window = Show(400, 300);

        var icon = window.GetVisualDescendants().OfType<AppIcon>()
            .Single(part => part.Classes.Contains("level") && part.DataContext is Notice { Level: NoticeLevel.Error });
        Assert.Equal("Error", icon.IconKey);
        Assert.Equal(((ISolidColorBrush)window.FindResource("StatusDangerBrush")!).Color, ((ISolidColorBrush)icon.Foreground!).Color);
        Assert.IsNotType<BorderPositioned>(icon.GetVisualParent());
    }

    [AvaloniaFact]
    public void Show_FourNotices_PaintsEverySecondRow()
    {
        log.Info("one");
        log.Info("two");
        log.Info("three");
        log.Info("four");

        var window = Show(400, 300);

        AssertAlternation(window, 4);
    }

    [AvaloniaFact]
    public void Add_ANotice_KeepsTheAlternation()
    {
        log.Info("one");
        log.Info("two");
        log.Info("three");
        var window = Show(400, 300);

        log.Info("four");
        log.Info("five");
        window.Settle();

        AssertAlternation(window, 5);
    }

    private static void AssertAlternation(Window window, int count)
    {
        var list = window.GetVisualDescendants().OfType<ItemsControl>().Single(items => items.Name == "rows");
        var rows = list.GetRealizedContainers().Cast<ContentPresenter>().OrderBy(row => row.Bounds.Y).ToList();
        var band = ((ISolidColorBrush)window.FindResource("SurfacePanelBrush")!).Color;

        Assert.Equal(count, rows.Count);
        for (var i = 0; i < rows.Count; i++)
        {
            if (i % 2 == 1)
                Assert.Equal(band, ((ISolidColorBrush)rows[i].Background!).Color);
            else
                Assert.Null(rows[i].Background);
            Assert.Equal(list.Bounds.Width, rows[i].Bounds.Width);
        }
        for (var i = 1; i < rows.Count; i++)
            Assert.Equal(rows[i - 1].Bounds.Bottom, rows[i].Bounds.Top);
    }

    private Window Show(double width, double height)
    {
        var window = windows.Add(new Window { Content = new ListNotices { DataContext = log }, Width = width, Height = height });
        window.Show();
        window.Settle();
        return window;
    }
}
