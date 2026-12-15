// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Tempo
{
    public interface IAnimatedDouble
    {
        double AnimationPosition { get; }

        // The fraction of the period, from 0 to 1. It rises steadily through one period.
        double Phase { get; }
        event EventHandler PositionChanged;
    }
}
