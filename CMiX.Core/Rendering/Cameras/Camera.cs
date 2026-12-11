// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Rendering.Cameras
{
    public partial class Camera : Item, IModifiable, IDisposable
    {
        public Camera(PartFactory parts)
        {
            Settings = parts.Make<CameraSettings>();
            ModifierManager = parts.Make<PrefabManager>();
        }

        public CameraSettings Settings { get; set; }
        public PrefabManager ModifierManager { get; set; }

        [ObservableProperty]
        private bool modifierManagerIsExpanded = true;

        [ObservableProperty]
        private bool settingsIsExpanded = true;

        public void Dispose()
        {
            ModifierManager.Dispose();
        }
    }
}
