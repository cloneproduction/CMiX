// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Shell.Prompts;

namespace CMiX.Studio.Avalonia.Tests.Support;

// Answers the question before a running show without a window. By default the answer is Cancel.
public sealed class FakeRunningShowPrompt : IRunningShowPrompt
{
    public bool Answer { get; set; }

    // Each question with the text of its button.
    public List<string> Asked { get; } = [];

    public Task<bool> AskAsync(string question, string action)
    {
        Asked.Add($"{question} [{action}]");
        return Task.FromResult(Answer);
    }
}
