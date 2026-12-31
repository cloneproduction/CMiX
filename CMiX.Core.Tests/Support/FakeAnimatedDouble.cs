// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Tempo;

namespace CMiX.Core.Tests.Support;

// A clock of 500 ms per period, at a phase, a number of loops, a time and a resync that the test sets.
internal sealed class FakeAnimatedDouble : IAnimatedDouble
{
    public double AnimationPosition => 0;
    public double Phase { get; set; }
    public int Loops { get; set; }
    public double Period => 500;
    public double ElapsedMilliseconds { get; set; }
    public double ResyncMilliseconds { get; set; }
    public bool IsEngineBeatLost { get; set; }
    public event EventHandler PositionChanged { add { } remove { } }
}
