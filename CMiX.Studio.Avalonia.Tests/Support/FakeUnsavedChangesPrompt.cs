using CMiX.Studio.Avalonia.Notices;
using CMiX.Studio.Avalonia.Prompts;

namespace CMiX.Studio.Avalonia.Tests.Support
{
    // Answers the question about the unsaved changes without a window. By default the answer is Cancel.
    public sealed class FakeUnsavedChangesPrompt : IUnsavedChangesPrompt
    {
        public UnsavedChangesChoice Answer { get; set; } = UnsavedChangesChoice.Cancel;

        // When set, the answer waits until a test sets the result.
        public TaskCompletionSource<UnsavedChangesChoice>? HeldAnswer { get; set; }

        public int TimesAsked { get; private set; }

        public Task<UnsavedChangesChoice> AskAsync()
        {
            TimesAsked++;
            if (HeldAnswer is not null)
                return HeldAnswer.Task;
            return Task.FromResult(Answer);
        }
    }
}
