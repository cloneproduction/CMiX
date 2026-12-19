// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Presets;
using CMiX.Core.Prefabs;
using Xunit;

namespace CMiX.Core.Tests.Presets;

public class PresetRulesTests
{
    [Fact]
    public void KeptByPreset_EveryValueOfAnItem_IsKept()
    {
        var ofAnItem = typeof(IPrefab).GetProperties().Select(property => property.Name);

        Assert.Subset(PresetRules.KeptByPreset.ToHashSet(), ofAnItem.ToHashSet());
    }
}
