// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Xunit;

namespace CMiX.Foundation.Tests;

public class OwnThreadTests
{
    [Fact]
    public async Task Run_AWork_RunsOutsideTheThreadPoolAndGivesItsResult()
    {
        var caller = Environment.CurrentManagedThreadId;

        var (isOfThePool, thread) = await OwnThread.Run(() => (Thread.CurrentThread.IsThreadPoolThread, Environment.CurrentManagedThreadId));

        Assert.False(isOfThePool);
        Assert.NotEqual(caller, thread);
    }

    [Fact]
    public async Task Run_AWorkThatThrows_GivesTheExceptionToTheCaller()
    {
        var thrown = new IOException("The drive does not answer.");

        var caught = await Assert.ThrowsAsync<IOException>(() => OwnThread.Run<int>(() => throw thrown));

        Assert.Same(thrown, caught);
    }
}
