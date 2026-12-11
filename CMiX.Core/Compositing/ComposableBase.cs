// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Compositing
{
    public abstract partial class ComposableBase : Item, IComposable, IDisposable
    {
        protected ComposableBase(PartFactory parts)
        {
            Compositing = parts.Make<CompositingSettings>();
            Mask = parts.Make<MaskSettings>();
            TextureModifierManager = parts.Make<PrefabManager>();
            ModifierManager = parts.Make<PrefabManager>();
        }

        public CompositingSettings Compositing { get; set; }
        public MaskSettings Mask { get; set; }
        public PrefabManager TextureModifierManager { get; set; }
        public PrefabManager ModifierManager { get; set; }

        [ObservableProperty]
        private bool textureModifierIsExpanded = true;

        [ObservableProperty]
        private bool modifierIsExpanded = true;

        public virtual void Dispose()
        {
            TextureModifierManager.Dispose();
            ModifierManager.Dispose();
        }
    }
}
