// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation.Modulators;
using CMiX.Foundation;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// One kind of item that the inspector can show, with the item of the project that stands for it.
internal sealed record MeasuredKind(string Name, IControl Item)
{
    // Set for a modulator: the inspector shows it as a card of the item.
    public IModulator? Modulator { get; init; }

    public Type Type => (Modulator ?? Item).GetType();
}
