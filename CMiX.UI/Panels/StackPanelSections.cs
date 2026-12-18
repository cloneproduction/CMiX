// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Layout;

namespace CMiX.UI.Panels
{
    // The root of the content of a view. Its style sets the gap between the sections.
    // Two sections next to each other are SectionSpacing apart, as two entries of the tree. A section and a row are RowSectionSpacing
    // apart. A hidden child takes no gap.
    // A presenter or a stack of sections that shows a section at its edge counts as that section.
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

        // The gap between a section and a child that is not a section.
        public static readonly StyledProperty<double> RowSectionSpacingProperty =
            AvaloniaProperty.Register<StackPanelSections, double>(nameof(RowSectionSpacing));

        public double RowSectionSpacing
        {
            get => GetValue(RowSectionSpacingProperty);
            set => SetValue(RowSectionSpacingProperty, value);
        }

        static StackPanelSections()
        {
            AffectsMeasure<StackPanelSections>(SectionSpacingProperty, RowSectionSpacingProperty);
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
                if (!child.IsVisible)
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
                if (!child.IsVisible)
                    continue;

                if (previous is not null)
                    y += GapBetween(previous, child);
                var width = Math.Max(finalSize.Width, child.DesiredSize.Width);
                child.Arrange(new Rect(0, y, width, child.DesiredSize.Height));
                y += child.DesiredSize.Height;
                previous = child;
            }
            return finalSize;
        }

        private double GapBetween(Control above, Control below)
        {
            var sectionAbove = EndsWithSection(above);
            var sectionBelow = StartsWithSection(below);
            if (sectionAbove && sectionBelow)
                return SectionSpacing;
            if (sectionAbove || sectionBelow)
                return RowSectionSpacing;
            return Spacing;
        }

        // A section, or a presenter or a stack of sections that shows a section first.
        private static bool StartsWithSection(Control control)
        {
            if (control is ExpanderIndented)
                return true;

            if (control is ContentPresenter { Child: { } child })
                return StartsWithSection(child);

            if (control is StackPanelSections { Orientation: Orientation.Vertical } sections)
            {
                var first = sections.Children.FirstOrDefault(candidate => candidate.IsVisible);
                return first is not null && StartsWithSection(first);
            }

            return false;
        }

        // A section, or a presenter or a stack of sections that shows a section last.
        private static bool EndsWithSection(Control control)
        {
            if (control is ExpanderIndented)
                return true;

            if (control is ContentPresenter { Child: { } child })
                return EndsWithSection(child);

            if (control is StackPanelSections { Orientation: Orientation.Vertical } sections)
            {
                var last = sections.Children.LastOrDefault(candidate => candidate.IsVisible);
                return last is not null && EndsWithSection(last);
            }

            return false;
        }
    }
}
