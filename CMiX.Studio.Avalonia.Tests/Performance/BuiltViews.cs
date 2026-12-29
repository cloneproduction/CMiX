// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Reflection;
using Avalonia;
using CMiX.Studio.Avalonia.Views.Compositing;
using CMiX.Studio.Avalonia.Views.Shell.Windows;
using CMiX.Studio.Avalonia.Views.Texturing;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// Tells whether this process already built a view of the inspector or an owned window. The first view of a kind is slow only one time in a process.
// Avalonia registers the properties of a class when the class is used for the first time.
internal static class BuiltViews
{
    private static bool IsAnyBuilt => IsUsed(typeof(PanelShader)) || IsUsed(typeof(PanelComposable));

    private static bool IsUsed(Type view)
    {
        var properties = typeof(AvaloniaPropertyRegistry).GetProperty("Properties", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!;
        return ((IEnumerable<AvaloniaProperty>)properties.GetValue(AvaloniaPropertyRegistry.Instance)!).Any(property => property.OwnerType == view);
    }

    public static void AssertNone() =>
        Assert.False(IsAnyBuilt, "This process already built a view of the inspector, so a first show is not a first one. Run this fact alone, with a filter on its name.");

    // Preferences is an owned window.
    public static void AssertNoOwnedWindow() =>
        Assert.False(IsUsed(typeof(WindowOwned)), "This process already opened an owned window, so a first open is not a first one. Run this fact alone, with a filter on its name.");

    public static void AssertSome() => Assert.True(IsAnyBuilt, "The inspector showed its items, but the check of the built views does not see them.");
}
