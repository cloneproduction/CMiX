using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Prefabs;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Positioning;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Prefabs;

public class SelectorPrefabLookTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public void Show_TheClearButton_IsRoundedOnTheRightOnly()
    {
        var outliner = new SelectorPrefab();
        windows.Add(new Window { Content = outliner, Width = 400, Height = 100 }).Show();
        Dispatcher.UIThread.RunJobs();

        var clear = outliner.GetVisualDescendants().OfType<Button>().Single(button => button.Name == "deleteItemButton");

        Assert.Equal(ControlPosition.Right, PositionedControl.GetPosition(clear));
    }

    [AvaloniaFact]
    public void Show_APrefabSelected_JoinsTheDropDownTheNameAndRemoveInOneStitchedRow()
    {
        var compositions = TestServiceProviderFactory.Create().GetRequiredService<PrefabManager>();
        compositions.Edits.AddItem(typeof(Composition));
        var outliner = new SelectorPrefab { DataContext = compositions, ItemsSource = compositions.ManagerData.Items };
        windows.Add(new Window { Content = outliner, Width = 400, Height = 100 }).Show();
        Dispatcher.UIThread.RunJobs();

        var row = outliner.GetVisualDescendants().OfType<DockPanelPositioned>().Single();
        var comboBox = outliner.GetVisualDescendants().OfType<ComboBox>().Single(box => box.Name == "comboBox");
        var clear = outliner.GetVisualDescendants().OfType<Button>().Single(button => button.Name == "deleteItemButton");
        var name = row.Children.OfType<Panel>().Single();

        Assert.Same(row, comboBox.Parent);
        Assert.Same(row, clear.Parent);
        Assert.True(clear.IsVisible);
        Assert.True(PositionedControl.GetStitched(clear));
        Assert.Equal(ControlPosition.Left, PositionedControl.GetPosition(comboBox));
        Assert.Equal(ControlPosition.Right, PositionedControl.GetPosition(clear));
        Assert.Equal(-Line.Top, row.HorizontalSpacing);
        Assert.Equal(comboBox.Bounds.Right - Line.Top, name.Bounds.Left);
        Assert.Equal(name.Bounds.Right - Line.Top, clear.Bounds.Left);
    }

    private static Thickness Line => (Thickness)Application.Current!.FindResource("OutlineThickness")!;

    [AvaloniaFact]
    public void Open_TheList_JoinsItUnderTheRowAtItsLeftEdgeAndAtLeastTheDropDownWidth()
    {
        var compositions = CompositionsWithOne();
        var outliner = new SelectorPrefab { DataContext = compositions, ItemsSource = compositions.ManagerData.Items, Margin = new Thickness(100, 100, 0, 0) };
        windows.Add(new Window { Content = outliner, Width = 600, Height = 600 }).Show();
        Dispatcher.UIThread.RunJobs();
        var comboBox = outliner.GetVisualDescendants().OfType<ComboBox>().Single(box => box.Name == "comboBox");

        comboBox.IsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();

        var popup = comboBox.GetVisualDescendants().OfType<Popup>().Single();
        var card = popup.Child!.GetVisualDescendants().OfType<Border>().First(border => border.Name == "PART_Surface");
        var box = comboBox.PointToScreen(default);
        var at = card.PointToScreen(default);
        Assert.Equal(box.X, at.X);
        Assert.Equal(box.Y + comboBox.Bounds.Height + (double)Application.Current!.FindResource("SpacingStitched")!, at.Y);
        Assert.True(card.Bounds.Width >= (double)Application.Current!.FindResource("ComboBoxDropDownWidth")!, $"The list is {card.Bounds.Width} wide.");
    }

    private static PrefabManager CompositionsWithOne()
    {
        var compositions = TestServiceProviderFactory.Create().GetRequiredService<PrefabManager>();
        compositions.Edits.AddItem(typeof(Composition));
        return compositions;
    }

    private SelectorPrefab ShowSelector(PrefabManager compositions, Control addContent)
    {
        var outliner = new SelectorPrefab { DataContext = compositions, ItemsSource = compositions.ManagerData.Items, AddContent = addContent };
        windows.Add(new Window { Content = outliner, Width = 400, Height = 100 }).Show();
        Dispatcher.UIThread.RunJobs();
        return outliner;
    }

    [AvaloniaFact]
    public void Show_NothingSelected_GivesTheAddContentTheRightEndOfTheRow()
    {
        var add = new Button { Content = "New Control Texture" };
        var compositions = CompositionsWithOne();
        compositions.ClearSelection();
        var outliner = ShowSelector(compositions, add);

        var comboBox = outliner.GetVisualDescendants().OfType<ComboBox>().Single(box => box.Name == "comboBox");
        var border = add.GetVisualDescendants().OfType<Border>().Single(part => part.Name == "border");

        Assert.Null(((PrefabManager)outliner.DataContext!).SelectedItem);
        Assert.Equal(ControlPosition.Left, PositionedControl.GetPosition(comboBox));
        Assert.Equal(ControlPosition.Right, PositionedControl.GetPosition(add));
        Assert.Equal(Line, border.BorderThickness);
    }

    private static BorderPositioned NameFrame(SelectorPrefab outliner)
    {
        var name = outliner.GetVisualDescendants().OfType<TextBoxEditable>().Single(box => box.Name == "nameBox");
        return name.GetVisualDescendants().OfType<BorderPositioned>().Single(part => part.Name == "frame");
    }

    private static Color ColorOf(IBrush? brush) => ((ISolidColorBrush)brush!).Color;

    private static Color Token(string key) => ((ISolidColorBrush)Application.Current!.FindResource(key)!).Color;

    [AvaloniaFact]
    public void Show_APrefabSelected_TheNameBoxHasTheFrameOfAnInput()
    {
        var outliner = ShowSelector(CompositionsWithOne(), new Button { Content = "New Control Texture" });

        var name = outliner.GetVisualDescendants().OfType<TextBoxEditable>().Single(box => box.Name == "nameBox");
        var frame = NameFrame(outliner);

        Assert.True(name.IsVisible);
        Assert.Same(Application.Current!.FindResource("BorderInput"), frame.Theme);
        Assert.Equal(ControlPosition.None, PositionedControl.GetPosition(frame));
        Assert.Equal(Line, frame.BorderThickness);
        Assert.Equal(Token("SurfaceInputBrush"), ColorOf(frame.Background));
        Assert.Equal(Token("OutlineInputBrush"), ColorOf(frame.BorderBrush));
    }

    [AvaloniaFact]
    public void Show_APrefabSelectedUnderThePointer_TheNameBoxHasTheHoverFillAndOutline()
    {
        var outliner = ShowSelector(CompositionsWithOne(), new Button { Content = "New Control Texture" });
        var frame = NameFrame(outliner);

        ((IPseudoClasses)frame.Classes).Set(":pointerover", true);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(Token("SurfaceInputHoverBrush"), ColorOf(frame.Background));
        Assert.Equal(Token("OutlineInputHoverBrush"), ColorOf(frame.BorderBrush));
    }

    [AvaloniaFact]
    public void Edit_TheNameOfAPrefab_GivesTheNameBoxThePressedFill()
    {
        var outliner = ShowSelector(CompositionsWithOne(), new Button { Content = "New Control Texture" });
        var name = outliner.GetVisualDescendants().OfType<TextBoxEditable>().Single(box => box.Name == "nameBox");
        var frame = NameFrame(outliner);

        name.SetCurrentValue(TextBoxEditable.IsEditingProperty, true);
        Dispatcher.UIThread.RunJobs();

        Assert.Contains("pressed", frame.Classes);
        Assert.Equal(Token("SurfaceInputPressedBrush"), ColorOf(frame.Background));
    }

    [AvaloniaFact]
    public void Show_APrefabSelected_TheNameHasTheForegroundColor()
    {
        var outliner = ShowSelector(CompositionsWithOne(), new Button { Content = "New Control Texture" });

        var name = outliner.GetVisualDescendants().OfType<TextBoxEditable>().Single(box => box.Name == "nameBox");
        var text = name.GetVisualDescendants().OfType<TextBlockHighlighted>().Single(block => block.Name == "textDisplay");

        Assert.Same(Application.Current!.FindResource("ForegroundBrush"), text.Foreground);
    }

    private static object? TipOfTheName(SelectorPrefab outliner) =>
        ToolTip.GetTip(outliner.GetVisualDescendants().OfType<TextBoxEditable>().Single(box => box.Name == "nameBox"));

    [AvaloniaFact]
    public void Show_APrefabSelected_TheTooltipHasTheTitleNameAndTheWholeName()
    {
        const string name = "A very long name of a composition that never fits in the row of a selector of this width";
        var compositions = CompositionsWithOne();
        var outliner = ShowSelector(compositions, new Button());

        ((Composition)compositions.SelectedItem!).Name.Value = name;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(new TipContent("Name", Description: name), TipOfTheName(outliner));
    }

    // The name of the user is also a word of CMiX.
    [AvaloniaFact]
    public void Language_ChangedTwoTimes_TranslatesTheTitleOfTheTooltipAndKeepsTheName()
    {
        var compositions = CompositionsWithOne();
        var outliner = ShowSelector(compositions, new Button());
        ((Composition)compositions.SelectedItem!).Name.Value = "Light";

        LanguageScope.ChangeTwoTimes(
            () => Assert.Equal(new TipContent("名称", Description: "Light"), TipOfTheName(outliner)),
            () => Assert.Equal(new TipContent("Name", Description: "Light"), TipOfTheName(outliner)));
    }

    [AvaloniaFact]
    public void ClearSelection_AfterASelection_TakesTheTooltipAway()
    {
        var compositions = CompositionsWithOne();
        var outliner = ShowSelector(compositions, new Button());
        Assert.NotNull(TipOfTheName(outliner));

        compositions.ClearSelection();
        Dispatcher.UIThread.RunJobs();

        Assert.Null(TipOfTheName(outliner));
    }
}
