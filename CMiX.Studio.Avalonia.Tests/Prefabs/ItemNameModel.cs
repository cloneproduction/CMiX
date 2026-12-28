// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Tests.Prefabs;

public class ItemNameModel : ObservableObject
{
    private IControl? selectedItem;

    public IControl? SelectedItem
    {
        get => selectedItem;
        set => SetProperty(ref selectedItem, value);
    }
}
