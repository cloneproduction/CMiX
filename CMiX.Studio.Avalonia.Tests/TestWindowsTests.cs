// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Reflection;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using CMiX.Core.Compositing;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests;

public class TestWindowsTests
{
    [AvaloniaFact]
    public void Dispose_AWindowAndAMainWindowWithChanges_ClosesBoth()
    {
        var windows = new TestWindows();
        var window = windows.Add(new Window { Width = 200, Height = 100 });
        window.Show();
        var (_, mainWindow, viewModel) = windows.ShowMainWindow();
        viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));
        var closed = 0;
        window.Closed += (_, _) => closed++;
        mainWindow.Closed += (_, _) => closed++;

        windows.Dispose();

        Assert.Equal(2, closed);
    }

    // Dispose reads the dispatcher. On another thread it can make a dispatcher with no loop, and the tests on the UI thread fail.
    [Fact]
    public void Scan_ATestClassThatHoldsTestWindows_RunsEachTestOnTheUiThread()
    {
        var faults = typeof(TestWindows).Assembly.GetTypes()
            .Where(HoldsTestWindows)
            .SelectMany(type => type.GetMethods())
            .Where(RunsOutsideTheUiThread)
            .Select(method => $"{method.DeclaringType!.Name}.{method.Name}");

        Assert.Empty(faults);
    }

    private static bool HoldsTestWindows(Type type) =>
        type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Any(field => field.FieldType == typeof(TestWindows));

    private static bool RunsOutsideTheUiThread(MethodInfo method) =>
        method.GetCustomAttribute<FactAttribute>() is { } fact and not AvaloniaFactAttribute and not AvaloniaTheoryAttribute;
}
