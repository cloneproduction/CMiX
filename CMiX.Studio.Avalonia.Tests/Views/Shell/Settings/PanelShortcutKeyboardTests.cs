// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Settings;
using CMiX.UI.Positioning;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Settings;

// The drawn keyboard, on the real shortcut map and table.
public class PanelShortcutKeyboardTests : IDisposable
{
    private static readonly IReadOnlyList<KeyModifiers> EverySetOfModifiers =
        Enumerable.Range(0, 8).Select(bits => (KeyModifiers)bits).ToList();

    private readonly TempFolder temp = TempFolder.PathOnly("shortcuts");
    private readonly TestWindows windows = new();
    private readonly FakeKeyboardLanguage language = new();
    private readonly ShortcutMap map;
    private readonly ShortcutKeyboard keyboard;

    public PanelShortcutKeyboardTests()
    {
        map = new ShortcutMap(temp.PathOf(ShortcutMap.FileName));
        keyboard = new ShortcutTable(map, LanguageScope.WatcherOf(new InterfaceState()), language).Keyboard;
    }

    public void Dispose()
    {
        windows.Dispose();
        temp.Dispose();
    }

    private PanelShortcutKeyboard Show(double width, double height)
    {
        var view = new PanelShortcutKeyboard { DataContext = keyboard };
        windows.Add(new Window { Content = view, Width = width, Height = height }).Show();
        TestServiceProviderFactory.Pump();
        return view;
    }

    // The size where the drawing is not scaled.
    private PanelShortcutKeyboard ShowUnscaled() => Show(945, 284);

    private static List<Button> ButtonsOf(Control view) => view.GetVisualDescendants().OfType<Button>().ToList();

    private static Button ButtonOf(Control view, Key key) =>
        ButtonsOf(view).Single(button => ((ShortcutKey)button.DataContext!).Key.Key == key);

    private static Rect PlaceOf(Control view, Visual part) =>
        new Rect(part.Bounds.Size).TransformToAABB(part.TransformToVisual(view)!.Value);

    private static Color Brush(string role) => ((ISolidColorBrush)Application.Current!.FindResource(role + "Brush")!).Color;

    private static Color SurfaceOf(Button button) =>
        ((ISolidColorBrush)button.GetVisualDescendants().OfType<BorderPositioned>().Single().Background!).Color;

    private static Color OutlineOf(Button button) =>
        ((ISolidColorBrush)button.GetVisualDescendants().OfType<BorderPositioned>().Single().BorderBrush!).Color;

    private static Color ColorOf(TextBlock text) => ((ISolidColorBrush)text.Foreground!).Color;

    private static TextBlock TextOf(Button button, string text) =>
        button.GetVisualDescendants().OfType<TextBlock>().Single(block => block.IsEffectivelyVisible && block.Text == text);

    private static void Click(Button button)
    {
        var window = TopLevel.GetTopLevel(button)!;
        var center = button.TranslatePoint(new Point(button.Bounds.Width / 2, button.Bounds.Height / 2), window)!.Value;
        window.MouseMove(center);
        window.MouseDown(center, MouseButton.Left);
        window.MouseUp(center, MouseButton.Left);
        TestServiceProviderFactory.Pump();
    }

    [AvaloniaFact]
    public void Show_TheKeyboard_PutsEachKeyAtItsPlace()
    {
        var view = ShowUnscaled();

        // A letter key is 48, a function key is 24 high, and the gap is 4.
        Assert.Equal(new Rect(0, 0, 48, 24), PlaceOf(view, ButtonOf(view, Key.Escape)));
        Assert.Equal(new Rect(78, 80, 48, 48), PlaceOf(view, ButtonOf(view, Key.Q)));
        Assert.Equal(new Rect(208, 236, 321, 48), PlaceOf(view, ButtonOf(view, Key.Space)));
        Assert.Equal(new Rect(845, 184, 48, 48), PlaceOf(view, ButtonOf(view, Key.Up)));
    }

    [AvaloniaFact]
    public void Show_AGermanKeyboard_HasAnEnterOfTwoRows()
    {
        language.PickGerman();
        keyboard.FollowLanguage();

        var view = ShowUnscaled();

        Assert.Equal(new Rect(715, 80, 61, 100), PlaceOf(view, ButtonOf(view, Key.Enter)));
        Assert.Equal(new Rect(338, 80, 48, 48), PlaceOf(view, ButtonOf(view, Key.Z)));
    }

