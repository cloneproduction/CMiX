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
    public record AsciiModel : TextureFilterModel
    {
        public PrefabManagerModel TextureSelector { get; set; } = new();
        public ModulatableValueModel<int> GlyphCount { get; set; } = ModulatableValueModel<int>.Of(176);
        public ModulatableValueModel<float> Size { get; set; } = ModulatableValueModel<float>.Of(12.0f);
        public GenericValueModel<Read> Read { get; set; } = new(Shaders.Read.Max);
        public ModulatableValueModel<float> Response { get; set; } = ModulatableValueModel<float>.Of(5.0f);
        public ModulatableValueModel<float> Colorize { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public GenericValueModel<string> Outside { get; set; } = new("#FF000000");
        public ModulatableValueModel<float> Invert { get; set; } = ModulatableValueModel<float>.Of(0.0f);

        public override IEnumerable<PrefabManagerModel> TextureSelectors() => new[] { TextureSelector };
    }
}
