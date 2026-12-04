// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modifiers;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering;
using CMiX.Core.Texturing;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Compositing
{
    public partial class Layer : ObservableObject, IControl, IPrefab, ITextureModifiable, IModifiable, IHasCompositionID, IMoveRestricted, IDisposable, IComposable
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

        public Guid ID { get; set; }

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

        public IControlModel ToModel() => new LayerModel
        {
            ID = ID,
            PrefabService = (PrefabServiceModel)PrefabService.ToModel(),
            Compositing = (CompositingSettingsModel)Compositing.ToModel(),
            Mask = (MaskSettingsModel)Mask.ToModel(),
            AmbientOcclusion = (AmbientOcclusionModel)AmbientOcclusion.ToModel(),
            LocalReflection = (LocalReflectionModel)LocalReflection.ToModel(),
            TextureModifierManager = (PrefabManagerModel)TextureModifierManager.ToModel(),
            ModifierManager = (PrefabManagerModel)ModifierManager.ToModel(),
            ModelEntityManager = (PrefabManagerModel)ModelEntityManager.ToModel(),
            CameraManager = (PrefabManagerModel)CameraManager.ToModel(),
            LightManager = (PrefabManagerModel)LightManager.ToModel()
        };

        public void FromModel(IControlModel model)
        {
            var m = (LayerModel)model;
            ID = m.ID;
            PrefabService.FromModel(m.PrefabService);
            Compositing.FromModel(m.Compositing);
            Mask.FromModel(m.Mask);
            AmbientOcclusion.FromModel(m.AmbientOcclusion);
            LocalReflection.FromModel(m.LocalReflection);

            TextureModifierManager.LoadFrom(m.TextureModifierManager);
            ModifierManager.LoadFrom(m.ModifierManager);
            ModelEntityManager.LoadFrom(m.ModelEntityManager);
            CameraManager.LoadFrom(m.CameraManager);
            LightManager.LoadFrom(m.LightManager);
        }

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
