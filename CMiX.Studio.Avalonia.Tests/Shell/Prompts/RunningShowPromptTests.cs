// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Shell.Prompts;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Dialogs;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Prompts;

public class RunningShowPromptTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public void OptionsOf_AQuestionAndAnAction_HaveTheActionThenCancelAndNoDefaultButton()
    {
        var options = RunningShowPrompt.OptionsOf("Open it?", "Open");

        Assert.Equal("Open it?", options.Text);
        Assert.Equal(["Open", "Cancel"], options.Buttons.Select(button => button.Caption));
        Assert.DoesNotContain(options.Buttons, button => button.IsDefault);
        Assert.Equal([false, true], options.Buttons.Select(button => button.IsCancel));
    }

    [AvaloniaFact]
    public async Task Press_AHeldEnterThenEscape_DoesNothingThenCancels()
    {
        var (dialog, answer) = Show();

        for (var repeat = 0; repeat < 3; repeat++)
            dialog.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        dialog.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.False(answer.IsCompleted);

        dialog.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(DialogMessageResult.Cancel, await answer);
    }

    [AvaloniaTheory]
    [InlineData("Open", DialogMessageResult.Confirm)]
    [InlineData("Cancel", DialogMessageResult.Cancel)]
    public async Task Click_EachButton_GivesItsResult(string caption, DialogMessageResult expected)
    {
        var (dialog, answer) = Show();

        dialog.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, caption))
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(expected, await answer);
    }

    private (DialogMessage Dialog, Task<DialogMessageResult> Answer) Show()
    {
        var owner = windows.Add(new Window { Width = 600, Height = 400 });
        owner.Show();
        var dialog = new DialogMessage(RunningShowPrompt.OptionsOf("Open it?", "Open"));
        var answer = dialog.ShowDialog<DialogMessageResult>(owner);
        Dispatcher.UIThread.RunJobs();
        return (dialog, answer);
    }
}
