// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Threading;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Support;

public class UiThreadTests
{
    [Fact]
    public async Task Run_ASyncBody_RunsOnTheUiThread()
    {
        var isUiThread = false;

        await UiThread.Run(() => { isUiThread = Dispatcher.UIThread.CheckAccess(); });

        Assert.True(isUiThread);
    }

    [Fact]
    public async Task Run_AnAsyncBody_StaysOnTheUiThread()
    {
        var isUiThread = false;

        await UiThread.Run(async () =>
        {
            await Task.Yield();
            isUiThread = Dispatcher.UIThread.CheckAccess();
        });

        Assert.True(isUiThread);
    }

    [Fact]
    public async Task Run_ABodyThatFails_GivesTheFailure()
    {
        void Fail() => throw new InvalidOperationException("The body failed.");

        await Assert.ThrowsAsync<InvalidOperationException>(() => UiThread.Run(Fail));
    }
}
