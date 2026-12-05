// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Prompts;

namespace CMiX.Studio.Avalonia.Tests.Support
{
    // Answers the question about the remove of a preset without a window. By default the answer is no.
    public sealed class FakePresetRemovePrompt : IPresetRemovePrompt
    {
        public bool Answer { get; set; }

        // The names of the presets that the prompt asked about, in order.
        public List<string> Asked { get; } = new();

        public Task<bool> AskAsync(string presetName)
        {
            Asked.Add(presetName);
            return Task.FromResult(Answer);
        }
    }
}
