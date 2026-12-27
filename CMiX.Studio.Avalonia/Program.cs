// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using CMiX.Studio.Avalonia.Shell.Themes;

namespace CMiX.Studio.Avalonia;

public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // App installs CrashSave as soon as the container is built.
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .With(StudioFonts.Options())
            .LogToTrace();
    }
}
