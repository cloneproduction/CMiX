// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;

namespace CMiX.Core.Prefabs
{
    public interface IPrefab : IControl
    {
        GenericValue<string> Name { get; }
        GenericValue<bool> Hidden { get; }
        GenericValue<bool> Solo { get; }

        public virtual string DisplayName => TypeDisplayName.PascalCaseToDisplay(GetType().Name);
    }
}
