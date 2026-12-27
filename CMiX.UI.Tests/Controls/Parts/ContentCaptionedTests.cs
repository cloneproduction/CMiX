// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Menus;
using CMiX.UI.Tests.Support;
using CommunityToolkit.Mvvm.Input;
using Avalonia.VisualTree;
using Xunit;

namespace CMiX.UI.Tests.Controls.Parts;

// A captioned row shows a Reset menu only when it has a reset command.
public class ContentCaptionedTests
{
    [AvaloniaFact]
    public void ResetCommand_Set_GivesAResetMenuThatRunsIt()
    {
        var ran = false;
        var row = new ContentCaptioned { Caption = "BPM", ResetCommand = new RelayCommand(() => ran = true) };
        TestWindow.Show(row, 300, 60);

        var entry = Assert.Single(ContextMenuRequest.Open(row)!.Items.OfType<MenuItem>());
        Assert.Equal("Reset", entry.Header);
        MenuEntries.Click(entry);

        Assert.True(ran);
    }

    [AvaloniaFact]
    public void ResetCommand_NotSet_GivesNoMenu()
    {
        var row = new ContentCaptioned { Caption = "BPM" };
        TestWindow.Show(row, 300, 60);

        Assert.False(ContextMenuOpener.HasMenu(row));
    }

    [AvaloniaFact]
    public void ResetCommand_SetToNull_RemovesTheMenu()
    {
        var row = new ContentCaptioned { Caption = "BPM", ResetCommand = new RelayCommand(() => { }) };
        TestWindow.Show(row, 300, 60);
        Assert.True(ContextMenuOpener.HasMenu(row));

        row.ResetCommand = null;

        Assert.False(ContextMenuOpener.HasMenu(row));
    }

    [AvaloniaFact]
    public void Caption_InChinese_IsDrawnInChineseAndStaysEnglish()
    {
        var row = new ContentCaptioned { Caption = "Opacity" };
        TestWindow.Show(row, 300, 60);
        var text = row.GetVisualDescendants().OfType<TextBlock>().Single();

        LanguageScope.Run(new() { ["Opacity"] = "不透明度" }, () =>
        {
            Assert.Equal("不透明度", text.Text);
            Assert.Equal("Opacity", row.Caption);
        });
        Assert.Equal("Opacity", text.Text);
    }
}
