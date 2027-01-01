// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Concurrent;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Projects;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Projects;

public class ImagePngTests : IDisposable
{
    private const int Green = 1;
    private const int Red = 2;

    private readonly TestWindows windows = new();
    private readonly ConcurrentDictionary<byte[], Bitmap> decoded = new();
    private readonly ConcurrentDictionary<byte[], ManualResetEventSlim> holds = new();
    private readonly ConcurrentBag<bool> decodesOnUiThread = [];
    private readonly int uiThread = Environment.CurrentManagedThreadId;
    private int decodes;

    public void Dispose()
    {
        foreach (var hold in holds.Values)
            hold.Set();
        windows.Dispose();
    }

    // A red picture with a green band at the top and at the bottom, each one a fifth of the height.
    private static byte[] Png()
    {
        using var bitmap = new RenderTargetBitmap(new PixelSize(960, 540));
        using (var context = bitmap.CreateDrawingContext())
        {
            context.FillRectangle(Brushes.Lime, new Rect(0, 0, 960, 540));
            context.FillRectangle(Brushes.Red, new Rect(0, 108, 960, 324));
        }
        using var stream = new MemoryStream();
        bitmap.Save(stream);
        return stream.ToArray();
    }

    private Bitmap Decode(byte[] bytes, int width)
    {
        Interlocked.Increment(ref decodes);
        decodesOnUiThread.Add(Environment.CurrentManagedThreadId == uiThread);
        if (holds.TryGetValue(bytes, out var hold))
            hold.Wait(TimeSpan.FromSeconds(30));
        return decoded[bytes] = Bitmap.DecodeToWidth(new MemoryStream(bytes), width);
    }

    private ManualResetEventSlim Hold(byte[] bytes) => holds[bytes] = new ManualResetEventSlim();

    private Window Show(ImagePng image)
    {
        var window = windows.Add(new Window { Content = image, Width = 320, Height = 100 });
        window.Show();
        window.Settle();
        return window;
    }

    private async Task<(ImagePng Image, Window Window, byte[] Bytes)> ShowPng()
    {
        var bytes = Png();
        var image = new ImagePng(Decode) { Bytes = bytes, DecodeWidth = 380 };
        var window = Show(image);
        await Until(() => image.Source is not null);
        return (image, window, bytes);
    }

    private static async Task Until(Func<bool> isTrue)
    {
        var time = Stopwatch.StartNew();
        while (!isTrue())
        {
            Assert.True(time.Elapsed < TimeSpan.FromSeconds(30), "The wait is too long.");
            await Task.Delay(5);
        }
    }

    // A freed bitmap of Avalonia has no implementation, and its size throws.
    private static bool IsFreed(Bitmap bitmap)
    {
        try
        {
            _ = bitmap.PixelSize;
            return false;
        }
        catch (NullReferenceException)
        {
            return true;
        }
    }

    [AvaloniaTheory]
    [InlineData(380)]
    [InlineData(960)]
    public async Task Bytes_OfAPng_ShowAtTheWidthOfTheDecode(int width)
    {
        var image = new ImagePng { Bytes = Png(), DecodeWidth = width };
        Show(image);
        await Until(() => image.Source is not null);

        Assert.Equal(width, ((Bitmap)image.Source!).PixelSize.Width);
    }

    [AvaloniaFact]
    public async Task DecodeWidth_Changed_DecodesAgain()
    {
        var (image, _, bytes) = await ShowPng();
        var first = decoded[bytes];
        image.DecodeWidth = 960;
        await Until(() => image.Source != first);

        Assert.Equal(960, decoded[bytes].PixelSize.Width);
        Assert.True(IsFreed(first));
    }

    [AvaloniaFact]
    public async Task Bytes_OfAPng_DecodeOffTheUiThread()
    {
        await ShowPng();

        Assert.Equal([false], decodesOnUiThread);
    }

    [AvaloniaFact]
    public async Task Picture_InAWidePlace_FillsItAndCutsTheTopAndTheBottom()
    {
        var (image, window, _) = await ShowPng();
        window.Settle();

        // The picture is 320 x 180 in a place of 320 x 100: 40 are cut at the top, and the green band has only 36.
        Assert.Equal(new Rect(0, 0, 320, 100), image.Bounds);
        var frame = InkFrame.Capture(window);
        foreach (var (x, y) in new[] { (1, 1), (318, 1), (1, 98), (318, 98), (160, 50) })
        {
            Assert.InRange(frame.Channel(x, y, Green), 0, 10);
            Assert.InRange(Math.Max(frame.Channel(x, y, Red), frame.Channel(x, y, 0)), 245, 255);
        }
    }

