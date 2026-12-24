// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Tempo;

namespace CMiX.Core.Modulation.Modulators;

// The model part that the modulators of EasedModulatorBase share. The JSON keys are fixed.
public abstract record EasedModulatorModelBase : TimedModulatorModelBase
{
    public EasingModel Easing { get; set; } = new();
}
