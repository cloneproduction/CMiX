// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using CMiX.Studio.Avalonia.Language;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Settings;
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

    public static LanguageWatcher WatcherOf(InterfaceState state) => new(state, new Log(TimeProvider.System));

    // Changes the language to Chinese and back to English, with a check after each change. For a view that needs only the words.
    public static void ChangeTwoTimes(Action inChinese, Action inEnglish)
    {
        var state = new InterfaceState();
        WatcherOf(state).Attach();
        ChangeTwoTimes(state, inChinese, inEnglish);
    }

    // The same with the state that the attached watcher of the test listens to.
    public static void ChangeTwoTimes(InterfaceState state, Action inChinese, Action inEnglish)
    {
        try
        {
            state.Language = LanguageChoice.Chinese;
            TestServiceProviderFactory.Pump();
            inChinese();

            state.Language = LanguageChoice.English;
            TestServiceProviderFactory.Pump();
            inEnglish();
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
