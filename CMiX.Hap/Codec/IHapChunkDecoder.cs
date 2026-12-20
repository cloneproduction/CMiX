// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Codec;

// Decodes the chunks of one chunked plane for HapDecoder: in order on one thread, or on pool threads.
// The plane starts at planeOffset in the output of the frame. False means that a chunk is bad.
internal interface IHapChunkDecoder
{
    bool TryDecodeChunks(ReadOnlySpan<byte> sample, HapChunkTable table, Span<byte> plane, int planeOffset);
}
