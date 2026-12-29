// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.UI.Search;
using Xunit;

namespace CMiX.UI.Tests.Search;

public class SearchRulesTests
{
    [Fact]
    public void Matches_AnEmptyQuery_MatchesEveryText()
    {
        Assert.True(SearchRules.Matches("", "Blur"));
        Assert.True(SearchRules.Matches("", ""));
        Assert.True(SearchRules.Matches(null, "Blur"));
    }

    [Fact]
    public void Matches_ADifferentCase_Matches()
    {
        Assert.True(SearchRules.Matches("BLUR", "Blur"));
        Assert.True(SearchRules.Matches("blur", "BLUR"));
    }

    [Theory]
    [InlineData("isik", "Işık")]
    [InlineData("IŞIK", "Işık")]
    [InlineData("ışık", "Işık")]
    [InlineData("ice", "İçe Aktar")]
    [InlineData("golge", "Yumuşak Gölge")]
    public void Matches_TurkishLetters_MatchWithAndWithoutTheirMarks(string query, string text)
    {
        Assert.True(SearchRules.Matches(query, text));
        Assert.True(SearchRules.MatchesEveryWord(query, text));
        Assert.NotEqual(SearchRank.None, SearchRules.RankOf(query, text, null, null));
    }

    [Fact]
    public void RankOf_AWholeNameWithTurkishLetters_IsTheWholeName()
    {
        Assert.Equal(SearchRank.WholeName, SearchRules.RankOf("isik", "Işık", "Light", null));
    }

    [Fact]
    public void MatchIn_TurkishLetters_MarksThePlaceInTheText()
    {
        Assert.Equal(new SearchMatch(6, 4), SearchRules.MatchIn("isik", "Yönlü Işık"));
    }

    [Fact]
    public void Matches_ANullText_MatchesOnlyTheEmptyQuery()
    {
        Assert.True(SearchRules.Matches("", null));
        Assert.True(SearchRules.Matches(null, null));
        Assert.False(SearchRules.Matches("blur", null));
    }

    [Fact]
    public void Matches_APartOfAWord_Matches()
    {
        Assert.True(SearchRules.Matches("lur", "Blur"));
        Assert.False(SearchRules.Matches("blurs", "Blur"));
    }

    [Fact]
    public void Matches_SpacesInTheQueryOrTheText_Matches()
    {
        Assert.True(SearchRules.Matches("ColorGrading", "Color Grading"));
        Assert.True(SearchRules.Matches("color grading", "Color Grading"));
        Assert.True(SearchRules.Matches("Color  Grading", "Color Grading"));
        Assert.True(SearchRules.Matches("rgr", "Color Grading"));
        Assert.True(SearchRules.Matches("color grading", "ColorGrading"));
        Assert.False(SearchRules.Matches("color glow", "Color Grading"));
    }

    [Fact]
    public void Matches_AWhiteQuery_MatchesEveryText()
    {
        Assert.True(SearchRules.Matches("  ", "Blur"));
        Assert.True(SearchRules.Matches(" ", null));
    }

    [Fact]
    public void MatchIn_APartOfAWord_GivesItsStartAndLength()
    {
        Assert.Equal(new SearchMatch(1, 3), SearchRules.MatchIn("lur", "Blur"));
        Assert.Equal(new SearchMatch(0, 2), SearchRules.MatchIn("BL", "Blur"));
    }

    [Fact]
    public void MatchIn_NoMatch_GivesNone()
    {
        Assert.Equal(SearchMatch.None, SearchRules.MatchIn("glow", "Blur"));
        Assert.Equal(SearchMatch.None, SearchRules.MatchIn("blur", null));
        Assert.False(SearchMatch.None.IsFound);
    }

    [Fact]
    public void MatchIn_AnEmptyOrWhiteQuery_GivesNone()
    {
        Assert.Equal(SearchMatch.None, SearchRules.MatchIn("", "Blur"));
        Assert.Equal(SearchMatch.None, SearchRules.MatchIn(null, "Blur"));
        Assert.Equal(SearchMatch.None, SearchRules.MatchIn("  ", "Blur"));
    }

    [Fact]
    public void MatchIn_AQueryWithoutTheSpaceOfTheText_CoversTheSpace()
    {
        Assert.Equal(new SearchMatch(0, 13), SearchRules.MatchIn("ColorGrading", "Color Grading"));
        Assert.Equal(new SearchMatch(4, 4), SearchRules.MatchIn("rgr", "Color Grading"));
    }

