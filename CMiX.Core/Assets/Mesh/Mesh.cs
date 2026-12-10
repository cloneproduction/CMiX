// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Assets.Mesh;
using CMiX.Core.BaseControls;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core
{
    public partial class Mesh : ControlBase, IHasCompositionID, IDisposable
    {
        public Mesh(GenericValue<MeshType> meshTypeSelector,
                    Vector3 scale,
                    Vector3 offset,
                    GenericValue<float> radius,
                    GenericValue<float> height,
                    GenericValue<float> thickness,
                    GenericValue<int> tessellation,
                    Integer2 tessellationXY,
                    GenericValue<bool> generateBackFace,
                    GenericValue<bool> visibility,
                    AssetSelector geometry,
                    Text3DSettings text3DSettings,
                    PrefabManager explodeTriangleTextureManager,
                    GenericValue<float> explodeStrength,
                    PrefabManager displacementTextureManager,
                    GenericValue<float> displacementStrength,
                    GenericValue<float> flatNormals)
        {
            MeshTypeSelector = meshTypeSelector;
            Scale = scale;
            Offset = offset;
            Radius = radius;
            Height = height;
            Thickness = thickness;
            Tessellation = tessellation;
            TessellationXY = tessellationXY;
            GenerateBackFace = generateBackFace;
            Visibility = visibility;
            Geometry = geometry;
            Text3DSettings = text3DSettings;
            ExplodeTriangleTextureManager = explodeTriangleTextureManager;
            ExplodeStrength = explodeStrength;
            DisplacementTextureManager = displacementTextureManager;
            DisplacementStrength = displacementStrength;
            FlatNormals = flatNormals;
        }

        [ObservableProperty]
        private bool isExpanded = true;

        private Guid _compositionID;
        public Guid CompositionID
        {
            get => _compositionID;
            set
            {
                _compositionID = value;
                ExplodeTriangleTextureManager.CompositionID = value;
                DisplacementTextureManager.CompositionID = value;
            }
        }

        public GenericValue<MeshType> MeshTypeSelector { get; set; }
        public Text3DSettings Text3DSettings { get; set; }
        public AssetSelector Geometry { get; set; }
        public Vector3 Scale { get; set; }
        public Vector3 Offset { get; set; }
        public GenericValue<float> Radius { get; set; }
        public GenericValue<float> Height { get; set; }
        public GenericValue<float> Thickness { get; set; }
        public GenericValue<int> Tessellation { get; set; }
        public Integer2 TessellationXY { get; set; }
        public GenericValue<bool> GenerateBackFace { get; set; }
        public GenericValue<bool> Visibility { get; set; }
        public PrefabManager ExplodeTriangleTextureManager { get; set; }
        public GenericValue<float> ExplodeStrength { get; set; }
        public PrefabManager DisplacementTextureManager { get; set; }
        public GenericValue<float> DisplacementStrength { get; set; }
        public GenericValue<float> FlatNormals { get; set; }

        public void Dispose()
        {
            ExplodeTriangleTextureManager.Dispose();
            DisplacementTextureManager.Dispose();
        }
    }
}
