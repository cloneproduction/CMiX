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
    private Key? pointedKey;
    private Key? pressedKey;
    private Key? clickedKey;
    private string shownText = string.Empty;

    internal ShortcutKeyboard(IReadOnlyList<ShortcutScope> scopes, IKeyboardLanguage language)
    {
        this.language = language;
        entries = scopes.SelectMany(scope => scope.Entries).ToList();
        var everywhere = new ShortcutColumn("Everywhere in CMiX", scopes.Where(scope => ShortcutMap.IsGlobalScope(scope.Name)).ToList());
        // The List keys also work in the tree.
        Places =
        [
            new ShortcutPlace("Project Tree", [ColumnOf(scopes, "In the Project Tree", ShortcutMap.TreeScope, ShortcutMap.ListScope), everywhere]),
            new ShortcutPlace("Curve Editor", [ColumnOf(scopes, "In the Curve Editor", ShortcutMap.CurveScope), everywhere]),
        ];
        place = Places[0];
        ClickCommand = new RelayCommand<ShortcutKey>(Click);
        DrawKeys();
    }

    public IReadOnlyList<ShortcutPlace> Places { get; }

    // Another list after the user picked another keyboard language in Windows.
    public IReadOnlyList<ShortcutKey> Keys
    {
        get => keys;
        private set => SetProperty(ref keys, value);
    }

    public IRelayCommand<ShortcutKey> ClickCommand { get; }

    // A combo box that loses its selection writes null. The place then stays.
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

    // The drawn key under the pointer. The lists light its lines.
    public Key? PointedKey
    {
        get => pointedKey;
        set
        {
            if (!SetProperty(ref pointedKey, value))
                return;

            clickedKey = null;
            Refresh();
        }
    }

    // The key that the user holds. A modifier key is not here, but in HeldModifiers.
    public Key? PressedKey
    {
        get => pressedKey;
        private set => SetProperty(ref pressedKey, value);
    }

    // Says which shortcuts the keys show, in the language of the application.
    public string ShownText
    {
        get => shownText;
        private set => SetProperty(ref shownText, value);
    }

    public void Press(Key key)
    {
        if (ModifierOf(key) != KeyModifiers.None)
            return;

        PressedKey = key;
        Refresh();
    }

    public void Release(Key key)
    {
        if (PressedKey == key)
            ReleaseAll();
    }

    // The window does not get the release of a key after it lost the focus.
    public void ReleaseAll()
    {
        PressedKey = null;
        Refresh();
    }

    // The page closed. The place stays.
    public void Clear()
    {
        SetProperty(ref heldModifiers, KeyModifiers.None, nameof(HeldModifiers));
        SetProperty(ref pointedEntry, null, nameof(PointedEntry));
        SetProperty(ref pointedKey, null, nameof(PointedKey));
        LockedModifiers = KeyModifiers.None;
        PressedKey = null;
        clickedKey = null;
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
        var drawn = Place.Columns.SelectMany(column => column.Scopes).SelectMany(scope => scope.Entries).Where(IsDrawn).ToList();
        var entriesOfKeys = drawn.ToLookup(entry => entry.Gesture!.Key);
        foreach (var key in Keys)
            Show(key, entriesOfKeys[key.Key.Key].ToList(), shown);

        var lit = PressedKey ?? PointedKey;
        var sought = entriesOfKeys[PressedKey ?? clickedKey ?? Key.None].FirstOrDefault();
        foreach (var entry in entries)
        {
            entry.IsPicked = IsDrawn(entry) && entry.Gesture!.Key == lit;
            entry.IsSought = entry == sought;
        }

        ShownText = TextOf(shown);
    }

    // The entries have the order of the columns, so an entry of the place comes before an entry of a global scope.
    private void Show(ShortcutKey key, IReadOnlyList<ShortcutEntry> entriesOfKey, KeyModifiers shown)
    {
        var entry = entriesOfKey.FirstOrDefault(candidate => candidate == PointedEntry)
            ?? entriesOfKey.FirstOrDefault(candidate => candidate.Gesture!.KeyModifiers == shown);

        key.Label = entry is null ? null : ShortcutCommands.KeyLabelOf(entry.Name);
        key.IsHere = entry is not null;
        key.IsFree = !key.IsModifier && entriesOfKey.Count == 0;
        key.HasMore = entriesOfKey.Any(candidate => candidate.Gesture!.KeyModifiers != shown);
        key.IsConflict = entriesOfKey.Any(candidate => candidate.IsConflict);
        key.IsPressed = IsPressed(key, shown);
        key.Tip = TipOf(entriesOfKey);
    }

    private bool IsPressed(ShortcutKey key, KeyModifiers shown)
    {
        if (key.IsModifier)
            return shown.HasFlag(key.Key.Modifier);

        return key.Key.Key == PressedKey || key.Key.Key == DrawnGestureOfPointedEntry()?.Key;
    }

    private static string? TipOf(IReadOnlyList<ShortcutEntry> entriesOfKey)
    {
        if (entriesOfKey.Count == 0)
            return null;

        return string.Join('\n', entriesOfKey.Select(entry => $"{KeyGestureToTextConverter.TextOf(entry.Gesture!)}: {UiText.Of(entry.Label)}"));
    }

    private static string TextOf(KeyModifiers shown)
    {
        if (shown == KeyModifiers.None)
            return UiText.Of("Shortcuts with no modifier");

        var names = new[] { (KeyModifiers.Control, "Ctrl"), (KeyModifiers.Shift, "Shift"), (KeyModifiers.Alt, "Alt") }
            .Where(modifier => shown.HasFlag(modifier.Item1))
            .Select(modifier => modifier.Item2);
        return UiText.Format("Shortcuts with {0}", string.Join('+', names));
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

    // A click on a modifier key locks it, and a second click unlocks it. A click on another key scrolls the lists to its first line.
    private void Click(ShortcutKey? key)
    {
        if (key is null)
            return;

        if (key.IsModifier)
        {
            LockedModifiers ^= key.Key.Modifier;
            Refresh();
            return;
        }

        // A second click scrolls again, so the sought line goes off first.
        clickedKey = null;
        Refresh();
        clickedKey = key.Key.Key;
        Refresh();
    }

    private static ShortcutColumn ColumnOf(IReadOnlyList<ShortcutScope> scopes, string title, params string[] names) =>
        new(title, names.Select(name => scopes.Single(scope => scope.Name == name)).ToList());
}
