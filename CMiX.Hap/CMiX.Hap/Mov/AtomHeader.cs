// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Mov;

// The header of one atom: its four character code and where its body is in the stream.
internal readonly record struct AtomHeader(string Type, long Offset, int HeaderSize, long BodySize)
{
    public long BodyOffset => Offset + HeaderSize;

    public long End => BodyOffset + BodySize;
}
