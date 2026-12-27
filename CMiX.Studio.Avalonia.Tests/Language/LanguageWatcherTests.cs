// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Headless.XUnit;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Language;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.UI.Language;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Language;

public class LanguageWatcherTests : IDisposable
{
    private readonly InterfaceState state = new();
    private readonly Log log = new(new FakeTimeProvider());
    private readonly LanguageWatcher watcher;

    public LanguageWatcherTests()
    {
        watcher = new LanguageWatcher(state, log);
    }

    public void Dispose() => UiText.SetTable(Application.Current!, TextTable.English);

    [AvaloniaFact]
    public void Constructor_AStateInChinese_ChangesNothing()
    {
        state.Language = LanguageChoice.Chinese;

        Assert.Equal("Language", UiText.Of("Language"));
    }

    [AvaloniaFact]
    public void Attach_AStateInChinese_GivesTheChineseWords()
    {
        state.Language = LanguageChoice.Chinese;

        watcher.Attach();

        Assert.Equal("语言 (Language)", UiText.Of("Language"));
        Assert.Empty(log.All);
    }

    [AvaloniaFact]
    public void Language_ChangedTwoTimes_SetsTheTableBeforeChanged()
    {
        watcher.Attach();
        var words = new List<string>();
        watcher.Changed += (_, _) => words.Add(UiText.Of("Language"));

        state.Language = LanguageChoice.Chinese;
        state.Language = LanguageChoice.English;

        Assert.Equal(["语言 (Language)", "Language"], words);
        Assert.Empty(log.All);
    }

    [AvaloniaFact]
    public void Language_WithNoFileTwoTimes_GivesEnglishAndOneWarningEachTime()
    {
        var french = new LanguageChoice("fr", "Français");
        state.Language = LanguageChoice.Chinese;
        watcher.Attach();

        state.Language = french;

        Assert.Equal("Language", UiText.Of("Language"));
        var warning = Assert.Single(log.All);
        Assert.Equal(LogLevel.Warning, warning.Level);
        Assert.Contains("Français", warning.Text);
        Assert.Equal(1, warning.Count);

        state.Language = LanguageChoice.Chinese;
        Assert.Equal("语言 (Language)", UiText.Of("Language"));
        state.Language = french;

        // The Log counts a text that comes again.
        Assert.Equal("Language", UiText.Of("Language"));
        Assert.Same(warning, Assert.Single(log.All));
        Assert.Equal(2, warning.Count);
    }
}
