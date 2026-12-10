// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Transformation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Distortion)]
    public class TransformTexture : TextureFilterBase
    {
        public TransformTexture(PrefabService prefabService,
                        ModulatableVector2 location,
                        ModulatableVector2 scale,
                        ModulatableValue<float> rotation,
                        ModulatableValue<float> uniform,
                        Blend blend,
                        Transform2D transform2D,
                        GenericValue<SampleMode> sampleMode,
                        SamplerState samplerState,
                        ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Location = location;
            Scale = scale;

            Bindables = new List<ModulatableValue<float>>
            {
                rotation, uniform,
                location.X, location.Y,
                scale.X, scale.Y
            };
            Location.Labeled(nameof(Location));
            Scale.Labeled(nameof(Scale));
            Rotation.Labeled(nameof(Rotation));
            Uniform.Labeled(nameof(Uniform));
        }

        public ModulatableVector2 Location { get; }
        public ModulatableVector2 Scale { get; }
        public ModulatableValue<float> Rotation => Bindables[0];
        public ModulatableValue<float> Uniform => Bindables[1];
    }
}
