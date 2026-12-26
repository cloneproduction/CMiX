// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Assets.Mesh;

namespace CMiX.Studio.Avalonia.Views.Assets.Mesh;

// The alignments of the Text3D view, in the order of their icons on screen.
public static class Text3DAlignments
{
    public static TextAlignment[] Horizontal { get; } =
        [
            TextAlignment.Leading,
            TextAlignment.Center,
            TextAlignment.Trailing,
            TextAlignment.Justified,
        ];

    public static ParagraphAlignment[] Paragraph { get; } =
        [
            ParagraphAlignment.Near,
            ParagraphAlignment.Center,
            ParagraphAlignment.Far,
        ];
}
