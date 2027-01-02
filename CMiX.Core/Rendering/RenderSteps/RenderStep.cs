// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Rendering.RenderSteps;

// One step of the render list. It writes one target. It reads only the targets of earlier steps.
// ItemId: the scene, the texture, or the group that owns the blend or the filters. Empty for a hidden group.
// Source: for a blend, the target under the items. For a filter, the target that it reads. -1 for none.
// ItemIds: for a blend, the items, back first. For a filter, the filters, the first to run first.
// Targets: for a blend, the target of each item.
// Key: for a filter, it stays the same while its filters run on the same picture. It keys the engine filter objects. Empty for the other kinds.
// It starts with what the context renders: the number of a wall output, "worn/" and the id of the composable, "preview" or "final".
// IsHiddenGroup: true for the Blend step and the Filter step of the hidden group of a root filter.
public sealed record RenderStep(
    RenderStepKind Kind,
    Guid ItemId,
    int Target,
    int Source,
    IReadOnlyList<Guid> ItemIds,
    IReadOnlyList<int> Targets,
    string Key,
    bool IsHiddenGroup)
{
    // The key of the engine filter object of one filter of this step.
    public string FilterKeyOf(Guid filterId) => filterId.ToString("D") + Key;
}
