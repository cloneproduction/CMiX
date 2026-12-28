// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Avalonia.Input;
using CMiX.UI.Converters;
using CMiX.UI.Language;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;

// The state of the drawn keyboard: the shortcuts of one place, for the modifiers that the user holds.
public sealed class ShortcutKeyboard : ObservableObject
{
    private const KeyModifiers DrawnModifiers = KeyModifiers.Control | KeyModifiers.Shift | KeyModifiers.Alt;

    private readonly IReadOnlyList<ShortcutEntry> entries;
    private readonly IKeyboardLanguage language;
    private nint drawnLanguage;
    private IReadOnlyList<ShortcutKey> keys = [];
    private ShortcutPlace place;
    private KeyModifiers heldModifiers;
    private KeyModifiers lockedModifiers;
    private ShortcutEntry? pointedEntry;
    private Key? pickedKey;

    internal ShortcutKeyboard(IReadOnlyList<ShortcutScope> scopes, IKeyboardLanguage language)
    {
        this.language = language;
        entries = scopes.SelectMany(scope => scope.Entries).ToList();
        // The List keys also work in the tree.
        Places =
        [
            PlaceOf(scopes, ShortcutMap.TreeScope, ShortcutMap.ListScope),
            PlaceOf(scopes, ShortcutMap.ListScope),
            PlaceOf(scopes, ShortcutMap.CurveScope),
        ];
        place = Places[0];
        TogglePickCommand = new RelayCommand<ShortcutKey>(TogglePickOf);
        DrawKeys();
    }

    public IReadOnlyList<ShortcutPlace> Places { get; }

    // Another list after the user picked another keyboard language in Windows.
    public IReadOnlyList<ShortcutKey> Keys
    {
        get => keys;
        private set => SetProperty(ref keys, value);
    }

    public IRelayCommand<ShortcutKey> TogglePickCommand { get; }

    // A list that loses its selection writes null. The place then stays.
    public ShortcutPlace Place
    {
        get => place;
        set
        {
            if (value is null || !SetProperty(ref place, value))
                return;

            SetProperty(ref pointedEntry, null, nameof(PointedEntry));
            Refresh();
        }
    }

    // The view writes the modifiers that the user holds in its window.
    public KeyModifiers HeldModifiers
    {
        get => heldModifiers;
        set
        {
            if (SetProperty(ref heldModifiers, value))
                Refresh();
        }
    }

    // The modifiers of the modifier keys that the user clicked.
    public KeyModifiers LockedModifiers
    {
        get => lockedModifiers;
        private set => SetProperty(ref lockedModifiers, value);
    }

    // The line of the lists under the pointer.
    public ShortcutEntry? PointedEntry
    {
        get => pointedEntry;
        set
        {
            if (SetProperty(ref pointedEntry, value))
                Refresh();
        }
    }

    public Key? PickedKey
    {
        get => pickedKey;
        private set => SetProperty(ref pickedKey, value);
    }

    // A press of a key. A held key repeats, so a second press keeps the pick. A modifier key picks nothing.
    public void Pick(Key key)
    {
        if (ModifierOf(key) != KeyModifiers.None)
            return;

        PickedKey = key;
        Refresh();
    }

    // A click on a key. A second click takes the pick or the lock away.
    public void TogglePick(Key key)
    {
        var modifier = ModifierOf(key);
        if (modifier != KeyModifiers.None)
            LockedModifiers ^= modifier;
        else if (PickedKey == key)
            PickedKey = null;
        else
            PickedKey = key;

        Refresh();
    }

    // The page closed. The place stays.
    public void Clear()
    {
        SetProperty(ref heldModifiers, KeyModifiers.None, nameof(HeldModifiers));
        SetProperty(ref pointedEntry, null, nameof(PointedEntry));
        LockedModifiers = KeyModifiers.None;
        PickedKey = null;
        Refresh();
    }

    // The view calls it when the user can have picked another keyboard language in Windows.
    public void FollowLanguage()
    {
        if (language.Id != drawnLanguage)
            DrawKeys();
    }

    private void DrawKeys()
    {
        drawnLanguage = language.Id;
        Keys = KeyboardLayout.Of(language).Select(key => new ShortcutKey(key)).ToList();
        Refresh();
    }

