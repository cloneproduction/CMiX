// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;

namespace CMiX.Core.Prefabs
{
    public interface IPrefabModel : IItemModel
    {
        GenericValueModel<string> Name { get; }
        GenericValueModel<bool> Hidden { get; }
        GenericValueModel<bool> Solo { get; }
    }
}
