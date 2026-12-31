// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Xml.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Preview;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Popups.Frames;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Preview;

// The guides in the View popup of ToolbarPreview, in the main window.
public sealed class ToolbarPreviewGuidesTests : IDisposable
{
    private readonly TestWindows windows = new();
    private TreeMainScreen screen = null!;
    private PanelSide left = null!;
    private PanelSide right = null!;

    public void Dispose() => windows.Dispose();

    private void Show()
    {
        screen = TreeMainScreen.Show(windows, panel: PanelChoice.Preview);
        screen.Composition.SelectedOutput.Value = 2;
        TestServiceProviderFactory.ShowChoice(screen.Window, PanelChoice.Preview, PanelSidePosition.Right);
        screen.Window.Settle();
        left = TestServiceProviderFactory.PanelSideAt(screen.Window, PanelSidePosition.Left);
        right = TestServiceProviderFactory.PanelSideAt(screen.Window, PanelSidePosition.Right);
    }

    private static T Part<T>(Visual root, string name) where T : Control =>
        root.GetVisualDescendants().OfType<T>().Single(part => part.Name == name);

    private static ToggleButtonPopup ViewToggleOf(PanelSide panel) => Part<ToggleButtonPopup>(panel, "viewToggle");

    private static Control Open(PanelSide panel)
    {
        var toggle = ViewToggleOf(panel);
        PopupMouse.Click((Window)TopLevel.GetTopLevel(panel)!, toggle, MouseButton.Left);
        var popup = toggle.GetLogicalDescendants().OfType<Popup>().Single();
        Assert.True(popup.IsOpen);
        return popup.Child!;
    }

    private static void Close(PanelSide panel)
    {
        panel.GetVisualDescendants().OfType<ToolbarPreview>().Single().CloseView();
        ((Window)TopLevel.GetTopLevel(panel)!).Settle();
        Assert.False(ViewToggleOf(panel).GetLogicalDescendants().OfType<Popup>().Single().IsOpen);
    }

    private static ListBox ListOf(Control content) => Part<ListBox>(content, "guideList");

    private static void Click(Control content, PreviewGuide guide) =>
        PopupMouse.ClickEntry(ListOf(content).ContainerFromIndex((int)guide)!);

    private static void Pick(Control content, string list, int index) =>
        PopupMouse.ClickEntry(Part<ListBoxCaptioned>(content, list).GetVisualDescendants().OfType<ListBoxItem>().ElementAt(index));

    private static PreviewGuide[] SelectedIn(Control content) =>
        ListOf(content).GetVisualDescendants().OfType<ListBoxItem>().Where(item => item.IsSelected).Select(item => (PreviewGuide)item.DataContext!).ToArray();

    private static void AssertOn(PanelSide panel, Control content, params PreviewGuide[] guides)
    {
        Assert.Equal(guides, panel.PreviewViewSettings.Guides.Shown.Order());
        Assert.Equal(guides, SelectedIn(content));
    }

    [AvaloniaFact]
    public void Guide_ClickedTwoTimes_IsOnThenOff()
    {
        Show();
        var content = Open(right);
        AssertOn(right, content);

        foreach (var guide in Enum.GetValues<PreviewGuide>())
        {
            Click(content, guide);
            AssertOn(right, content, guide);
            Click(content, guide);
            AssertOn(right, content);
        }
    }

    [AvaloniaFact]
    public void Guides_TwoClicked_AreOnTogether()
    {
        Show();
        var content = Open(right);

        Click(content, PreviewGuide.Thirds);
        Click(content, PreviewGuide.Diagonals);
        AssertOn(right, content, PreviewGuide.Thirds, PreviewGuide.Diagonals);

        Click(content, PreviewGuide.Thirds);
        AssertOn(right, content, PreviewGuide.Diagonals);
    }

    [AvaloniaFact]
    public void Guide_ARightClick_ChangesNothing()
    {
        Show();
        var content = Open(right);
        Click(content, PreviewGuide.Thirds);
        Click(content, PreviewGuide.Center);

        PopupMouse.Click(screen.Window, ListOf(content).ContainerFromIndex((int)PreviewGuide.Radial)!, MouseButton.Right);

        AssertOn(right, content, PreviewGuide.Center, PreviewGuide.Thirds);
    }

    [AvaloniaTheory]
    [InlineData(RawInputModifiers.Shift, new[] { PreviewGuide.Center, PreviewGuide.Radial })]
    [InlineData(RawInputModifiers.Control, new[] { PreviewGuide.Center, PreviewGuide.Thirds, PreviewGuide.Radial })]
    public void Guide_AClickWithAModifier_KeepsTheOtherGuides(RawInputModifiers modifier, PreviewGuide[] expected)
    {
        Show();
        var content = Open(right);
        Click(content, PreviewGuide.Center);
        Click(content, PreviewGuide.Radial);

        var point = PopupMouse.PointOf(screen.Window, ListOf(content).ContainerFromIndex((int)PreviewGuide.Thirds)!);
        TreeDragMouse.Render(screen.Window);
        screen.Window.MouseMove(point, modifier);
        screen.Window.MouseDown(point, MouseButton.Left, modifier);
        screen.Window.MouseUp(point, MouseButton.Left, modifier);
        screen.Window.Settle();

        AssertOn(right, content, expected);
    }

