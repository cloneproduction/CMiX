// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.UI.Language;
using Xunit;

namespace CMiX.UI.Tests.Language;

public class TextTableTests
{
    private static TextTable Table(params string[] keys) =>
        new(keys.Select(key => KeyValuePair.Create(key, $"<{key}>")));

    [Theory]
    [InlineData("Move up")]
    [InlineData("Move Up")]
    [InlineData("MOVE UP")]
    public void Of_FullText_IgnoresTheCase(string english)
    {
        Assert.Equal("<Move up>", Table("Move up").Of(english));
    }

    [Theory]
    [InlineData("Play")]
    [InlineData("Move")]
    [InlineData("Move up now")]
    public void Of_MissingWord_GivesEnglish(string english)
    {
        Assert.Equal(english, Table("Move up").Of(english));
    }

    [Fact]
    public void Of_ChineseText_GivesItBack()
    {
        var table = new TextTable([KeyValuePair.Create("Blur", "模糊")]);

        Assert.Equal("模糊", table.Of(table.Of("Blur")));
    }

    [Fact]
    public void Of_ContextWithItsOwnWord_GivesTheWordOfTheContext()
    {
        Assert.Equal("<Command|Add>", Table("Add", "Command|Add").Of("Command|Add"));
    }

    [Fact]
    public void Of_ContextWithNoWordOfItsOwn_GivesTheWordAfterTheLine()
    {
        Assert.Equal("<Screen>", Table("Screen").Of("BlendMode|Screen"));
    }

    [Theory]
    [InlineData("A|B", "B")]
    [InlineData("A|B X", "B X")]
    [InlineData("A|B|C", "B|C")]
    public void Of_ContextWithNoWord_GivesEnglishWithNoContext(string english, string expected)
    {
        Assert.Equal(expected, Table("A").Of(english));
    }

    [Theory]
    [InlineData("Scale X", "<Scale> X")]
    [InlineData("Scale W", "<Scale> W")]
    [InlineData("Scale 12", "<Scale> 12")]
    [InlineData("Blur.001", "<Blur>.001")]
    [InlineData("Row 0 X", "<Row> 0 X")]
    public void Of_LastPart_ComesBackAfterTheWord(string english, string expected)
    {
        Assert.Equal(expected, Table("Scale", "Blur", "Row").Of(english));
    }

    [Theory]
    [InlineData("Plan X9")]
    [InlineData("Plan x")]
    [InlineData("Plan V")]
    [InlineData("Plan.X")]
    [InlineData("Plan-9")]
    [InlineData("Plan9")]
    [InlineData("PlanX")]
    [InlineData("Plan ")]
    [InlineData("Plan.")]
    public void Of_OtherLastPart_IsNotTakenOff(string english)
    {
        Assert.Equal(english, Table("Plan").Of(english));
    }

    [Theory]
    [InlineData("Row 0 X")]
    [InlineData("Blur.001")]
    [InlineData("X")]
    [InlineData(" X")]
    [InlineData("2")]
    [InlineData(".5")]
    public void Of_LastPartWithNoWordBefore_GivesTheFullEnglishText(string english)
    {
        Assert.Equal(english, Table("Scale").Of(english));
    }

    [Theory]
    [InlineData("<Command|Scale X>", "Command|Scale X", "Scale X", "Command|Scale", "Scale")]
    [InlineData("<Scale X>", "Scale X", "Command|Scale", "Scale")]
    [InlineData("<Command|Scale> X", "Command|Scale", "Scale")]
    [InlineData("<Scale> X", "Scale")]
    [InlineData("Scale X")]
    public void Of_ContextAndLastPart_LooksInTheOrderOfTheRules(string expected, params string[] keys)
    {
        Assert.Equal(expected, Table(keys).Of("Command|Scale X"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Of_NoText_GivesAnEmptyText(string? english)
    {
        Assert.Equal("", Table("Scale").Of(english));
        Assert.Equal("", TextTable.English.Of(english));
    }

    [Fact]
    public void Of_WordsChangedAfterwards_KeepsTheWords()
    {
        var words = new Dictionary<string, string> { ["Blur"] = "模糊" };
        var table = new TextTable(words);

        words["Blur"] = "changed";

        Assert.Equal("模糊", table.Of("Blur"));
    }
}
