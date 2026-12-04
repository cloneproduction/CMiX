// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Prefabs
{
    public interface IPrefab : IControl
    {
        PrefabService PrefabService { get; set; }

        public virtual string DisplayName => TypeDisplayName.PascalCaseToDisplay(GetType().Name);
    }
}
