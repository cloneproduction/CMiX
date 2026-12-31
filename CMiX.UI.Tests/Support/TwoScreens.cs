// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;

namespace CMiX.UI.Tests.Support;

// Gives a headless window two screens, side by side. The headless platform has only one.
internal static class TwoScreens
{
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static void SideBySide(Window window, int width, int height)
    {
        var platform = window.PlatformImpl!;
        var screens = platform.GetType().GetField("_screen", Members)!.GetValue(platform)!;
        var all = screens.GetType().BaseType!.GetField("_allScreens", Members)!;
        var pair = Array.CreateInstance(all.FieldType.GetGenericArguments()[0], 2);
        for (var index = 0; index < 2; index++)
            pair.SetValue(ScreenAt(screens, index + 1, new PixelRect(index * width, 0, width, height)), index);

        all.SetValue(screens, pair);
    }

    private static object ScreenAt(object screens, int key, PixelRect bounds)
    {
        var screen = screens.GetType().GetMethod("CreateScreenFromKey", Members)!.Invoke(screens, [key])!;
        typeof(Screen).GetProperty(nameof(Screen.Bounds))!.SetValue(screen, bounds);
        typeof(Screen).GetProperty(nameof(Screen.WorkingArea))!.SetValue(screen, bounds);
        return screen;
    }
}
