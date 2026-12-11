// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Compositing;
using CMiX.Core.Factories;

namespace CMiX.Core.Modulation.Modifiers
{
    [HiddenInMenu]
    [ModifierPanel(typeof(Layer))]
    public class RenderSequenceEntityModifier : Modifier
    {
        public RenderSequenceEntityModifier(PartFactory parts) : base(parts)
        {
            EntityType = parts.Value<EntityType>();
            Control = parts.Modulatable<float>().Labeled(nameof(Control));
            Bindables = new List<ModulatableValue<float>> { Control };
        }

        public ModulatableValue<float> Control { get; }

        public GenericValue<EntityType> EntityType { get; set; }
    }
}
