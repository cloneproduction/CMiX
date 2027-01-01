// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Threading.Tasks;
using CMiX.Studio.Avalonia.Views.Shell.Dialogs;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Shell.Prompts;

// Shows the question in a dialog over the main window. Enter does nothing, so a held key changes no show. Escape is Cancel.
public sealed class RunningShowPrompt : IRunningShowPrompt
{
    public static DialogMessageOptions OptionsOf(string question, string action) => new(
        question,
        "Warning",
        [
            new DialogMessageButton(action, DialogMessageResult.Confirm),
            new DialogMessageButton(UiText.Of("Cancel"), DialogMessageResult.Cancel, IsCancel: true)
        ]);

    public async Task<bool> AskAsync(string question, string action)
    {
        if (MainWindowOwner.Find() is not { } owner)
            return false;

        return await DialogMessage.ShowAsync(owner, OptionsOf(question, action)) == DialogMessageResult.Confirm;
    }
}
