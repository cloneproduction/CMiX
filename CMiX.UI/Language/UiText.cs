// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Globalization;
using Avalonia;
using Avalonia.Data;

namespace CMiX.UI.Language;

// Gives a text of CMiX in the language of the application. Never give it a text of the user.
public static class UiText
{
    public static readonly AttachedProperty<TextTable> TableProperty =
        AvaloniaProperty.RegisterAttached<Application, TextTable>("Table", typeof(UiText), TextTable.English);

    public static TextTable GetTable(Application application) => application.GetValue(TableProperty);

    public static void SetTable(Application application, TextTable table) => application.SetValue(TableProperty, table);

    public static string Of(string? english) => CurrentTable().Of(english);

    // Sorts texts from A to Z in the language of the application. Upper and lower case are the same.
    public static StringComparer Order() => StringComparer.Create(CurrentTable().Culture, ignoreCase: true);

    // Capitals in the language of the application: the capital of i is İ in Turkish.
    public static string ToUpper(string text) => text.ToUpper(CurrentTable().Culture);

    public static string Format(string english, params object?[] values) =>
        string.Format(CultureInfo.CurrentCulture, Of(english), values);

    // The same binding as {ui:Text ...}, for a control that C# makes. The text follows the language.
    public static Binding Binding(string english)
    {
        var binding = TableBinding();
        binding.Converter = TextTableToTextConverter.Instance;
        binding.ConverterParameter = english;
        return binding;
    }

    // For a control that makes its texts again on a change of the language. The binding is weak: it does not keep the control.
    public static Binding TableBinding()
    {
        CountBinding();
        return new Binding("(ui:UiText.Table)", BindingMode.OneWay)
        {
            Source = Application.Current,
            TypeResolver = (_, _) => typeof(UiText)
        };
    }

    // Each binding leaves a listener on the application. Avalonia drops the listeners of the texts that are gone
    // only when a property of the application changes, so a new count comes after this number of bindings.
    internal const int BindingsPerCount = 1000;

    private static readonly AttachedProperty<BindingCount?> BindingCountProperty =
        AvaloniaProperty.RegisterAttached<Application, BindingCount?>("BindingCount", typeof(UiText));

    private static void CountBinding()
    {
        if (Application.Current is not { } application || !application.CheckAccess())
            return;

        var count = application.GetValue(BindingCountProperty);
        if (count is null || count.Value == BindingsPerCount)
        {
            count = new BindingCount();
            application.SetValue(BindingCountProperty, count);
        }

        count.Value++;
    }

    private sealed class BindingCount
    {
        public int Value { get; set; }
    }

    // Only the thread of the application can read its table. Another thread gets English.
    private static TextTable CurrentTable()
    {
        if (Application.Current is { } application && application.CheckAccess())
            return GetTable(application);

        return TextTable.English;
    }
}
