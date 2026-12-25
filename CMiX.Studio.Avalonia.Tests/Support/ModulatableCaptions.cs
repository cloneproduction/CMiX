// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Views.Modulation;

namespace CMiX.Studio.Avalonia.Tests.Support;

// The captions of the Modulatable editors of a shown view, from top to bottom. The assign buttons are not in the list.
public static class ModulatableCaptions
{
    public static List<string> Of(Control view) =>
        view.GetVisualDescendants()
            .OfType<UserControlModulatable>()
            .Where(editor => editor is not ButtonModulatorAssign)
            .Select(editor => editor.Caption)
            .ToList();
}
