// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Rendering.Cameras;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Modulation.Modifiers;

[ModifierPanel(typeof(Camera))]
public class ZoomModifier : ModulatableModifier
{
    public ZoomModifier(PartFactory parts) : base(parts)
    {
        Distance = parts.Modulatable<float>().Labeled(nameof(Distance));
        FOV = parts.Modulatable<float>().Labeled(nameof(FOV));
        Bindables = [Distance, FOV];
    }

    public ModulatableValue<float> Distance { get; }
    public ModulatableValue<float> FOV { get; }
}
