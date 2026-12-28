# Plan: Show the shortcuts on a drawn keyboard

## Purpose

An operator at Dataland learns the shortcuts before a show, and looks one up between two scenes. A list of 46 lines does not
show which keys are free, or what Shift does to a key. A drawn keyboard shows both at one look.

Mockup: `docs/ui-kit/mockups/shortcut-keyboard.html`. The owner tried it and gave the go on 2026-12-28, with the wider Preferences window.

Blender shows a list only. Premiere Pro and Dorico draw the keyboard. Dorico lights the keys that work with the modifier that the user holds.

## Redesign of 2026-12-28

The users did not understand the first design. This section wins over the rest of the plan where the two differ.

| Part | First design | Now |
|---|---|---|
| Place | A row with Tree, List, Curve | The box "Area": Project Tree, Curve Editor |
| Key that does something | A hue for each modifier | Brighter, as a control that is on |
| Key that the user holds, modifier that is on | Filled with its hue | The white outline |
| More shortcuts with other modifiers | The letters C, S and A | One dot |
| Conflict | A muted red dot | A red "!" |
| Lists | Three columns of cards | Two cards, the area and Global, with a card for each group |
| Keyboard | American only | The keyboard language of Windows: American, German, French and others |
| Low window | The page scrolls | The keyboard becomes smaller, only the lists scroll |

The tokens of the first design are gone: four colors, `WarningMuted` and five sizes. The redesign adds no token.

## What the owner sees

```
BEFORE: Preferences, Keymap             AFTER: Preferences, Keymap
┌──────────────────────────┐            ┌──────────────────────────────────────┐
│              [Reset All] │            │ [Tree|List|Curve]  legend [Reset All]│
│ Edit                     │            │ ┌──────────────────────────────────┐ │
│   Undo         Ctrl+Z    │            │ │ the keyboard                     │ │
│ File                     │            │ └──────────────────────────────────┘ │
│   New Project  Ctrl+N    │            │ Tree          List         Edit      │
│ Window                   │            │   Open Enter    Add Sh+A     Undo    │
│ Tree                     │            │   ...           ...        File      │
│ List                     │            │                            Window    │
│ Curve                    │            └──────────────────────────────────────┘
└──────────────────────────┘
```

| The user does | The keyboard shows |
|---|---|
| Nothing | The shortcuts with no modifier. A key with more shortcuts has marks: S, C, A or a pair such as S A |
| Holds Shift, or clicks Shift | The shortcuts with Shift. The Shift keys are filled. The marks that stay need one more modifier |
| Clicks Shift again | Shift is off |
| Clicks Tree, List or Curve | The keys of that place, and the keys that work everywhere |
| Clicks a key, or presses it | The key has a white frame. A second click takes it away, a second press does not. Its lines in the list are lit, and the first one scrolls into view |
| Puts the pointer on a line of the list | The key and the modifiers of that shortcut light up |
| Changes a shortcut in the list, as today | The key changes at once. A conflict shows the dot on the key and in the list, as today |

Colors: Ctrl orange, Shift blue, Alt green. Each mark also has the letter, so the color is never the only sign.
A key of the place is `AccentMuted`. A key that works everywhere is `SurfaceOn`. A free key is `SurfaceCard`.

## What was found

| Fact | Where |
|---|---|
| The window already holds the modifiers that the user holds: `KeyHintPointer.HeldModifiers`, for each window | `CMiX.UI/KeyHints/KeyHintPointer.cs:32` |
| It stays set when the window loses the focus with Alt held (Alt+Tab): the key up goes to the other application. It corrects itself only at the next move of the pointer in the window. The footer of the main window has the same fault | the same file: only `OnMoved`, `OnKeyDown` and `OnKeyUp` write it |
| Preferences and the Log share one first size, 640 by 420, from two tokens in the theme of `WindowOwned` | `WindowOwned.axaml:52` |
| The page of a tab scrolls. The views do not | `TabControl.axaml:203` |
| The conflicts are ready: `ShortcutMap.ConflictPartnersOf`. The List keys also work in the tree: `AreTreeAndList` | `ShortcutMap.cs` |
| The joined buttons are the theme `ListBoxInline` | `PanelSide.axaml:122` |

