// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Threading.Tasks;

namespace CMiX.Studio.Avalonia.Prompts
{
    // Asks before a user preset file is deleted for good. True when the user says Remove.
    public interface IPresetRemovePrompt
    {
        Task<bool> AskAsync(string presetName);
    }
}
