// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.VisualTree;

namespace CMiX.Studio.Avalonia.Tests.Support;

// The texts that a shown view has on the screen, from top to bottom.
public static class VisibleTexts
{
    public static List<string> Of(Control view) =>
        view.GetVisualDescendants()
            .OfType<TextBlock>()
            .Where(text => text.IsEffectivelyVisible && !string.IsNullOrEmpty(text.Text))
            .Select(text => text.Text!)
            .ToList();
}
