// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;

namespace CMiX.Studio.Avalonia.Shell.Settings;

// The ids of the last types that the user added (StudioInterfaceSettings.RecentAdds), for the Recent group of the Add popups.
// A change goes through SettingsFile.Change.
public sealed class RecentAddsState
{
    public const int Kept = 20;

    // 0 shows no Recent group. The adds are still remembered.
    public const int Shown = 0;

    private readonly SettingsFile<StudioSettings> file;

    public RecentAddsState(SettingsFile<StudioSettings> file) => this.file = file;

    // Puts the id first. An id that is in the list moves to the top. The list keeps Kept ids.
    public void Remember(string id) =>
        file.Change(settings => PutFirst((settings.Interface ??= new StudioInterfaceSettings()).RecentAdds ??= [], id));

    private static void PutFirst(List<string> ids, string id)
    {
        ids.Remove(id);
        ids.Insert(0, id);
        if (ids.Count > Kept)
            ids.RemoveRange(Kept, ids.Count - Kept);
    }

    // The first Shown ids of the list that the popup can take, newest first.
    public IReadOnlyList<string> IdsAmong(IReadOnlySet<string> available)
    {
        var ids = file.Current.Interface?.RecentAdds;
        if (ids is null)
            return [];

        return ids.Where(available.Contains).Take(Shown).ToList();
    }
}
