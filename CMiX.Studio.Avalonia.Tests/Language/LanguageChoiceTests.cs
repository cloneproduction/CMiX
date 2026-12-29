// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Language;
using CMiX.UI.Language;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Language;

public class LanguageChoiceTests
{
    [Fact]
    public void All_TheLanguages_StartWithEnglishAndHaveTheirOwnNames()
    {
        Assert.Equal([LanguageChoice.English, LanguageChoice.Chinese, LanguageChoice.Turkish], LanguageChoice.All);
        Assert.Equal(["en", "zh-Hans", "tr"], LanguageChoice.All.Select(choice => choice.Code));
        Assert.Equal(["English", "简体中文", "Türkçe"], LanguageChoice.All.Select(choice => choice.Name));
    }

    [Fact]
    public void Table_Chinese_HasTheWordsOfTheFile()
    {
        var table = LanguageChoice.Chinese.Table();

        Assert.Equal("语言 (Language)", table.Of("Language"));
        Assert.Equal("保存与加载", table.Of("Save & Load"));
    }

    [Fact]
    public void Table_Turkish_HasTheWordsOfTheFile()
    {
        var table = LanguageChoice.Turkish.Table();

        Assert.Equal("Dil (Language)", table.Of("Language"));
        Assert.Equal("Kaydet ve Yükle", table.Of("Save & Load"));
        Assert.Equal("tr", table.Culture.Name);
    }

    [Fact]
    public void Table_English_IsTheTableWithNoWords()
    {
        Assert.Same(TextTable.English, LanguageChoice.English.Table());
    }

    [Fact]
    public void Table_LanguageWithNoFile_GivesEnglishOnEachCall()
    {
        var french = new LanguageChoice("fr", "Français");

        Assert.Same(TextTable.English, french.Table());
        Assert.Same(TextTable.English, french.Table());
    }
}
