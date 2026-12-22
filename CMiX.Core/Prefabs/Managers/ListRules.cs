// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Reflection;
using CMiX.Core.Compositing;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Texturing;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;

namespace CMiX.Core.Prefabs.Managers;

// The one rule of which kinds of item an owner type can hold. The tree and the add menus use it.
public static class ListRules
{
    // A modifier goes to an owner that its ModifierPanel names, a filter, a texture or a modulator to an owner with that list.
    // A stack takes filters and textures.
    public static bool CanHold(Type ownerType, Type itemType)
    {
        if (ownerType is null || itemType is null)
            return false;

        var panels = itemType.GetCustomAttributes<ModifierPanelAttribute>().ToList();
        var isFilter = typeof(ITextureFilter).IsAssignableFrom(itemType);
        var isTexture = typeof(ITextureSource).IsAssignableFrom(itemType);
        var isModulator = typeof(IModulator).IsAssignableFrom(itemType);

        if (panels.Count == 0 && !isFilter && !isTexture && !isModulator)
            return true;

        var isStack = typeof(IStack).IsAssignableFrom(ownerType);

        return panels.Any(panel => panel.PanelOwner.IsAssignableFrom(ownerType))
            || (isFilter && (isStack || typeof(ITextureModifiable).IsAssignableFrom(ownerType)))
            || (isTexture && (isStack || typeof(ITexturable).IsAssignableFrom(ownerType)))
            || (isModulator && typeof(IModulatable).IsAssignableFrom(ownerType));
    }
}
