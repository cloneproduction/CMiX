// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using CMiX.UI.Areas.Tree;

namespace CMiX.UI.Areas.Layout
{
    // The rules of one split direction.
    internal abstract class SplitDirectionAxis
    {
        private static readonly SplitDirectionAxis Horizontal = new SplitDirectionAxisHorizontal();
        private static readonly SplitDirectionAxis Vertical = new SplitDirectionAxisVertical();

        public static SplitDirectionAxis Of(SplitDirection direction) => direction switch
        {
            SplitDirection.Vertical => Vertical,
            _ => Horizontal,
        };

        // Exchanges X and Y of a stacked split. A second turn gives the first value again.
        public abstract Rect Turn(Rect rect);

        public abstract Point Turn(Point point);

        // The least height of a split, from the least heights of its two areas and the size of its edge.
        public abstract double LeastHeight(double first, double edge, double second);

        // The least length of an area along the split, from its least height.
        public abstract double LeastLength(Func<double> leastHeight);

        // The direction that the edge of the split resizes.
        public abstract GridResizeDirection ResizeDirection { get; }

        // The cursor of the edge of the split.
        public abstract StandardCursorType Cursor { get; }

        // The word of the join that grows the first area, and of the join that grows the second area.
        public abstract string JoinFirstWord { get; }

        public abstract string JoinSecondWord { get; }

        private sealed class SplitDirectionAxisHorizontal : SplitDirectionAxis
        {
            public override Rect Turn(Rect rect) => rect;

            public override Point Turn(Point point) => point;

            public override double LeastHeight(double first, double edge, double second) => Math.Max(first, second);

            public override double LeastLength(Func<double> leastHeight) => 0;

            public override GridResizeDirection ResizeDirection => GridResizeDirection.Columns;

            public override StandardCursorType Cursor => StandardCursorType.SizeWestEast;

            public override string JoinFirstWord => "Right";

            public override string JoinSecondWord => "Left";
        }

        private sealed class SplitDirectionAxisVertical : SplitDirectionAxis
        {
            public override Rect Turn(Rect rect) => new(rect.Y, rect.X, rect.Height, rect.Width);

            public override Point Turn(Point point) => new(point.Y, point.X);

            public override double LeastHeight(double first, double edge, double second) => first + edge + second;

            public override double LeastLength(Func<double> leastHeight) => leastHeight();

            public override GridResizeDirection ResizeDirection => GridResizeDirection.Rows;

            public override StandardCursorType Cursor => StandardCursorType.SizeNorthSouth;

            public override string JoinFirstWord => "Down";

            public override string JoinSecondWord => "Up";
        }
    }
}
