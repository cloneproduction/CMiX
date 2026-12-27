// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Modulation.Modulators;

// The place that the engine played in the loop, from 0 to 1, the number of loops, and the age of the message.
public sealed record ModulatorPlayhead(double Phase, int Cycle, double AgeMilliseconds);
