// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;

namespace CMiX.Core.Prefabs
{
    public class PrefabService : ControlBase
    {
        public PrefabService(GenericValue<string> name,
                             GenericValue<bool> visibility,
                             GenericValue<bool> solo)
        {
            Name = name;
            Visibility = visibility;
            Solo = solo;
            // A solo goes to the other peer and makes no undo step.
            Solo.IsMomentary = true;
        }

        public GenericValue<string> Name { get; set; }
        public GenericValue<bool> Visibility { get; set; }
        public GenericValue<bool> Solo { get; set; }
    }
}
