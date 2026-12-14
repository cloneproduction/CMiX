// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Controls.Documents;

namespace CMiX.UI.Tests.Support
{
    // The text of a TextBlock that holds its text in a Run, as a shortcut does (Run.shortcut).
    internal static class TextRuns
    {
        // The one Run of a TextBlock.
        public static Run Single(TextBlock block) => block.Inlines!.OfType<Run>().Single();

        // The text that a TextBlock shows, from its Text or from its Runs.
        public static string TextOf(TextBlock block)
        {
            if (block.Inlines is { Count: > 0 } inlines)
            {
                return inlines.Text ?? string.Empty;
            }
            return block.Text ?? string.Empty;
        }
    }
}
