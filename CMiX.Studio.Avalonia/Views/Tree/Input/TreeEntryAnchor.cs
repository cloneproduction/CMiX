// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using CMiX.Studio.Avalonia.Views.Controls.Tree;

namespace CMiX.Studio.Avalonia.Views
{
    // The places of an entry where a popup opens.
    internal static class TreeEntryAnchor
    {
        public static Point? CenterOf(EntryTree entry, Visual relativeTo)
        {
            var content = entry.IndentedContent;
            return content.TranslatePoint(new Point(content.Bounds.Width / 2, content.Bounds.Height / 2), relativeTo);
        }
    }
}
