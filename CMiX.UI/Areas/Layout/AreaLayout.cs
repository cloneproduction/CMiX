// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Layout;
using CMiX.UI.Areas.Tree;

namespace CMiX.UI.Areas.Layout
{
    // The bounds of each area and of each edge in a room. The bounds of a split are the bounds of its edge.
    internal sealed class AreaLayout
    {
        private readonly Dictionary<AreaNode, Rect> bounds = new();
        private readonly Dictionary<AreaSplit, Rect> rooms = new();
        private readonly double edgeSize;
        private readonly double pixelScale;
        private readonly Func<AreaLeaf, double> leastHeightOf;

        public AreaLayout(double edgeSize, double pixelScale, Func<AreaLeaf, double> leastHeightOf)
        {
            this.edgeSize = edgeSize;
            this.pixelScale = pixelScale;
            this.leastHeightOf = leastHeightOf;
        }

        public Rect BoundsOf(AreaNode node) => bounds.GetValueOrDefault(node);

        public void Place(AreaNode node, Rect room)
        {
            bounds[node] = room;
            node.Match(split => PlaceSplit(split, room), _ => { });
        }

        private void PlaceSplit(AreaSplit split, Rect room)
        {
            rooms[split] = room;
            var line = split.Direction.Turn(room);
            var free = Math.Max(0, line.Width - edgeSize);

            // A whole number of pixels, so each gap has the same size on screen.
            var first = LayoutHelper.RoundLayoutValue(FirstLength(split, free * split.Ratio, free), pixelScale);
            var second = Math.Max(free - first, LeastLength(split, split.Second));
            Place(split.First, split.Direction.Turn(line.WithWidth(first)));
            Place(split.Second, split.Direction.Turn(new Rect(line.X + first + edgeSize, line.Y, second, line.Height)));
            bounds[split] = split.Direction.Turn(new Rect(line.X + first, line.Y, edgeSize, line.Height));
        }

        // The ratio that puts the edge of the split at the point. Each area keeps one pixel, so the ratio stays a share.
        public double RatioAt(AreaSplit split, Point point)
        {
            var line = split.Direction.Turn(rooms[split]);
            var free = line.Width - edgeSize;
            var wanted = Math.Max(1, Math.Min(split.Direction.Turn(point).X - line.X, free - 1));
            return FirstLength(split, wanted, free) / free;
        }

        public double LeastHeightOf(AreaNode node) => node.Match(LeastHeightOfSplit, leastHeightOf);

        // A stacked split needs its two areas and its edge. A split side by side needs its higher area.
        private double LeastHeightOfSplit(AreaSplit split)
        {
            var first = LeastHeightOf(split.First);
            var second = LeastHeightOf(split.Second);
            if (split.Direction == SplitDirection.Horizontal)
            {
                return Math.Max(first, second);
            }

            return first + edgeSize + second;
        }

        // An area is never lower than its least height. Its width is free.
        private double LeastLength(AreaSplit split, AreaNode child)
        {
            if (split.Direction == SplitDirection.Horizontal)
            {
                return 0;
            }

            return LeastHeightOf(child);
        }

        private double FirstLength(AreaSplit split, double wanted, double free) =>
            Math.Max(LeastLength(split, split.First), Math.Min(wanted, free - LeastLength(split, split.Second)));
    }
}
