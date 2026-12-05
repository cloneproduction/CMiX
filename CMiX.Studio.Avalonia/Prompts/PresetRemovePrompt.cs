// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Threading.Tasks;
using CMiX.Studio.Avalonia.Views.Dialogs;

namespace CMiX.Studio.Avalonia.Prompts
{
    // Shows the question in a dialog over the main window. Enter is Remove. Escape is Cancel.
    public sealed class PresetRemovePrompt : IPresetRemovePrompt
    {
        public static DialogMessageOptions OptionsFor(string presetName) => new(
            $"Remove the preset \"{presetName}\"? The file is deleted.",
            "Warning",
            new[]
            {
                new DialogMessageButton("Remove", DialogMessageResult.Ok, IsDefault: true),
                new DialogMessageButton("Cancel", DialogMessageResult.Cancel, IsCancel: true)
            });

        // False when there is no main window.
        public async Task<bool> AskAsync(string presetName)
        {
            if (MainWindowOwner.Find() is not { } owner)
                return false;

            return await DialogMessage.ShowAsync(owner, OptionsFor(presetName)) == DialogMessageResult.Ok;
        }
    }
}
