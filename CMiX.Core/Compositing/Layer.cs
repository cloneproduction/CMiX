// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modifiers;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering;
using CMiX.Core.Texturing;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Compositing
{
    public partial class Layer : ControlBase, IPrefab, ITextureModifiable, IModifiable, IHasCompositionID, IMoveRestricted, IDisposable, IComposable
    {
        public Layer(PrefabService prefabService,
                     CompositingSettings compositingSettings,
                     MaskSettings maskSettings,
                     AmbientOcclusion ambientOcclusion,
                     LocalReflection localReflectionModel,
                     PrefabManager modelEntityManager,
                     PrefabManager cameraManager,
                     PrefabManager lightManager,
                     PrefabManager textureModifierManager,
                     PrefabManager layerModifier)
        {
            ID = prefabService.ID;

            PrefabService = prefabService;

            Compositing = compositingSettings;
            Mask = maskSettings;
            AmbientOcclusion = ambientOcclusion;
            LocalReflection = localReflectionModel;

            TextureModifierManager = textureModifierManager;
            ModelEntityManager = modelEntityManager;
            CameraManager = cameraManager;
            LightManager = lightManager;
            ModifierManager = layerModifier;
        }

        public PrefabService PrefabService { get; set; }

        public CompositingSettings Compositing { get; set; }
        public MaskSettings Mask { get; set; }

        public AmbientOcclusion AmbientOcclusion { get; set; }
        public LocalReflection LocalReflection { get; set; }


        public PrefabManager ModelEntityManager { get; set; }
        public PrefabManager CameraManager { get; set; }
        public PrefabManager LightManager { get; set; }
        public PrefabManager TextureModifierManager { get; set; }
        public PrefabManager ModifierManager { get; set; }

        private Guid _compositionID;
        public Guid CompositionID
        {
            get => _compositionID;
            set
            {
                _compositionID = value;
                ModelEntityManager.CompositionID = value;
                CameraManager.CompositionID = value;
                LightManager.CompositionID = value;
                TextureModifierManager.CompositionID = value;
                ModifierManager.CompositionID = value;
            }
        }

        [ObservableProperty]
        private int selectedTabItemIndex;

        // The entities, cameras and lights of this layer that a layer of otherLayers also holds.
        public IReadOnlyList<IPrefab> GetSharedItems(IEnumerable<Layer> otherLayers)
        {
            var others = otherLayers.Where(other => !ReferenceEquals(other, this)).ToList();

            return new[] { ModelEntityManager, CameraManager, LightManager }
                .SelectMany(manager => manager.ManagerData.Items)
                .OfType<IPrefab>()
                .Where(item => others.Any(other => other.Holds(item)))
                .ToList();
        }

        // The other layers that also hold an item of this layer.
        public IReadOnlyList<Layer> GetLayersHolding(IControl item, IEnumerable<Layer> otherLayers) =>
            otherLayers.Where(other => !ReferenceEquals(other, this) && other.Holds(item)).ToList();

        // A layer cannot leave its composition while another layer there holds the same items.
        public IReadOnlyList<IPrefab> GetItemsBlockingMove(IEnumerable<IControl> siblings) =>
            GetSharedItems(siblings.OfType<Layer>());

        private bool Holds(IControl item) =>
            ModelEntityManager.ManagerData.Items.Contains(item)
            || CameraManager.ManagerData.Items.Contains(item)
            || LightManager.ManagerData.Items.Contains(item);

        public void Dispose()
        {
            ModelEntityManager.Dispose();
            CameraManager.Dispose();
            LightManager.Dispose();
            TextureModifierManager.Dispose();
            ModifierManager.Dispose();
        }
    }
}