## Limits

- The drawing is a US keyboard. A gesture holds a letter, not a place, so on a French keyboard the drawn Q is still the key Q. Only its place differs.
- A shortcut with a key that is not drawn (the number pad) or with the Windows key shows in the list only.
- Escape is drawn. It closes Preferences, as today, so a press of it picks nothing.
- Tab, and the keys that the control with the focus uses (Space, Enter and the arrows on the joined buttons), pick no key. A click on the drawn key always does.
- The three columns become narrow in a narrow window, and a long name ends with an ellipsis, as in the list today.
- No drag of a shortcut from key to key. The list stays the one place to change a shortcut.

## Names

| Name | Kind | Why |
|---|---|---|
| `ShortcutKeyboard` | new, state in `Shell/Settings/Shortcuts` | The family `Shortcut...`: Map, Table, Scope, Entry |
| `ShortcutPlace` | new | A choice of the joined buttons: a name and the scopes that work there |
| `ShortcutKey` | new | One drawn key: its text, its place, its label, its marks |
| `ShortcutMark` | new | The modifiers of one more shortcut of the key |
| `KeyboardLayout`, `KeyboardKey` | new, a pure table | Where each key is, in units of one key |
| `PanelShortcutKeyboard` | new view in `Views/Shell/Settings` | Kind first: Panel |
| `PanelKeyboardKeys` | new layout panel, next to the view | It places the keys by their units |
| `ShortcutCommands.KeyLabelOf` | new | The short name for a key. `LabelOf` stays for the list |
| `ShortcutTable.Scopes` | keeps | All scopes. The tests and `ShownTexts` read it |
| `SettingsShortcut` | keeps | It gets the keyboard above the lists |
| `KeyCtrl`, `KeyShift`, `KeyAlt` | new roles, three aliases as `SoloOn` | Of `StatusWarning`, `Blue` and `Green`, the colors of the mockup. The word Modifier is an effect in CMiX, so the family is `Key` |
| `TextKey` | new role, an alias of `SurfaceWindow` | The dark letter on these three colors, as in the mockup. `TextOn` is white |
| `ButtonKeyboard` | new theme, in the resources of the view | The look of one drawn key |
| `KeyboardKeySize` (48, twice `ControlHeightMD`), `KeyboardListsMinHeight` (96, four times), `WindowPreferencesWidth` (1160), `WindowPreferencesHeight` (640) | new sizes | The mockup |

The nearest control for `PanelShortcutKeyboard` is `ListGroupedSearch`: both show entries from a view model and pick one. They share no part,
because a key has a fixed place and a list does not. The nearest layout panel for `PanelKeyboardKeys` is `UniformGridPositioned`. It gives each
child the same size, and the keys have eleven different widths. So both parts are new.

Architecture: Model View ViewModel, as the rest of the Studio. `ShortcutKeyboard` holds the state and has no control in it. The simplest option is good enough: each change makes the state of all 84 keys again.

## Phases

Status: done on 2026-12-28. The owner looks at it in the Studio.

Each step is one commit. Complexity: 1 is Sonnet, 2 to 4 is Opus, 5 is the main agent.

### Phase 1: the ground

**1.1 The held modifiers end with the focus of the window.** Complexity 2. The fix is in `KeyHintPointer`, so the footer of the main window gets it too.

```csharp
// before: no handler for a window that is no longer active
// after, in the static constructor
WindowBase.IsActiveProperty.Changed.AddClassHandler<WindowBase>(OnIsActiveChanged);

private static void OnIsActiveChanged(WindowBase window, AvaloniaPropertyChangedEventArgs e)
{
    if (!window.IsActive)
        window.SetValue(HeldModifiersProperty, KeyModifiers.None);
}
```

The next key down after the return sets the modifiers again. Test: `Deactivate_WithAltHeld_ClearsTheHeldModifiers`, which does it twice, in `KeyHintPointerTests`. It deactivates the window as `PopupCloseTests` does, with the callback of the platform.

**1.2 Preferences has its own first size.** Complexity 2. `WindowOwned` gets two properties. Its theme gives the default, so the Log keeps 640 by 420.

