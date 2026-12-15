// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Sources
{
    public class BubbleNoise : TextureSourceBase, ITextureSource
    {
        public BubbleNoise(PartFactory parts) : base(parts)
        {
            TextureResolution = parts.Make<TextureResolution>();
            Time = parts.Modulatable<float>().Labeled(nameof(Time));
            Frequency = parts.Modulatable<float>().Labeled(nameof(Frequency));
            Contrast = parts.Modulatable<float>().Labeled(nameof(Contrast));
            BackgroundColor = parts.Value<string>();
            BubbleColor = parts.Value<string>();

            Modulators.Add(Time, Frequency, Contrast);
        }

        public TextureResolution TextureResolution { get; set; }
        public ModulatableValue<float> Time { get; set; }
        public ModulatableValue<float> Frequency { get; set; }
        public ModulatableValue<float> Contrast { get; set; }
        public GenericValue<string> BackgroundColor { get; set; }
        public GenericValue<string> BubbleColor { get; set; }
    }
}
