// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;

namespace CMiX.Studio.Avalonia.Views.Shell.Windows;

// Keeps a window inside the working area of its screen (the screen without the task bar).
public static class WindowFit
{
    // The size of a window (in device independent pixels) on a working area (in screen pixels).
    public static Size Compute(PixelRect workingArea, double scaling, Size size) =>
        new(Math.Min(size.Width, workingArea.Width / scaling), Math.Min(size.Height, workingArea.Height / scaling));

    // The position of a window of the given size inside a working area, all in screen pixels.
    public static PixelPoint ComputePosition(PixelRect workingArea, PixelSize size, PixelPoint position)
    {
        var x = Math.Max(workingArea.X, Math.Min(position.X, workingArea.Right - size.Width));
        var y = Math.Max(workingArea.Y, Math.Min(position.Y, workingArea.Bottom - size.Height));
        return new PixelPoint(x, y);
    }

    // Fits the window on the screen where it is. A window with no screen stays as it is.
    public static void FitToScreen(Window window)
    {
        if (window.Screens.ScreenFromWindow(window) is not { } screen)
            return;

        var size = Compute(screen.WorkingArea, screen.Scaling, window.ClientSize);
        if (size != window.ClientSize)
        {
            window.Width = size.Width;
            window.Height = size.Height;
        }

        window.Position = ComputePosition(screen.WorkingArea, PixelSize.FromSize(size, screen.Scaling), window.Position);
    }
}
