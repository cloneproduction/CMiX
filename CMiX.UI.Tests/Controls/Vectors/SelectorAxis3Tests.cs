// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Vectors;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Positioning;
using CMiX.UI.Tests.Support;
using CommunityToolkit.Mvvm.Input;
using CMiX.UI.Values;
using Xunit;

namespace CMiX.UI.Tests.Controls.Vectors;

// Each toggle of a SelectorAxis3 has the menu of a value, and it keeps the look of a ToggleButton.
public class SelectorAxis3Tests
{
    private static ToggleButton[] TogglesOf(Control selector) =>
        selector.GetVisualDescendants().OfType<ToggleButton>().ToArray();

    [AvaloniaFact]
    public void Reset_OnEachToggle_RunsOnlyItsOwnCommand()
    {
        var runs = new int[3];
        var selector = new SelectorAxis3
        {
            Caption = "Flip",
            XResetCommand = new RelayCommand(() => runs[0]++),
            YResetCommand = new RelayCommand(() => runs[1]++),
            ZResetCommand = new RelayCommand(() => runs[2]++),
        };
        TestWindow.Show(selector, 300, 100);

        for (var axis = 0; axis < 3; axis++)
        {
            var before = runs.ToArray();
            before[axis]++;

            MenuEntries.Click(MenuEntries.ById(ContextMenuRequest.Open(TogglesOf(selector)[axis])!.Items, "value.reset"));

            Assert.Equal(before, runs);
        }
    }

    [AvaloniaTheory]
    [InlineData(0, "Flip X")]
    [InlineData(1, "Flip Y")]
    [InlineData(2, "Flip Z")]
    public void Open_TheMenuOfAToggle_HasTheTitleResetCopyAndPaste(int axis, string title)
    {
        var reset = new RelayCommand(() => { });
        var selector = new SelectorAxis3 { Caption = "Flip", XResetCommand = reset, YResetCommand = reset, ZResetCommand = reset };
        TestWindow.Show(selector, 300, 100);

        var menu = ContextMenuRequest.Open(TogglesOf(selector)[axis])!;

        Assert.Equal(title, PopupTitle.GetText(menu));
        Assert.Equal(["Reset", "-", "Copy", "Paste"], menu.Items.OfType<MenuItem>().Select(item => item.Header).ToArray());
    }

    [AvaloniaFact]
    public void Show_TheThreeToggles_HaveTheLookOfAToggleButton()
    {
        var selector = new SelectorAxis3 { Caption = "Flip", XIsChecked = true };
        TestWindow.Show(selector, 300, 100);

        foreach (var toggle in TogglesOf(selector))
        {
            var plain = new ToggleButton
            {
                Content = toggle.Content,
                IsChecked = toggle.IsChecked,
                Width = toggle.Bounds.Width,
            };
            PositionedControl.SetPosition(plain, PositionedControl.GetPosition(toggle));
            TestWindow.Show(new StackPanel { Children = { plain } }, 300, 100);

            Assert.Same(plain.Theme, toggle.Theme);
            Assert.Equal(plain.Bounds.Size, toggle.Bounds.Size);
            Assert.Equal(PartsOf(plain), PartsOf(toggle));
        }
    }

    // The type, the box, the corners and the fill of each part of the template.
    private static string[] PartsOf(Control toggle) =>
        toggle.GetVisualDescendants().OfType<Control>().Select(part =>
        {
            var place = part.TranslatePoint(new Point(0, 0), toggle);
            var border = part as Border;
            return $"{part.GetType().Name} {place} {part.Bounds.Size} {border?.CornerRadius} {border?.Background}";
        }).ToArray();

    [AvaloniaFact]
    public void Title_InChinese_IsTheTranslatedNameOfEachToggle()
    {
        var selector = new SelectorAxis3 { Caption = "Flip" };
        TestWindow.Show(selector, 300, 100);
        var toggles = TogglesOf(selector);

        Assert.Equal(["Flip X", "Flip Y", "Flip Z"], toggles.Select(ControlTitle.Of));
        LanguageScope.Run(new() { ["Flip"] = "翻转" },
            () => Assert.Equal(["翻转 X", "翻转 Y", "翻转 Z"], toggles.Select(ControlTitle.Of)));
    }
}
