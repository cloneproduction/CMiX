// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Modulation.Modulators
{
    // The values of the steps, from 0 to 1. The count of the modulator shows the first values and keeps the others.
    // Two patterns are equal when their values are equal, one by one.
    public sealed record StepPattern(IReadOnlyList<float> Values)
    {
        public const int ValueCount = 64;

        public bool Equals(StepPattern other)
        {
            if (other is null)
                return false;
            return Values.SequenceEqual(other.Values);
        }

        public override int GetHashCode()
        {
            var hash = new HashCode();
            foreach (var value in Values)
                hash.Add(value);
            return hash.ToHashCode();
        }
    }
}