    [Fact]
    public void MatchIn_AQueryWithSpaces_GivesTheLettersOfTheText()
    {
        Assert.Equal(new SearchMatch(0, 12), SearchRules.MatchIn("color grading", "ColorGrading"));
        Assert.Equal(new SearchMatch(4, 3), SearchRules.MatchIn(" r g ", "Color Grading"));
    }

    [Fact]
    public void MatchesEveryWord_TwoWordsInTwoTexts_Matches()
    {
        Assert.True(SearchRules.MatchesEveryWord("filter blur", "Blur", "Filter Blur"));
        Assert.True(SearchRules.MatchesEveryWord("filter blur", "Blur", null, "Filter"));
    }

    [Fact]
    public void MatchesEveryWord_AWordInNoText_DoesNotMatch()
    {
        Assert.False(SearchRules.MatchesEveryWord("filter glow", "Blur", "Filter Blur"));
        Assert.False(SearchRules.MatchesEveryWord("blur", null, null));
    }

    [Fact]
    public void MatchesEveryWord_OneWordWithoutItsSpaces_Matches()
    {
        Assert.True(SearchRules.MatchesEveryWord("colorgrading", "Color Grading", "Filter Color"));
    }

    [Fact]
    public void MatchesEveryWord_EmptyQuery_Matches()
    {
        Assert.True(SearchRules.MatchesEveryWord("", "Blur"));
        Assert.True(SearchRules.MatchesEveryWord("  ", null));
        Assert.True(SearchRules.MatchesEveryWord(null));
    }

    [Theory]
    [InlineData("blur glow", "Blur Glow", SearchRank.WholeName)]
    [InlineData("BLURGLOW", "Blur Glow", SearchRank.WholeName)]
    [InlineData("blur gl", "Blur Glow", SearchRank.StartOfName)]
    [InlineData("blurgl", "Blur Glow", SearchRank.StartOfName)]
    [InlineData("b", "Blur Glow", SearchRank.StartOfName)]
    [InlineData("glow", "Blur Glow", SearchRank.StartOfWord)]
    [InlineData("glow bl", "Blur Glow", SearchRank.StartOfWord)]
    [InlineData("blur gl", "Motion Blur Glow", SearchRank.StartOfWord)]
    [InlineData("blurgl", "Motion Blur Glow", SearchRank.StartOfWord)]
    [InlineData("bg", "Blur Glow", SearchRank.Initials)]
    [InlineData("mb", "Motion Blur Glow", SearchRank.Initials)]
    [InlineData("lp", "LED Panel", SearchRank.Initials)]
    [InlineData("lur", "Blur Glow", SearchRank.PartOfName)]
    [InlineData("rgl", "Blur Glow", SearchRank.PartOfName)]
    [InlineData("low lur", "Blur Glow", SearchRank.PartOfName)]
    [InlineData("noise", "Fbm", SearchRank.Path)]
    [InlineData("texture fb", "Fbm", SearchRank.Path)]
    [InlineData("bgx", "Blur Glow", SearchRank.None)]
    [InlineData("gb", "Blur Glow", SearchRank.None)]
    [InlineData("blur", null, SearchRank.None)]
    public void RankOf_AQuery_GivesTheFirstRankThatFits(string query, string? name, SearchRank expected)
    {
        Assert.Equal(expected, SearchRules.RankOf(query, name, englishName: null, path: "Texture Noise"));
    }

    [Theory]
    [InlineData("模糊发光", SearchRank.WholeName)]
    [InlineData("模糊", SearchRank.StartOfName)]
    [InlineData("发光", SearchRank.PartOfName)]
    [InlineData("blur glow", SearchRank.WholeName)]
    [InlineData("glow", SearchRank.StartOfWord)]
    [InlineData("bg", SearchRank.Initials)]
    [InlineData("发光 blur", SearchRank.PartOfName)]
    [InlineData("滤镜 blur", SearchRank.Path)]
    public void RankOf_ANameInTwoLanguages_TakesTheBestRank(string query, SearchRank expected)
    {
        Assert.Equal(expected, SearchRules.RankOf(query, "模糊发光", "Blur Glow", "滤镜 Filter"));
    }

    [Fact]
    public void RankOf_AnEmptyOrWhiteQuery_GivesEveryNameOneRank()
    {
        foreach (var query in new[] { null, "", "  " })
            Assert.Single(new[] { "Blur", "Blur Glow", "LED Panel" }.Select(name => SearchRules.RankOf(query, name, null, null)).Distinct());
    }
}
