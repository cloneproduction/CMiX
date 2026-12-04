// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Studio.Avalonia.ViewModels.Tree
{
    public sealed record TargetPlace(PrefabManager List, IControl Item, int Index)
    {
        // The place of the item in the list, or null when the list does not hold the item.
        public static TargetPlace? Of(PrefabManager? list, IControl? item)
        {
            if (list == null || item == null)
                return null;

            var index = list.ManagerData.Items.IndexOf(item);
            if (index < 0)
                return null;

            return new TargetPlace(list, item, index);
        }

        // The item and the list that acts on it. The Index is -1 when the list reaches the item in another list, as the Repository does.
        public static TargetPlace? Reached(PrefabManager? list, IControl? item)
        {
            if (list == null || item == null)
                return null;

            return new TargetPlace(list, item, list.ManagerData.Items.IndexOf(item));
        }
    }
}
