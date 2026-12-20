// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Codec;

namespace CMiX.Hap.Playback;

// One decoded frame of a clip. The reader writes the buffer before it makes the frame, and nobody writes it after.
// Another thread gets the frame through one volatile write only.
internal sealed class DecodedFrame
{
    public DecodedFrame(long frame, long generation, byte[] buffer, HapFrameLayout layout)
    {
        Frame = frame;
        Generation = generation;
        Buffer = buffer;
        Layout = layout;
    }

    public long Frame { get; }

    // The generation of the playhead anchor for which the reader decoded the frame.
    public long Generation { get; }

    public HapFrameLayout Layout { get; }

    // The block bytes of the planes, as the layout gives them.
    public ReadOnlyMemory<byte> Bytes => Buffer.AsMemory(0, Layout.TotalByteCount);

    // The buffer of the pool. Only the owner of the frame gives it back to the pool.
    internal byte[] Buffer { get; }
}
