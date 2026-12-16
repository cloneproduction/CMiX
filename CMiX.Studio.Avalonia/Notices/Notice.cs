// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Notices
{
    // One notice of the footer. A repeat of the same level and text adds to Count.
    public sealed partial class Notice : ObservableObject
    {
        [ObservableProperty]
        private int count = 1;

        public Notice(NoticeLevel level, string text)
        {
            Level = level;
            Text = text;
            Line = OneLine(text);
        }

        public NoticeLevel Level { get; }

        public string Text { get; }

        // The text on one line: each line break becomes one space.
        public string Line { get; }

        private static string OneLine(string text) =>
            text.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ').Trim();
    }
}
