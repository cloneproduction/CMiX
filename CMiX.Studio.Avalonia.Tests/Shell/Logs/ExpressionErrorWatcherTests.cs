// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Toggles;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Logs;

// A committed text that is not a number and not an expression writes its error to the footer, also from a popup.
public class ExpressionErrorWatcherTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public void Commit_InvalidExpressionInTheMainWindow_AddsOneError()
    {
        var (provider, window, _) = windows.ShowMainWindow();
        var log = provider.GetRequiredService<Log>();
        var input = new NumericInput { Value = 4, Minimum = 0, Maximum = 10 };
        AddOnTop(window, input);

        CommitText(input, "2*");

        var entry = Assert.Single(log.All, e => e.Level == LogLevel.Error);
        Assert.StartsWith("Error evaluating the value: ", entry.Text);
        Assert.True(entry.Text.Length > "Error evaluating the value: ".Length);
        Assert.Equal(1, entry.Count);
        Assert.Equal(4, input.Value);
    }

    // The headless platform opens a popup in the overlay layer of the window.
    [AvaloniaFact]
    public void Commit_InvalidExpressionInAPopup_ReachesTheMainWindow()
    {
        var (provider, window, _) = windows.ShowMainWindow();
        var log = provider.GetRequiredService<Log>();
        var input = new NumericInput { Value = 4, Minimum = 0, Maximum = 10 };
        var toggle = new ToggleButtonPopup { Content = "Open", PopupContent = input };
        AddOnTop(window, toggle);
        toggle.Open();
        Dispatcher.UIThread.RunJobs();

        CommitText(input, "2*");

        var entry = Assert.Single(log.All, e => e.Level == LogLevel.Error);
        Assert.StartsWith("Error evaluating the value: ", entry.Text);
    }

    // The Studio on Windows opens a popup in its own PopupRoot. The headless platform gives no PopupRoot, so the test makes one
    // as Popup.Open does: the Popup is the logical parent of the root.
    [AvaloniaFact]
    public void Commit_InvalidExpressionInAPopupRoot_ReachesTheMainWindow()
    {
        var (provider, window, _) = windows.ShowMainWindow();
        var log = provider.GetRequiredService<Log>();
        var popup = new Popup();
        AddOnTop(window, popup);
        using var root = TestPopupRoot.Of(window);
        ((ISetLogicalParent)root).SetParent(popup);
        var input = new NumericInput { Value = 4, Minimum = 0, Maximum = 10 };
        root.Content = input;
        root.Show();
        Dispatcher.UIThread.RunJobs();
        Assert.Same(root, input.GetVisualRoot());

        CommitText(input, "2*");

        var entry = Assert.Single(log.All, e => e.Level == LogLevel.Error);
        Assert.StartsWith("Error evaluating the value: ", entry.Text);
    }

    private static void AddOnTop(Window window, Control control)
    {
        DockPanel.SetDock(control, Dock.Top);
        ((DockPanel)window.Content!).Children.Insert(0, control);
        Dispatcher.UIThread.RunJobs();
    }

    private static void CommitText(NumericInput input, string text)
    {
        input.IsEditing = true;
        Dispatcher.UIThread.RunJobs();
        input.GetVisualDescendants().OfType<TextBox>().First(box => box.Name == "PART_TextBox").Text = text;
        input.Commit();
        Dispatcher.UIThread.RunJobs();
    }
}
