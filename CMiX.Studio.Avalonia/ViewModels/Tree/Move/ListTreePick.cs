// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Studio.Avalonia.ViewModels.Tree.Layout;
using CMiX.Studio.Avalonia.ViewModels.Tree.Rows;

namespace CMiX.Studio.Avalonia.ViewModels.Tree.Move
{
    // The pointer math of a drag: the start threshold and the candidate nearest the dragged row.
    public sealed class ListTreePick
    {
        private readonly ListTreeDragNumbers numbers;

        public ListTreePick(ListTreeDragNumbers numbers)
        {
            this.numbers = numbers;
        }

        public bool HasPassedThreshold(ListTreePress press, ListTreePoint pointer) => IsFarther(press.Pointer, pointer, numbers.Threshold);

        public static bool IsFarther(ListTreePoint from, ListTreePoint to, double distance) => SquareDistanceOf(from, to) > distance * distance;

        public static bool IsNearer(ListTreePoint from, ListTreePoint to, double distance) => SquareDistanceOf(from, to) < distance * distance;

        private static double SquareDistanceOf(ListTreePoint from, ListTreePoint to)
        {
            var dx = to.X - from.X;
            var dy = to.Y - from.Y;
            return dx * dx + dy * dy;
        }

        public ListTreeCandidate Nearest(IReadOnlyList<ListTreeCandidate> candidates, ListTreePress press, ListTreePoint pointer) =>
            candidates.MinBy(candidate => DistanceOf(candidate, press, pointer))
            ?? throw new ArgumentException("No candidates.", nameof(candidates));

        // A hand that shakes does not change the pick.
        public ListTreeCandidate NearestOrCurrent(IReadOnlyList<ListTreeCandidate> candidates, ListTreeCandidate current, ListTreePress press, ListTreePoint pointer)
        {
            var nearest = Nearest(candidates, press, pointer);
            if (candidates.FirstOrDefault(candidate => candidate.Slot == current.Slot) is not { } kept)
                return nearest;

            return DistanceOf(nearest, press, pointer) > DistanceOf(kept, press, pointer) - numbers.Hysteresis ? kept : nearest;
        }

        // Every row has the full width, so the pointer x gives the depth.
        public double DistanceOf(ListTreeCandidate candidate, ListTreePress press, ListTreePoint pointer)
        {
            var dx = pointer.X - press.Pointer.X;
            var dy = pointer.Y - press.GrabOffsetY - candidate.Place.Y;
            var levelX = (candidate.Place.Depth - press.Depth) * numbers.PixelsPerLevel;
            return Math.Sqrt(Square((levelX - dx) * numbers.HorizontalWeight) + Square(dy));
        }

        private static double Square(double value) => value * value;
    }
}
