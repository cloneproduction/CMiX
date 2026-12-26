// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Texturing;
using CMiX.Foundation;

namespace CMiX.Core.Compositing;

public static class ComposableLoopRules
{
    // True when the item reaches the holder through the items that it holds or wears, at any depth. The holder would render itself.
    public static bool WouldLoop(IControl holder, IControl item) => Reaches(item, holder, []);

    private static bool Reaches(IControl control, IControl holder, HashSet<IControl> visited)
    {
        if (ReferenceEquals(control, holder))
            return true;
        if (!visited.Add(control))
            return false;

        return HeldOrWornBy(control).Any(item => Reaches(item, holder, visited));
    }

    // The items in the stack or the entity list of the control, and the composables that it wears.
    private static IEnumerable<IControl> HeldOrWornBy(IControl control)
    {
        if (control is IStack stack)
            foreach (var item in stack.Stack.ManagerData.Items)
                yield return item;

        if (control is Layer layer)
            foreach (var item in layer.ModelEntityManager.ManagerData.Items)
                yield return item;

        if (control is ITexturable texturable)
        {
            var textures = texturable.Texture.DiffuseTexture.TextureManager.ManagerData.Items
                .Concat(texturable.Texture.MaskTexture.TextureManager.ManagerData.Items);
            foreach (var item in textures.Where(item => item is IComposable))
                yield return item;
        }
    }
}
