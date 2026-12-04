// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Materials;
using CMiX.Core.Modifiers;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing;
using CMiX.Core.Transformation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Compositing
{
    public partial class Entity : ObservableObject, IModelEntity, ITexturable, IModifiable, IDisposable, IHasCompositionID
    {
        public Entity(PrefabService prefabService,
                      Mesh mesh,
                      TransformSRT transformSRT,
                      PrefabManager modifierManager,
                      Material material,
                      Texture texture,
                      Color color)
        {
            ID = prefabService.ID;
            PrefabService = prefabService;
            Mesh = mesh;
            TransformSRT = transformSRT;
            
            ModifierManager = modifierManager;
            Color = color;
            Texture = texture;
            Material = material;
        }

        public Guid ID { get; set; }
        public PrefabService PrefabService { get; set; }
        public PrefabManager ModifierManager { get; set; }
        public TransformSRT TransformSRT { get; set; }
        public Mesh Mesh { get; set; }
        public Color Color { get; set; }
        public Texture Texture { get; set; }
        public Material Material { get; set; }


        private Guid _compositionID;
        public Guid CompositionID
        {
            get => _compositionID;
            set
            {
                _compositionID = value;
                ModifierManager.CompositionID = value;
                Texture.CompositionID = value;
                Material.CompositionID = value;
                Mesh.CompositionID = value;
            }
        }

        [ObservableProperty]
        private bool transformSRTIsExpanded = true;

        [ObservableProperty]
        private bool modifierManagerIsExpanded = true;

        [ObservableProperty]
        private bool materialIsExpanded = true;

        [ObservableProperty]
        private bool colorPaletteManagerIsExpanded = true;

        [ObservableProperty]
        private bool meshIsExpanded = true;

        public IControlModel ToModel() => new EntityModel
        {
            ID = ID,
            PrefabService = (PrefabServiceModel)PrefabService.ToModel(),
            Mesh = (MeshModel)Mesh.ToModel(),
            TransformSRT = (TransformSRTModel)TransformSRT.ToModel(),
            Color = (ColorModel)Color.ToModel(),
            ModifierManager = (PrefabManagerModel)ModifierManager.ToModel(),
            Texture = (TextureModel)Texture.ToModel(),
            Material = (MaterialModel)Material.ToModel(),
        };  

        public void FromModel(IControlModel model)
        {
            var m = (EntityModel)model;
            ID = m.ID;
            PrefabService.FromModel(m.PrefabService);
            Mesh.FromModel(m.Mesh);
            TransformSRT.FromModel(m.TransformSRT);
            Color.FromModel(m.Color);
            Texture.FromModel(m.Texture);
            Material.FromModel(m.Material);

            ModifierManager.LoadFrom(m.ModifierManager);
        }

        public void Dispose()
        {
            ModifierManager.Dispose();
            Mesh.Dispose();
            Material.Dispose();
            Texture.DiffuseTexture.TextureManager.Dispose();
            Texture.MaskTexture.TextureManager.Dispose();
        }
    }
}
