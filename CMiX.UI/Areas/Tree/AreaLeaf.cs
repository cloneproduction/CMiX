// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.UI.Areas.Tree;

public partial class AreaLeaf : AreaNode
{
    [ObservableProperty]
    private string key;

    // The source that the panel of the area shows, as the Output of a Preview panel. Null gives the first source of the panel.
    [ObservableProperty]
    private string? source;

    public AreaLeaf(string key)
    {
        this.key = key;
    }

    public override T Match<T>(Func<AreaSplit, T> split, Func<AreaLeaf, T> leaf) => leaf(this);

    public override void Match(Action<AreaSplit> split, Action<AreaLeaf> leaf) => leaf(this);
}
