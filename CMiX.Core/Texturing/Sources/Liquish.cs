// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Sources
{
    public class Liquish : TextureSourceBase, ITextureSource
    {
        public Liquish(PartFactory parts) : base(parts)
        {
            TextureResolution = parts.Make<TextureResolution>();
            Time = parts.Modulatable<float>().Labeled(nameof(Time));
            Scale = parts.Make<ModulatableVector2>();
            ColorA = parts.Value<string>();
            ColorB = parts.Value<string>();
            ColorC = parts.Value<string>();

            Modulators.Add(Time, Scale.X, Scale.Y);
        }

        public TextureResolution TextureResolution { get; set; }
        public ModulatableValue<float> Time { get; set; }
        public ModulatableVector2 Scale { get; set; }
        public GenericValue<string> ColorA { get; set; }
        public GenericValue<string> ColorB { get; set; }
        public GenericValue<string> ColorC { get; set; }
    }
}
