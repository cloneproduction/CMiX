// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// The errors of a measure. An error does not stop the measure: each one is kept once, with the first place where it came and a count.
// It also sees the exceptions that the code of the Studio catches, because the user sees only their result.
internal sealed class MeasuredErrors : IDisposable
{
    private readonly Dictionary<string, FoundError> found = [];
    private readonly int thread = Environment.CurrentManagedThreadId;
    private bool isReading;

    private sealed record FoundError(string FirstPlace, int Count);

    public MeasuredErrors() => AppDomain.CurrentDomain.FirstChanceException += OnException;

    // The frame that runs, for the text of an error.
    public string Place { get; set; } = string.Empty;

    public bool IsEmpty => found.Count == 0;

    public string Report => string.Join(Environment.NewLine, found.Select(error => $"{error.Value.Count} x {error.Key}{Environment.NewLine}    first: {error.Value.FirstPlace}"));

    public void Add(string text)
    {
        var error = found.GetValueOrDefault(text) ?? new FoundError(Place, 0);
        found[text] = error with { Count = error.Count + 1 };
    }

    // Runs a check. A check that fails is an error with the text.
    public void Check(string text, Action check)
    {
        try
        {
            check();
        }
        catch (Xunit.Sdk.XunitException exception)
        {
            Add($"{text}: {string.Join(" ", exception.Message.Split('\n').Take(4).Select(line => line.Trim()))}");
        }
    }

    public void Dispose() => AppDomain.CurrentDomain.FirstChanceException -= OnException;

    private void OnException(object? sender, System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs e)
    {
        // The tasks of the sync end with a cancel. The checks of the test throw too.
        if (isReading || Environment.CurrentManagedThreadId != thread || e.Exception is OperationCanceledException or Xunit.Sdk.XunitException)
            return;

        isReading = true;
        var frames = new StackTrace(1, true).GetFrames()
            .Where(frame => frame.GetMethod()?.DeclaringType?.Namespace is { } name && name.StartsWith("CMiX.", StringComparison.Ordinal) && !name.Contains(".Tests"))
            .Take(4).Select(frame => $"{frame.GetMethod()!.DeclaringType!.Name}.{frame.GetMethod()!.Name}:{frame.GetFileLineNumber()}");
        Add($"{e.Exception.GetType().Name}: {e.Exception.Message} at {string.Join(" < ", frames)}");
        isReading = false;
    }
}
