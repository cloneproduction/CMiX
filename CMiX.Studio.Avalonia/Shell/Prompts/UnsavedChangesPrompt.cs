// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Threading.Tasks;
using CMiX.Studio.Avalonia.Views.Shell.Dialogs;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Shell.Prompts;

// Shows the question in a dialog over the main window. Enter is Save. Escape is Cancel.
public sealed class UnsavedChangesPrompt : IUnsavedChangesPrompt
{
    // Each read gives the texts in the language of now.
    public static DialogMessageOptions Options => new(
        UiText.Of("Save change before closing ?"),
        "Warning",
        [
            new DialogMessageButton(UiText.Of("Save"), DialogMessageResult.Save, IsDefault: true),
            new DialogMessageButton(UiText.Of("Don't Save"), DialogMessageResult.DontSave),
            new DialogMessageButton(UiText.Of("Cancel"), DialogMessageResult.Cancel, IsCancel: true)
        ]);

    public async Task<UnsavedChangesChoice> AskAsync()
    {
        if (MainWindowOwner.Find() is not { } owner)
            return UnsavedChangesChoice.Cancel;

        return ToChoice(await DialogMessage.ShowAsync(owner, Options));
    }

    public static UnsavedChangesChoice ToChoice(DialogMessageResult result) => result switch
    {
        DialogMessageResult.Save => UnsavedChangesChoice.Save,
        DialogMessageResult.DontSave => UnsavedChangesChoice.DontSave,
        _ => UnsavedChangesChoice.Cancel
    };
}
