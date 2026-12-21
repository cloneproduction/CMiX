// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.Choices;

public class ComboBoxCaptionedDisabledItemsTests
{
    private static readonly string[] Items = ["Loop", "PingPong", "Eject", "Hold"];

    private static (Window Window, ComboBoxCaptioned Combo, ComboBox Inner) ShowOpen(string[]? disabled)
    {
        var combo = new ComboBoxCaptioned { Width = 300, Height = 30, ItemsSource = Items, SelectedItem = "Loop", DisabledItems = disabled };
        var window = TestWindow.Show(combo, 400, 400);
        var inner = combo.GetVisualDescendants().OfType<ComboBox>().Single();
        inner.IsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        return (window, combo, inner);
    }

    private static Control Entry(ComboBox inner, int index) => (Control)inner.ContainerFromIndex(index)!;

    // The headless mouse hit-tests the window, as a real click does, so it skips a disabled entry.
    private static Point CenterInWindow(Window window, Control entry) =>
        entry.TranslatePoint(new Point(entry.Bounds.Width / 2, entry.Bounds.Height / 2), window)!.Value;

    [AvaloniaFact]
    public void Open_TwoDisabledItems_GreysOutOnlyTheirEntries()
    {
        var (_, _, inner) = ShowOpen(["PingPong", "Eject"]);

        Assert.True(Entry(inner, 0).IsEnabled);
        Assert.False(Entry(inner, 1).IsEnabled);
        Assert.False(Entry(inner, 2).IsEnabled);
        Assert.True(Entry(inner, 3).IsEnabled);
        Assert.Contains(":disabled", Entry(inner, 1).Classes);
    }

    [AvaloniaFact]
    public void Click_ADisabledEntry_KeepsTheSelection()
    {
        var (window, combo, inner) = ShowOpen(["PingPong"]);

        PointerInput.Click(window, CenterInWindow(window, Entry(inner, 1)));

        Assert.Equal("Loop", combo.SelectedItem);
    }

    [AvaloniaFact]
    public void Click_AnEnabledEntry_SelectsIt()
    {
        var (window, combo, inner) = ShowOpen(["PingPong"]);

        PointerInput.Click(window, CenterInWindow(window, Entry(inner, 3)));

        Assert.Equal("Hold", combo.SelectedItem);
    }

    [AvaloniaFact]
    public void SelectedIndex_OfTheInnerBoxOnADisabledItem_GoesBackToTheSelection()
    {
        var (_, combo, inner) = ShowOpen(["PingPong"]);
        inner.IsDropDownOpen = false;
        Dispatcher.UIThread.RunJobs();

        inner.SelectedIndex = 1;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("Loop", combo.SelectedItem);
        Assert.Equal("Loop", inner.SelectedItem);
    }

    [AvaloniaFact]
    public void PasteValueText_TheNameOfADisabledItem_KeepsTheSelection()
    {
        var (_, combo, _) = ShowOpen(["PingPong"]);
        var text = (CMiX.UI.Values.IValueText)combo;

        Assert.False(text.CanPasteValueText("PingPong"));
        text.PasteValueText("PingPong");

        Assert.Equal("Loop", combo.SelectedItem);
    }

    [AvaloniaFact]
    public void DisabledItems_SetToNullWhileOpen_EnablesEveryEntry()
    {
        var (_, combo, inner) = ShowOpen(["PingPong"]);

        combo.DisabledItems = null;
        Dispatcher.UIThread.RunJobs();

        Assert.True(Entry(inner, 1).IsEnabled);
    }
}
