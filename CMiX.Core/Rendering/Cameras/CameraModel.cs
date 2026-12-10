// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Rendering.Cameras
{
    public record CameraModel : ItemModel
    {
        public CameraSettingsModel Settings { get; init; } = new();
        public PrefabManagerModel ModifierManager { get; init; } = new();
    }
}
