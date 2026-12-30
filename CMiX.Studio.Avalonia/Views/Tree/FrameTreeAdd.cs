// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Views.Tree;

// The line where the highlighted entry of the Add menu puts its item, over the full width of the tree. Every kind has the same line.
// The bounds are the line. The label is higher than the line, over its right end: it gives the role of an input.
public sealed class FrameTreeAdd : Panel
{
    public const string ThicknessKey = "TreeDropLineThickness";

    private readonly TextBlockShadowed role = new();
    private readonly Border label = new() { IsVisible = false };

    private TreeAddLine? line;
    private double? top;

    public FrameTreeAdd()
    {
        this.Bind(BackgroundProperty, this.GetResourceObservable("OutlineActiveBrush"));
        label.Child = role;
        label.Bind(Border.BackgroundProperty, label.GetResourceObservable("SurfacePopupBrush"));
        label.Bind(Border.BorderBrushProperty, label.GetResourceObservable("OutlineActiveBrush"));
        label.Bind(Border.BorderThicknessProperty, label.GetResourceObservable("OutlineThickness"));
        label.Bind(HeightProperty, label.GetResourceObservable("TreeKindSquareSize"));
        label.Bind(Border.PaddingProperty, label.GetResourceObservable("PaddingControlTight"));
        label.Bind(Border.CornerRadiusProperty, label.GetResourceObservable("CornerRadiusAll"));
        role.Bind(TextBlock.ForegroundProperty, role.GetResourceObservable("ActiveForegroundBrush"));
        Children.Add(label);
    }

    internal Border Label => label;

    // The text of the shown label, or null.
    internal string? Role => label.IsVisible ? role.Text : null;

    // The line and its label, in the panel of the entries.
    internal Rect ShownBounds => label.IsVisible ? Bounds.Union(label.Bounds.Translate(Bounds.Position)) : Bounds;

    // True when the line has another place or another label. The top is the one that the new row gets.
    public bool Show(TreeAddLine? shown, double? topOfNewRow)
    {
        if (shown == line && topOfNewRow == top)
            return false;

        line = shown;
        top = topOfNewRow;
        IsVisible = top is not null;
        label.IsVisible = shown?.Place.Role is not null;
        if (shown?.Place.Role is { } text)
            role.Text = UiText.Of(text);

        return true;
    }

    // In the gap above the row that comes after the line, on whole pixels.
    public Rect RectIn(double width, double gap)
    {
        if (top is not { } below)
            return default;

        var thickness = TreeResources.Read(this, ThicknessKey, 0.0);
        return new Rect(0, below - gap + Math.Floor((gap - thickness) / 2), width, thickness);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        label.Measure(Size.Infinity);
        return default;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var size = label.DesiredSize;
        var end = TreeResources.Read(this, "SpacingMD", 0.0);
        label.Arrange(new Rect(finalSize.Width - end - size.Width, Math.Floor((finalSize.Height - size.Height) / 2), size.Width, size.Height));
        return finalSize;
    }
}
