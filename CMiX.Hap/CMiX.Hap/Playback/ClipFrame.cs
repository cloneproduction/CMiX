// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Codec;

namespace CMiX.Hap.Playback;

// The decoded frame that the player shows: the block bytes of its planes, as the layout gives them.
// The bytes stay valid until the next Update, Open, Close or Dispose of the player. Upload them before.
public sealed record ClipFrame(long Index, HapFrameLayout Layout, ReadOnlyMemory<byte> Bytes);
