// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Diagnostics;
using Avalonia.Headless;
using Avalonia.Threading;

namespace CMiX.Studio.Avalonia.Tests.Support;

// Runs the animation frames of a window. Avalonia asks for the next frame with a timer when nothing changes in the window,
// and a timer runs only while the dispatcher runs its loop.
public static class AnimationFrames
{
    private static readonly TimeSpan Longest = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(5);

    public static void RunUntil(Func<bool> condition)
    {
        var clock = Stopwatch.StartNew();
        while (!condition() && clock.Elapsed < Longest)
        {
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            RunLoop();
        }
    }

    private static void RunLoop()
    {
        var loop = new DispatcherFrame();
        DispatcherTimer.RunOnce(() => loop.Continue = false, Pause);
        Dispatcher.UIThread.PushFrame(loop);
    }
}
