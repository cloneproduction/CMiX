// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Preview;

// The scale and the place of the image in a Preview panel.
public sealed partial class PreviewZoom : ObservableObject
{
    // One step of the wheel or of a zoom key.
    public const double Step = 1.15;

    private const double SmallestScale = 0.05;
    private const double LargestScale = 16;

    private static readonly Point Middle = new(0.5, 0.5);

    private Size panelPixels;
    private PixelSize image;
    private double renderScaling = 1;

    // They stay while there is no image, so the same view comes back with it.
    private double exactScale;
    private Point center = Middle;

    // The size in its own pixels. Empty when there is no image.
    public PixelSize Image
    {
        get => image;
        private set => SetProperty(ref image, value);
    }

    // In the units of the panel. Empty when there is no image.
    public Rect ImageRect
    {
        get;
        private set => SetProperty(ref field, value);
    }

    // Pixels of the screen per pixel of the image. 0 when there is no image.
    public double Scale
    {
        get;
        private set => SetProperty(ref field, value);
    }

    public PreviewZoomMode Mode
    {
        get;
        private set => SetProperty(ref field, value);
    }

    private bool HasImage => image.Width > 0 && image.Height > 0 && panelPixels.Width > 0 && panelPixels.Height > 0;

    private double FitScale => Math.Min(panelPixels.Width / image.Width, panelPixels.Height / image.Height);

    private double FillScale => Math.Max(panelPixels.Width / image.Width, panelPixels.Height / image.Height);

    // With no image, the next image comes with the mode.
    [RelayCommand]
    public void Fit()
    {
        Mode = PreviewZoomMode.Fit;
        Refresh();
    }

    [RelayCommand]
    public void Fill()
    {
        Mode = PreviewZoomMode.Fill;
        Refresh();
    }

    [RelayCommand]
    public void SetScale(double scale)
    {
        if (!HasImage)
            return;

        exactScale = LimitScale(scale);
        Mode = PreviewZoomMode.Free;
        Refresh();
    }

    public void ZoomIn() => SetScale(Scale * Step);

    public void ZoomOut() => SetScale(Scale * (1 / Step));

    public void ZoomAt(Point point, double factor)
    {
        if (!HasImage)
            return;

        var newScale = LimitScale(exactScale * factor);
        var fromMiddle = point * renderScaling - new Point(panelPixels.Width / 2, panelPixels.Height / 2);
        MoveCenter(fromMiddle / exactScale - fromMiddle / newScale);
        exactScale = newScale;
        Mode = PreviewZoomMode.Free;
        Refresh();
    }

    public void PanBy(Vector distance)
    {
        if (!HasImage)
            return;

        MoveCenter(-distance * renderScaling / exactScale);
        Mode = PreviewZoomMode.Free;
        Refresh();
    }

    // Gives the action that puts back the mode, the scale and the center of now.
    public Action KeepView()
    {
        var (keptMode, keptScale, keptCenter) = (Mode, exactScale, center);
        return () =>
        {
            exactScale = keptScale;
            center = keptCenter;
            Mode = keptMode;
            Refresh();
        };
    }

    public void Update(Size panel, PixelSize image, double renderScaling)
    {
        panelPixels = panel * renderScaling;
        this.renderScaling = renderScaling;
        Image = image;
        Refresh();
    }

    // A scale of now that is past a limit stays allowed, so a zoom in never makes the image smaller.
    private double LimitScale(double scale)
    {
        var smallest = Math.Min(Math.Min(SmallestScale, FitScale), exactScale);
        var largest = Math.Max(LargestScale, exactScale);
        return Math.Clamp(scale, smallest, largest);
    }

    private void MoveCenter(Vector imagePixels)
    {
        center = new Point(
            Math.Clamp(center.X + imagePixels.X / image.Width, 0, 1),
            Math.Clamp(center.Y + imagePixels.Y / image.Height, 0, 1));
    }

    private void Refresh()
    {
        if (!HasImage)
        {
            Scale = 0;
            ImageRect = default;
            return;
        }

        if (Mode != PreviewZoomMode.Free)
        {
            exactScale = Mode == PreviewZoomMode.Fit ? FitScale : FillScale;
            center = Middle;
        }

        Scale = exactScale;
        ImageRect = RectOnWholePixels();
    }

    // The size is rounded alone, so it stays the same during a pan.
    private Rect RectOnWholePixels()
    {
        var width = image.Width * exactScale;
        var height = image.Height * exactScale;
        var left = RoundToPixel(panelPixels.Width / 2 - center.X * width);
        var top = RoundToPixel(panelPixels.Height / 2 - center.Y * height);
        return new Rect(
            left / renderScaling,
            top / renderScaling,
            RoundToPixel(width) / renderScaling,
            RoundToPixel(height) / renderScaling);
    }

    private static double RoundToPixel(double value) => Math.Floor(value + 0.5);
}
