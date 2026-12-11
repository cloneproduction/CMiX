// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Distortion)]
    public class TransformTexture : TextureFilterBase
    {
        public TransformTexture(PartFactory parts) : base(parts)
        {
            Location = parts.Make<ModulatableVector2>().Labeled(nameof(Location));
            Scale = parts.Make<ModulatableVector2>().Labeled(nameof(Scale));
            Rotation = parts.Modulatable<float>().Labeled(nameof(Rotation));
            Uniform = parts.Modulatable<float>().Labeled(nameof(Uniform));

            // The order of the shader pins.
            Bindables = new()
            {
                Rotation, Uniform,
                Location.X, Location.Y,
                Scale.X, Scale.Y
            };
        }

        public ModulatableVector2 Location { get; }
        public ModulatableVector2 Scale { get; }
        public ModulatableValue<float> Rotation { get; }
        public ModulatableValue<float> Uniform { get; }
    }
}
