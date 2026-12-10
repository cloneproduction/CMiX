// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Transformation;

namespace CMiX.Core.Texturing.Sources
{
    public record CheckerBoardModel : ItemModel
    {
        public Integer2Model Resolution { get; set; } = new(1024, 1024);
        public GenericValueModel<bool> UseCompositionResolution { get; set; } = new(false);
        public Transform2DModel Transform2D { get; set; } = new();
        public ModulatableVector2Model CellCount { get; set; } = ModulatableVector2Model.Of(8.0f, 8.0f);
        public GenericValueModel<string> ColorA { get; set; } = new("#FFFFFF");
        public GenericValueModel<string> ColorB { get; set; } = new("#000000");
        public PrefabManagerModel TextureModifierManager { get; set; } = new();
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
