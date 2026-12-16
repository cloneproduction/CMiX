// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Assets;
using CMiX.Core.Assets.Mesh;
using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Prefabs.Managers;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core
{
    public partial class Mesh : ControlBase, IDisposable
    {
        public Mesh(PartFactory parts)
        {
            MeshTypeSelector = parts.Value<MeshType>();
            Scale = parts.Make<Vector3>();
            Offset = parts.Make<Vector3>();
            Radius = parts.Value<float>();
            Height = parts.Value<float>();
            Thickness = parts.Value<float>();
            Tessellation = parts.Value<int>();
            TessellationXY = parts.Make<Integer2>();
            GenerateBackFace = parts.Value<bool>();
            Visibility = parts.Value<bool>();
            Geometry = parts.Make<AssetSelector>().OfKind(AssetKind.Geometry);
            Text3DSettings = parts.Make<Text3DSettings>();
            ExplodeTriangleTextureManager = parts.Make<PrefabManager>();
            ExplodeStrength = parts.Value<float>();
            DisplacementTextureManager = parts.Make<PrefabManager>();
            DisplacementStrength = parts.Value<float>();
            FlatNormals = parts.Value<float>();
        }

        [ObservableProperty]
        private bool isExpanded = true;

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
