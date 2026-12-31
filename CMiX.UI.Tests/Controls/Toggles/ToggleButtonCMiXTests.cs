using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Tests.Support;
using CMiX.UI.Values;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests.Controls.Toggles;

// ToggleButtonCMiX shows a Reset menu on a context request, but not for a request from a popup below it.
// With ContentIconLead.IconKey it shows an icon at the left end. Without it the caption keeps its place.
public class ToggleButtonCMiXTests
{
    [AvaloniaFact]
    public void ContextRequest_OnTheToggle_OpensTheMenu()
    {
        var toggle = new ToggleButtonCMiX { ResetCommand = new RelayCommand(() => { }) };
        TestWindow.Show(toggle, 300, 100);

        ContextMenuInput.Request(toggle);

        Assert.True(toggle.ContextMenu!.IsOpen);
    }

    [AvaloniaFact]
    public void ContextRequest_FromAPopupBelowTheToggle_OpensNoMenu()
    {
        var inside = new Border { Width = 20, Height = 20 };
        var popup = new Popup { Child = inside };
        var toggle = new ToggleButtonCMiX { Content = popup, ResetCommand = new RelayCommand(() => { }) };
        TestWindow.Show(toggle, 300, 100);
        popup.IsOpen = true;
        Dispatcher.UIThread.RunJobs();

        inside.RaiseEvent(new ContextRequestedEventArgs { Source = inside });
        Dispatcher.UIThread.RunJobs();

        Assert.Null(toggle.ContextMenu);
    }

    [AvaloniaFact]
    public void Show_IconKeyAndCaption_PutsTheIconAtPaddingContentAndCentersTheCaptionInTheRest()
    {
        var toggle = new ToggleButtonCMiX { Content = "Play", Width = 200 };
        ContentIconLead.SetIconKey(toggle, "Play");
        ContentIconLead.SetIconKeyChecked(toggle, "Pause");
        TestWindow.Show(toggle, 300, 100);
        var icon = Icon(toggle);
        var padding = Tokens.Get<Thickness>("PaddingContent");
        var iconLeft = icon.TranslatePoint(new Point(0, 0), toggle)!.Value.X;
        var restLeft = icon.TranslatePoint(new Point(icon.Bounds.Width, 0), toggle)!.Value.X + Tokens.Get<double>("SpacingContent");

        Assert.True(icon.IsVisible);
        Assert.Equal("Play", icon.IconKey);
        Assert.Equal(padding.Left, iconLeft, 3);
        Assert.Equal((restLeft + toggle.Bounds.Width - padding.Right) / 2, CaptionCenter(toggle, "Play"), 3);
    }

    [AvaloniaFact]
    public void IsChecked_WithIconKeyChecked_ShowsPause()
    {
        var toggle = new ToggleButtonCMiX { Content = "Play", Width = 200 };
        ContentIconLead.SetIconKey(toggle, "Play");
        ContentIconLead.SetIconKeyChecked(toggle, "Pause");
        TestWindow.Show(toggle, 300, 100);

        toggle.IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Pause", Icon(toggle).IconKey);

        toggle.IsChecked = false;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Play", Icon(toggle).IconKey);
    }

    [AvaloniaFact]
    public void Show_NoIconKey_KeepsTheCaptionInTheMiddleOfTheWholeWidth()
    {
        var toggle = new ToggleButtonCMiX { Content = "Play", Width = 200 };
        TestWindow.Show(toggle, 300, 100);
        var caption = Caption(toggle, "Play");
        var padding = Tokens.Get<Thickness>("PaddingContent");
        var captionLeft = caption.TranslatePoint(new Point(0, 0), toggle)!.Value.X;

        Assert.DoesNotContain(toggle.GetVisualDescendants().OfType<AppIcon>(), i => i.IsVisible);
        Assert.Equal(toggle.Bounds.Width / 2, CaptionCenter(toggle, "Play"), 3);
        Assert.Equal((toggle.Bounds.Width - caption.Bounds.Width) / 2, captionLeft, 3);
        Assert.True(captionLeft > padding.Left);
    }

    [AvaloniaFact]
    public void Show_NoIconKeyAndALongCaption_ScalesTheCaptionDownToTheWidth()
    {
        var toggle = new ToggleButtonCMiX { Content = "A caption longer than the toggle", Width = 60 };
        TestWindow.Show(toggle, 300, 100);
        var box = Caption(toggle, "A caption longer than the toggle").GetVisualAncestors().OfType<Border>().First();
        var left = box.TranslatePoint(new Point(0, 0), toggle)!.Value.X;
        var right = box.TranslatePoint(new Point(box.Bounds.Width, 0), toggle)!.Value.X;

        Assert.Equal(0, left, 3);
        Assert.Equal(toggle.Bounds.Width, right, 3);
    }

