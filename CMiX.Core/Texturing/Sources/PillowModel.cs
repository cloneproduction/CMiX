// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Sources
{
    public record PillowModel : TextureSourceShaderModel
    {
        public PillowModel()
        {
            TextureResolution = new() { Resolution = new(512, 512) };
        }

        public ModulatableVector2Model Size { get; set; } = ModulatableVector2Model.Of(0.0f, 0.0f);
        public ModulatableVector2Model Falloff { get; set; } = ModulatableVector2Model.Of(1.0f, 1.0f);
        public GenericValueModel<string> ColorA { get; set; } = new("#FFFFFFFF");
        public GenericValueModel<string> ColorB { get; set; } = new("#FF000000");
    }
}