    // Writes each key and each entry again. Only a value that changed raises its change.
    internal void Refresh()
    {
        var shown = ShownModifiers();
        var entriesOfKeys = Place.Columns.SelectMany(column => column).SelectMany(scope => scope.Entries)
            .Where(IsDrawn)
            .ToLookup(entry => entry.Gesture!.Key);
        foreach (var key in Keys)
            Show(key, entriesOfKeys[key.Key.Key].ToList(), shown);

        foreach (var entry in entries)
            entry.IsPicked = IsDrawn(entry) && entry.Gesture!.Key == PickedKey;
    }

    // The entries have the order of the columns, so an entry of the place comes before an entry of a global scope.
    private void Show(ShortcutKey key, IReadOnlyList<ShortcutEntry> entriesOfKey, KeyModifiers shown)
    {
        var entry = entriesOfKey.FirstOrDefault(candidate => candidate.Gesture!.KeyModifiers == shown);
        var isGlobal = entry is not null && ShortcutMap.IsGlobalScope(ShortcutMap.ScopeOf(entry.Name));

        key.Label = entry is null ? null : ShortcutCommands.KeyLabelOf(entry.Name);
        key.IsHere = entry is not null && !isGlobal;
        key.IsEverywhere = isGlobal;
        key.Marks = MarksOf(entriesOfKey, shown);
        key.IsConflict = entriesOfKey.Any(candidate => candidate.IsConflict);
        key.IsPicked = key.Key.Key == PickedKey || key.Key.Key == DrawnGestureOfPointedEntry()?.Key;
        key.IsHeld = key.IsModifier && shown.HasFlag(key.Key.Modifier);
        key.Tip = TipOf(entriesOfKey);
    }

    // The sets of modifiers that hold all the shown ones and more: the smallest first, then Ctrl, Shift, Alt.
    private static List<ShortcutMark> MarksOf(IEnumerable<ShortcutEntry> entriesOfKey, KeyModifiers shown) =>
        entriesOfKey.Select(entry => entry.Gesture!.KeyModifiers)
            .Where(modifiers => modifiers != shown && modifiers.HasFlag(shown))
            .Select(ShortcutMark.Of)
            .Distinct()
            .OrderBy(CountOf)
            .ThenByDescending(mark => mark.HasControl)
            .ThenByDescending(mark => mark.HasShift)
            .ToList();

    private static int CountOf(ShortcutMark mark) => new[] { mark.HasControl, mark.HasShift, mark.HasAlt }.Count(has => has);

    private static string? TipOf(IReadOnlyList<ShortcutEntry> entriesOfKey)
    {
        if (entriesOfKey.Count == 0)
            return null;

        return string.Join('\n', entriesOfKey.Select(entry => $"{KeyGestureToTextConverter.TextOf(entry.Gesture!)}: {UiText.Of(entry.Label)}"));
    }

    // The modifiers of the pointed entry, else the held and the locked ones.
    private KeyModifiers ShownModifiers()
    {
        if (DrawnGestureOfPointedEntry() is { } gesture)
            return gesture.KeyModifiers;

        return (HeldModifiers | LockedModifiers) & DrawnModifiers;
    }

    private KeyGesture? DrawnGestureOfPointedEntry() => PointedEntry is { } entry && IsDrawn(entry) ? entry.Gesture : null;

    // The drawing does not show a gesture with the Windows key.
    private static bool IsDrawn(ShortcutEntry entry) => entry.Gesture is { } gesture && !gesture.KeyModifiers.HasFlag(KeyModifiers.Meta);

    private KeyModifiers ModifierOf(Key key) => Keys.FirstOrDefault(candidate => candidate.Key.Key == key)?.Key.Modifier ?? KeyModifiers.None;

    private void TogglePickOf(ShortcutKey? key)
    {
        if (key is not null)
            TogglePick(key.Key.Key);
    }

    // A column for each scope of the place, then one column with the global scopes.
    private static ShortcutPlace PlaceOf(IReadOnlyList<ShortcutScope> scopes, params string[] names)
    {
        var columns = names.Select(name => (IReadOnlyList<ShortcutScope>)[scopes.Single(scope => scope.Name == name)])
            .Append(scopes.Where(scope => ShortcutMap.IsGlobalScope(scope.Name)).ToList())
            .ToList();
        return new ShortcutPlace(names[0], columns);
    }
}
