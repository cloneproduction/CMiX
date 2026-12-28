// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.UI.Values;

namespace CMiX.UI.Tests.Support;

// A clipboard in memory, so a test does not touch the clipboard of the system. Each call fails while it has an Error.
internal sealed class FakeClipboard : IValueClipboard
{
    public string? Text { get; set; }

    public Exception? Error { get; set; }

    // A call waits for this task before it answers.
    public Task Answer { get; set; } = Task.CompletedTask;

    public async Task<string?> GetTextAsync()
    {
        await AnswerOrFail();
        return Text;
    }

    public async Task SetTextAsync(string text)
    {
        await AnswerOrFail();
        Text = text;
    }

    private async Task AnswerOrFail()
    {
        await Answer;
        if (Error is not null)
            throw Error;
    }
}
