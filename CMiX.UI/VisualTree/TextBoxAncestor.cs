// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;

namespace CMiX.UI.VisualTree
{
    // Finds a TextBox between a source and a stop visual that holds it.
    public static class TextBoxAncestor
    {
        // True when the stop visual holds the source and a TextBox below the stop visual holds the source too.
        public static bool IsInside(Visual source, Visual stop)
        {
            if (!VisualContainment.Contains(stop, source))
            {
                return false;
            }

            for (var part = source; part != null && part != stop; part = part.GetVisualParent())
            {
                if (part is TextBox)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
