// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Tests.Codec;

// The forms of a texture section that HapDecoderTests builds for each HAP type.
public enum HapSectionForm
{
    Plain,
    Snappy,
    Chunked,
    ChunkedWithOffsets,
    InMultipleImages,
}