    [AvaloniaFact]
    public async Task Bytes_Changed_KeepThePictureUntilTheNewOneIsReady()
    {
        var (image, _, bytes) = await ShowPng();
        var first = decoded[bytes];
        var next = Png();
        var hold = Hold(next);
        image.Bytes = next;
        await Until(() => decodes == 2);

        Assert.Same(first, image.Source);
        Assert.False(IsFreed(first));

        hold.Set();
        await Until(() => image.Source != first);
        Assert.Same(decoded[next], image.Source);
        Assert.True(IsFreed(first));
    }

    [AvaloniaFact]
    public async Task Bytes_ChangedDuringADecode_ShowOnlyTheLastOnes()
    {
        var late = Png();
        var last = Png();
        var hold = Hold(late);
        var image = new ImagePng(Decode) { Bytes = late };
        Show(image);
        await Until(() => decodes == 1);
        image.Bytes = last;
        await Until(() => image.Source is not null);
        hold.Set();
        await Until(() => decoded.ContainsKey(late) && IsFreed(decoded[late]));

        Assert.Same(decoded[last], image.Source);
        Assert.False(IsFreed(decoded[last]));
    }

    [AvaloniaFact]
    public async Task Bytes_Null_ShowNothingAndFreeTheBitmap()
    {
        var (image, _, bytes) = await ShowPng();
        image.Bytes = null;

        Assert.Null(image.Source);
        Assert.True(IsFreed(decoded[bytes]));
    }

    [AvaloniaFact]
    public async Task Bytes_SameArray_DecodeOnce()
    {
        var (image, window, bytes) = await ShowPng();
        image.Bytes = bytes;
        window.Settle();
        await Task.Delay(50);

        Assert.Equal(1, decodes);
        Assert.Same(decoded[bytes], image.Source);
    }

    [AvaloniaFact]
    public async Task Image_OutOfTheTreeAndBack_FreesItsBitmapAndShowsTheBytesAgain()
    {
        var (image, window, bytes) = await ShowPng();
        var first = decoded[bytes];
        window.Content = null;

        Assert.Null(image.Source);
        Assert.True(IsFreed(first));

        window.Content = image;
        await Until(() => image.Source is not null);
        Assert.Equal(2, decodes);
        Assert.Same(decoded[bytes], image.Source);
        Assert.False(IsFreed(decoded[bytes]));
    }

    [AvaloniaFact]
    public async Task Image_OutOfTheTreeDuringADecode_FreesTheLateBitmap()
    {
        var bytes = Png();
        var hold = Hold(bytes);
        var image = new ImagePng(Decode) { Bytes = bytes };
        var window = Show(image);
        await Until(() => decodes == 1);
        window.Content = null;
        hold.Set();
        await Until(() => decoded.ContainsKey(bytes) && IsFreed(decoded[bytes]));

        Assert.Null(image.Source);
    }

    public static TheoryData<string> BadBytes => ["empty", "text", "start of a PNG", "header of a PNG", "zeros", "no width"];

    private static byte[] BytesOf(string bad) => bad switch
    {
        "empty" => [],
        "text" => "This is no picture."u8.ToArray(),
        "start of a PNG" => Png()[..20],
        "header of a PNG" => Png()[..50],
        "no width" => [.. Png()[..16], 0, 0, 0, 0, .. Png()[20..]],
        _ => new byte[4096],
    };

    [AvaloniaTheory]
    [MemberData(nameof(BadBytes))]
    public async Task Bytes_ThatAreNoPng_ShowNothing(string bad)
    {
        var bytes = BytesOf(bad);
        Assert.Throws<NullReferenceException>(() => Bitmap.DecodeToWidth(new MemoryStream(bytes), 380));
        var image = new ImagePng { Bytes = Png() };
        Show(image);
        await Until(() => image.Source is not null);

        image.Bytes = bytes;
        await Until(() => image.Source is null);
    }
}
