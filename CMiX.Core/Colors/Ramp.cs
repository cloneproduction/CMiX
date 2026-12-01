// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Colors
{
    // The stops are in the order of the position, two at least. The editor keeps them so.
    // Two ramps are equal when their stops are equal, one by one.
    public sealed record Ramp(IReadOnlyList<RampStop> Stops)
    {
        public static Ramp Default() => new(new[]
        {
            new RampStop(0f, "#FF000000"),
            new RampStop(1f, "#FFFFFFFF"),
        });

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
}
