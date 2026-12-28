// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using Avalonia.Input;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Language;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Settings.Shortcuts;

// The state of the drawn keyboard, on the real shortcut map and table.
public class ShortcutKeyboardTests : IDisposable
{
    private static readonly ShortcutMark Control = new(true, false, false);
    private static readonly ShortcutMark Shift = new(false, true, false);
    private static readonly ShortcutMark Alt = new(false, false, true);
    private static readonly ShortcutMark ControlShift = new(true, true, false);
    private static readonly ShortcutMark ControlAlt = new(true, false, true);
    private static readonly ShortcutMark ShiftAlt = new(false, true, true);
    private static readonly ShortcutMark ControlShiftAlt = new(true, true, true);

    private readonly TempFolder temp = TempFolder.PathOnly("shortcuts");
    private readonly InterfaceState interfaceState = new();
    private readonly FakeKeyboardLanguage language = new();
    private readonly LanguageWatcher watcher;
    private readonly ShortcutMap map;
    private readonly ShortcutTable table;
    private readonly ShortcutKeyboard keyboard;

    public ShortcutKeyboardTests()
    {
        map = new ShortcutMap(temp.PathOf(ShortcutMap.FileName));
        watcher = LanguageScope.WatcherOf(interfaceState);
        table = new ShortcutTable(map, watcher, language);
        keyboard = table.Keyboard;
    }

    public void Dispose() => temp.Dispose();

    private ShortcutKey KeyOf(Key key) => keyboard.Keys.Single(candidate => candidate.Key.Key == key);

    private ShortcutEntry Entry(string name) => table.Scopes.SelectMany(scope => scope.Entries).Single(entry => entry.Name == name);

    private ShortcutPlace PlaceOf(string name) => keyboard.Places.Single(place => place.Name == name);

    private List<string> PickedEntries() =>
        table.Scopes.SelectMany(scope => scope.Entries).Where(entry => entry.IsPicked).Select(entry => entry.Name).ToList();

    private static List<string?> ChangesOf(System.ComponentModel.INotifyPropertyChanged source)
    {
        var changes = new List<string?>();
        source.PropertyChanged += (_, e) => changes.Add(e.PropertyName);
        return changes;
    }

    [Fact]
    public void Places_OfTheKeyboard_HaveTheirScopesAndTheGlobalScopes()
    {
        Assert.Equal(["Tree", "List", "Curve"], keyboard.Places.Select(place => place.Name));
        Assert.Same(keyboard.Places[0], keyboard.Place);
        Assert.Equal(["Tree", "List", "Edit+File+Window"], ColumnsOf("Tree"));
        Assert.Equal(["List", "Edit+File+Window"], ColumnsOf("List"));
        Assert.Equal(["Curve", "Edit+File+Window"], ColumnsOf("Curve"));
        Assert.Equal(84, keyboard.Keys.Count);

        IEnumerable<string> ColumnsOf(string name) => PlaceOf(name).Columns.Select(column => string.Join('+', column.Select(scope => scope.Name)));
    }

    [Fact]
    public void Label_WithNoModifier_IsTheShortNameOfTheShortcut()
    {
        var expand = KeyOf(Key.E);

        Assert.Equal("Expand", expand.Label);
        Assert.True(expand.IsHere);
        Assert.False(expand.IsEverywhere);
        Assert.Equal("Remove", KeyOf(Key.Delete).Label);

        var free = KeyOf(Key.J);
        Assert.Null(free.Label);
        Assert.False(free.IsHere);
        Assert.False(free.IsEverywhere);
        Assert.Empty(free.Marks);
    }

    [Fact]
    public void HeldModifiers_Shift_ShowsTheShortcutsWithExactlyShift()
    {
        keyboard.HeldModifiers = KeyModifiers.Shift;

        Assert.Equal("Expand Branch", KeyOf(Key.E).Label);
        Assert.Equal("Add", KeyOf(Key.A).Label);
        Assert.Null(KeyOf(Key.H).Label);
        Assert.Null(KeyOf(Key.Z).Label);

        keyboard.HeldModifiers = KeyModifiers.None;

        Assert.Equal("Expand", KeyOf(Key.E).Label);
        Assert.Null(KeyOf(Key.A).Label);
    }