    [AvaloniaFact]
    public void Show_InANarrowWindow_ShowsAllOfTheKeyboard()
    {
        var view = Show(500, 600);

        Assert.All(ButtonsOf(view), button => Assert.True(PlaceOf(view, button).Right <= 500.5, $"{button.DataContext} ends at {PlaceOf(view, button).Right}."));
        Assert.True(PlaceOf(view, ButtonOf(view, Key.Right)).Right > 450);
    }

    [AvaloniaFact]
    public void Show_EveryPlaceAndModifierInEnglish_CutsNoText() => AssertNoTextIsCut();

    [AvaloniaFact]
    public void Show_EveryPlaceAndModifierInChinese_CutsNoText() => LanguageScope.RunInChinese(AssertNoTextIsCut);

    private void AssertNoTextIsCut()
    {
        var view = ShowUnscaled();
        var cut = new List<string>();
        var names = 0;
        foreach (var place in keyboard.Places)
        {
            keyboard.Place = place;
            foreach (var modifiers in EverySetOfModifiers)
            {
                keyboard.HeldModifiers = modifiers;
                TestServiceProviderFactory.Pump();
                foreach (var text in view.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible && !string.IsNullOrEmpty(text.Text)))
                {
                    names += text.Classes.Contains("name") ? 1 : 0;
                    var isCut = text.TextLayout.TextLines.Any(line => line.HasCollapsed)
                        || text.TextLayout.Height > text.Bounds.Height + 0.5
                        || text.TextLayout.WidthIncludingTrailingWhitespace > text.Bounds.Width + 0.5;
                    if (isCut)
                        cut.Add($"{place.Name} {keyboard.HeldModifiers}: {text.Text} on {((ShortcutKey?)text.FindAncestorOfType<Button>()!.DataContext)!.Key.Text}");
                }
            }
        }

