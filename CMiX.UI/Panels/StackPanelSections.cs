// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Collection;

namespace CMiX.UI.Panels;

// The root of the content of a view. Its style sets the gap between the sections.
// Two sections next to each other are SectionSpacing apart, as two entries of the tree. A section, a list of
// cards or a control marked with IsGroup is a group: a group and the part next to it are RowSectionSpacing apart.
// A section has the same gap below it open and closed. A hidden child and an empty view take no gap.
// A view or a stack of sections counts as the part that it shows at its edge.
public class StackPanelSections : StackPanel
{
    // The gap between two sections next to each other. The gap between other children is Spacing.
    public static readonly StyledProperty<double> SectionSpacingProperty =
        AvaloniaProperty.Register<StackPanelSections, double>(nameof(SectionSpacing));

    public double SectionSpacing
    {
        get => GetValue(SectionSpacingProperty);
        set => SetValue(SectionSpacingProperty, value);
    }

    // The gap between a group and the child next to it, when the two are not sections.
    public static readonly StyledProperty<double> RowSectionSpacingProperty =
        AvaloniaProperty.Register<StackPanelSections, double>(nameof(RowSectionSpacing));

    public double RowSectionSpacing
    {
        get => GetValue(RowSectionSpacingProperty);
        set => SetValue(RowSectionSpacingProperty, value);
    }

    // Marks a control as one group, for example a list slot or a stack of rows.
    public static readonly AttachedProperty<bool> IsGroupProperty =
        AvaloniaProperty.RegisterAttached<StackPanelSections, Control, bool>("IsGroup");

    public static bool GetIsGroup(Control control) => control.GetValue(IsGroupProperty);
    public static void SetIsGroup(Control control, bool value) => control.SetValue(IsGroupProperty, value);

    static StackPanelSections()
    {
        AffectsMeasure<StackPanelSections>(SectionSpacingProperty, RowSectionSpacingProperty);
        AffectsParentMeasure<StackPanelSections>(IsGroupProperty);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Orientation == Orientation.Horizontal)
            return base.MeasureOverride(availableSize);

        var slot = new Size(availableSize.Width, double.PositiveInfinity);
        double width = 0;
        double height = 0;
        Control? previous = null;
        foreach (var child in Children)
        {
            child.Measure(slot);
            if (!TakesPlace(child))
                continue;

            if (previous is not null)
                height += GapBetween(previous, child);
            width = Math.Max(width, child.DesiredSize.Width);
            height += child.DesiredSize.Height;
            previous = child;
        }
        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Orientation == Orientation.Horizontal)
            return base.ArrangeOverride(finalSize);

        double y = 0;
        Control? previous = null;
        foreach (var child in Children)
        {
            if (!TakesPlace(child))
            {
                child.Arrange(new Rect(0, y, finalSize.Width, 0));
                continue;
            }

            if (previous is not null)
                y += GapBetween(previous, child);
            var width = Math.Max(finalSize.Width, child.DesiredSize.Width);
            child.Arrange(new Rect(0, y, width, child.DesiredSize.Height));
            y += child.DesiredSize.Height;
            previous = child;
        }
        return finalSize;
    }

    // A hidden child and an empty view take no place and no gap.
    private static bool TakesPlace(Control child) => child.IsVisible && child.DesiredSize.Height > 0;

    private double GapBetween(Control above, Control below)
    {
        var last = LastPartOf(above);
        var first = EdgeOf(below, sections => sections.Children.FirstOrDefault(TakesPlace));
        if (last is ExpanderIndented && first is ExpanderIndented)
            return SectionSpacing;
        if (CountsAsGroup(last) || CountsAsGroup(first))
            return RowSectionSpacing;
        return Spacing;
    }

    // The part at the bottom of a control: a group or a row.
    internal static Control LastPartOf(Control control) => EdgeOf(control, sections => sections.Children.LastOrDefault(TakesPlace));

    private static bool CountsAsGroup(Control control) => control is ExpanderIndented or ListCard || GetIsGroup(control);

    // The part that a control shows at one edge: a group or a row. The edge gives the first or the last child of a stack.
    private static Control EdgeOf(Control control, Func<StackPanelSections, Control?> edge)
    {
        if (CountsAsGroup(control))
            return control;

        if (control is StackPanelSections { Orientation: Orientation.Vertical } sections && edge(sections) is { } child)
            return EdgeOf(child, edge);

        if (ViewIn(control) is { } view)
            return EdgeOf(view, edge);

        return control;
    }

    // The one part that a control shows. A control with a padding holds its own space, so the panel does not look inside.
    private static Control? ViewIn(Control control)
    {
        if (control is Panel || PaddingOf(control) != default)
            return null;

        var children = control.GetVisualChildren().ToList();
        if (children.Count == 1 && children[0] is Control { IsVisible: true } child)
            return child;

        return null;
    }

    private static Thickness PaddingOf(Control control) => control switch
    {
        Decorator decorator => decorator.Padding,
        ContentPresenter presenter => presenter.Padding,
        TemplatedControl templated => templated.Padding,
        _ => default
    };
}