```xml
<!-- before, in the template -->
Width="{DynamicResource WindowOwnedWidth}" Height="{DynamicResource WindowOwnedHeight}"
<!-- after: setters of the theme, then the template -->
<Setter Property="FirstWidth" Value="{DynamicResource WindowOwnedWidth}" />
<Setter Property="FirstHeight" Value="{DynamicResource WindowOwnedHeight}" />
Width="{TemplateBinding FirstWidth}" Height="{TemplateBinding FirstHeight}"
<!-- WindowPreferences.axaml -->
FirstWidth="{DynamicResource WindowPreferencesWidth}" FirstHeight="{DynamicResource WindowPreferencesHeight}"
```

When the screen is smaller than the window, the window takes the size of the working area. A pure function computes it, as `WindowDock.Compute`, and `OnOpened` applies it once:

```csharp
// WindowFit: the size of a window on a working area in screen pixels
public static Size Compute(PixelRect workingArea, double scaling, Size size) =>
    new(Math.Min(size.Width, workingArea.Width / scaling), Math.Min(size.Height, workingArea.Height / scaling));
```

The user can still make it smaller: the keyboard then shrinks (step 3.1). Tests: `Show_Preferences_HasItsOwnFirstSize`, `Compute_AWindowLargerThanTheScreen_GivesTheWorkingArea` at a scaling of 1.5, and
`Open_ALongEntry_OpensTheWindowAtItsFirstSize` and `Show_AnOwnedWindow_GivesItsContentTheFirstSize`, which are there today and stay. `DialogPreferencesTests` reads the new tokens. `GeometryScaleTests` gets the two sizes in `Allowed`: the owner chose them with the mockup.

Owner check: open Preferences and the Log. Preferences is wide, the Log is as before.

### Phase 2: the state of the keyboard, with no view

**2.1 `KeyboardLayout`.** Complexity 2. A pure table of 84 keys in `Shell/Settings/Shortcuts`, an `IReadOnlyList` for `StaticStateTests`: the `Key`, the text, X, the row and the width in units.

```csharp
public sealed record KeyboardKey(Key Key, string Text, double X, int Row, double Units)
{
    // Shift, Control or Alt for a modifier key, else None.
    public KeyModifiers Modifier { get; init; }
}
```

Tests in `KeyboardLayoutTests`: no two keys overlap, each row of the main block ends at 15 units, each `Key` is there once, and every default gesture of `ShortcutMap` has its key on the drawing.

**2.2 The short names of the keys.** Complexity 2. `ShortcutCommands.KeyLabelOf(name)`: a table for the long names, else `LabelOf`.

| Label in the list | On the key | Label in the list | On the key |
|---|---|---|---|
| Expand or Collapse | Expand | Next Panel | Next panel (as the list) |
| Collapse Others | as the list | Previous Panel | as the list |
| Expand the Branch | Expand branch | Maximize the Area | Maximize |
| Close One Level | Close level | New Project | New |
| Open One Level | Open level | Open Project | Open file |
| Clear the Search | Clear search | Save Project | Save |
| Reveal the Selected Entry | Reveal | Save Project As | Save as |
| Hide or Show | Hide | Redo (Alternative) | Redo |
| Show All Entries | Show all | Delete Everywhere | as the list, because Delete all says something else |
| Grab the Entry | Grab | Remove Point | Remove |
| Context Menu | Menu | Copy Curve, Paste Curve | Copy, Paste |
| Focus the Tree | Focus | Finer Grid, Coarser Grid | as the list |

The new words go into `Texts.zh-Hans.resx`, with the words that the long names use there. `ShownTexts` reads the short names too. Tests: `MissingWordTests`,
`StaleWordTests`, `TextsFileTests`, and `KeyLabelOf_EveryName_IsNotLongerThanItsLabel`.

**2.3 `ShortcutKeyboard`, `ShortcutPlace`, `ShortcutKey`, `ShortcutMark`.** Complexity 4.

