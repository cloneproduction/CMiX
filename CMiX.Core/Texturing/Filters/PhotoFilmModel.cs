// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Transformation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    public record PhotoFilmModel : TextureFilterModel
    {
        public GenericValueModel<string> ColorA { get; set; } = new("#FFFFFFFF");
        public GenericValueModel<string> ColorB { get; set; } = new("#FFFFFFFF");
        public ModulatableValueModel<float> Brightness { get; set; } = ModulatableValueModel<float>.Of("Brightness", 0.1f);
        public ModulatableValueModel<float> Chroma { get; set; } = ModulatableValueModel<float>.Of("Chroma", 1.414f);
        public ModulatableValueModel<float> ChromaGamma { get; set; } = ModulatableValueModel<float>.Of("Chroma Gamma", 1.0f);
        public ModulatableValueModel<float> Gamma { get; set; } = ModulatableValueModel<float>.Of("Gamma", 0.1f);
    }
}
