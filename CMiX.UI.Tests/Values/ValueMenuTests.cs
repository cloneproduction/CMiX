// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Steps;
using CMiX.UI.Menus;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Tests.Support;
using CMiX.UI.Values;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests.Values;

// The menu of a value in the language of the user.
public class ValueMenuTests
{
    private static readonly Dictionary<string, string> Chinese = new()
    {
        ["Reset"] = "重置",
        ["Copy"] = "复制",
        ["Paste"] = "粘贴",
        ["Position"] = "位置",
        ["Light"] = "灯光",
        ["Steps"] = "步数",
        ["ValuePreset|Steps"] = "阶梯",
        ["Flat"] = "平直",
    };

    private static DragValue ShowDragValue()
    {
        var drag = new DragValue { Caption = "Position X", ResetCommand = new RelayCommand(() => { }) };
        TestWindow.Show(drag, 300, 100);
        return drag;
    }

    private static EditorSteps ShowStepsWithPresets()
    {
        var values = Enumerable.Repeat(0.5f, StepsEdit.ValueCount).ToArray();
        var editor = new EditorSteps { ResetCommand = new RelayCommand(() => { }), Presets = [new("Steps", values), new("Flat", values)] };
        TestWindow.Show(editor, 300, 100);
        return editor;
    }

    private static List<MenuItem> EntriesOf(Control owner) => ContextMenuRequest.Open(owner)!.Items.OfType<MenuItem>().ToList();

    private static object?[] HeadersOf(Control owner) => EntriesOf(owner).Select(entry => entry.Header).ToArray();

    private static string?[] IdsOf(Control owner) => EntriesOf(owner).Select(MenuAnchor.GetId).ToArray();

    private static string?[] IconKeysOf(Control owner) => EntriesOf(owner).Select(entry => (entry.Icon as AppIcon)?.IconKey).ToArray();

    [AvaloniaFact]
    public void Open_InChinese_ShowsTheChineseWords()
    {
        var drag = ShowDragValue();

        LanguageScope.Run(Chinese, () =>
        {
            Assert.Equal(["重置", "-", "复制", "粘贴"], HeadersOf(drag));
            Assert.Equal("位置 X", PopupTitle.GetText(drag.ContextMenu!));
        });
        Assert.Equal(["Reset", "-", "Copy", "Paste"], HeadersOf(drag));
    }

    // A preset can have the word of a caption with another meaning: Steps.
    [AvaloniaFact]
    public void Open_InChineseWithPresets_ShowsTheWordsOfThePresets()
    {
        var editor = ShowStepsWithPresets();

        LanguageScope.Run(Chinese, () => Assert.Equal(["重置", "-", "复制", "粘贴", "-", "阶梯", "平直"], HeadersOf(editor)));
        Assert.Equal(["Reset", "-", "Copy", "Paste", "-", "Steps", "Flat"], HeadersOf(editor));
    }

    [AvaloniaFact]
    public void Open_InChinese_KeepsTheIdsAndTheIconKeys()
    {
        var editor = ShowStepsWithPresets();

        LanguageScope.Run(Chinese, () =>
        {
            Assert.Equal(new string?[] { "value.reset", null, "value.copy", "value.paste", null, "value.preset.0", "value.preset.1" }, IdsOf(editor));
            Assert.Equal(new string?[] { "Reset", null, "Copy", "Paste", null, null, null }, IconKeysOf(editor));
        });
    }

    [AvaloniaFact]
    public void Open_InChineseWithATitleOfTheUser_KeepsTheTitle()
    {
        var drag = ShowDragValue();
        ControlTitle.SetText(drag, "Light");

        LanguageScope.Run(Chinese, () =>
        {
            Assert.Equal(["重置", "-", "复制", "粘贴"], HeadersOf(drag));
            Assert.Equal("Light", PopupTitle.GetText(drag.ContextMenu!));
        });
    }
}
