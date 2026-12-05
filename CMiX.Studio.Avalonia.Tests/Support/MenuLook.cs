// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using CMiX.UI.Popups;
using CMiX.UI.Popups.Frames;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Support
{
    // The check of the CMiX look of an open menu: the menu names no theme, and its type theme draws it in a PopupFrame.
    internal static class MenuLook
    {
        public static void AssertHasTheCMiXLook(ContextMenu menu)
        {
            Assert.False(menu.IsSet(StyledElement.ThemeProperty), "The menu names a theme of its own.");
            Assert.NotEmpty(menu.GetVisualDescendants().OfType<PopupFrame>());
        }
    }
}
