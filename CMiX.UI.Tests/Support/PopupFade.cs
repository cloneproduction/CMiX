// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using System.Threading;
using Avalonia.Headless;
using Avalonia.Threading;
using CMiX.UI.Themes;

namespace CMiX.UI.Tests.Support;

// Renders frames until the fade of a popup is over. The animation clock follows the real time, so a tick alone does not end it.
internal static class PopupFade
{
    public static void Wait()
    {
        var clock = Stopwatch.StartNew();
        while (clock.Elapsed <= ThemeMotion.Duration)
        {
            Thread.Sleep(10);
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
        }
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }
}
