// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Mov;

// The first entry of the stsd atom of a video track: the codec tag and the size of the picture in pixels.
internal sealed record VideoDescription(string CodecTag, int Width, int Height)
{
    private const int CodecTagOffset = 4;
    private const int WidthOffset = 32;

    // Reads a video sample entry, with its size and its codec tag at the start.
    public static VideoDescription Read(ReadOnlySpan<byte> entry)
    {
        var reader = new AtomBodyReader(entry, "stsd");
        reader.MoveTo(CodecTagOffset);
        var codecTag = reader.ReadFourCharacterCode();
        reader.MoveTo(WidthOffset);
        int width = reader.ReadUInt16();
        int height = reader.ReadUInt16();
        return new VideoDescription(codecTag, width, height);
    }
}
