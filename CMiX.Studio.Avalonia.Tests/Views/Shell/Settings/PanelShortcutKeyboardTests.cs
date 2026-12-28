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
using CMiX.UI.ColorMath;
using CMiX.UI.Positioning;
using Xunit;
using Ellipse = Avalonia.Controls.Shapes.Ellipse;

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

    private PanelShortcutKeyboard Show(double width)
    {
        var view = new PanelShortcutKeyboard { DataContext = keyboard };
        windows.Add(new Window { Content = view, Width = width, Height = 600 }).Show();
        TestServiceProviderFactory.Pump();
        return view;
    }

    private PanelShortcutKeyboard ShowWide() => Show(1100);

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

    private static List<string> MarksOf(Button button) =>
        button.GetVisualDescendants().OfType<StackPanel>()
            .Where(mark => mark.DataContext is ShortcutMark)
            .Select(mark => string.Concat(VisibleTexts.Of(mark)))
            .ToList();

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
        var view = ShowWide();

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

        var view = ShowWide();

        Assert.Equal(new Rect(715, 80, 61, 100), PlaceOf(view, ButtonOf(view, Key.Enter)));
        Assert.Equal(new Rect(338, 80, 48, 48), PlaceOf(view, ButtonOf(view, Key.Z)));
    }

    [AvaloniaFact]
    public void Show_InANarrowWindow_ShowsAllOfTheKeyboard()
    {
        var view = Show(500);

        Assert.All(ButtonsOf(view), button => Assert.True(PlaceOf(view, button).Right <= 500.5, $"{button.DataContext} ends at {PlaceOf(view, button).Right}."));
        Assert.True(PlaceOf(view, ButtonOf(view, Key.Right)).Right > 450);
    }

    [AvaloniaFact]
    public void Show_EveryPlaceAndModifierInEnglish_CutsNoText() => AssertNoTextIsCut();

    [AvaloniaFact]
    public void Show_EveryPlaceAndModifierInChinese_CutsNoText() => LanguageScope.RunInChinese(AssertNoTextIsCut);

    private void AssertNoTextIsCut()
    {
        var view = ShowWide();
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

    [AvaloniaFact]
    public void Show_EachState_HasItsSurface()
    {
        var view = ShowWide();
        keyboard.HeldModifiers = KeyModifiers.Control;
        TestServiceProviderFactory.Pump();

        Assert.Equal(Brush("AccentMuted"), SurfaceOf(ButtonOf(view, Key.F)));
        Assert.Equal(Brush("SurfaceOn"), SurfaceOf(ButtonOf(view, Key.Z)));
        Assert.Equal(Brush("SurfaceCard"), SurfaceOf(ButtonOf(view, Key.P)));
        Assert.Equal(Brush("KeyCtrl"), SurfaceOf(ButtonOf(view, Key.LeftCtrl)));
        Assert.Equal(Brush("SurfaceCard"), SurfaceOf(ButtonOf(view, Key.LeftShift)));
    }

    [AvaloniaTheory]
    [InlineData(Key.LeftCtrl, "Ctrl", "KeyCtrl")]
    [InlineData(Key.RightShift, "Shift", "KeyShift")]
    [InlineData(Key.LeftAlt, "Alt", "KeyAlt")]
    public void Click_AModifierKeyTwoTimes_FillsItAndTakesTheFillAway(Key key, string text, string role)
    {
        var view = ShowWide();
        var button = ButtonOf(view, key);
        var color = Brush(role);
        Assert.Equal(color, ColorOf(TextOf(button, text)));

        Click(button);

        Assert.Equal(color, SurfaceOf(button));
        Assert.Equal(Brush("TextKey"), ColorOf(TextOf(button, text)));

        Click(button);

        Assert.Equal(Brush("SurfaceCard"), SurfaceOf(button));
        Assert.Equal(color, ColorOf(TextOf(button, text)));
    }

    [AvaloniaFact]
    public void Click_AKeyTwoTimes_GivesItTheFrameAndTakesItAway()
    {
        var view = ShowWide();
        var button = ButtonOf(view, Key.E);

        Click(button);

        Assert.Equal(Key.E, keyboard.PickedKey);
        Assert.Equal(Brush("ActiveForeground"), OutlineOf(button));
        Assert.False(button.IsFocused);

        Click(button);

        Assert.Null(keyboard.PickedKey);
    }

    [AvaloniaTheory]
    [InlineData("KeyCtrl")]
    [InlineData("KeyShift")]
    [InlineData("KeyAlt")]
    public void Contrast_OfTheLetterOnAModifierColor_IsEnough(string role)
    {
        Assert.True(ColorMix.Contrast(Brush("TextKey"), Brush(role)) >= 4.5);
    }

    [AvaloniaFact]
    public void Show_AKeyWithMoreShortcuts_HasAMarkForEachSetOfModifiers()
    {
        var view = ShowWide();

        Assert.Equal(["S", "A", "SA"], MarksOf(ButtonOf(view, Key.E)));
        Assert.Empty(MarksOf(ButtonOf(view, Key.P)));
    }

    // A low key has two lines, so the marks are beside the name of the key.
    [AvaloniaFact]
    public void Show_AFunctionKeyWithTwoShortcuts_HasRoomForTheNameAndTheMark()
    {
        map.Set("List.Rename", new KeyGesture(Key.F2));
        map.Set("List.Remove", new KeyGesture(Key.F2, KeyModifiers.Shift));

        var view = ShowWide();

        var button = ButtonOf(view, Key.F2);
        var name = PlaceOf(button, TextOf(button, "Rename"));
        var mark = PlaceOf(button, TextOf(button, "S"));
        Assert.True(name.Height >= 10 && name.Bottom <= 24, $"The name is at {name}.");
        Assert.True(mark.Bottom <= name.Top, $"The mark is at {mark} and the name is at {name}.");
    }

    [AvaloniaFact]
    public void Show_AConflict_ShowsTheDotOnTheKey()
    {
        var view = ShowWide();
        List<Key> Dots() => view.GetVisualDescendants().OfType<Ellipse>().Where(dot => dot.IsEffectivelyVisible)
            .Select(dot => ((ShortcutKey)dot.DataContext!).Key.Key).ToList();
        Assert.Empty(Dots());

        map.Set("List.Rename", new KeyGesture(Key.Delete));
        TestServiceProviderFactory.Pump();

        Assert.Equal([Key.Delete], Dots());
    }

    // The view makes the keys one time. A new hold changes only their values.
    [AvaloniaFact]
    public void HeldModifiers_Changed_KeepsTheSameButtons()
    {
        var view = ShowWide();
        var before = ButtonsOf(view);

        keyboard.HeldModifiers = KeyModifiers.Shift;
        TestServiceProviderFactory.Pump();

        Assert.Equal(before, ButtonsOf(view));
    }
}
