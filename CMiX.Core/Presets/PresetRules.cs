// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs;
using CMiX.Core.Texturing;

namespace CMiX.Core.Presets;

// The names of the parts that the apply of a preset never changes.
public static class PresetRules
{
    internal static readonly IReadOnlyList<string> KeptByPreset =
    [
        nameof(ItemModel.Name),
        nameof(ItemModel.Hidden),
        nameof(ItemModel.Solo),
        nameof(TextureShaderModel.PresetName),
    ];
}