    // ShownValue changes only the look. The stored state stays.

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    [InlineData(null)]
    public void ShownValue_SetThenNull_ChangesTheLookAndNotTheStoredState(bool? stored)
    {
        var toggle = new ToggleButtonCMiX { IsThreeState = true, IsChecked = stored };
        TestWindow.Show(toggle, 300, 100);
        var writes = 0;
        toggle.IsCheckedChanged += (_, _) => writes++;

        for (var round = 0; round < 2; round++)
        {
            foreach (var shown in new[] { true, false })
            {
                toggle.ShownValue = shown;
                AssertShows(toggle, shown);
                Assert.Equal(stored, toggle.IsChecked);
            }

            toggle.ShownValue = null;
            toggle.ShownValue = null;
            AssertShows(toggle, stored);
            Assert.Equal(stored, toggle.IsChecked);
        }

        Assert.Equal(0, writes);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void IsChecked_ChangedWhileAShownValueIsSet_ShowsTheShownValueUntilItIsNull(bool shown)
    {
        var toggle = new ToggleButtonCMiX { IsChecked = shown };
        TestWindow.Show(toggle, 300, 100);

        for (var round = 0; round < 2; round++)
        {
            toggle.IsChecked = shown;
            toggle.ShownValue = shown;

            toggle.IsChecked = !shown;
            AssertShows(toggle, shown);
            Assert.Equal(!shown, toggle.IsChecked);

            toggle.ShownValue = null;
            AssertShows(toggle, !shown);
            Assert.Equal(!shown, toggle.IsChecked);
        }
    }

    [AvaloniaFact]
    public void ShownValue_WithIconKeyChecked_ChangesTheIcon()
    {
        var toggle = new ToggleButtonCMiX { Content = "Play", Width = 200, IsChecked = false };
        ContentIconLead.SetIconKey(toggle, "Play");
        ContentIconLead.SetIconKeyChecked(toggle, "Pause");
        TestWindow.Show(toggle, 300, 100);

        for (var round = 0; round < 2; round++)
        {
            toggle.ShownValue = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Pause", Icon(toggle).IconKey);

            toggle.ShownValue = null;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Play", Icon(toggle).IconKey);
        }
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Input_WithAShownValue_TogglesTheStoredState(bool shown)
    {
        var toggle = new ToggleButtonCMiX { IsChecked = false, ShownValue = shown };
        var window = TestWindow.Show(toggle, 300, 100);

        PointerInput.Click(window, toggle, MouseButton.Left);
        Assert.True(toggle.IsChecked);
        AssertShows(toggle, shown);

        KeyInput.Press(toggle, Key.Enter);
        Assert.False(toggle.IsChecked);
        AssertShows(toggle, shown);
    }

    [AvaloniaFact]
    public void CopyValueText_WithAShownValue_IsTheStoredState()
    {
        var toggle = new ToggleButtonCMiX { IsChecked = false, ShownValue = true };

        Assert.Equal("False", ((IValueText)toggle).CopyValueText());
    }

    [AvaloniaFact]
    public void Reset_WithAShownValue_ResetsTheStoredStateAndKeepsTheShownValue()
    {
        var toggle = new ToggleButtonCMiX { IsChecked = true, ShownValue = true };
        toggle.ResetCommand = new RelayCommand(() => toggle.IsChecked = false);
        TestWindow.Show(toggle, 300, 100);

        MenuEntries.Click(ContextMenuRequest.Open(toggle)!.Items.OfType<MenuItem>().Single(i => Equals(i.Header, "Reset")));

        Assert.False(toggle.IsChecked);
        AssertShows(toggle, true);
    }

    private static void AssertShows(ToggleButtonCMiX toggle, bool? state)
    {
        Assert.Equal(state == true, toggle.Classes.Contains(":checked"));
        Assert.Equal(state == false, toggle.Classes.Contains(":unchecked"));
        Assert.Equal(state is null, toggle.Classes.Contains(":indeterminate"));
    }

    private static AppIcon Icon(Control button) =>
        button.GetVisualDescendants().OfType<AppIcon>().Single(i => i.Name == "PART_Icon");

    private static TextBlock Caption(Control button, string text) =>
        button.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == text);

    private static double CaptionCenter(Control button, string text)
    {
        var caption = Caption(button, text);
        return caption.TranslatePoint(new Point(caption.Bounds.Width / 2, 0), button)!.Value.X;
    }
}
