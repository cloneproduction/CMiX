// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Compositing;
using CMiX.Core.Modifiers;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering.Lights;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Modulation.Modifiers
{
    [ModifierPanel(typeof(LightEntity))]
    [ModifierPanel(typeof(Entity))]
    public partial class ColorPaletteModifier : Item, IModifier, IDisposable
    {
        public ColorPaletteModifier(PrefabManager colorManager,
                                    GenericValue<ResamplingMethod> resample)
        {
            ColorManager = colorManager;
            Resample = resample;
        }

        public PrefabManager ColorManager { get; set; }
        public GenericValue<ResamplingMethod> Resample { get; set; }

        [ObservableProperty]
        private bool isExpanded = true;

        public void Dispose()
        {
            ColorManager.Dispose();
        }
    }
}
