// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Resources;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Language;

// A language that the user can pick in Preferences.
// To add a language: add a file Texts.<code>.resx next to this file, add the choice here and add it to All.
public sealed class LanguageChoice
{
    private const string TextsFile = "CMiX.Studio.Avalonia.Language.Texts";

    public LanguageChoice(string code, string name)
    {
        Code = code;
        Name = name;
    }

    // The code of the language in studio-settings.json and in the name of its file.
    public string Code { get; }

    // The name of the language in the language itself. It is never translated.
    public string Name { get; }

    public static LanguageChoice English { get; } = new("en", "English");
    public static LanguageChoice Chinese { get; } = new("zh-Hans", "简体中文");
    public static LanguageChoice Turkish { get; } = new("tr", "Türkçe");

    public static IReadOnlyList<LanguageChoice> All { get; } = [English, Chinese, Turkish];

    // The words of the language. Another language than English gives TextTable.English only when its file is not there.
    public TextTable Table()
    {
        if (Code == English.Code)
            return TextTable.English;

        var files = new ResourceManager(TextsFile, typeof(LanguageChoice).Assembly);
        var culture = CultureInfo.GetCultureInfo(Code);
        var words = files.GetResourceSet(culture, createIfNotExists: true, tryParents: false);
        if (words is null)
            return TextTable.English;

        return new TextTable(words.Cast<DictionaryEntry>()
            .Select(entry => KeyValuePair.Create((string)entry.Key, (string)entry.Value!)))
        {
            Culture = culture
        };
    }

    public override string ToString() => Name;
}
