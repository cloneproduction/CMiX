// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Data.Converters;
using CMiX.Studio.Avalonia.Shell.Projects;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Views.Shell.Projects;

// The line under the name of a project: the date of its file, or what is special now. The values are the card, the card that opens, the table of words,
// then each property of the card that refreshes the text.
public sealed class ProjectCardToTextConverter : IMultiValueConverter
{
    private readonly TimeProvider time;

    public ProjectCardToTextConverter() : this(TimeProvider.System) { }

    internal ProjectCardToTextConverter(TimeProvider time) => this.time = time;

    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values[0] is not ProjectCard card)
            return null;
        if (card.IsMissing)
            return UiText.Of("File not found");
        if (card == values[1])
            return UiText.Of("Opening...");
        if (card.SavedAt is not { } savedAt)
            return null;

        var language = (values[2] as TextTable ?? TextTable.English).Culture;
        return string.Format(language, FormatOf(savedAt.Date), savedAt);
    }

    private string FormatOf(DateTime day)
    {
        var today = time.GetLocalNow().Date;
        if (day == today)
            return UiText.Of("Today, {0:HH:mm}");
        if (day == today.AddDays(-1))
            return UiText.Of("Yesterday, {0:HH:mm}");
        if (day.Year == today.Year)
            return UiText.Of("{0:d MMMM}");
        return UiText.Of("{0:d MMMM yyyy}");
    }
}
