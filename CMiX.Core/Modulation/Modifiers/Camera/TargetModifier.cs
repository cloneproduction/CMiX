// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Rendering.Cameras;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Modulation.Modifiers;

[ModifierPanel(typeof(Camera))]
public class TargetModifier : ModulatableModifier
{
    public TargetModifier(PartFactory parts) : base(parts)
    {
        Target = parts.Make<ModulatableVector3>().Labeled(nameof(Target));
        Bindables = [Target.X, Target.Y, Target.Z];
    }

    public ModulatableVector3 Target { get; }
}
