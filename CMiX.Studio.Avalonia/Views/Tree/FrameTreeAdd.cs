// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Views.Tree;

// The line where the highlighted entry of the Add menu puts its item, in the kind colour, from the indent of the new row to the right edge.
// The bounds are the line. The label is higher than the line, over its right end: it gives the role of an input.
public sealed class FrameTreeAdd : Panel
{
    public const string ThicknessKey = "TreeDropLineThickness";

    private readonly TreeKindBrushConverter kindBrush = new();
    private readonly CategoryToneConverter kindTone = new();
    private readonly TextBlock role = new();
    private readonly Border label = new() { IsVisible = false };

    private TreeAddLine? line;

    public FrameTreeAdd()
    {
        label.Child = role;
        label.Bind(HeightProperty, label.GetResourceObservable("TreeKindSquareSize"));
        label.Bind(Border.PaddingProperty, label.GetResourceObservable("PaddingControlTight"));
        label.Bind(Border.CornerRadiusProperty, label.GetResourceObservable("CornerRadiusAll"));
        role.Bind(TextBlock.ForegroundProperty, role.GetResourceObservable("ActiveForegroundBrush"));
        Children.Add(label);
    }

    public TreeLinePlace? Place { get; private set; }

    internal Border Label => label;

    // The text of the shown label, or null.
    internal string? Role => label.IsVisible ? role.Text : null;

    // The line and its label, in the panel of the entries.
    internal Rect ShownBounds => label.IsVisible ? Bounds.Union(label.Bounds.Translate(Bounds.Position)) : Bounds;

    // True when the line has another place or another look.
    public bool Show(TreeAddLine? shown, TreeLinePlace? place)
    {
        if (shown == line && place == Place)
            return false;

        line = shown;
        Place = place;
        IsVisible = place is not null;
        if (shown is not null)
            ShowLook(shown);

        return true;
    }

    private void ShowLook(TreeAddLine shown)
    {
        Background = kindBrush.DropOutlineOf(shown.Category, TreeNode.ComposableDepthUnder(shown.Place.Owner));
        label.IsVisible = shown.Place.Role is not null;
        if (shown.Place.Role is not { } text)
            return;

        role.Text = UiText.Of(text);
        label.Background = kindTone.Convert(shown.Category, typeof(IBrush), nameof(ToneRole.FillHover), CultureInfo.InvariantCulture) as IBrush;
    }

    // In the gap above the row that comes after the line, on whole pixels.
    public Rect RectIn(double width, double gap)
    {
        if (Place is not { } place)
            return default;

        var thickness = TreeResources.Read(this, ThicknessKey, 0.0);
        var top = place.Below - gap + Math.Floor((gap - thickness) / 2);
        return new Rect(place.Indent, top, Math.Max(0, width - place.Indent), thickness);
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
