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

    private void Click(Key key) => keyboard.ClickCommand.Execute(KeyOf(key));

    private string? SoughtEntry() => table.Scopes.SelectMany(scope => scope.Entries).SingleOrDefault(entry => entry.IsSought)?.Name;

    private ShortcutPlace PlaceOf(string name) => keyboard.Places.Single(place => place.Name == name);

    private List<string> PickedEntries() =>
        table.Scopes.SelectMany(scope => scope.Entries).Where(entry => entry.IsPicked).Select(entry => entry.Name).ToList();

    private static List<string?> ChangesOf(System.ComponentModel.INotifyPropertyChanged source)
    {
        var changes = new List<string?>();
        source.PropertyChanged += (_, e) => changes.Add(e.PropertyName);
        return changes;
    }

    [AvaloniaFact]
    public void Label_WithNoModifier_IsTheShortNameOfTheShortcut()
    {
        var expand = KeyOf(Key.E);

        Assert.Equal("Expand", expand.Label);
        Assert.True(expand.IsHere);
        Assert.False(expand.IsFree);
        Assert.Equal("Remove", KeyOf(Key.Delete).Label);

        var free = KeyOf(Key.J);
        Assert.Null(free.Label);
        Assert.False(free.IsHere);
        Assert.True(free.IsFree);
        Assert.False(free.HasMore);
        Assert.False(KeyOf(Key.LeftShift).IsFree);
    }

    [AvaloniaFact]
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

    [AvaloniaFact]
    public void HeldModifiers_WithALockedModifier_CountTogether()
    {
        Click(Key.LeftShift);
        keyboard.HeldModifiers = KeyModifiers.Control;

        Assert.Equal("Redo", KeyOf(Key.Z).Label);
        Assert.True(KeyOf(Key.Z).IsHere);
    }

    [AvaloniaFact]
    public void HeldModifiers_TheWindowsKey_ChangesNoKey()
    {
        keyboard.HeldModifiers = KeyModifiers.Meta;

        Assert.Equal("Expand", KeyOf(Key.E).Label);
        Assert.All(keyboard.Keys, key => Assert.False(key.IsPressed));
    }

    [AvaloniaFact]
    public void PointedEntry_WithAGesture_ShowsItsModifiersAndItsKey()
    {
        Click(Key.LeftAlt);

        keyboard.PointedEntry = Entry("Edit.Redo");

        Assert.Equal("Redo", KeyOf(Key.Z).Label);
        Assert.True(KeyOf(Key.Z).IsPressed);
        Assert.Null(keyboard.PressedKey);
        Assert.Empty(PickedEntries());
        Assert.True(KeyOf(Key.LeftCtrl).IsPressed);
        Assert.True(KeyOf(Key.RightShift).IsPressed);
        Assert.False(KeyOf(Key.LeftAlt).IsPressed);

        keyboard.PointedEntry = null;

        Assert.True(KeyOf(Key.LeftAlt).IsPressed);
        Assert.False(KeyOf(Key.Z).IsPressed);
        Assert.False(KeyOf(Key.LeftCtrl).IsPressed);
        Assert.Equal("Collapse Others", KeyOf(Key.E).Label);
    }

    [AvaloniaTheory]
    [InlineData(null)]
    [InlineData("Cmd+J")]
    public void PointedEntry_WithNoDrawnGesture_KeepsTheHeldModifiers(string? gesture)
    {
        map.Set("Tree.Focus", gesture is null ? null : KeyGesture.Parse(gesture));
        keyboard.HeldModifiers = KeyModifiers.Shift;

        keyboard.PointedEntry = Entry("Tree.Focus");

        Assert.Equal("Expand Branch", KeyOf(Key.E).Label);
        Assert.All(keyboard.Keys.Where(key => key.IsPressed), key => Assert.Equal(KeyModifiers.Shift, key.Key.Modifier));
    }

    [AvaloniaFact]
    public void Label_OfAPlaceAndAGlobalShortcutInConflict_IsTheOneOfThePlace()
    {
        map.Set("List.Rename", new KeyGesture(Key.Z, KeyModifiers.Control));
        keyboard.HeldModifiers = KeyModifiers.Control;

        var key = KeyOf(Key.Z);

        Assert.Equal("Rename", key.Label);
        Assert.True(key.IsHere);
        Assert.True(key.IsConflict);

        map.Reset("List.Rename");

        Assert.Equal("Undo", key.Label);
        Assert.False(key.IsConflict);
    }

    [AvaloniaFact]
    public void IsConflict_OfTwoShortcutsOfOneKeyWithOtherModifiers_IsFalse()
    {
        Assert.All(keyboard.Keys, key => Assert.False(key.IsConflict));
        Assert.False(KeyOf(Key.E).IsConflict);

        map.Set("Tree.Hide", new KeyGesture(Key.E, KeyModifiers.Shift));

        Assert.True(KeyOf(Key.E).IsConflict);
        Assert.False(KeyOf(Key.H).IsConflict);
    }

    [AvaloniaFact]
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

    [AvaloniaFact]
    public void IsModifier_OfTheKeys_IsTrueForSixKeys()
    {
        Assert.Equal(6, keyboard.Keys.Count(key => key.IsModifier));
        Assert.False(KeyOf(Key.LWin).IsModifier);
    }

    [AvaloniaFact]
    public void Set_AGestureInTheMap_ChangesTheSameKeys()
    {
        var keys = keyboard.Keys.ToList();
        keyboard.Press(Key.J);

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

    [AvaloniaFact]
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

    [AvaloniaTheory]
    [InlineData(Key.J, KeyModifiers.Meta)]
    [InlineData(Key.J, KeyModifiers.Meta | KeyModifiers.Shift)]
    [InlineData(Key.NumPad1, KeyModifiers.None)]
    public void Set_AGestureThatIsNotDrawn_ShowsOnNoKey(Key key, KeyModifiers modifiers)
    {
        map.Set("Tree.Hide", new KeyGesture(key, modifiers));

        keyboard.Press(Key.J);

        Assert.DoesNotContain(keyboard.Keys, candidate => candidate.Label == "Hide");
        Assert.Null(KeyOf(Key.J).Tip);
        Assert.True(KeyOf(Key.J).IsFree);
        Assert.Empty(PickedEntries());
    }

    [AvaloniaFact]
    public void Place_AnotherPlace_ShowsItsShortcutsAndClearsThePointedEntry()
    {
        keyboard.Press(Key.Delete);
        keyboard.PointedEntry = Entry("Tree.ExpandBranch");

        keyboard.Place = PlaceOf("Curve Editor");

        Assert.Null(keyboard.PointedEntry);
        Assert.Equal(Key.Delete, keyboard.PressedKey);
        Assert.Null(KeyOf(Key.E).Label);
        Assert.Equal("Nudge Up", KeyOf(Key.Up).Label);
        Assert.Equal("Remove", KeyOf(Key.Delete).Label);

        keyboard.HeldModifiers = KeyModifiers.Control;
        Assert.Equal("Copy", KeyOf(Key.C).Label);
        Assert.Equal("Undo", KeyOf(Key.Z).Label);

        keyboard.Place = PlaceOf("Project Tree");
        Assert.Null(KeyOf(Key.C).Label);
    }

    [AvaloniaFact]
    public void Place_ThePreview_ShowsItsShortcuts()
    {
        keyboard.Place = PlaceOf("Preview");

        Assert.Equal("Fit", KeyOf(Key.F).Label);
        Assert.Equal("Zoom In", KeyOf(Key.OemPlus).Label);
        Assert.Equal("Show Preview", KeyOf(Key.D0).Label);
        Assert.Equal("Show Output 9", KeyOf(Key.D9).Label);

        keyboard.HeldModifiers = KeyModifiers.Shift;
        Assert.Equal("Fill", KeyOf(Key.F).Label);
    }

    [AvaloniaFact]
    public void Place_Null_KeepsThePlace()
    {
        keyboard.Place = PlaceOf("Curve Editor");

        keyboard.Place = null!;

        Assert.Same(PlaceOf("Curve Editor"), keyboard.Place);
    }

    [AvaloniaFact]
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

    [AvaloniaFact]
    public void FollowLanguage_TheSameLanguage_KeepsTheKeys()
    {
        var before = keyboard.Keys;

        keyboard.FollowLanguage();

        Assert.Same(before, keyboard.Keys);
    }

    [AvaloniaFact]
    public void Places_OfTheKeyboard_HaveTheirScopesAndTheGlobalScopes()
    {
        Assert.Equal(["Project Tree", "Preview", "Curve Editor"], keyboard.Places.Select(place => place.Name));
        Assert.Same(keyboard.Places[0], keyboard.Place);
        Assert.Equal(["Project Tree: Tree+List", "Global: Edit+File+Window"], ColumnsOf("Project Tree"));
        Assert.Equal(["Preview: Preview", "Global: Edit+File+Window"], ColumnsOf("Preview"));
        Assert.Equal(["Curve Editor: Curve", "Global: Edit+File+Window"], ColumnsOf("Curve Editor"));

        IEnumerable<string> ColumnsOf(string name) =>
            PlaceOf(name).Columns.Select(column => $"{column.Title}: {string.Join('+', column.Scopes.Select(scope => scope.Name))}");
    }

    [AvaloniaFact]
    public void HasMore_OfAKey_IsTrueWhenOtherModifiersHaveAShortcut()
    {
        Assert.True(KeyOf(Key.E).HasMore);
        Assert.False(KeyOf(Key.W).HasMore);
        Assert.True(KeyOf(Key.A).HasMore);

        keyboard.HeldModifiers = KeyModifiers.Shift;

        Assert.True(KeyOf(Key.E).HasMore);
        Assert.True(KeyOf(Key.W).HasMore);
        Assert.False(KeyOf(Key.A).HasMore);
        Assert.False(KeyOf(Key.W).IsFree);
    }

    [AvaloniaFact]
    public void Press_AKeyInAClosedCardTwoTimes_OpensItsCardsEachTime()
    {
        var column = keyboard.Place.Columns[0];
        var list = column.Scopes.Single(scope => scope.Name == ShortcutMap.ListScope);
        var tree = column.Scopes.Single(scope => scope.Name == ShortcutMap.TreeScope);
        tree.IsExpanded = false;

        for (var turn = 0; turn < 2; turn++)
        {
            column.IsExpanded = false;
            list.IsExpanded = false;

            keyboard.Press(Key.Delete);

            Assert.True(column.IsExpanded);
            Assert.True(list.IsExpanded);
            Assert.False(tree.IsExpanded);
            keyboard.Release(Key.Delete);
        }
    }

    [AvaloniaFact]
    public void HeldModifiers_ChangedWhileAKeyIsHeld_KeepsTheCardThatTheUserClosed()
    {
        var column = keyboard.Place.Columns[0];
        keyboard.Press(Key.Delete);
        column.IsExpanded = false;

        keyboard.HeldModifiers = KeyModifiers.Shift;

        Assert.False(column.IsExpanded);
    }

    [AvaloniaFact]
    public void PointedEntry_InAConflict_ShowsItsOwnNameOnTheKey()
    {
        map.Set("List.Rename", new KeyGesture(Key.Delete));

        keyboard.PointedEntry = Entry("List.Remove");
        Assert.Equal("Remove", KeyOf(Key.Delete).Label);

        keyboard.PointedEntry = Entry("List.Rename");
        Assert.Equal("Rename", KeyOf(Key.Delete).Label);
    }

    [AvaloniaFact]
    public void Press_AKeyThenItsReleaseTwoTimes_LightsItsLinesOnlyWhileItIsHeld()
    {
        for (var time = 0; time < 2; time++)
        {
            keyboard.Press(Key.E);
            keyboard.Press(Key.E);

            Assert.True(KeyOf(Key.E).IsPressed);
            Assert.Equal(["Tree.Expand", "Tree.CollapseOthers", "Tree.ExpandBranch", "Tree.CollapseAll"], PickedEntries());
            Assert.Equal("Tree.Expand", SoughtEntry());

            keyboard.Release(Key.H);
            Assert.True(KeyOf(Key.E).IsPressed);

            keyboard.Release(Key.E);
            Assert.False(KeyOf(Key.E).IsPressed);
            Assert.Empty(PickedEntries());
            Assert.Null(SoughtEntry());
        }
    }

    [AvaloniaFact]
    public void Press_AModifierKey_DoesNothing()
    {
        keyboard.Press(Key.LeftShift);

        Assert.Null(keyboard.PressedKey);
        Assert.Equal(KeyModifiers.None, keyboard.LockedModifiers);
    }

    [AvaloniaFact]
    public void PointedKey_AKey_LightsItsLinesAndSeeksNone()
    {
        keyboard.PointedKey = Key.H;

        Assert.Equal(["Tree.Hide", "Tree.ShowAll"], PickedEntries());
        Assert.False(KeyOf(Key.H).IsPressed);
        Assert.Null(SoughtEntry());

        keyboard.PointedKey = null;

        Assert.Empty(PickedEntries());
    }

    [AvaloniaFact]
    public void ClickCommand_AKeyTwoTimes_SeeksItsFirstLineEachTime()
    {
        var changes = ChangesOf(Entry("Tree.Expand"));
        keyboard.PointedKey = Key.E;

        Click(Key.E);
        Click(Key.E);

        Assert.Equal("Tree.Expand", SoughtEntry());
        Assert.Equal(3, changes.Count(change => change == nameof(ShortcutEntry.IsSought)));

        keyboard.PointedKey = null;

        Assert.Null(SoughtEntry());
        Assert.Empty(PickedEntries());
    }

    [AvaloniaFact]
    public void ClickCommand_AModifierKeyTwoTimes_LocksAndUnlocks()
    {
        Click(Key.LeftShift);

        Assert.Equal(KeyModifiers.Shift, keyboard.LockedModifiers);
        Assert.Equal("Expand Branch", KeyOf(Key.E).Label);
        Assert.True(KeyOf(Key.LeftShift).IsPressed);
        Assert.True(KeyOf(Key.RightShift).IsPressed);
        Assert.False(KeyOf(Key.LeftCtrl).IsPressed);

        Click(Key.RightShift);

        Assert.Equal(KeyModifiers.None, keyboard.LockedModifiers);
        Assert.False(KeyOf(Key.LeftShift).IsPressed);
        Assert.Equal("Expand", KeyOf(Key.E).Label);
    }

    [AvaloniaFact]
    public void ClickCommand_WithNoKey_DoesNothing()
    {
        keyboard.ClickCommand.Execute(null);

        Assert.Null(SoughtEntry());
    }

    [AvaloniaFact]
    public void Clear_TwoTimes_ClearsAllButThePlace()
    {
        keyboard.Place = PlaceOf("Curve Editor");
        for (var time = 0; time < 2; time++)
        {
            keyboard.HeldModifiers = KeyModifiers.Control;
            Click(Key.LeftShift);
            keyboard.PointedKey = Key.Delete;
            Click(Key.Delete);
            keyboard.Press(Key.Delete);
            keyboard.PointedEntry = Entry("Curve.Copy");

            keyboard.Clear();

            Assert.Equal(KeyModifiers.None, keyboard.HeldModifiers);
            Assert.Equal(KeyModifiers.None, keyboard.LockedModifiers);
            Assert.Null(keyboard.PressedKey);
            Assert.Null(keyboard.PointedKey);
            Assert.Null(keyboard.PointedEntry);
            Assert.Null(SoughtEntry());
            Assert.Same(PlaceOf("Curve Editor"), keyboard.Place);
            Assert.All(keyboard.Keys, key => Assert.False(key.IsPressed));
            Assert.Empty(PickedEntries());
        }
    }

    [AvaloniaFact]
    public void PropertyChanged_OfAKey_IsRaisedOnlyForAValueThatChanged()
    {
        var expand = ChangesOf(KeyOf(Key.E));
        var hide = ChangesOf(KeyOf(Key.H));
        var state = ChangesOf(keyboard);

        keyboard.Refresh();
        keyboard.HeldModifiers = KeyModifiers.None;
        keyboard.Clear();
        Assert.Empty(expand);
        Assert.Empty(state);

        keyboard.Press(Key.E);
        keyboard.Press(Key.E);

        Assert.Equal([nameof(ShortcutKey.IsPressed)], expand);
        Assert.Equal([nameof(ShortcutKeyboard.PressedKey)], state);
        Assert.Empty(hide);
    }
}
