// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Colors.Modifiers
{
    public record ColorPaletteModifierModel : ItemModel
    {
        public PrefabManagerModel ColorManager { get; set; } = new();
        public GenericValueModel<ResamplingMethod> Resample { get; set; } = new(ResamplingMethod.Linear);
    }
}
