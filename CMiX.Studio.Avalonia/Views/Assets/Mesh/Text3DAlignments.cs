// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Assets.Mesh;

namespace CMiX.Studio.Avalonia.Views.Assets.Mesh
{
    // The alignments of the Text3D view, in the order of their icons on screen.
    public static class Text3DAlignments
    {
        public static Text3DHorizontalAlignment[] Horizontal { get; } =
            new[]
            {
                Text3DHorizontalAlignment.Leading,
                Text3DHorizontalAlignment.Center,
                Text3DHorizontalAlignment.Trailing,
                Text3DHorizontalAlignment.Justified,
            };

        public static ParagraphAlignment[] Paragraph { get; } =
            new[]
            {
                ParagraphAlignment.Leading,
                ParagraphAlignment.Center,
                ParagraphAlignment.Trailing,
                ParagraphAlignment.Justified,
            };
    }
}
