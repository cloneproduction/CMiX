// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Compositing;

// An owner of a stack of composables. Implement it explicitly, so that ItemIds finds no second part.
public interface IStack
{
    PrefabManager Stack { get; }
}
