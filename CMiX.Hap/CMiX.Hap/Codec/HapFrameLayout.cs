// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Codec;

// The planes of one HAP frame for a clip type and a size. This is the one place of the BC size math.
// A BC texture holds whole blocks of 4 x 4 pixels, so the padded size is a multiple of 4.
// The shader scales the texture coordinates by the crop scale to show the real size.
// The planes follow each other in the decoded frame: plane 0 first, then plane 1.
public sealed class HapFrameLayout
{
    // The largest width and height of a clip that plays: the largest texture of Direct3D 11.
    public const int MaxSize = 16384;

    private const int TextureBlockSize = 4;

    private readonly Plane[] planes;

    private HapFrameLayout(HapType type, HapColorMode colorMode, int width, int height, Plane[] planes, int totalByteCount)
    {
        Type = type;
        ColorMode = colorMode;
        Width = width;
        Height = height;
        this.planes = planes;
        TotalByteCount = totalByteCount;
    }

    public HapType Type { get; }

    public HapColorMode ColorMode { get; }

    public int Width { get; }

    public int Height { get; }

    public int PaddedWidth => Padded(Width);

    public int PaddedHeight => Padded(Height);

    public float CropScaleX => (float)Width / PaddedWidth;

    public float CropScaleY => (float)Height / PaddedHeight;

    public int PlaneCount => planes.Length;

    public int TotalByteCount { get; }

    public HapTextureFormat PlaneFormat(int index) => planes[index].Texture.Format;

    public int PlaneOffset(int index) => planes[index].Offset;

    public int PlaneByteCount(int index) => planes[index].ByteCount;

    internal byte PlaneTextureCode(int index) => planes[index].Texture.Code;

    // Gives -1 when no plane has the texture code.
    internal int PlaneIndexOf(byte textureCode) => Array.FindIndex(planes, plane => plane.Texture.Code == textureCode);

    // Hap HDR gets the unsigned BC6H format. Use ForSignedHdr for a clip with signed BC6H frames.
    public static HapFrameLayout For(HapType type, int width, int height)
    {
        switch (type)
        {
            case HapType.Hap:
                return Create(type, HapColorMode.None, width, height, Bc1);
            case HapType.HapAlpha:
                return Create(type, HapColorMode.None, width, height, Bc3);
            case HapType.HapQ:
                return Create(type, HapColorMode.YCoCg, width, height, YCoCgBc3);
            case HapType.HapQAlpha:
                return Create(type, HapColorMode.YCoCgWithAlphaPlane, width, height, YCoCgBc3, Bc4);
            case HapType.HapAlphaOnly:
                return Create(type, HapColorMode.AlphaOnly, width, height, Bc4);
            case HapType.HapR:
                return Create(type, HapColorMode.None, width, height, Bc7);
            case HapType.HapHdr:
                return Create(type, HapColorMode.Linear, width, height, Bc6HUnsigned);
        }
        throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown HAP type.");
    }

    public static HapFrameLayout ForSignedHdr(int width, int height) =>
        Create(HapType.HapHdr, HapColorMode.Linear, width, height, Bc6HSigned);

    public static int BytesPerBlock(HapTextureFormat format)
    {
        if (format is HapTextureFormat.BC1 or HapTextureFormat.BC4)
            return 8;
        return 16;
    }

    private static HapFrameLayout Create(HapType type, HapColorMode colorMode, int width, int height, params PlaneTexture[] textures)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        long blocks = (long)(Padded(width) / TextureBlockSize) * (Padded(height) / TextureBlockSize);
        var planes = new Plane[textures.Length];
        long offset = 0;
        for (var index = 0; index < textures.Length; index++)
        {
            var byteCount = blocks * BytesPerBlock(textures[index].Format);
            if (offset + byteCount > int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(width), $"A frame of {width} x {height} is too large.");
            planes[index] = new Plane(textures[index], (int)offset, (int)byteCount);
            offset += byteCount;
        }
        return new HapFrameLayout(type, colorMode, width, height, planes, (int)offset);
    }

    private static PlaneTexture Bc1 => new(HapTextureFormat.BC1, HapSectionType.TextureBC1);

    private static PlaneTexture Bc3 => new(HapTextureFormat.BC3, HapSectionType.TextureBC3);

    private static PlaneTexture YCoCgBc3 => new(HapTextureFormat.BC3, HapSectionType.TextureYCoCgBC3);

    private static PlaneTexture Bc4 => new(HapTextureFormat.BC4, HapSectionType.TextureBC4);

    private static PlaneTexture Bc7 => new(HapTextureFormat.BC7, HapSectionType.TextureBC7);

    private static PlaneTexture Bc6HUnsigned => new(HapTextureFormat.BC6HUnsigned, HapSectionType.TextureBC6HUnsigned);

    private static PlaneTexture Bc6HSigned => new(HapTextureFormat.BC6HSigned, HapSectionType.TextureBC6HSigned);

    private static int Padded(int size) => (int)(((long)size + TextureBlockSize - 1) / TextureBlockSize * TextureBlockSize);

    private sealed record PlaneTexture(HapTextureFormat Format, byte Code);

    private sealed record Plane(PlaneTexture Texture, int Offset, int ByteCount);
}
