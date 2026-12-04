// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Threading.Tasks;
using CMiX.Studio.Avalonia.Views.Dialogs;

namespace CMiX.Studio.Avalonia.Prompts
{
    // Shows the question in a dialog over the main window. Enter is Save. Escape is Cancel.
    public sealed class UnsavedChangesPrompt : IUnsavedChangesPrompt
    {
        public const string Question = "Save change before closing ?";

        public static DialogMessageOptions Options { get; } = new(
            Question,
            "Warning",
            new[]
            {
                new DialogMessageButton("Save", DialogMessageResult.Save, IsDefault: true),
                new DialogMessageButton("Don't Save", DialogMessageResult.DontSave),
                new DialogMessageButton("Cancel", DialogMessageResult.Cancel, IsCancel: true)
            });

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
}