    [AvaloniaFact]
    public void Guides_AfterThePopupClosesAndOpens_StayOnAndSelected()
    {
        Show();
        var content = Open(right);
        Click(content, PreviewGuide.GoldenRatio);
        Click(content, PreviewGuide.Grid);

        for (var round = 0; round < 2; round++)
        {
            Close(right);
            Assert.Equal([PreviewGuide.GoldenRatio, PreviewGuide.Grid], right.PreviewViewSettings.Guides.Shown);
            content = Open(right);
            AssertOn(right, content, PreviewGuide.GoldenRatio, PreviewGuide.Grid);
        }

        Click(content, PreviewGuide.Grid);
        AssertOn(right, content, PreviewGuide.GoldenRatio);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Guides_AfterThePanelLeavesAndComesBack_StayOnAndSelected(bool isOpen)
    {
        Show();
        var side = new PanelSide { Context = screen.ViewModel, Choice = PanelChoice.Preview };
        var window = windows.Add(new Window { Content = side, Width = 442, Height = 500 });
        window.Show();
        window.Settle();
        var content = Open(side);
        Click(content, PreviewGuide.GoldenRatio);
        Click(content, PreviewGuide.Grid);

        for (var round = 0; round < 2; round++)
        {
            if (!isOpen)
                Close(side);
            window.Content = null;
            window.Settle();
            Assert.Equal([PreviewGuide.GoldenRatio, PreviewGuide.Grid], side.PreviewViewSettings.Guides.Shown);

            window.Content = side;
            window.Settle();
            AssertOn(side, Open(side), PreviewGuide.GoldenRatio, PreviewGuide.Grid);
        }
    }

    [AvaloniaFact]
    public void Guides_AfterTheChoiceChangesAndComesBack_StayOnAndSelected()
    {
        Show();
        var content = Open(right);
        Click(content, PreviewGuide.GoldenRatio);
        Click(content, PreviewGuide.Grid);
        Close(right);

        TestServiceProviderFactory.ShowChoice(screen.Window, PanelChoice.Log, PanelSidePosition.Right);
        screen.Window.Settle();
        Assert.Equal([PreviewGuide.GoldenRatio, PreviewGuide.Grid], right.PreviewViewSettings.Guides.Shown);

        TestServiceProviderFactory.ShowChoice(screen.Window, PanelChoice.Preview, PanelSidePosition.Right);
        screen.Window.Settle();
        AssertOn(right, Open(right), PreviewGuide.GoldenRatio, PreviewGuide.Grid);
    }

    [AvaloniaFact]
    public void Guides_AfterTheSourceChanges_StayOnAndSelected()
    {
        Show();
        var content = Open(right);
        Click(content, PreviewGuide.GoldenRatio);
        Click(content, PreviewGuide.Grid);

        foreach (var source in new[] { "Output 2", null })
        {
            right.Source = source;
            screen.Window.Settle();
            AssertOn(right, content, PreviewGuide.GoldenRatio, PreviewGuide.Grid);
        }
    }

    [AvaloniaFact]
    public void Options_OfAGuide_ShowOnlyWhileItIsOn()
    {
        Show();
        var content = Open(right);

        for (var round = 0; round < 2; round++)
        {
            AssertShown();
            Click(content, PreviewGuide.Grid);
            AssertShown("gridCellsList", "gridGapList");
            Click(content, PreviewGuide.Radial);
            AssertShown("gridCellsList", "gridGapList", "radialPartsList");
            right.PreviewViewSettings.Guides.IsHidden = true;
            screen.Window.Settle();
            AssertShown("gridCellsList", "gridGapList", "radialPartsList");
            Click(content, PreviewGuide.Grid);
            AssertShown("radialPartsList");
            Click(content, PreviewGuide.Radial);
        }

        void AssertShown(params string[] names) =>
            Assert.Equal(names, content.GetVisualDescendants().OfType<ListBoxCaptioned>().Skip(1).Where(list => list.IsVisible).Select(list => list.Name));
    }

    [AvaloniaFact]
    public void Options_EachValue_ReachesTheSettings()
    {
        Show();
        var guides = right.PreviewViewSettings.Guides;
        var content = Open(right);
        Click(content, PreviewGuide.Grid);
        Click(content, PreviewGuide.Radial);

        AssertEach("gridCellsList", [8, 32, 16], [0, 2, 1], () => guides.GridCells);
        AssertEach("gridGapList", [PreviewGridGap.Small, PreviewGridGap.Large, PreviewGridGap.None], [1, 2, 0], () => guides.GridGap);
        AssertEach("radialPartsList", [4, 5, 8, 12, 6], [0, 1, 3, 4, 2], () => guides.RadialParts);

        void AssertEach(string list, object[] values, int[] places, Func<object> read)
        {
            foreach (var (value, place) in values.Zip(places))
            {
                Pick(content, list, place);
                Assert.Equal(value, read());
                Assert.Equal(value, Part<ListBox>(Part<ListBoxCaptioned>(content, list), "innerListBox").SelectedItem);
            }
        }
    }

    [AvaloniaFact]
    public void Eye_HidesThenAPick_ShowsTheGuidesAgain()
    {
        Show();
        var guides = right.PreviewViewSettings.Guides;
        var content = Open(right);
        var eye = Part<ToggleButton>(content, "guidesEye");
        var list = ListOf(content);
        Click(content, PreviewGuide.Thirds);

        foreach (var guide in new[] { PreviewGuide.Grid, PreviewGuide.Center })
        {
            PopupMouse.ClickEntry(eye);
            Assert.True(guides.IsHidden);
            Assert.True(eye.IsChecked);
            Assert.Equal(0.5, list.Opacity);

            Click(content, guide);
            Assert.False(guides.IsHidden);
            Assert.False(eye.IsChecked);
            Assert.Equal(1, list.Opacity);
        }

        PopupMouse.ClickEntry(eye);
        PopupMouse.ClickEntry(eye);
        Assert.False(guides.IsHidden);
        AssertOn(right, content, PreviewGuide.Center, PreviewGuide.Thirds, PreviewGuide.Grid);
    }

    [AvaloniaFact]
    public void Guides_OfTwoPanels_AreApart()
    {
        Show();
        Click(Open(left), PreviewGuide.Thirds);
        Close(left);
        var content = Open(right);
        AssertOn(right, content);
        Click(content, PreviewGuide.Radial);
        Pick(content, "radialPartsList", 0);
        PopupMouse.ClickEntry(Part<ToggleButton>(content, "guidesEye"));
        Close(right);

        AssertOn(left, Open(left), PreviewGuide.Thirds);
        Assert.False(left.PreviewViewSettings.Guides.IsHidden);
        Assert.Equal(6, left.PreviewViewSettings.Guides.RadialParts);
        Assert.Equal([PreviewGuide.Radial], right.PreviewViewSettings.Guides.Shown);
    }

    [AvaloniaTheory]
    [InlineData(null)]
    [InlineData("Texts.zh-Hans.resx")]
    [InlineData("Texts.tr.resx")]
    public void View_InEachLanguage_ShowsItsTextsWholeInsideTheWindow(string? wordsFile)
    {
        var words = wordsFile is null ? [] : WordsOf(wordsFile);
        // The main window sets the words of its own language when it shows.
        Show();
        LanguageScope.Run(words, () =>
        {
            var content = Open(right);
            Click(content, PreviewGuide.Grid);
            Click(content, PreviewGuide.Radial);

            var shown = content.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible).Select(text => text.Text).ToList();
            foreach (var name in new[] { "Guides", "Dynamic Symmetry", "Grid Cells", "Grid Gap", "Small", "Radial Parts" })
                Assert.Contains(words.GetValueOrDefault(name, name), shown);

            var failures = content.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible).Select(FaultOf).Where(fault => fault is not null);
            Assert.Empty(failures);
            Assert.Equal(8, content.GetVisualDescendants().OfType<ContentIconName>().Count());

            var surface = content.GetVisualDescendants().OfType<PopupSurface>().Single();
            var place = new Rect(screen.Window.PointToClient(surface.PointToScreen(default)), surface.Bounds.Size);
            Assert.True(new Rect(screen.Window.Bounds.Size).Contains(place), $"The popup {place} leaves the window {screen.Window.Bounds.Size}.");
        });
    }

    // The place of the text, cut by each box around it.
    private static string? FaultOf(TextBlock text)
    {
        var needed = text.TextLayout.WidthIncludingTrailingWhitespace;
        var start = (text.Bounds.Width - text.Padding.Left - text.Padding.Right - needed) / 2;
        if (text.TextLayout.TextLines.Any(line => line.HasCollapsed) || start < -0.5)
            return $"{text.Text} needs {needed} of {text.Bounds.Width}.";

        foreach (var box in text.GetVisualAncestors().OfType<Control>().TakeWhile(box => box is not PopupSurface))
        {
            var left = text.TranslatePoint(new Point(text.Padding.Left, 0), box)!.Value.X;
            if (left < -0.5 || left + needed > box.Bounds.Width + 0.5)
                return $"{text.Text} at {left} with {needed} leaves {box.GetType().Name} of {box.Bounds.Width}.";
        }

        return null;
    }

    private static Dictionary<string, string> WordsOf(string file) =>
        XDocument.Load(Path.Combine(SourceTree.Root(), "CMiX.Studio.Avalonia", "Language", file)).Root!.Elements("data")
            .ToDictionary(data => data.Attribute("name")!.Value, data => data.Element("value")!.Value);
}
