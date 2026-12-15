// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Sources
{
    public record CheckerBoardModel : TextureSourceShaderModel
    {
        public ModulatableVector2Model CellCount { get; set; } = ModulatableVector2Model.Of(8.0f, 8.0f);
        public GenericValueModel<string> ColorA { get; set; } = new("#FFFFFF");
        public GenericValueModel<string> ColorB { get; set; } = new("#000000");
    }
}
