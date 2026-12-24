// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Modulation.Modifiers;

// Drives the Alpha of a Layer or a Composition on top of its Alpha slider.
[ModifierPanel(typeof(IComposable))]
public class AlphaModifier : ModulatableModifier
{
    public AlphaModifier(PartFactory parts) : base(parts)
    {
        Alpha = parts.Modulatable<float>().Labeled(nameof(Alpha));
        Bindables = [Alpha];
    }

    public ModulatableValue<float> Alpha { get; }
}
