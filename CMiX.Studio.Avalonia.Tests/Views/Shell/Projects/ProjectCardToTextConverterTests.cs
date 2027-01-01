// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;
using Avalonia.Headless.XUnit;
using CMiX.Studio.Avalonia.Language;
using CMiX.Studio.Avalonia.Shell.Projects;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Projects;
using CMiX.UI.Language;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Projects;

public class ProjectCardToTextConverterTests
{
    private static readonly ProjectCardToTextConverter Converter = new(new NewYearNoon());

    // The first of January 2027, so yesterday is in another year.
    private sealed class NewYearNoon : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
        public override DateTimeOffset GetUtcNow() => new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);
    }

    private static ProjectCard CardSavedAt(string date)
    {
        var card = new ProjectCard(@"Y:\show.cmix");
        card.Update(new ProjectCardFile(DateTime.Parse(date, CultureInfo.InvariantCulture), null));
        return card;
    }

    private static object? TextOf(ProjectCard? card, ProjectCard? opening, TextTable table) =>
        Converter.Convert([card, opening, table], typeof(string), null, CultureInfo.InvariantCulture);

    [AvaloniaTheory]
    [InlineData("2027-01-01 09:05", "Today, 09:05", "今天 09:05")]
    [InlineData("2026-12-31 23:05", "Yesterday, 23:05", "昨天 23:05")]
    [InlineData("2026-12-30 23:05", "30 December 2026", "2026年12月30日")]
    [InlineData("2027-02-03 10:00", "3 February", "2月3日")]
    public void Convert_ADate_IsInTheLanguageOfTheStudio(string date, string english, string chinese)
    {
        var card = CardSavedAt(date);

        Assert.Equal(english, TextOf(card, null, TextTable.English));
        LanguageScope.RunInChinese(() => Assert.Equal(chinese, TextOf(card, null, LanguageChoice.Chinese.Table())));
    }

    [AvaloniaFact]
    public void Convert_AMissingCard_SaysFileNotFound()
    {
        var card = new ProjectCard(@"X:\gone.cmix");
        Assert.Null(TextOf(card, null, TextTable.English));

        card.Update(null);

        Assert.Equal("File not found", TextOf(card, null, TextTable.English));
    }

    [AvaloniaFact]
    public void Convert_TheCardThatOpens_SaysOpening()
    {
        var card = CardSavedAt("2027-01-01 09:05");

        Assert.Equal("Opening...", TextOf(card, card, TextTable.English));
        Assert.Equal("Today, 09:05", TextOf(card, new ProjectCard(card.Path), TextTable.English));
        Assert.Null(TextOf(null, null, TextTable.English));
    }
}
