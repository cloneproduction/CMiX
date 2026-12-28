// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;

// One card under the drawn keyboard: the title in English and the scopes in it.
public sealed class ShortcutColumn : ObservableObject
{
    private bool isExpanded = true;

    public ShortcutColumn(string title, IReadOnlyList<ShortcutScope> scopes)
    {
        Title = title;
        Scopes = scopes;
    }

    public string Title { get; }

    public IReadOnlyList<ShortcutScope> Scopes { get; }

    public bool IsExpanded
    {
        get => isExpanded;
        set => SetProperty(ref isExpanded, value);
    }
}
