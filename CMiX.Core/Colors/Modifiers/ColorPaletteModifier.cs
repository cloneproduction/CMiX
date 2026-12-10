// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Compositing;
using CMiX.Core.Modifiers;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering.Lights;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Colors.Modifiers
{
    [ModifierPanel(typeof(LightEntity))]
    [ModifierPanel(typeof(Entity))]
    public partial class ColorPaletteModifier : ControlBase, IModifier, IDisposable
    {
        public ColorPaletteModifier(PrefabService prefabService,
                                    PrefabManager colorManager,
                                    GenericValue<ResamplingMethod> resample)
        {
            PrefabService = prefabService;
            ColorManager = colorManager;
            Resample = resample;
        }

        public PrefabService PrefabService { get; set; }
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
