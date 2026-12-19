// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Logs;
using CMiX.Studio.Avalonia.Views.Shell.Windows;
using CMiX.UI.Areas;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Windows;

// A click on the entry of the footer opens the Log window: one window, owned by the main window, that a press outside keeps open.
public class WindowLogTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private (MainWindow Window, Main ViewModel) ShowWithAnEntry()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        viewModel.Log.Warning("The file is missing.");
        window.Settle();
        return (window, viewModel);
    }

    private static Button EntryOf(MainWindow window) =>
        window.GetVisualDescendants().OfType<PanelLog>().Single().FindControl<Button>("latestEntry")!;

    private static void ClickTheEntry(MainWindow window)
    {
        PopupMouse.Click(window, EntryOf(window), MouseButton.Left);
        TestServiceProviderFactory.Pump();
    }

    private static WindowLog? LogWindowOf(Window window) =>
        window.OwnedWindows.OfType<WindowLog>().SingleOrDefault();

    [AvaloniaFact]
    public void Click_TheEntry_OpensTheLogWindow()
    {
        var (window, viewModel) = ShowWithAnEntry();

        ClickTheEntry(window);

        var logWindow = LogWindowOf(window);
        Assert.NotNull(logWindow);
        Assert.True(logWindow.IsVisible);
        Assert.Same(window, logWindow.Owner);
        Assert.Same(viewModel.Log, logWindow.DataContext);
        Assert.Equal("Info", logWindow.IconKey);
        Assert.Equal("Log", logWindow.Title);
        Assert.Same(viewModel.Log, logWindow.GetVisualDescendants().OfType<ListLog>().Single().DataContext);
    }

    [AvaloniaFact]
    public void Click_TheEntryTwice_KeepsOneWindow()
    {
        var (window, _) = ShowWithAnEntry();
        ClickTheEntry(window);
        var logWindow = LogWindowOf(window)!;
        var activations = 0;
        logWindow.Activated += (_, _) => activations++;

        ClickTheEntry(window);

        Assert.Same(logWindow, Assert.Single(window.OwnedWindows));
        Assert.Equal(1, activations);
    }

    [AvaloniaFact]
    public void Press_OutsideTheWindow_KeepsItOpen()
    {
        var (window, _) = ShowWithAnEntry();
        ClickTheEntry(window);
        var logWindow = LogWindowOf(window)!;
        var closed = false;
        logWindow.Closed += (_, _) => closed = true;

        PopupMouse.Click(window, window.GetVisualDescendants().OfType<PanelAreas>().Single(), MouseButton.Left);
        TestServiceProviderFactory.Pump();

        Assert.False(closed);
        Assert.True(logWindow.IsVisible);
        Assert.Same(logWindow, LogWindowOf(window));
    }

    [AvaloniaFact]
    public void Escape_InTheWindow_ClosesIt()
    {
        var (window, _) = ShowWithAnEntry();
        ClickTheEntry(window);
        var logWindow = LogWindowOf(window)!;
        var closed = false;
        logWindow.Closed += (_, _) => closed = true;

        // The headless platform sends a key to the focused control of any window. The click left the focus on the entry of the main window.
        window.FocusManager?.ClearFocus();

        logWindow.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();

        Assert.True(closed);
        Assert.Null(LogWindowOf(window));
    }

    [AvaloniaFact]
    public void Open_ALongEntry_OpensTheWindowAtItsFirstSize()
    {
        var (window, viewModel) = ShowWithAnEntry();
        var text = new string('a', 9) + string.Concat(Enumerable.Repeat(" word", 98)) + ".";
        viewModel.Log.Error(text);
        window.Settle();

        ClickTheEntry(window);
        var logWindow = LogWindowOf(window)!;
        logWindow.Settle();

        var presenter = logWindow.GetVisualDescendants().OfType<ContentPresenter>().Single(part => part.Name == "PART_ContentPresenter" && part.TemplatedParent == logWindow);
        Assert.Equal((double)Application.Current!.FindResource("WindowOwnedWidth")!, presenter.Bounds.Width);
        Assert.Equal((double)Application.Current!.FindResource("WindowOwnedHeight")!, presenter.Bounds.Height);
        Assert.True(logWindow.ClientSize.Width < 700, $"The window is {logWindow.ClientSize.Width} wide.");
        var block = logWindow.GetVisualDescendants().OfType<TextBlock>().Single(part => part.Text == text);
        Assert.True(block.TextLayout.TextLines.Count > 1, "The long entry stays on one line.");
    }

    [AvaloniaFact]
    public void Resize_TheWindowNarrower_WrapsTheTextOnMoreLines()
    {
        var (window, viewModel) = ShowWithAnEntry();
        var text = new string('a', 9) + string.Concat(Enumerable.Repeat(" word", 40)) + ".";
        viewModel.Log.Error(text);
        window.Settle();
        ClickTheEntry(window);
        var logWindow = LogWindowOf(window)!;
        logWindow.Settle();
        var block = logWindow.GetVisualDescendants().OfType<TextBlock>().Single(part => part.Text == text);
        var linesAtOpen = block.TextLayout.TextLines.Count;

        logWindow.Width = 400;
        logWindow.Settle();

        Assert.True(block.TextLayout.TextLines.Count > linesAtOpen, "The text does not wrap on more lines.");
        var right = block.TranslatePoint(new Point(block.Bounds.Width, 0), logWindow)!.Value.X;
        Assert.True(right <= logWindow.ClientSize.Width, "The text goes out of the window.");
    }

    [AvaloniaFact]
    public void Open_TheWindow_ShowsTheNewestAtTheBottom()
    {
        var (window, viewModel) = ShowWithAnEntry();
        for (var i = 0; i < 40; i++)
            viewModel.Log.Info($"Entry {i}");
        window.Settle();

        ClickTheEntry(window);
        var logWindow = LogWindowOf(window)!;
        logWindow.Settle();

        var scroll = logWindow.GetVisualDescendants().OfType<ListLog>().Single().FindControl<ScrollViewer>("scrollLog")!;
        Assert.True(scroll.Extent.Height > scroll.Viewport.Height, "The list is not full.");
        Assert.Equal(scroll.Extent.Height - scroll.Viewport.Height, scroll.Offset.Y, 1);
        var newest = logWindow.GetVisualDescendants().OfType<TextBlock>().Single(block => block.Text == "Entry 39");
        Assert.True(newest.TranslatePoint(new Point(0, newest.Bounds.Height), scroll)!.Value.Y <= scroll.Viewport.Height + 0.5, "The newest entry is not in view.");
    }
}
