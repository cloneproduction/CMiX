// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Layout;
using CMiX.UI.Popups.Placement;

namespace CMiX.UI.Popups.Frames
{
    // The shape of a tip on one edge of the card: its box, its outline, the cover of the border and its place on the card.
    internal abstract class PopupTipShape
    {
        private const double Middle = PopupTip.Base / 2;
        private const double DepthWithOverlap = PopupTip.Depth + PopupTip.Overlap;
        private const double Outside = -PopupTip.Depth;

        private static readonly PopupTipShape Top = new PopupTipShapeTop();
        private static readonly PopupTipShape Bottom = new PopupTipShapeBottom();
        private static readonly PopupTipShape Left = new PopupTipShapeLeft();
        private static readonly PopupTipShape Right = new PopupTipShapeRight();

        public static PopupTipShape Of(PopupSide edge) => edge switch
        {
            PopupSide.Top => Top,
            PopupSide.Bottom => Bottom,
            PopupSide.Left => Left,
            _ => Right,
        };

        // The size of the box of the tip: wide on the top and the bottom edge, high on the left and the right edge.
        public abstract Size Size { get; }

        // The start and the end of the line under the base that the fill covers.
        public abstract Point Cover { get; }
        public abstract Point CoverEnd { get; }

        // The corners of the tip in its own box: the end of the base on the card, the point, then the other end of the base.
        // The first and the last point are on the line of the border of the card.
        public abstract Point[] Outline();

        // Sets the alignment and the margin of the tip. Along is the distance from the start of the edge to the start of the base.
        public abstract void Place(PopupTip tip, double along);

        private sealed class PopupTipShapeTop : PopupTipShape
        {
            public override Size Size => new(PopupTip.Base, DepthWithOverlap);
            public override Point Cover => new(0, DepthWithOverlap);
            public override Point CoverEnd => new(PopupTip.Base, DepthWithOverlap);

            public override Point[] Outline() =>
                new[] { new Point(0, PopupTip.Depth), new Point(Middle, 0), new Point(PopupTip.Base, PopupTip.Depth) };

            public override void Place(PopupTip tip, double along)
            {
                tip.HorizontalAlignment = HorizontalAlignment.Left;
                tip.VerticalAlignment = VerticalAlignment.Top;
                tip.Margin = new Thickness(along, Outside, 0, 0);
            }
        }

        private sealed class PopupTipShapeBottom : PopupTipShape
        {
            public override Size Size => new(PopupTip.Base, DepthWithOverlap);
            public override Point Cover => new(0, 0);
            public override Point CoverEnd => new(PopupTip.Base, 0);

            public override Point[] Outline() =>
                new[] { new Point(0, PopupTip.Overlap), new Point(Middle, DepthWithOverlap), new Point(PopupTip.Base, PopupTip.Overlap) };

            public override void Place(PopupTip tip, double along)
            {
                tip.HorizontalAlignment = HorizontalAlignment.Left;
                tip.VerticalAlignment = VerticalAlignment.Bottom;
                tip.Margin = new Thickness(along, 0, 0, Outside);
            }
        }

        private sealed class PopupTipShapeLeft : PopupTipShape
        {
            public override Size Size => new(DepthWithOverlap, PopupTip.Base);
            public override Point Cover => new(DepthWithOverlap, 0);
            public override Point CoverEnd => new(DepthWithOverlap, PopupTip.Base);

            public override Point[] Outline() =>
                new[] { new Point(PopupTip.Depth, 0), new Point(0, Middle), new Point(PopupTip.Depth, PopupTip.Base) };

            public override void Place(PopupTip tip, double along)
            {
                tip.HorizontalAlignment = HorizontalAlignment.Left;
                tip.VerticalAlignment = VerticalAlignment.Top;
                tip.Margin = new Thickness(Outside, along, 0, 0);
            }
        }

        private sealed class PopupTipShapeRight : PopupTipShape
        {
            public override Size Size => new(DepthWithOverlap, PopupTip.Base);
            public override Point Cover => new(0, 0);
            public override Point CoverEnd => new(0, PopupTip.Base);

            public override Point[] Outline() =>
                new[] { new Point(PopupTip.Overlap, 0), new Point(DepthWithOverlap, Middle), new Point(PopupTip.Overlap, PopupTip.Base) };

            public override void Place(PopupTip tip, double along)
            {
                tip.HorizontalAlignment = HorizontalAlignment.Right;
                tip.VerticalAlignment = VerticalAlignment.Top;
                tip.Margin = new Thickness(0, along, Outside, 0);
            }
        }
    }
}
