// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Runtime.CompilerServices;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Prefabs.Visibility;

// Gives the ids of the visible items of a list, in its order. A hidden list gives none. Call it on the thread that changes the controls.
// It listens to nothing: it reads the version of the list and of the visibility, so the order of the listeners of a change cannot give old ids.
public class VisibleItemsProcessor
{
    private readonly VisibilityProcessor visibility;
    private readonly ConditionalWeakTable<ManagerData, Entry> entries = [];

    public VisibleItemsProcessor(VisibilityProcessor visibility)
    {
        this.visibility = visibility;
    }

    public IReadOnlyList<Guid> GetVisibleIds(PrefabManager manager) =>
        manager is null || manager.Hidden.Value
            ? []
            : entries.GetValue(manager.ManagerData, data => new Entry(data)).GetIds(visibility);

    // The visible ids of one list, and the versions of the list and of the visibility that they come from.
    private sealed class Entry
    {
        private readonly ManagerData data;
        private Guid[] ids;
        private int itemsVersion;
        private int visibilityVersion;

        public Entry(ManagerData data)
        {
            this.data = data;
        }

        public IReadOnlyList<Guid> GetIds(VisibilityProcessor visibility)
        {
            if (ids is null || itemsVersion != data.ItemsVersion || visibilityVersion != visibility.Version)
            {
                ids = data.Items.Where(item => !visibility.IsHidden(item.ID)).Select(item => item.ID).ToArray();
                itemsVersion = data.ItemsVersion;
                visibilityVersion = visibility.Version;
            }

            return ids;
        }
    }
}
