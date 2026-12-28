// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using CMiX.Studio.Avalonia.Language;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Tests.Support;

// Runs an action with the words of a language, then puts English back.
internal static class LanguageScope
{
    public static void Run(Dictionary<string, string> words, Action action) => RunWith(new TextTable(words), action);

    // With the words of the file of the Studio.
    public static void RunInChinese(Action action) => RunWith(LanguageChoice.Chinese.Table(), action);

    public static async Task RunInChineseAsync(Func<Task> action)
    {
        UiText.SetTable(Application.Current!, LanguageChoice.Chinese.Table());
        try
        {
            await action();
        }
        finally
        {
            UiText.SetTable(Application.Current!, TextTable.English);
        }
    }

    private static void RunWith(TextTable table, Action action)
    {
        UiText.SetTable(Application.Current!, table);
        try
        {
            action();
        }
        finally
        {
            UiText.SetTable(Application.Current!, TextTable.English);
        }
    }
}
