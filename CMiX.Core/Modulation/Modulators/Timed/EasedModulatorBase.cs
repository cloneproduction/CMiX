// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Tempo;
using CMiX.Foundation.Factories;
using CMiX.Foundation.Undo;

namespace CMiX.Core.Modulation.Modulators;

// A timed modulator with an Easing that bends its output.
public abstract class EasedModulatorBase : TimedModulatorBase
{
    protected EasedModulatorBase(PartFactory parts, MasterBeat masterBeat, TransactionManager transactions, ModulatorOutputReader outputs)
        : base(parts, masterBeat, transactions, outputs)
    {
        Easing = parts.Make<Easing>();
    }

    public Easing Easing { get; set; }
}