    [Fact]
    public void HeldModifiers_WithALockedModifier_CountTogether()
    {
        keyboard.TogglePick(Key.LeftShift);
        keyboard.HeldModifiers = KeyModifiers.Control;

        Assert.Equal("Redo", KeyOf(Key.Z).Label);
        Assert.True(KeyOf(Key.Z).IsEverywhere);
        Assert.False(KeyOf(Key.Z).IsHere);
    }

    [Fact]
    public void HeldModifiers_TheWindowsKey_ChangesNoKey()
    {
        keyboard.HeldModifiers = KeyModifiers.Meta;

        Assert.Equal("Expand", KeyOf(Key.E).Label);
        Assert.All(keyboard.Keys, key => Assert.False(key.IsHeld));
    }

    [Fact]
    public void PointedEntry_WithAGesture_ShowsItsModifiersAndItsKey()
    {
        keyboard.TogglePick(Key.LeftAlt);

        keyboard.PointedEntry = Entry("Edit.Redo");

        Assert.Equal("Redo", KeyOf(Key.Z).Label);
        Assert.True(KeyOf(Key.Z).IsPicked);
        Assert.Null(keyboard.PickedKey);
        Assert.Empty(PickedEntries());
        Assert.True(KeyOf(Key.LeftCtrl).IsHeld);
        Assert.True(KeyOf(Key.RightShift).IsHeld);
        Assert.False(KeyOf(Key.LeftAlt).IsHeld);

        keyboard.PointedEntry = null;

        Assert.True(KeyOf(Key.LeftAlt).IsHeld);
        Assert.False(KeyOf(Key.Z).IsPicked);
        Assert.False(KeyOf(Key.LeftCtrl).IsHeld);
        Assert.Equal("Collapse Others", KeyOf(Key.E).Label);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Cmd+J")]
    public void PointedEntry_WithNoDrawnGesture_KeepsTheHeldModifiers(string? gesture)
    {
        map.Set("Tree.Focus", gesture is null ? null : KeyGesture.Parse(gesture));
        keyboard.HeldModifiers = KeyModifiers.Shift;

        keyboard.PointedEntry = Entry("Tree.Focus");

        Assert.Equal("Expand Branch", KeyOf(Key.E).Label);
        Assert.All(keyboard.Keys, key => Assert.False(key.IsPicked));
    }

    [Fact]
    public void Label_OfAPlaceAndAGlobalShortcutInConflict_IsTheOneOfThePlace()
    {
        map.Set("List.Rename", new KeyGesture(Key.Z, KeyModifiers.Control));
        keyboard.HeldModifiers = KeyModifiers.Control;

        var key = KeyOf(Key.Z);

        Assert.Equal("Rename", key.Label);
        Assert.True(key.IsHere);
        Assert.False(key.IsEverywhere);
        Assert.True(key.IsConflict);

        map.Reset("List.Rename");

        Assert.Equal("Undo", key.Label);
        Assert.False(key.IsConflict);
    }

    [Fact]
    public void IsConflict_OfTwoShortcutsOfOneKeyWithOtherModifiers_IsFalse()
    {
        Assert.All(keyboard.Keys, key => Assert.False(key.IsConflict));
        Assert.False(KeyOf(Key.E).IsConflict);

        map.Set("Tree.Hide", new KeyGesture(Key.E, KeyModifiers.Shift));

        Assert.True(KeyOf(Key.E).IsConflict);
        Assert.False(KeyOf(Key.H).IsConflict);
    }

    [Fact]
    public void Marks_OfAKey_AreTheOtherSetsThatHoldTheShownModifiers()
    {
        Assert.Equal([Shift, Alt, ShiftAlt], KeyOf(Key.E).Marks);

        keyboard.HeldModifiers = KeyModifiers.Shift;
        Assert.Equal([ShiftAlt], KeyOf(Key.E).Marks);

        keyboard.HeldModifiers = KeyModifiers.Control;
        Assert.Empty(KeyOf(Key.E).Marks);
        Assert.Equal([ControlShift], KeyOf(Key.Z).Marks);
    }

    [Fact]
    public void Marks_OfEverySet_AreInTheOrderOfTheCountThenControlShiftAlt()
    {
        map.Set("Tree.Hide", new KeyGesture(Key.J, KeyModifiers.Control | KeyModifiers.Shift | KeyModifiers.Alt));
        map.Set("Tree.Grab", new KeyGesture(Key.J, KeyModifiers.Shift | KeyModifiers.Alt));
        map.Set("Tree.Group", new KeyGesture(Key.J, KeyModifiers.Control | KeyModifiers.Alt));
        map.Set("Tree.Open", new KeyGesture(Key.J, KeyModifiers.Control | KeyModifiers.Shift));
        map.Set("Tree.Menu", new KeyGesture(Key.J, KeyModifiers.Alt));
        map.Set("Tree.Search", new KeyGesture(Key.J, KeyModifiers.Shift));
        map.Set("Tree.Reveal", new KeyGesture(Key.J, KeyModifiers.Control));

        Assert.Equal([Control, Shift, Alt, ControlShift, ControlAlt, ShiftAlt, ControlShiftAlt], KeyOf(Key.J).Marks);
    }

    [Fact]
    public void Marks_OfTwoEntriesWithOneSet_AreOneMark()
    {
        map.Set("Tree.Hide", new KeyGesture(Key.J, KeyModifiers.Shift));
        map.Set("Edit.Undo", new KeyGesture(Key.J, KeyModifiers.Shift));

        Assert.Equal([Shift], KeyOf(Key.J).Marks);
    }

    [Fact]
    public void Tip_OfAKey_HasOneLineForEachShortcut()
    {
        var lines = KeyOf(Key.E).Tip!.Split('\n');

        Assert.Equal(4, lines.Length);
        Assert.Contains("E: Expand or Collapse", lines);
        Assert.Contains("Shift+E: Expand the Branch", lines);
        Assert.Null(KeyOf(Key.J).Tip);
        Assert.Null(KeyOf(Key.LeftShift).Tip);
    }

    [AvaloniaFact]
    public void Tip_AfterAChangeOfTheLanguage_HasTheNewWords()
    {
        watcher.Attach();

        LanguageScope.ChangeTwoTimes(interfaceState,
            () => Assert.Contains("Shift+E: 展开分支", KeyOf(Key.E).Tip),
            () => Assert.Contains("Shift+E: Expand the Branch", KeyOf(Key.E).Tip));
    }

    [Fact]
    public void Pick_AKeyTwoTimes_KeepsThePick()
    {
        keyboard.Pick(Key.E);
        keyboard.Pick(Key.E);

        Assert.Equal(Key.E, keyboard.PickedKey);
        Assert.True(KeyOf(Key.E).IsPicked);
        Assert.Equal(["Tree.Expand", "Tree.CollapseOthers", "Tree.ExpandBranch", "Tree.CollapseAll"], PickedEntries());

        keyboard.Pick(Key.H);

        Assert.False(KeyOf(Key.E).IsPicked);
        Assert.Equal(["Tree.Hide", "Tree.ShowAll"], PickedEntries());
    }

    [Fact]
    public void Pick_AModifierKey_DoesNothing()
    {
        keyboard.Pick(Key.E);

        keyboard.Pick(Key.LeftShift);

        Assert.Equal(Key.E, keyboard.PickedKey);
        Assert.Equal(KeyModifiers.None, keyboard.LockedModifiers);
    }

    [Fact]
    public void TogglePick_AKeyTwoTimes_ClearsThePick()
    {
        keyboard.TogglePick(Key.E);
        Assert.Equal(Key.E, keyboard.PickedKey);

        keyboard.TogglePick(Key.E);

        Assert.Null(keyboard.PickedKey);
        Assert.False(KeyOf(Key.E).IsPicked);
        Assert.Empty(PickedEntries());
    }

    [Fact]
    public void TogglePick_AModifierKeyTwoTimes_LocksAndUnlocks()
    {
        keyboard.TogglePick(Key.LeftShift);

        Assert.Equal(KeyModifiers.Shift, keyboard.LockedModifiers);
        Assert.Null(keyboard.PickedKey);
        Assert.Equal("Expand Branch", KeyOf(Key.E).Label);
        Assert.True(KeyOf(Key.LeftShift).IsHeld);
        Assert.True(KeyOf(Key.RightShift).IsHeld);
        Assert.False(KeyOf(Key.LeftCtrl).IsHeld);

        keyboard.TogglePick(Key.RightShift);

        Assert.Equal(KeyModifiers.None, keyboard.LockedModifiers);
        Assert.False(KeyOf(Key.LeftShift).IsHeld);
        Assert.Equal("Expand", KeyOf(Key.E).Label);
    }

    [Fact]
    public void TogglePickCommand_WithAKeyAndWithNone_PicksOnlyTheKey()
    {
        keyboard.TogglePickCommand.Execute(KeyOf(Key.E));
        keyboard.TogglePickCommand.Execute(null);

        Assert.Equal(Key.E, keyboard.PickedKey);
    }

    [Fact]
    public void IsModifier_OfTheKeys_IsTrueForSixKeys()
    {
        Assert.Equal(6, keyboard.Keys.Count(key => key.IsModifier));
        Assert.False(KeyOf(Key.LWin).IsModifier);
    }

    [Fact]
    public void Set_AGestureInTheMap_ChangesTheSameKeys()
    {
        var keys = keyboard.Keys.ToList();
        keyboard.Pick(Key.J);

        map.Set("Tree.Hide", new KeyGesture(Key.J));
        Assert.Equal("Hide", KeyOf(Key.J).Label);
        Assert.Null(KeyOf(Key.H).Label);
        Assert.Equal(["Tree.Hide"], PickedEntries());

        map.ResetAll();
        Assert.Null(KeyOf(Key.J).Label);
        Assert.Equal("Hide", KeyOf(Key.H).Label);
        Assert.Empty(PickedEntries());

        Assert.Equal(keys, keyboard.Keys);
    }

    [Fact]
    public void Set_AGestureWhenTheFileCannotBeSaved_StillChangesTheKey()
    {
        var failing = new ShortcutTable(new ShortcutMap(temp.PathOf("bad\0name.json")), LanguageScope.WatcherOf(new InterfaceState()), language);
        var hide = failing.Scopes.SelectMany(scope => scope.Entries).Single(entry => entry.Name == "Tree.Hide");
        var keys = failing.Keyboard.Keys.ToDictionary(key => key.Key.Key);

        hide.Gesture = new KeyGesture(Key.J);
        Assert.NotNull(failing.SaveError);
        Assert.Equal("Hide", keys[Key.J].Label);

        hide.Gesture = new KeyGesture(Key.K);
        Assert.NotNull(failing.SaveError);
        Assert.Null(keys[Key.J].Label);
        Assert.Equal("Hide", keys[Key.K].Label);
    }

    [Theory]
    [InlineData(Key.J, KeyModifiers.Meta)]
    [InlineData(Key.J, KeyModifiers.Meta | KeyModifiers.Shift)]
    [InlineData(Key.NumPad1, KeyModifiers.None)]
    public void Set_AGestureThatIsNotDrawn_ShowsOnNoKey(Key key, KeyModifiers modifiers)
    {
        map.Set("Tree.Hide", new KeyGesture(key, modifiers));

        keyboard.Pick(Key.J);

        Assert.DoesNotContain(keyboard.Keys, candidate => candidate.Label == "Hide");
        Assert.Null(KeyOf(Key.J).Tip);
        Assert.Empty(KeyOf(Key.J).Marks);
        Assert.Empty(PickedEntries());
    }

    [Fact]
    public void Place_AnotherPlace_ShowsItsShortcutsAndClearsThePointedEntry()
    {
        keyboard.Pick(Key.Delete);
        keyboard.PointedEntry = Entry("Tree.ExpandBranch");

        keyboard.Place = PlaceOf("Curve");

        Assert.Null(keyboard.PointedEntry);
        Assert.Equal(Key.Delete, keyboard.PickedKey);
        Assert.Null(KeyOf(Key.E).Label);
        Assert.Equal("Nudge Up", KeyOf(Key.Up).Label);
        Assert.Equal("Remove", KeyOf(Key.Delete).Label);

        keyboard.HeldModifiers = KeyModifiers.Control;
        Assert.Equal("Copy", KeyOf(Key.C).Label);
        Assert.Equal("Undo", KeyOf(Key.Z).Label);

        keyboard.Place = PlaceOf("Tree");
        Assert.Null(KeyOf(Key.C).Label);
    }

    [Fact]
    public void Place_Null_KeepsThePlace()
    {
        keyboard.Place = PlaceOf("List");

        keyboard.Place = null!;

        Assert.Same(PlaceOf("List"), keyboard.Place);
    }

    [Fact]
    public void Clear_TwoTimes_ClearsAllButThePlace()
    {
        keyboard.Place = PlaceOf("List");
        for (var time = 0; time < 2; time++)
        {
            keyboard.HeldModifiers = KeyModifiers.Control;
            keyboard.TogglePick(Key.LeftShift);
            keyboard.Pick(Key.Delete);
            keyboard.PointedEntry = Entry("List.Add");

            keyboard.Clear();

            Assert.Equal(KeyModifiers.None, keyboard.HeldModifiers);
            Assert.Equal(KeyModifiers.None, keyboard.LockedModifiers);
            Assert.Null(keyboard.PickedKey);
            Assert.Null(keyboard.PointedEntry);
            Assert.Same(PlaceOf("List"), keyboard.Place);
            Assert.All(keyboard.Keys, key => Assert.False(key.IsHeld || key.IsPicked));
            Assert.Empty(PickedEntries());
            Assert.Equal("Remove", KeyOf(Key.Delete).Label);
        }
    }

    [Fact]
    public void FollowLanguage_AnotherLanguageTwoTimes_MovesTheShortcutsWithTheirLetters()
    {
        keyboard.HeldModifiers = KeyModifiers.Control;
        var american = keyboard.Keys;
        var place = KeyOf(Key.Z).Key;

        for (var time = 0; time < 2; time++)
        {
            language.PickGerman();
            keyboard.FollowLanguage();
            Assert.Equal("Undo", KeyOf(Key.Z).Label);
            Assert.NotEqual(place, KeyOf(Key.Z).Key);

            language.PickAmerican();
            keyboard.FollowLanguage();
            Assert.Equal("Undo", KeyOf(Key.Z).Label);
            Assert.Equal(place, KeyOf(Key.Z).Key);
        }

        Assert.NotSame(american, keyboard.Keys);
    }

    [Fact]
    public void FollowLanguage_TheSameLanguage_KeepsTheKeys()
    {
        var before = keyboard.Keys;

        keyboard.FollowLanguage();

        Assert.Same(before, keyboard.Keys);
    }

    [Fact]
    public void PropertyChanged_OfAKey_IsRaisedOnlyForAValueThatChanged()
    {
        var expand = ChangesOf(KeyOf(Key.E));
        var hide = ChangesOf(KeyOf(Key.H));
        var entry = ChangesOf(Entry("Tree.Expand"));
        var state = ChangesOf(keyboard);

        keyboard.Refresh();
        keyboard.HeldModifiers = KeyModifiers.None;
        keyboard.Clear();
        Assert.Empty(expand);
        Assert.Empty(state);

        keyboard.Pick(Key.E);
        keyboard.Pick(Key.E);

        Assert.Equal([nameof(ShortcutKey.IsPicked)], expand);
        Assert.Equal([nameof(ShortcutEntry.IsPicked)], entry);
        Assert.Equal([nameof(ShortcutKeyboard.PickedKey)], state);
        Assert.Empty(hide);
    }
}
