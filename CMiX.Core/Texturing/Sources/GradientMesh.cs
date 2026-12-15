// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Sources
{
    public class GradientMesh : TextureSourceBase, ITextureSource
    {
        public GradientMesh(PartFactory parts) : base(parts)
        {
            TextureResolution = parts.Make<TextureResolution>();
            Time = parts.Modulatable<float>().Labeled(nameof(Time));
            RotationSpeed = parts.Modulatable<float>().Labeled(nameof(RotationSpeed));
            Color1 = parts.Value<string>();
            Color2 = parts.Value<string>();
            Color3 = parts.Value<string>();
            Color4 = parts.Value<string>();
            GradientType = parts.Value<GradientMeshType>();

            Modulators.Add(Time, RotationSpeed);
        }

        public TextureResolution TextureResolution { get; set; }
        public ModulatableValue<float> Time { get; set; }
        public ModulatableValue<float> RotationSpeed { get; set; }
        public GenericValue<string> Color1 { get; set; }
        public GenericValue<string> Color2 { get; set; }
        public GenericValue<string> Color3 { get; set; }
        public GenericValue<string> Color4 { get; set; }
        public GenericValue<GradientMeshType> GradientType { get; set; }
    }
}
