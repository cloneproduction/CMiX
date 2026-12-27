// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;
using Avalonia;

namespace CMiX.UI.Language;

// Gives a text of CMiX in the language of the application. Never give it a text of the user.
public static class UiText
{
    public static readonly AttachedProperty<TextTable> TableProperty =
        AvaloniaProperty.RegisterAttached<Application, TextTable>("Table", typeof(UiText), TextTable.English);

    public static TextTable GetTable(Application application) => application.GetValue(TableProperty);

    public static void SetTable(Application application, TextTable table) => application.SetValue(TableProperty, table);

    public static string Of(string? english) => CurrentTable().Of(english);

    public static string Format(string english, params object?[] values) =>
        string.Format(CultureInfo.CurrentCulture, Of(english), values);

    // Only the thread of the application can read its table. Another thread gets English.
    private static TextTable CurrentTable()
    {
        if (Application.Current is { } application && application.CheckAccess())
            return GetTable(application);

        return TextTable.English;
    }
}
