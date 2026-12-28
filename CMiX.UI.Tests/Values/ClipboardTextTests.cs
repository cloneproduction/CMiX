// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.UI.Tests.Support;
using CMiX.UI.Values;
using Xunit;

namespace CMiX.UI.Tests.Values;

// A clipboard that fails throws nothing. The control raises FailedEvent, and the next call tries again.
public class ClipboardTextTests
{
    private readonly FakeClipboard clipboard = new();
    private readonly List<string> errors = [];
    private readonly Button control = new();
    private readonly Window window;

    public ClipboardTextTests()
    {
        window = TestWindow.Show(control);
        ClipboardText.SetClipboard(window, clipboard);
        window.AddHandler(ClipboardText.FailedEvent, (_, e) => errors.Add(e.Error));
    }

    private static Exception Busy() => new TimeoutException("busy");

    private static void Run(Func<Task> call)
    {
        Dispatcher.UIThread.Post(async () => await call());
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void WriteAsync_AClipboardThatFailsTwice_RaisesTwoEventsThenWrites()
    {
        clipboard.Error = Busy();
        Run(() => ClipboardText.WriteAsync(control, "1"));
        Run(() => ClipboardText.WriteAsync(control, "1"));
        Assert.Equal(["busy", "busy"], errors);

        clipboard.Error = null;
        Run(() => ClipboardText.WriteAsync(control, "2"));

        Assert.Equal("2", clipboard.Text);
        Assert.Equal(2, errors.Count);
    }

    [AvaloniaFact]
    public void ReadAsync_AClipboardThatFailsTwice_GivesNullAndRaisesTwoEventsThenReads()
    {
        clipboard.Text = "1";
        clipboard.Error = Busy();
        for (var call = 1; call <= 2; call++)
        {
            var text = "not read";
            Run(async () => text = await ClipboardText.ReadAsync(control));
            Assert.Null(text);
            Assert.Equal(call, errors.Count);
        }

        clipboard.Error = null;
        string? read = null;
        Run(async () => read = await ClipboardText.ReadAsync(control));

        Assert.Equal("1", read);
        Assert.Equal(2, errors.Count);
    }

    [AvaloniaFact]
    public void ReadSilentlyAsync_AClipboardThatFails_GivesNullAndRaisesNoEvent()
    {
        clipboard.Error = Busy();
        var text = "not read";

        Run(async () => text = await ClipboardText.ReadSilentlyAsync(control));

        Assert.Null(text);
        Assert.Empty(errors);
    }

    [AvaloniaFact]
    public void WriteAsync_TheControlLeavesTheWindowBeforeTheFailure_RaisesTheEventOnTheWindow()
    {
        var answer = new TaskCompletionSource();
        clipboard.Answer = answer.Task;
        clipboard.Error = Busy();
        Run(() => ClipboardText.WriteAsync(control, "1"));
        window.Content = null;
        Dispatcher.UIThread.RunJobs();
        Assert.Null(TopLevel.GetTopLevel(control));

        answer.SetResult();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(["busy"], errors);
    }

    [AvaloniaFact]
    public void WriteAsync_AControlInNoWindow_DoesNothing()
    {
        Run(() => ClipboardText.WriteAsync(new Button(), "1"));

        Assert.Null(clipboard.Text);
        Assert.Empty(errors);
    }
}
