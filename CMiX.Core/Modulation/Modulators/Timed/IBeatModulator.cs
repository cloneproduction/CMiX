// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Tempo;
using CMiX.Foundation.BaseControls;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Core.Modulation.Modulators;

// What PanelBeat binds to.
public interface IBeatModulator
{
    GenericValue<int> BeatIndex { get; }

    MasterBeat MasterBeat { get; }

    float BPM { get; }

    IRelayCommand MultiplyCommand { get; }

    IRelayCommand DivideCommand { get; }
}
