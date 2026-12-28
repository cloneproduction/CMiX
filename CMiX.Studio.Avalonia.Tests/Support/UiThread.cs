// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless;

namespace CMiX.Studio.Avalonia.Tests.Support;

// Runs a body on the UI thread of the Avalonia session, as an AvaloniaFact does. A GpuFact and a MeasureFact need it.
internal static class UiThread
{
    public static Task Run(Action body) => Run(() =>
    {
        body();
        return Task.CompletedTask;
    });

    public static Task Run(Func<Task> body)
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(UiThread).Assembly);
        return session.Dispatch(async () =>
        {
            await body();
            return true;
        }, CancellationToken.None);
    }
}
