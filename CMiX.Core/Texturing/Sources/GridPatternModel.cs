// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Sources
{
    // The defaults are the preset Square: the old node at its defaults on 1920 by 1080.
    public record GridPatternModel : TextureSourceShaderModel
    {
        public GridPatternModel()
        {
            TextureResolution = new() { Resolution = new(512, 512) };
        }

        public ModulatableValueModel<float> Size { get; set; } = ModulatableValueModel<float>.Of(1080.0f / 3.5f);
        public ModulatableValueModel<float> Stagger { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> RowHeight { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> GridRotation { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> Line { get; set; } = ModulatableValueModel<float>.Of(0.5f * 1080.0f / 3.5f);
        public ModulatableValueModel<float> Softness { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public GenericValueModel<GridShape> Shape { get; set; } = new(GridShape.Lines);
        public ModulatableValueModel<float> Dot { get; set; } = ModulatableValueModel<float>.Of(0.25f);
        public ModulatableValueModel<float> Seed { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public GenericValueModel<string> ColorA { get; set; } = new("#FF000000");
        public GenericValueModel<string> ColorB { get; set; } = new("#FFFFFFFF");
    }
}
