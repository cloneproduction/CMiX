// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Tests.Support;
using CMiX.UI.Values;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests.Controls.Choices;

// ListBoxIcons picks with a left press only and has the menu of a value editor.
public class ListBoxIconsTests
{
    private enum Mode { Add, Multiply, Divide }

    private static ListBoxIcons Show(out Window window)
    {
        var list = new ListBoxIcons { Theme = Tokens.Theme("ListBoxInlineIcons"), ItemsSource = new[] { Mode.Add, Mode.Multiply, Mode.Divide }, SelectedItem = Mode.Add };
        window = TestWindow.Show(list, 400, 100);
        return list;
    }

    private static object?[] EntriesOf(ListBoxIcons list) => list.ContextMenu!.Items.OfType<MenuItem>().Select(entry => entry.Header).ToArray();

    [AvaloniaFact]
    public void Click_Left_PicksTheIcon()
    {
        var list = Show(out var window);

        PointerInput.Click(window, list.ContainerFromIndex(2)!, MouseButton.Left);

        Assert.Equal(Mode.Divide, list.SelectedItem);
    }

    [AvaloniaFact]
    public void Click_RightWithAReset_OpensTheMenuAndPicksNothing()
    {
        var list = Show(out var window);
        var runs = 0;
        list.ResetCommand = new RelayCommand(() => runs++);

        PointerInput.Click(window, list.ContainerFromIndex(2)!, MouseButton.Right);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(Mode.Add, list.SelectedItem);
        Assert.True(list.ContextMenu!.IsOpen);
        Assert.Equal(["Reset", "-", "Copy", "Paste"], EntriesOf(list));
        MenuEntries.Click(list.ContextMenu.Items.OfType<MenuItem>().First());
        Assert.Equal(1, runs);
    }

    [AvaloniaFact]
    public void Click_RightWithNoReset_OpensAMenuWithCopyAndPasteOnly()
    {
        var list = Show(out var window);

        PointerInput.Click(window, list.ContainerFromIndex(2)!, MouseButton.Right);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(Mode.Add, list.SelectedItem);
        Assert.Equal(["Copy", "Paste"], EntriesOf(list));
    }

    [AvaloniaFact]
    public void Paste_TheNameOfAnItem_PicksIt()
    {
        var list = Show(out _);
        var text = (IValueText)list;

        Assert.Equal("Add", text.CopyValueText());
        Assert.False(text.CanPasteValueText("Subtract"));
        text.PasteValueText("divide");

        Assert.Equal(Mode.Divide, list.SelectedItem);
    }
}
