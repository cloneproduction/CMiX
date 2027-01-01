// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.Prefabs;

namespace CMiX.Core.Prefabs.Managers;

// Gives the edits of a list. The DI binds it to the services that the edits need.
public delegate ListEdits ListEditsFactory(PrefabManager list, IItemList items);
