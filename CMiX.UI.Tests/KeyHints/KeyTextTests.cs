// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;
using Avalonia.Headless.XUnit;
using CMiX.UI.Entries;
using CMiX.UI.KeyHints;
using CMiX.UI.Language;
using CMiX.UI.Tests.Support;
using CMiX.UI.Values;
using Xunit;

namespace CMiX.UI.Tests.KeyHints;

public class KeyTextTests
{
    private static readonly Dictionary<string, string> Chinese = new()
    {
        ["Click"] = "单击",
        ["Right click"] = "右键",
        ["Double click"] = "双击",
        ["Drag"] = "拖动",
        ["Wheel"] = "滚轮",
        ["Arrows"] = "方向键",
        ["Shift"] = "位移",
        ["Space"] = "颜色空间",
        ["Delete"] = "删除",
    };

    [AvaloniaTheory]
    [InlineData(ValueKeyHints.Click, "单击")]
    [InlineData(ValueKeyHints.RightClick, "右键")]
    [InlineData(EntryKeyHints.DoubleClick, "双击")]
    [InlineData(ValueKeyHints.Drag, "拖动")]
    [InlineData("Arrows", "方向键")]
    [InlineData(ValueKeyHints.CtrlWheel, "Ctrl+滚轮")]
    [InlineData(ValueKeyHints.AltDrag, "Alt+拖动")]
    public void Of_AMouseWord_IsTranslated(string key, string chinese)
    {
        Assert.Equal(key, KeyText.Of(key));
        LanguageScope.Run(Chinese, () => Assert.Equal(chinese, KeyText.Of(key)));
    }

    [AvaloniaTheory]
    [InlineData("Shift")]
    [InlineData("Space")]
    [InlineData("Delete")]
    [InlineData("Ctrl+Shift+Space")]
    [InlineData("Ctrl++")]
    public void Of_TheNameOfAKey_StaysInEnglish(string key)
    {
        LanguageScope.Run(Chinese, () => Assert.Equal(key, KeyText.Of(key)));
    }

    [AvaloniaFact]
    public void CapitalsOf_InTurkish_GivesTurkishCapitalsToTheMouseWordsOnly()
    {
        var turkish = new TextTable([KeyValuePair.Create("Click", "Tıklama işi")]) { Culture = CultureInfo.GetCultureInfo("tr") };
        LanguageScope.RunWith(turkish, () => Assert.Equal("SHIFT+TIKLAMA İŞİ", KeyText.CapitalsOf("Shift+Click")));

        Assert.Equal("SHIFT+CLICK", KeyText.CapitalsOf("Shift+Click"));
    }
}
