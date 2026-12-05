// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Media;

namespace CMiX.Studio.Avalonia.Tree.Kinds
{
    // The colors of a kind of entry, for each state of the entry.
    // The fills are the color of the kind, faint, over the background of the tree: they go behind the name.
    // The kinds are the color of the kind, stronger: they go in the count squares of a collapsed entry.
    public sealed record CategoryTone(
        Color Fill,
        Color FillHover,
        Color FillSelected,
        Color Kind,
        Color KindHover,
        Color KindSelected)
    {
        // A color of the tone by its role. The XAML of the tree asks for a role by name (see CategoryToneConverter).
        public Color Of(ToneRole role) => role switch
        {
            ToneRole.Fill => Fill,
            ToneRole.FillHover => FillHover,
            ToneRole.FillSelected => FillSelected,
            ToneRole.Kind => Kind,
            ToneRole.KindHover => KindHover,
            _ => KindSelected
        };
    }
}
