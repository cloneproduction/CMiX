// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Compositing;

public record CompositionModel : ComposableModelBase
{
    // A new composition shows on the first output.
    public CompositionModel() => SelectedOutput = new(1);

    public PrefabManagerModel LayerManager { get; init; } = new();
}
