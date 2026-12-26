// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using System.Runtime.CompilerServices;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Tree;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests;

// A closed test window must be garbage. A window that stays alive keeps its whole project graph alive.
public class WindowLeakTests
{
    [AvaloniaFact]
    public void Dispose_OfTheTestWindows_LetsTheMainWindowGo()
    {
        var window = ShowAndClose(openMenu: false);

        AssertCollected(window);
    }

    [AvaloniaFact]
    public void Dispose_OfTheTestWindowsWithAnOpenMenu_LetsTheMainWindowGo()
    {
        var window = ShowAndClose(openMenu: true);

        AssertCollected(window);
    }

    // The full suite keeps the thread pool busy. The window must go when the pool is free again.
    [AvaloniaFact]
    public void Dispose_OfTheTestWindowsWhileTheThreadPoolIsBusy_LetsTheMainWindowGo()
    {
        var release = new ManualResetEventSlim();
        ThreadPool.GetMinThreads(out var workers, out _);
        for (var i = 0; i < workers * 2; i++)
            ThreadPool.QueueUserWorkItem(_ => release.Wait());
        var window = ShowAndClose(openMenu: false);
        new Thread(() =>
        {
            Thread.Sleep(BusyTime);
            release.Set();
        }).Start();

        AssertCollected(window);
    }

    private static readonly TimeSpan BusyTime = TimeSpan.FromMilliseconds(200);
    private static readonly TimeSpan CollectTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan CollectPause = TimeSpan.FromMilliseconds(20);

    // The service container compiles its services in jobs on the thread pool. A job that waits holds the container,
    // and the container holds the main window. So the collector gets more tries, until the timeout.
    private static void AssertCollected(WeakReference window)
    {
        var wait = Stopwatch.StartNew();
        GarbageCollection.Collect();
        while (window.IsAlive && wait.Elapsed < CollectTimeout)
        {
            Thread.Sleep(CollectPause);
            GarbageCollection.Collect();
        }

        Assert.False(window.IsAlive, "The main window is still alive after its close.");
    }

    // The window lives only in this frame, so nothing on the test stack keeps it.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference ShowAndClose(bool openMenu)
    {
        var windows = new TestWindows();
        var screen = TreeMainScreen.Show(windows);
        screen.Window.Settle();
        screen.Window.Click(screen.Window.CenterOf(screen.Window));
        if (openMenu)
        {
            var entry = screen.View.GetVisualDescendants().OfType<EntryTree>().First();
            screen.Window.RightClick(screen.Window.CenterOf(entry));
            Assert.True(screen.View.Menu?.IsOpen);
        }
        windows.Dispose();
        screen.Window.Settle();
        Dispatcher.UIThread.RunJobs();
        return new WeakReference(screen.Window);
    }
}
