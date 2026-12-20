// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Codec;

// The type bytes of the HAP sections (HapVideoDRAFT.md).
// The type of a texture section holds the compressor in the high nibble and the texture code in the low nibble.
// A chunk of a chunked section uses the compressor values CompressorNone and CompressorSnappy.
internal static class HapSectionType
{
    public const byte CompressorNone = 0x0A;
    public const byte CompressorSnappy = 0x0B;
    public const byte CompressorChunked = 0x0C;

    public const byte TextureBC1 = 0x0B;
    public const byte TextureBC3 = 0x0E;
    public const byte TextureYCoCgBC3 = 0x0F;
    public const byte TextureBC7 = 0x0C;
    public const byte TextureBC4 = 0x01;
    public const byte TextureBC6HUnsigned = 0x02;
    public const byte TextureBC6HSigned = 0x03;

    public const byte MultipleImages = 0x0D;
    public const byte DecodeInstructions = 0x01;
    public const byte ChunkCompressorTable = 0x02;
    public const byte ChunkSizeTable = 0x03;
    public const byte ChunkOffsetTable = 0x04;

    public static byte Compressor(byte type) => (byte)(type >> 4);

    public static byte TextureCode(byte type) => (byte)(type & 0x0F);

    public static byte Texture(byte compressor, byte textureCode) => (byte)((compressor << 4) | textureCode);

    public static bool IsTexture(byte type) => IsCompressor(Compressor(type)) && IsTextureCode(TextureCode(type));

    private static bool IsCompressor(byte compressor) =>
        compressor is CompressorNone or CompressorSnappy or CompressorChunked;

    private static bool IsTextureCode(byte code) =>
        code is TextureBC1 or TextureBC3 or TextureYCoCgBC3 or TextureBC7 or TextureBC4
            or TextureBC6HUnsigned or TextureBC6HSigned;
}
