// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering;
using CMiX.Core.Tempo;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Compositing;

public record ProjectModel : ItemModel
{
    public ProjectModel() => ID = ManagerIDs.Project;

    public PrefabManagerModel CompositionManager {  get; set; } = new();
    public MasterBeatModel MasterBeat { get; set; } = new();
    public OutputMappingManagerModel OutputMappingManager { get; set; } = new();
    public PrefabManagerModel RedisAddressManager { get; set; } = new();
    public GenericValueModel<Guid> PreviewItem { get; set; } = new();
}
