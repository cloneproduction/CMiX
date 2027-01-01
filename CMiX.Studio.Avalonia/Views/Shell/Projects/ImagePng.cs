// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;

namespace CMiX.Studio.Avalonia.Views.Shell.Projects;

// Shows a PNG from its bytes, decoded to a width in pixels. It holds a bitmap only while it is in the visual tree.
public sealed class ImagePng : global::Avalonia.Controls.Image
{
    public static readonly StyledProperty<byte[]?> BytesProperty = AvaloniaProperty.Register<ImagePng, byte[]?>(nameof(Bytes));

    public static readonly StyledProperty<int> DecodeWidthProperty = AvaloniaProperty.Register<ImagePng, int>(nameof(DecodeWidth), 960);

    private readonly Func<byte[], int, Bitmap?> decode;
    private int lastDecode;

    static ImagePng() => StretchProperty.OverrideDefaultValue<ImagePng>(Stretch.UniformToFill);

    public ImagePng() : this(DecodeOrNull) { }

    internal ImagePng(Func<byte[], int, Bitmap?> decode) => this.decode = decode;

    public byte[]? Bytes { get => GetValue(BytesProperty); set => SetValue(BytesProperty, value); }

    public int DecodeWidth { get => GetValue(DecodeWidthProperty); set => SetValue(DecodeWidthProperty, value); }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == BytesProperty || change.Property == DecodeWidthProperty)
            ShowBytes();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ShowBytes();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        ShowBytes();
    }

    private async void ShowBytes()
    {
        var number = ++lastDecode;
        var width = DecodeWidth;
        Bitmap? decoded = null;
        if (Bytes is { } bytes && this.IsAttachedToVisualTree())
            decoded = await Task.Run(() => decode(bytes, width));

        if (number == lastDecode)
            Show(decoded);
        else
            decoded?.Dispose();
    }

    private void Show(Bitmap? next)
    {
        var previous = Source as Bitmap;
        Source = next;
        previous?.Dispose();
    }

    // Avalonia throws a NullReferenceException for bytes that are no picture.
    private static Bitmap? DecodeOrNull(byte[] bytes, int width)
    {
        try { return Bitmap.DecodeToWidth(new MemoryStream(bytes), width); }
        catch (NullReferenceException) { return null; }
    }
}
