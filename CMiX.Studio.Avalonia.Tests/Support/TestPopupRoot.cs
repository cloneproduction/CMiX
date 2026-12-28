// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Reflection;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Platform;

namespace CMiX.Studio.Avalonia.Tests.Support;

// The headless platform opens a popup in the window itself. This makes a PopupRoot of the window, as Windows does.
internal static class TestPopupRoot
{
    // The window implementation of the headless platform is also its popup implementation.
    public static PopupRoot Of(Window window)
    {
        var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        var impl = Activator.CreateInstance(window.PlatformImpl!.GetType(), flags, null, [true, PixelFormat.Rgba8888], null)!;
        return (PopupRoot)Activator.CreateInstance(typeof(PopupRoot), window, impl)!;
    }
}
