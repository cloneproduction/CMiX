// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Mov;

namespace CMiX.Hap.Playback;

// The bytes of an opened clip. The clip file owns the stream and disposes it.
internal sealed class ClipFile : IDisposable
{
    private readonly Stream stream;

    public ClipFile(Stream stream)
    {
        this.stream = stream;
    }

    public static ClipFile OpenRead(string path)
    {
        var options = new FileStreamOptions
        {
            Mode = FileMode.Open,
            Access = FileAccess.Read,
            Share = FileShare.Read,
            Options = FileOptions.RandomAccess,
        };
        return new ClipFile(new FileStream(path, options));
    }

    // Throws MovFormatException for a file that is not a MOV file with a video track.
    public MovIndex ReadIndex() => MovReader.Read(stream);

    // Reads the bytes of the range into the start of the buffer.
    // A range past the end of the stream or a short read gives false.
    public bool TryRead(ByteRange range, Span<byte> buffer)
    {
        if (range.Offset < 0 || range.Length > buffer.Length || range.End > stream.Length)
            return false;
        stream.Position = range.Offset;
        var target = buffer[..(int)range.Length];
        return stream.ReadAtLeast(target, target.Length, throwOnEndOfStream: false) == target.Length;
    }

    public void Dispose() => stream.Dispose();
}
