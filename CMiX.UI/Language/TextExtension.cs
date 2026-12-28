// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Data;
using Avalonia.Markup.Xaml;

namespace CMiX.UI.Language;

// The XAML word of a translated text: {ui:Text Play}, {ui:Text {Binding Name}} or {ui:Text 'Clock source: {0}', Value={Binding Name}}.
public sealed class TextExtension : MarkupExtension
{
    // An English text or a binding to one.
    private readonly object text;

    public TextExtension(object text)
    {
        this.text = text;
    }

    // The binding of the value that goes into the place {0} of the text. A value that needs a translation is a {ui:Text} too.
    [AssignBinding]
    public IBinding? Value { get; set; }

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        if (Value is not null)
            return WithTable(Value, (string)text);

        if (text is BindingBase binding)
            return WithTable(binding, null);

        return UiText.Binding((string)text);
    }

    private static MultiBinding WithTable(IBinding value, string? sentence) => new()
    {
        Mode = BindingMode.OneWay,
        Converter = ValueAndTextTableToTextConverter.Instance,
        ConverterParameter = sentence,
        Bindings = { value, UiText.TableBinding() }
    };
}
