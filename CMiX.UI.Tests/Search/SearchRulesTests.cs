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
    public void MatchesAny_TheSecondText_Matches()
    {
        Assert.True(SearchRules.MatchesAny("effect", "Blur", "Effect"));
        Assert.True(SearchRules.MatchesAny("effect", null, "Effect"));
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

    [Fact]
    public void MatchesAny_NeitherText_DoesNotMatch()
    {
        Assert.False(SearchRules.MatchesAny("glow", "Blur", "Effect"));
        Assert.False(SearchRules.MatchesAny("glow", null, null));
    }
}
