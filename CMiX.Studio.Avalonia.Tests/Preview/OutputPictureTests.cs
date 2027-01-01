// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Runtime.InteropServices;
using Avalonia.Headless.XUnit;
using CMiX.Core.Compositing;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Preview.Spout;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Preview;

public class OutputPictureTests
{
    private const uint Unorm = 28;
    // The colors are 0xAABBGGRR.
    private const uint Black = 0xFF000000;
    private const uint Red = 0xFF0000FF;
    private const uint Blue = 0xFFFF0000;
    private static readonly TimeSpan HoldLimit = TimeSpan.FromSeconds(30);

    private readonly FakeTimeProvider time = new();

    [AvaloniaFact]
    public async Task TakeAsync_OutputOneIsBlack_GivesOutputTwo()
    {
        var output = CreateOutput([3, 2, 1], Engine(new() { [1] = Frame(Black), [2] = Frame(Red), [3] = Frame(Blue) }));

        var png = await output.TakeAsync();

        AssertPng(png, 4, 2, SKColors.Red);
    }

    [AvaloniaFact]
    public async Task TakeAsync_AnUnusedOutputWithAnImage_DoesNotTryIt()
    {
        IReadOnlyList<string>? tried = null;
        var engine = Engine(new() { [1] = Frame(Black), [2] = Frame(Red) });
        var output = CreateOutput([1], names =>
        {
            tried = names;
            return engine(names);
        });

        Assert.Null(await output.TakeAsync());
        Assert.Equal(["CMiX Output 1"], tried);
    }

    [AvaloniaTheory]
    [InlineData(0x00000000u, false)]
    [InlineData(0xFF080808u, false)]
    [InlineData(0xFF000009u, true)]
    [InlineData(0xFF000900u, true)]
    [InlineData(0xFF090000u, true)]
    public async Task TakeAsync_ADarkOutput_GivesAPictureOnlyOverTheLimit(uint color, bool hasPicture)
    {
        var frame = Frame(Black);
        MemoryMarshal.Cast<byte, uint>(frame.Pixels.AsSpan())[^1] = color;
        var output = CreateOutput([1], Engine(new() { [1] = frame }));

        Assert.Equal(hasPicture, await output.TakeAsync() != null);
    }

    [AvaloniaFact]
    public async Task TakeAsync_NoSender_GivesNull()
    {
        var output = CreateOutput([1, 2], Engine([]));

        Assert.Null(await output.TakeAsync());
    }

    [AvaloniaFact]
    public async Task TakeAsync_NoUsedOutput_ReadsNothing()
    {
        var reads = 0;
        var output = CreateOutput([], _ =>
        {
            reads++;
            return [Frame(Red)];
        });

        Assert.Null(await output.TakeAsync());
        Assert.Equal(0, reads);
    }

