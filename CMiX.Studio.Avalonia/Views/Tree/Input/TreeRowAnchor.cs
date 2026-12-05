// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using CMiX.Studio.Avalonia.Views.Controls;
using CMiX.Studio.Avalonia.Views.Controls.Tree;

namespace CMiX.Studio.Avalonia.Views
{
    // The places of a row where a popup opens.
    internal static class TreeRowAnchor
    {
        public static Point? CenterOf(RowTree row, Visual relativeTo)
        {
            var content = row.IndentedContent;
            return content.TranslatePoint(new Point(content.Bounds.Width / 2, content.Bounds.Height / 2), relativeTo);
        }
    }
}
