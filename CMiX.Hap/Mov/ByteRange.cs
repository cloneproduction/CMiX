// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Mov;

// A run of bytes in the file.
internal readonly record struct ByteRange(long Offset, long Length)
{
    public long End => Offset + Length;
}