    [AvaloniaFact]
    public async Task TakeAsync_TheReadThrows_GivesNullAndTheNextReadWorks()
    {
        var reads = 0;
        var output = CreateOutput([1], _ =>
        {
            reads++;
            if (reads == 1)
                throw new InvalidOperationException("test");
            return [Frame(Red)];
        });

        Assert.Null(await output.TakeAsync());
        Assert.NotNull(await output.TakeAsync());
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TakeAsync_TheReadIsTooSlow_GivesNullAfterOneSecondAndTheReadEndsAlone(bool readThrows)
    {
        using var hold = new ManualResetEventSlim();
        var isFreed = false;
        var reads = 0;
        var output = CreateOutput([1], _ =>
        {
            reads++;
            if (reads > 1)
                return [Frame(Red)];
            return HeldFrames(hold, readThrows, () => isFreed = true);
        });
        var take = output.TakeAsync();

        time.Now += time.TimestampFrequency - 1;
        time.FireDueTimers();
        Assert.False(take.IsCompleted);

        time.Now += 1;
        time.FireDueTimers();
        Assert.Null(await take);
        Assert.False(output.LastRead.IsCompleted);

        hold.Set();
        await output.LastRead;
        Assert.True(isFreed);
        Assert.NotNull(await output.TakeAsync());
    }

    [AvaloniaFact]
    public async Task TakeAsync_DuringARead_GivesNullAtOnceAndStartsNoRead()
    {
        using var hold = new ManualResetEventSlim();
        var reads = 0;
        var output = CreateOutput([1], _ =>
        {
            Interlocked.Increment(ref reads);
            return HeldFrames(hold, false, () => { });
        });
        var first = output.TakeAsync();
        var firstRead = output.LastRead;

        var second = output.TakeAsync();

        Assert.True(second.IsCompleted);
        Assert.Null(await second);
        Assert.Same(firstRead, output.LastRead);

        hold.Set();
        Assert.NotNull(await first);
        Assert.Equal(1, reads);
        Assert.NotNull(await output.TakeAsync());
        Assert.Equal(2, reads);
    }

    [AvaloniaFact]
    public async Task TakeAsync_APixelWithAlphaZero_IsOpaqueInThePng()
    {
        // R 20, G 100, B 200, A 0.
        var output = CreateOutput([1], Engine(new() { [1] = Frame(0x00C86414) }));

        var png = await output.TakeAsync();

        AssertPng(png, 4, 2, new SKColor(20, 100, 200, 255));
    }

    [GpuFact]
    public void ReadFrames_AMissingSenderAndARealOne_GivesTheFrameOfTheRealOne()
    {
        var name = $"cmix-test-{Guid.NewGuid():N}";
        using var sender = SpoutTestSender.Create(64, 32, Unorm, Red)!;
        using var map = SpoutTestMap.Create(name, (uint)sender.Handle, 64, 32, Unorm);

        var frame = Assert.Single(OutputPicture.ReadFrames([$"{name}-missing", name]));

        Assert.Equal(64, frame.Width);
        Assert.Equal(32, frame.Height);
        Assert.Equal(Red, MemoryMarshal.Cast<byte, uint>(frame.Pixels)[0]);
    }

    // A project with one visible root group on each output.
    private OutputPicture CreateOutput(int[] usedOutputs, Func<IReadOnlyList<string>, IEnumerable<SpoutFrame>> readFrames)
    {
        var provider = TestServiceProviderFactory.Create();
        var project = provider.GetRequiredService<Project>();
        var sources = provider.GetRequiredService<PreviewSources>();
        foreach (var output in usedOutputs)
        {
            project.CompositionManager.Edits.AddItem(typeof(Composition));
            ((Composition)project.CompositionManager.SelectedItem).SelectedOutput.Value = output;
        }

        TestServiceProviderFactory.Pump();
        return new OutputPicture(sources, time, readFrames);
    }

    // The frames of the outputs that send an image.
    private static Func<IReadOnlyList<string>, IEnumerable<SpoutFrame>> Engine(Dictionary<int, SpoutFrame> frames)
    {
        var senders = frames.ToDictionary(pair => $"CMiX Output {pair.Key}", pair => pair.Value);
        return names => names.Where(senders.ContainsKey).Select(name => senders[name]);
    }

    private static SpoutFrame Frame(uint color)
    {
        var pixels = new byte[4 * 2 * sizeof(uint)];
        MemoryMarshal.Cast<byte, uint>(pixels.AsSpan()).Fill(color);
        return new SpoutFrame(4, 2, pixels);
    }

    // A read that waits until the test lets it go.
    private static IEnumerable<SpoutFrame> HeldFrames(ManualResetEventSlim hold, bool throws, Action free)
    {
        try
        {
            hold.Wait(HoldLimit);
            if (throws)
                throw new InvalidOperationException("test");
            yield return Frame(Red);
        }
        finally
        {
            free();
        }
    }

    private static void AssertPng(byte[]? png, int width, int height, SKColor color)
    {
        Assert.NotNull(png);
        Assert.Equal([0x89, 0x50, 0x4E, 0x47], png[..4]);
        using var bitmap = SKBitmap.Decode(png);
        Assert.Equal(width, bitmap.Width);
        Assert.Equal(height, bitmap.Height);
        Assert.All(bitmap.Pixels, pixel => Assert.Equal(color, pixel));
    }
}