```csharp
public sealed class ShortcutKeyboard : ObservableObject
{
    public IReadOnlyList<ShortcutPlace> Places { get; }   // Tree (Tree, List), List (List), Curve (Curve)
    public ShortcutPlace Place { get; set; }
    public IReadOnlyList<ShortcutKey> Keys { get; }
    public KeyModifiers HeldModifiers { get; set; }       // the view writes it from the window
    public KeyModifiers LockedModifiers { get; }          // a click on a modifier key
    public ShortcutEntry? PointedEntry { get; set; }      // the line under the pointer
    public Key? PickedKey { get; }
    public void Pick(Key key);                            // a press: a held key repeats, and a modifier key is ignored
    public void TogglePick(Key key);                      // a click: a second click clears it, a modifier key locks
    public void Clear();                                  // the page closed
}
```

The rules, each with a test in `ShortcutKeyboardTests`:

- The shown modifiers are those of the pointed entry, else held and locked together.
- A key shows the entry of the place or of a global scope whose gesture has the key and exactly the shown modifiers. With a conflict, the entry of the place comes first.
- A mark is there for each other set of modifiers that holds all the shown ones. Two entries with the same set give one mark. The order is by the count, then Ctrl, Shift, Alt.
- A key has the conflict dot when one of the entries of the place on this key has `IsConflict`, the same rule as the dot in the list.
- The tooltip has one line for each shortcut of the key: `Shift+E: Expand the Branch`. A free key has no tooltip.
- An entry has `IsPicked` when its gesture has the picked key.
- `Pick` two times keeps the key. `TogglePick` two times clears it.
- A change of the map, of the place or of the language makes the keys again.
- The same `ShortcutKey` objects stay, and only their properties change. So a click does not make 84 controls again.

`ShortcutTable` makes the keyboard in its constructor and gives it as `Keyboard`. `ShortcutTable` calls `Keyboard.Refresh()` at the end of `RefreshEntries`.

`ShortcutPlace.Columns` gives the lists under the keyboard: for Tree, the columns Tree, List and Edit + File + Window.

### Phase 3: the view

**3.1 `PanelKeyboardKeys` and `PanelShortcutKeyboard`.** Complexity 5. The colors and the size tokens come in this step, with their first use.

- One `ItemsControl` on `Keys`, with `PanelKeyboardKeys` as its panel. The container theme binds X, Row and Units.
  A key is `Units * (size + gap) - gap` wide. The row of the function keys is `ControlHeightMD` high, the others `KeyboardKeySize`.
- Each key is a `Button` that takes no focus, so Tab does not stop 84 times. The states are classes: `here`, `everywhere`, `picked`, `held`.
- A mark is a row of letters, each on its color, in `FontSizeXS` with `CornerRadiusAll`. The mockup has 8 and a radius of 2, and the Studio has no such size.
- A modifier key at rest has its name in its color. It has no line under it, other than in the mockup. A held one is filled, with `TextKey`.
- `KeyboardKeySize` is a named sum in `GeometryScaleTests`: two times `ControlHeightMD`. The gap between the keys is `SpacingSM`. The arrows start at 15.25 units, so no token is there for that gap.
- A `Viewbox` with `StretchDirection="DownOnly"` holds the keys. In a narrow window the keyboard shrinks and is never cut.
- The label has `FontSizeXS`, two lines at most, and an ellipsis after that. The comment of `FontSizeXS` in `Typography.axaml` gets this use.
- The label goes through `{ui:Text {Binding Label}}`. The cap, the letter of a mark and the tooltip are three lines in `Allowed` of `TextBindingTests`, with the reasons that are there today:
  the keys of a gesture, and a property that calls `UiText`.
- The caps stay in English, as the names of the keys do today. `PseudoLanguageTests` counts the view as a place that shows keys. `NamesInEnglish.IsGesture` gets the words
  Esc, Backspace, Caps, Win, Menu, Insert, Home, End, PgUp, PgDn. It is only used for a text that is a key, so the word Menu of CMiX still needs its translation.
- The roles go into `docs/ui-library.md` in this step: the family `Key`, and the place `Key` of the family `Text`.

Tests in `PanelShortcutKeyboardTests`: the place of Q, of Space and of Up in pixels, no cut label in English and in Chinese for every place and every set of
modifiers, the color of each state, the contrast of the letter on each mark (4.5 or more), a click on Shift two times, and a window of half the width that shows all of the keyboard.

