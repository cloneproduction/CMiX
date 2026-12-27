// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation.Factories;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Prefabs;

// An item with a list of modifiers. It ends the list together with itself.
public abstract partial class ItemModifiable : Item, IModifiable, IDisposable
{
    protected ItemModifiable(PartFactory parts)
    {
        ModifierManager = parts.Make<PrefabManager>();
    }

    public PrefabManager ModifierManager { get; set; }

    [ObservableProperty]
    private bool modifierManagerIsExpanded = true;

    public virtual void Dispose()
    {
        ModifierManager.Dispose();
    }
}
