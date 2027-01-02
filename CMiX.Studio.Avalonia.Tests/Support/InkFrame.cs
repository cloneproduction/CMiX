// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

namespace CMiX.Studio.Avalonia.Tests.Support;

// One rendered frame of a window. A test renders a part with and without its ink, and the pixels that change are the ink.
// This needs the real renderer, which TestAppBuilder starts.
internal sealed class InkFrame
{
    // A channel that changes by more than this is ink, also the faint edge of the anti-aliasing.
    private const int InkThreshold = 3;

    private readonly byte[] pixels;
    private readonly int rowBytes;

    private InkFrame(byte[] pixels, int rowBytes)
    {
        this.pixels = pixels;
        this.rowBytes = rowBytes;
    }

    public static InkFrame Capture(TopLevel window)
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        return Read(window.CaptureRenderedFrame());
    }

    // Runs only the jobs that draw, so a timer that is due does not change the window first. The renderer takes a change after the frame before it.
    public static InkFrame CaptureWithNoTimer(TopLevel window)
    {
        for (var i = 0; i < 3; i++)
        {
            Dispatcher.UIThread.RunJobs(DispatcherPriority.Render);
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
        return Read(window.GetLastRenderedFrame());
    }

    private static InkFrame Read(WriteableBitmap? bitmap)
    {
        var frame = bitmap ?? throw new InvalidOperationException("No rendered frame: the test needs the real renderer.");
        using var locked = frame.Lock();
        var pixels = new byte[locked.RowBytes * locked.Size.Height];
        Marshal.Copy(locked.Address, pixels, 0, pixels.Length);
        return new InkFrame(pixels, locked.RowBytes);
    }

    // The smallest box that holds every pixel of the area that differs from the other frame. Null when no pixel differs.
    public PixelRect? InkIn(InkFrame other, PixelRect area)
    {
        var left = int.MaxValue;
        var right = int.MinValue;
        var top = int.MaxValue;
        var bottom = int.MinValue;
        for (var y = area.Y; y < area.Bottom; y++)
        {
            for (var x = area.X; x < area.Right; x++)
            {
                if (!DiffersAt(other, x, y))
                    continue;
                left = Math.Min(left, x);
                right = Math.Max(right, x);
                top = Math.Min(top, y);
                bottom = Math.Max(bottom, y);
            }
        }
        if (left == int.MaxValue)
            return null;
        return new PixelRect(left, top, right - left + 1, bottom - top + 1);
    }

    // One channel of one pixel, in the order of the frame.
    public int Channel(int x, int y, int channel) => pixels[y * rowBytes + x * 4 + channel];

    private bool DiffersAt(InkFrame other, int x, int y)
    {
        var index = y * rowBytes + x * 4;
        for (var channel = 0; channel < 3; channel++)
        {
            if (Math.Abs(pixels[index + channel] - other.pixels[index + channel]) > InkThreshold)
                return true;
        }
        return false;
    }
}
