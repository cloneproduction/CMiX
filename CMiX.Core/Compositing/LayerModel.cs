// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering;

namespace CMiX.Core.Compositing
{
    public record LayerModel : ComposableModelBase
    {
        public AmbientOcclusionModel AmbientOcclusion { get; init; } = new();
        public LocalReflectionModel LocalReflection { get; init; } = new();
        public PrefabManagerModel ModelEntityManager { get; init; } = new();
        public PrefabManagerModel CameraManager { get; init; } = new();
        public PrefabManagerModel LightManager { get; init; } = new();
    }
}