        Assert.True(names > 40, $"The keys showed only {names} names.");
        Assert.True(cut.Count == 0, string.Join(Environment.NewLine, cut));
    }

    // The view makes the keys one time. A new hold changes only their values.
    [AvaloniaFact]
    public void HeldModifiers_Changed_KeepsTheSameButtons()
    {
        var view = ShowUnscaled();
        var before = ButtonsOf(view);

        keyboard.HeldModifiers = KeyModifiers.Shift;
        TestServiceProviderFactory.Pump();

        Assert.Equal(before, ButtonsOf(view));
    }

    [AvaloniaTheory]
    [InlineData(1600, 300)]
    [InlineData(1600, 900)]
    public void Show_InAWideWindow_IsInTheMiddle(double width, double height)
    {
        var view = Show(width, height);

        var left = PlaceOf(view, ButtonOf(view, Key.LeftCtrl)).Left;
        var right = PlaceOf(view, ButtonOf(view, Key.Right)).Right;

        Assert.Equal(left, width - right, 1.0);
        Assert.Equal(Math.Min(width / 945, height / 284), PlaceOf(view, ButtonOf(view, Key.Q)).Height / 48, 0.01);
    }

    [AvaloniaFact]
    public void Show_EachState_HasTheLookOfAControl()
    {
        var view = ShowUnscaled();
        keyboard.HeldModifiers = KeyModifiers.Control;
        keyboard.Press(Key.S);
        TestServiceProviderFactory.Pump();

        // Search does something now, Expand needs other modifiers, P has no shortcut.
        Assert.Equal(Brush("SurfaceOn"), SurfaceOf(ButtonOf(view, Key.F)));
        Assert.Equal(Brush("SurfaceRaised"), SurfaceOf(ButtonOf(view, Key.E)));
        Assert.Equal(1, ButtonOf(view, Key.E).Opacity);
        Assert.Equal((double)Application.Current!.FindResource("OpacityDisabled")!, ButtonOf(view, Key.P).Opacity);
        Assert.Equal(1, ButtonOf(view, Key.LeftShift).Opacity);

        Assert.Equal(new[] { Key.LeftCtrl, Key.RightCtrl, Key.S }.Order(),
            ButtonsOf(view).Where(button => OutlineOf(button) == Brush("OutlineActive")).Select(button => ((ShortcutKey)button.DataContext!).Key.Key).Order());
    }

    [AvaloniaFact]
    public void Click_AModifierKeyTwoTimes_GivesItTheOutlineAndTakesItAway()
    {
        var view = ShowUnscaled();
        var button = ButtonOf(view, Key.LeftCtrl);

        Click(button);
        Assert.Equal(Brush("OutlineActive"), OutlineOf(button));
        Assert.Equal(Brush("ActiveForeground"), ColorOf(TextOf(button, "Ctrl")));
        Assert.False(button.IsFocused);

        Click(button);
        Assert.Equal(global::Avalonia.Media.Colors.Transparent, OutlineOf(button));
        Assert.Equal(Brush("TextMuted"), ColorOf(TextOf(button, "Ctrl")));
    }

    [AvaloniaFact]
    public void Point_AKeyThenAnotherPlace_LightsItsLinesAndPutsThemOut()
    {
        var view = ShowUnscaled();
        var window = TopLevel.GetTopLevel(view)!;

        window.MouseMove(PlaceOf(view, ButtonOf(view, Key.E)).Center);
        Assert.Equal(Key.E, keyboard.PointedKey);

        window.MouseMove(PlaceOf(view, ButtonOf(view, Key.H)).Center);
        Assert.Equal(Key.H, keyboard.PointedKey);

        window.MouseMove(new Point(2, 40));
        window.MouseMove(new Point(60, 10));
        Assert.Null(keyboard.PointedKey);
    }

    [AvaloniaFact]
    public void Show_AKeyWithMoreShortcuts_HasTheDot()
    {
        var view = ShowUnscaled();

        Assert.NotNull(TextOf(ButtonOf(view, Key.E), "•"));
        Assert.DoesNotContain("•", VisibleTexts.Of(ButtonOf(view, Key.W)));
        Assert.DoesNotContain("•", VisibleTexts.Of(ButtonOf(view, Key.P)));
    }

    // A function key has half the height, and it still has two lines.
    [AvaloniaFact]
    public void Show_AFunctionKeyWithTwoShortcuts_HasRoomForTheNameAndTheDot()
    {
        map.Set("List.Rename", new KeyGesture(Key.F2));
        map.Set("List.Remove", new KeyGesture(Key.F2, KeyModifiers.Shift));

        var view = ShowUnscaled();

        var button = ButtonOf(view, Key.F2);
        var name = TextOf(button, "Rename");
        Assert.True(PlaceOf(button, name).Bottom <= 24.5, $"The name is at {PlaceOf(button, name)}.");
        Assert.True(name.TextLayout.Height <= name.Bounds.Height + 0.5);
        Assert.True(PlaceOf(button, TextOf(button, "•")).Bottom <= PlaceOf(button, name).Top + 0.5);
    }

    [AvaloniaFact]
    public void Show_AConflict_ShowsTheMarkOnTheKey()
    {
        var view = ShowUnscaled();
        List<Key> Marked() => ButtonsOf(view).Where(button => VisibleTexts.Of(button).Contains("!")).Select(button => ((ShortcutKey)button.DataContext!).Key.Key).ToList();
        Assert.Empty(Marked());

        map.Set("List.Rename", new KeyGesture(Key.Delete));
        TestServiceProviderFactory.Pump();

        Assert.Equal([Key.Delete], Marked());
        Assert.Equal(Brush("StatusDanger"), ColorOf(TextOf(ButtonOf(view, Key.Delete), "!")));
    }

    // The tooltip has the size and the line height of every tooltip, so its lines do not cover each other.
    [AvaloniaFact]
    public void Open_TheTooltipOfAKey_HasTheTextOfATooltip()
    {
        var view = ShowUnscaled();
        var button = ButtonOf(view, Key.E);

        ToolTip.SetIsOpen(button, true);
        TestServiceProviderFactory.Pump();

        // The tooltip control is an internal value of the control, so the test reads it by its property.
        var property = (AvaloniaProperty)typeof(ToolTip).GetField("ToolTipProperty",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)!.GetValue(null)!;
        var tip = (ToolTip)button.GetValue(property)!;
        var text = tip.GetVisualDescendants().OfType<TextBlock>().First(block => block.Text?.Contains("Expand") == true);
        Assert.Equal((double)Application.Current!.FindResource("FontSizeMD")!, text.FontSize);
        Assert.True(double.IsNaN(text.LineHeight), $"The line height is {text.LineHeight}.");
        ToolTip.SetIsOpen(button, false);
    }
}
