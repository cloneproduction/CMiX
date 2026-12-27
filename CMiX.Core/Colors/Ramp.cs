// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Colors;

// The stops are in the order of the position, two at least. The ramp puts them in order.
// Two ramps are equal when their stops are equal, one by one.
public sealed record Ramp(IReadOnlyList<RampStop> Stops)
{
    public IReadOnlyList<RampStop> Stops { get; } = InOrder(Stops);

    // Two stops at one position keep their order.
    private static IReadOnlyList<RampStop> InOrder(IReadOnlyList<RampStop> stops)
    {
        if (stops is null)
            return null;
        return stops.OrderBy(stop => stop.Position).ToArray();
    }

    public static Ramp Default() => new(
    [
        new RampStop(0f, "#FF000000"),
        new RampStop(1f, "#FFFFFFFF"),
    ]);

    public bool Equals(Ramp other)
    {
        if (other is null)
            return false;
        return Stops.SequenceEqual(other.Stops);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var stop in Stops)
            hash.Add(stop);
        return hash.ToHashCode();
    }
}
