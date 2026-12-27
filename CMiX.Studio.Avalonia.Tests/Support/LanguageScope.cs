// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Tests.Support;

// Runs an action with the words of a language, then puts English back.
internal static class LanguageScope
{
    public static void Run(Dictionary<string, string> words, Action action)
    {
        UiText.SetTable(Application.Current!, new TextTable(words));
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
