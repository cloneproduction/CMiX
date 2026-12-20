// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Codec;

// The reason why HapDecoder refused a sample.
internal enum HapDecodeError
{
    None,
    // The output is smaller than the frame of the layout.
    OutputTooSmall,
    // A section header or a section body goes past the end of its data.
    Truncated,
    // The top section is no texture section and no multiple images section.
    UnknownSectionType,
    // The texture type of a section is not the texture type of the plane, or a plane comes twice.
    WrongTextureType,
    // The sample holds fewer planes than the layout.
    MissingPlane,
    // A decoded plane does not have the byte count of the layout.
    WrongPlaneSize,
    // The decode instructions of a chunked section are bad.
    BadChunkTable,
    // A Snappy block is bad.
    BadSnappyData,
}
