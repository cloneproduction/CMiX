// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Layout;

namespace CMiX.Studio.Avalonia.Tree.Move;

// The pointer math of a drag: the start threshold and the candidate nearest the dragged entry.
public sealed class TreePick
{
    private readonly TreeDragNumbers numbers;

    public TreePick(TreeDragNumbers numbers)
    {
        this.numbers = numbers;
    }

    public bool HasPassedThreshold(TreePress press, TreePoint pointer) => IsFarther(press.Pointer, pointer, numbers.Threshold);

    public static bool IsFarther(TreePoint from, TreePoint to, double distance) => SquareDistanceOf(from, to) > distance * distance;

    public static bool IsNearer(TreePoint from, TreePoint to, double distance) => SquareDistanceOf(from, to) < distance * distance;

    private static double SquareDistanceOf(TreePoint from, TreePoint to)
    {
        var dx = to.X - from.X;
        var dy = to.Y - from.Y;
        return dx * dx + dy * dy;
    }

    public TreeCandidate Nearest(IReadOnlyList<TreeCandidate> candidates, TreePress press, TreePoint pointer) =>
        candidates.MinBy(candidate => DistanceOf(candidate, press, pointer))
        ?? throw new ArgumentException("No candidates.", nameof(candidates));

    // A hand that shakes does not change the pick.
    public TreeCandidate NearestOrCurrent(IReadOnlyList<TreeCandidate> candidates, TreeCandidate current, TreePress press, TreePoint pointer)
    {
        var nearest = Nearest(candidates, press, pointer);
        if (candidates.FirstOrDefault(candidate => candidate.Slot == current.Slot) is not { } kept)
            return nearest;

        return DistanceOf(nearest, press, pointer) > DistanceOf(kept, press, pointer) - numbers.Hysteresis ? kept : nearest;
    }

    // Every entry has the full width, so the pointer x gives the depth.
    public double DistanceOf(TreeCandidate candidate, TreePress press, TreePoint pointer)
    {
        var dx = pointer.X - press.Pointer.X;
        var dy = pointer.Y - press.GrabOffsetY - candidate.Place.Y;
        var levelX = (candidate.Place.Depth - press.Depth) * numbers.PixelsPerLevel;
        return Math.Sqrt(Square((levelX - dx) * numbers.HorizontalWeight) + Square(dy));
    }

    // The pointer that holds the dragged entry exactly at the place.
    public TreePoint PointerAt(TreePlace place, TreePress press) =>
        new(press.Pointer.X + (place.Depth - press.Depth) * numbers.PixelsPerLevel, place.Y + press.GrabOffsetY);

    private static double Square(double value) => value * value;
}
