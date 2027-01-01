// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using CMiX.Studio.Avalonia.Preview.Spout;

namespace CMiX.Studio.Avalonia.Preview;

// Takes a PNG of the first used output that is not black. The UI thread calls it, and a background task reads the GPU.
public sealed class OutputPicture : IOutputPicture
{
    private const int BytesPerPixel = 4;
    private const byte BlackLimit = 8;

    private static readonly TimeSpan TimeLimit = TimeSpan.FromSeconds(1);
    private static readonly Vector Dpi = new(96, 96);

    private readonly PreviewSources sources;
    private readonly TimeProvider time;
    private readonly Func<IReadOnlyList<string>, IEnumerable<SpoutFrame>> readFrames;

    public OutputPicture(PreviewSources sources, TimeProvider time)
        : this(sources, time, ReadFrames)
    {
    }

    internal OutputPicture(PreviewSources sources, TimeProvider time, Func<IReadOnlyList<string>, IEnumerable<SpoutFrame>> readFrames)
    {
        this.sources = sources;
        this.time = time;
        this.readFrames = readFrames;
    }

    // The last read. It can run longer than TakeAsync waits.
    internal Task<byte[]?> LastRead { get; private set; } = Task.FromResult<byte[]?>(null);

    public async Task<byte[]?> TakeAsync()
    {
        if (!LastRead.IsCompleted)
            return null;

        var senderNames = sources.Outputs.Where(source => source.IsUsed).Select(source => source.SenderName).ToArray();
        if (senderNames.Length == 0)
            return null;

        LastRead = Task.Run(() => ReadPng(senderNames));
        try
        {
            return await LastRead.WaitAsync(TimeLimit, time);
        }
        catch (TimeoutException)
        {
            return null;
        }
    }

    // Reads the frames one by one. The caller that stops early frees the GPU too.
    internal static IEnumerable<SpoutFrame> ReadFrames(IReadOnlyList<string> senderNames)
    {
        var senders = senderNames.Select(SpoutSenderInfo.Read).OfType<SpoutSenderInfo>().ToArray();
        if (senders.Length == 0)
            yield break;

        using var picture = SpoutPicture.Create();
        if (picture == null)
            yield break;

        foreach (var frame in senders.Select(picture.Read).OfType<SpoutFrame>())
            yield return frame;
    }

    // Gives null after an error: the save goes on with no new picture.
    private byte[]? ReadPng(IReadOnlyList<string> senderNames)
    {
        try
        {
            var frame = readFrames(senderNames).FirstOrDefault(frame => !IsBlack(frame.Pixels));
            if (frame == null)
                return null;

            return ToPng(frame);
        }
        catch (Exception)
        {
            return null;
        }
    }

    // Alpha does not count.
    private static bool IsBlack(byte[] pixels)
    {
        for (int i = 0; i < pixels.Length; i += BytesPerPixel)
        {
            if (pixels[i] > BlackLimit || pixels[i + 1] > BlackLimit || pixels[i + 2] > BlackLimit)
                return false;
        }

        return true;
    }

    private static unsafe byte[] ToPng(SpoutFrame frame)
    {
        fixed (byte* pixels = frame.Pixels)
        {
            var size = new PixelSize(frame.Width, frame.Height);
            using var bitmap = new Bitmap(PixelFormat.Rgba8888, AlphaFormat.Opaque, (nint)pixels, size, Dpi, frame.Width * BytesPerPixel);
            using var stream = new MemoryStream();
            bitmap.Save(stream);
            return stream.ToArray();
        }
    }
}
