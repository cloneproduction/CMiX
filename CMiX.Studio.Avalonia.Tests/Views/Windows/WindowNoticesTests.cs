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
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Notices;
using CMiX.Studio.Avalonia.Views.Windows;
using CMiX.Studio.Avalonia.Windows;
using CMiX.UI.Areas;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Windows;

// A click on the notice of the footer opens the Notices window: one window, owned by the main window, that a press outside keeps open.
public class WindowNoticesTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private (MainWindow Window, Main ViewModel) ShowWithANotice()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        viewModel.Notices.Warning("The file is missing.");
        window.Settle();
        return (window, viewModel);
    }

    private static Button NoticeOf(MainWindow window) =>
        window.GetVisualDescendants().OfType<PanelNotices>().Single().FindControl<Button>("latestNotice")!;

    private static void ClickTheNotice(MainWindow window)
    {
        PopupMouse.Click(window, NoticeOf(window), MouseButton.Left);
        TestServiceProviderFactory.Pump();
    }

    private static WindowNotices? NoticesOf(Window window) =>
        window.OwnedWindows.OfType<WindowNotices>().SingleOrDefault();

    [AvaloniaFact]
    public void Click_TheNotice_OpensTheNoticesWindow()
    {
        var (window, viewModel) = ShowWithANotice();

        ClickTheNotice(window);

        var notices = NoticesOf(window);
        Assert.NotNull(notices);
        Assert.True(notices.IsVisible);
        Assert.Same(window, notices.Owner);
        Assert.Same(viewModel.Notices, notices.DataContext);
        Assert.Equal("Info", notices.IconKey);
        Assert.Equal("Notices", notices.Title);
        Assert.Same(viewModel.Notices, notices.GetVisualDescendants().OfType<ListNotices>().Single().DataContext);
    }

    [AvaloniaFact]
    public void Click_TheNoticeTwice_KeepsOneWindow()
    {
        var (window, _) = ShowWithANotice();
        ClickTheNotice(window);
        var notices = NoticesOf(window)!;
        var activations = 0;
        notices.Activated += (_, _) => activations++;

        ClickTheNotice(window);

        Assert.Same(notices, Assert.Single(window.OwnedWindows));
        Assert.Equal(1, activations);
    }

    [AvaloniaFact]
    public void Press_OutsideTheWindow_KeepsItOpen()
    {
        var (window, _) = ShowWithANotice();
        ClickTheNotice(window);
        var notices = NoticesOf(window)!;
        var closed = false;
        notices.Closed += (_, _) => closed = true;

        PopupMouse.Click(window, window.GetVisualDescendants().OfType<PanelAreas>().Single(), MouseButton.Left);
        TestServiceProviderFactory.Pump();

        Assert.False(closed);
        Assert.True(notices.IsVisible);
        Assert.Same(notices, NoticesOf(window));
    }

    [AvaloniaFact]
    public void Escape_InTheWindow_ClosesIt()
    {
        var (window, _) = ShowWithANotice();
        ClickTheNotice(window);
        var notices = NoticesOf(window)!;
        var closed = false;
        notices.Closed += (_, _) => closed = true;

        // The headless platform sends a key to the focused control of any window. The click left the focus on the notice of the main window.
        window.FocusManager?.ClearFocus();

        notices.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();

        Assert.True(closed);
        Assert.Null(NoticesOf(window));
    }

    [AvaloniaFact]
    public void Open_ALongNotice_OpensTheWindowAtItsFirstSize()
    {
        var (window, viewModel) = ShowWithANotice();
        var text = new string('a', 9) + string.Concat(Enumerable.Repeat(" word", 98)) + ".";
        viewModel.Notices.Error(text);
        window.Settle();

        ClickTheNotice(window);
        var notices = NoticesOf(window)!;
        notices.Settle();

        var presenter = notices.GetVisualDescendants().OfType<ContentPresenter>().Single(part => part.Name == "PART_ContentPresenter" && part.TemplatedParent == notices);
        Assert.Equal((double)Application.Current!.FindResource("WindowOwnedWidth")!, presenter.Bounds.Width);
        Assert.Equal((double)Application.Current!.FindResource("WindowOwnedHeight")!, presenter.Bounds.Height);
        Assert.True(notices.ClientSize.Width < 700, $"The window is {notices.ClientSize.Width} wide.");
        var block = notices.GetVisualDescendants().OfType<TextBlock>().Single(part => part.Text == text);
        Assert.True(block.TextLayout.TextLines.Count > 1, "The long notice stays on one line.");
    }

    [AvaloniaFact]
    public void Resize_TheWindowNarrower_WrapsTheTextOnMoreLines()
    {
        var (window, viewModel) = ShowWithANotice();
        var text = new string('a', 9) + string.Concat(Enumerable.Repeat(" word", 40)) + ".";
        viewModel.Notices.Error(text);
        window.Settle();
        ClickTheNotice(window);
        var notices = NoticesOf(window)!;
        notices.Settle();
        var block = notices.GetVisualDescendants().OfType<TextBlock>().Single(part => part.Text == text);
        var linesAtOpen = block.TextLayout.TextLines.Count;

        notices.Width = 400;
        notices.Settle();

        Assert.True(block.TextLayout.TextLines.Count > linesAtOpen, "The text does not wrap on more lines.");
        var right = block.TranslatePoint(new Point(block.Bounds.Width, 0), notices)!.Value.X;
        Assert.True(right <= notices.ClientSize.Width, "The text goes out of the window.");
    }

    [AvaloniaFact]
    public void Open_TheWindow_ShowsTheNewestAtTheBottom()
    {
        var (window, viewModel) = ShowWithANotice();
        for (var i = 0; i < 40; i++)
            viewModel.Notices.Info($"Notice {i}");
        window.Settle();

        ClickTheNotice(window);
        var notices = NoticesOf(window)!;
        notices.Settle();

        var scroll = notices.GetVisualDescendants().OfType<ListNotices>().Single().FindControl<ScrollViewer>("scrollNotices")!;
        Assert.True(scroll.Extent.Height > scroll.Viewport.Height, "The list is not full.");
        Assert.Equal(scroll.Extent.Height - scroll.Viewport.Height, scroll.Offset.Y, 1);
        var newest = notices.GetVisualDescendants().OfType<TextBlock>().Single(block => block.Text == "Notice 39");
        Assert.True(newest.TranslatePoint(new Point(0, newest.Bounds.Height), scroll)!.Value.Y <= scroll.Viewport.Height + 0.5, "The newest notice is not in view.");
    }
}
