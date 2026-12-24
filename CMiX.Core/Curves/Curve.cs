// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Curves;

// The points are in the order of X, two at least. The editor keeps them so.
// Two curves are equal when their points are equal, one by one.
public sealed record Curve(IReadOnlyList<CurvePoint> Points)
{
    public static Curve Identity() => new(
    [
        new CurvePoint(0f, 0f, CurvePointShape.Smooth, 0f),
        new CurvePoint(1f, 1f, CurvePointShape.Smooth, 0f),
    ]);

    public static Curve Flat(float y) => new(
    [
        new CurvePoint(0f, y, CurvePointShape.Smooth, 0f),
        new CurvePoint(1f, y, CurvePointShape.Smooth, 0f),
    ]);

    // The last point takes the Y of the first point.
    public Curve WithLinkedEnds()
    {
        if (Points[^1].Y == Points[0].Y)
            return this;
        return new Curve([.. Points.SkipLast(1), Points[^1] with { Y = Points[0].Y }]);
    }

    public bool Equals(Curve other)
    {
        if (other is null)
            return false;
        return Points.SequenceEqual(other.Points);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var point in Points)
            hash.Add(point);
        return hash.ToHashCode();
    }
}
