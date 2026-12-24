// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes.ControlThemes;

// The line under the title of a popup, the line of a menu and the line between the groups of a list are one line.
public class SeparatorLookTests
{
    private static void AssertIsTheLine(Visual root)
    {
        var line = root.GetVisualDescendants().OfType<Separator>().Single(separator => separator.IsEffectivelyVisible);
        var fill = line.GetVisualDescendants().OfType<Border>().Single();

        Assert.Equal(Tokens.Get<double>("SeparatorSize"), line.Height);
        Assert.Equal(Tokens.Get<Thickness>("PaddingRule"), line.Margin);
        Assert.Equal(Tokens.Color("SeparatorBrush"), ((ISolidColorBrush)fill.Background!).Color);
        Assert.Equal(line.Bounds.Size, fill.Bounds.Size);
        Assert.True(line.Bounds.Height > 0);
    }

    [AvaloniaFact]
    public void Show_TheTitleOfAPopup_HasTheLine()
    {
        var frame = new PopupFrame { Content = new Border { Width = 100, Height = 20 } };
        PopupTitle.SetText(frame, "Title");
        TestWindow.Show(frame, 300, 200);

        AssertIsTheLine(frame);
    }

    [AvaloniaFact]
    public void Open_AMenuWithADashEntry_HasTheLine()
    {
        var menu = new ContextMenu
        {
            ItemsSource = new[] { new MenuItem { Header = "A" }, new MenuItem { Header = "-" }, new MenuItem { Header = "B" } },
        };
        var owner = new Border { Width = 200, Height = 30, ContextMenu = menu };
        TestWindow.Show(owner, 500, 400);
        menu.Open(owner);
        Dispatcher.UIThread.RunJobs();

        AssertIsTheLine(menu);
        menu.Close();
    }

    [AvaloniaFact]
    public void Open_AListWithAGroup_HasTheLine()
    {
        var combo = new ComboBoxCaptioned { Width = 300, Height = 30, ItemsSource = new[] { "A", "B" }, GroupStarts = new[] { "B" } };
        TestWindow.Show(combo, 400, 400);
        combo.GetVisualDescendants().OfType<ComboBox>().Single().IsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();

        AssertIsTheLine(combo.GetVisualDescendants().OfType<Popup>().Single().Child!);
    }
}
