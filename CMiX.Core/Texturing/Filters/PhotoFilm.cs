// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Color)]
    public partial class PhotoFilm : TextureFilterBase
    {
        public PhotoFilm(PartFactory parts) : base(parts)
        {
            ColorA = parts.Value<string>().Labeled(nameof(ColorA));
            ColorB = parts.Value<string>().Labeled(nameof(ColorB));
            Brightness = parts.Modulatable<float>().Labeled(nameof(Brightness));
            Chroma = parts.Modulatable<float>().Labeled(nameof(Chroma));
            ChromaGamma = parts.Modulatable<float>().Labeled(nameof(ChromaGamma));
            Gamma = parts.Modulatable<float>().Labeled(nameof(Gamma));

            // The order of the shader pins.
            Bindables = new() { Brightness, Chroma, ChromaGamma, Gamma };
            Colors = new() { ColorA, ColorB };
        }

        public GenericValue<string> ColorA { get; set; }
        public GenericValue<string> ColorB { get; set; }
        public ModulatableValue<float> Brightness { get; }
        public ModulatableValue<float> Chroma { get; }
        public ModulatableValue<float> ChromaGamma { get; }
        public ModulatableValue<float> Gamma { get; }

        [ObservableProperty]
        private bool chromaIsExpanded;
    }
}