**3.2 The Keymap page.** Complexity 5. `SettingsShortcut` gets the bar (the places, a hint, the legend, Reset All), the keyboard and the columns.

```xml
<!-- before -->
<ItemsControl x:Name="scopeList" ItemsSource="{Binding Scopes}">
<!-- after: one ExpanderIndented per scope as before, in the columns of the place -->
<ItemsControl x:Name="columnList" ItemsSource="{Binding Keyboard.Place.Columns}">
```

- The code behind connects the window to the state and has no logic: it binds `HeldModifiers` from `KeyHintPointer`, it gives a key down that nobody handled to `Pick`,
  and it calls `Clear` when the page closes. It removes its handlers there, so an open and close leaves nothing behind.
- A box that records takes the key first and handles it, so a new shortcut does not pick a key.
- A pick scrolls the lit lines into view. The code is `ui:BringIntoView.When="{Binding IsPicked}"`, which is there today.
- The keyboard stays in view: the lists have a scroll area of their own, with a transparent background so the wheel works over a gap. The height of the page is the height
  of the view of the tab. With no tab around it the height stays free. The lists have a least height (`KeyboardListsMinHeight`, four times `ControlHeightMD`), so a low window scrolls the page again.

```xml
MinHeight="{Binding $parent[ScrollViewer].Viewport.Height}"
```

  A fixed height cuts the page in a low window, so it is a least height. The lists are in `PanelRoomLeft`, a new small panel that asks only for its
  own least height. The test makes the window lower and higher, two times.

Tests: in `SettingsShortcutTests`, the tests of all names and of the order of the headers change to one test per place, and one that all places together show every name.
In `DialogPreferencesTests`: `Show_TheKeymapPage_ShowsOneOpenCardPerScopeUnderResetAll` counts the scopes of the place, `Wheel_OverTheGapBetweenTwoKeyBoxes_ScrollsThePage` reads the scroll area
of the lists, and `Pick_ChineseThenEnglish_TranslatesTheFourPagesAtOnce` skips the caps and the letters of the marks.
New: `KeyDown_Shift_ShowsTheShiftShortcuts`, `KeyDown_E_LightsItsLines`, `Point_ALine_LightsItsKeyAndItsModifiers`, `Record_AShortcut_PicksNoKey`,
`Pick_AKeyBelowTheView_ScrollsItsLineIntoView`, `Close_ThePage_ClearsTheLockAndTheHandlers`, done twice.

Owner check: the list of the mockup answer, in the Studio.

**3.3 The documents.** Complexity 1. The section Keyboard shortcuts and the section Preferences of `docs/DEVELOPMENT.md`. The sentence "A red dot marks a gesture" stays, with the keyboard next to it.

### End of the plan

Tier 2, once: the suites of CMiX.UI and of the Studio, because no file of the Core changes.

## Risks

| Risk | What keeps it away |
|---|---|
| Another session changes `Texts.zh-Hans.resx` or the texts at the same time | Commit by path, and read the diff of the file before the commit |
| A key press in Preferences runs a command of the main window | The keys of the main window are its own `KeyBindings`. A test presses Ctrl+Z in Preferences and reads the undo list |
| 84 buttons make the page slow to open | The keys are made once per open of the page. A test counts the key buttons that a hold of Shift makes: zero. The marks of a key are made again |

## What changed during the work

- `PanelRoomLeft` is new, see step 3.2.
- The page clears the keyboard after it left the window. A clear during the leave broke the marks, and the next click on Shift threw. `Close_ThePageTwoTimes_ClearsTheStateAndStopsTheKeys` holds it.
- A function key is low, so its marks are beside its name.
- `LineHeightXS`, `PaddingKeyboardKey` and `PaddingKeyboardMark` are new tokens. The owner has not seen them yet.

## Review

Fable 5.2 reviewed this plan on 2026-12-28 and found ten faults. All are corrected above. The four large ones: the height of the page had no code, three tests
that break had no name, a held key made the frame blink, and the small screen had no code.
