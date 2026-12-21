# Add browser plan

## Purpose

An operator at Dataland adds a layer, a filter, a texture or a modifier while a show is set up, and again during a live
tweak. Today every Add popup opens its categories as submenus beside the popup, and the side of a submenu depends on the
edge of the window. This plan replaces the submenus with one flat list in the popup: a header per group, only what the
selected node can take, a Recent group at the top, and a search on the name and the path.

## The design, as the owner approved it

The mockups are `docs/ui-kit/mockups/add-browser-tree.html` (version Flat, hidden) and `docs/ui-kit/mockups/add-browser.html`.

- One flat list in the popup. Nothing opens beside the popup.
- A header for each top group (Composable, Content, Texture, Filter, Modifier). A sub header for each category
  (Filter, then Color, Blur, Distortion, ...). A popup of one type (Add Filter) shows its categories as its top headers.
- A header is text only. Each entry shows the kind square of its top group, then its name (mockup, `item()` and `header()`).
- An entry that the selected node cannot take is hidden, not greyed. A header with no entry left is hidden too.
- A Recent group at the top: the first 5 entries of the history that the popup can take. No Recent group when none fits.
  The history holds the last 20 different picks, newest first, and stays after a restart. One history for every Add popup.
- While the user types, the headers hide and the matches show in one level. Each word of the text must be in the name or
  in the path of the entry ("Filter Color"). The case and the spaces do not count: `colorgrading` finds Color Grading.
  Order: the Recent entries, then a match of every word in the name, then the other matches. An entry shows once.
- At the right end of an entry, a muted label gives the type of the entry ("Filter", "Modifier"). Only Tree Add shows it.
  A popup of one type shows no label.
- The popup keeps one width at rest and while the user types: `AddPanelWidth` goes from 200 to 240.

### How the references do it

- Blender 4.0: Add menus keep cascading submenus. A user types in an open Add menu to search it, and "Recently searched
  items are now at the top of search lists" (release notes 4.0, User Interface). A drag from a socket opens a search of
  compatible nodes only (manual, Node Editors).
- TiXL: `SymbolBrowser.cs` is one search field over one flat list, with no category browsing.
- vvvv gamma: "Connectable Nodes" lists only what fits a link. tonfilm (forum 20112, #11): "as soon as you type something,
  the list is flat". Users ask for recent and often used nodes first (#8, #83, #91).
- Unreal: the context menu has "Context Sensitive", on by default, which filters the menu by the context. Its categories
  open in place. Favorites live in the separate Palette panel.

The plan takes the flat list of TiXL, the filter by context of vvvv and Unreal, and the recent first of Blender.

## Questions for the owner before phase 1

Each question has a recommendation. The steps use the recommendation until the owner answers. One question at a time.

| # | Question | Recommendation and reason |
|---|---|---|
| Q1 | What goes under the pointer when a popup opens `UnderCursor`? Today `PanelAdd` puts the entry used last there (`PanelAdd.cs` lines 41 to 126), and `PanelAddTypes` puts the search field there. | Decided by the owner (2026-12-21): an Add popup always opens on its first item, the search field, never on the entry used last. The last pick is the first Recent entry, one entry below the field. A context menu keeps its rule: the first item on the first open, then the entry used last. Step 7.1 writes this into CLAUDE.md and DEVELOPMENT.md. |
| Q2 | How does the user open the Add panel of the tree? | Decided by the owner (2026-12-21): Shift+A only. Phase 0B removes the Add entry of the tree menu and hides the toolbar over the tree (`ToolbarProjectTree`). The toolbar keeps its code. |
| Q7 | The hidden toolbar also holds the Clear solo button: the lit S that shows while a solo is on, and clears every solo on a click (`ToolbarProjectTree.axaml` line 52). It hides with the toolbar. Is that good? | Decided by the owner (2026-12-21): yes, it hides with the toolbar. While it is hidden, nothing in the tree shows that a solo is on. |
| Q8 | Ctrl+Right opens the Add panel beside the cursor entry of the tree (`TreeAddBeside`, `TreeKeyInput.cs` line 60). Does it stay? | Decided by the owner (2026-12-21): remove it (step 0.4). Shift+A is the one way to add. |
| Q3 | How many entries show before the list scrolls? Today 10 (`ListGroupedSearch.VisibleEntries`, line 139). The mockup shows about 16 (`max-height: 440px`). | Decided by the owner (2026-12-21): 16 for the Add popups. A list of 100 entries in 10 rows hides most of a group. |
| Q4 | The new words Recent (the group), Remember (the verb of the history) and the name of the label at the right end. | Decided by the owner (2026-12-21): Recent, `Remember` and `TypeLabel`. |
| Q5 | Where is the history file? | Decided by the owner (2026-12-21): in `studio-settings.json`, key `Interface.RecentAdds`, with the other user settings. It is not project data. |
| Q6 | The mockups `add-browser.html`, `add-browser-tree.html` and the old `add-filter-panel.html`. | Decided by the owner (2026-12-21): remove the three files in step 7.2, after the Studio check. Ask the owner once more before the removal. |

## Facts from the code

Each fact names the line that proves it.

- `ListGroupedSearch` already has the flat look at rest: with `Collapsible="False"` and `GroupsOpenBeside="False"`, a header
  is a name only and its items always show (`ListGroupedSearch.axaml.cs`, `IsOpen` line 199 and `ShowEntries` line 346).
  `CollapseFrom` and `StartsOpen` do nothing when `Collapsible` is false (line 199).
- Three views use `ListGroupedSearch`: `PanelAdd`, `PanelAddTypes` and `SelectorPreset`. `SelectorPreset` shows no search
  field (`SelectorPreset.axaml` line 30, `ShowsSearch="False"`) and sets no `KindIconKey`. So a change of the search or of
  the kind icon reaches only the Add popups.
- The submenus come from `GroupsOpenBeside="True"` (`PanelAddTypes.axaml` line 11, `PanelAdd.cs` line 39) and from a
  `PickerItem` with a `Group` (`PanelAdd.ToPicker`). `ListGroupedSearchCard` shows them.
- `PanelAdd` uses the nesting for its anchor too: `lastPickedId` (line 42), `candidate.Leaves` (line 103) and
  `item.Group` in `HoldsPickedLast` (lines 117 to 126).
- A greyed entry comes from `TreeAddCatalogue.GroupsFor`, which gives every entry with `Enabled: false` when the target
  cannot take it (`TreeAddCatalogue.cs` line 37), and from `PanelAdd.ToPicker`, which keeps it.
- A header is dimmed when its group has no enabled item (`ListGroupedSearchEntries.DimWhenEmpty`, lines 141 to 147, and
  `PickerGroup.HasEnabledItems`, line 14). A group with no item at all is dimmed too.
- With kind icons, a header has the icon and its text starts at `IconSize + SpacingIcon` (24). An item has no icon and its
  text starts at `SpacingSM` (4) (`ListGroupedSearchEntries.cs` lines 28 to 32 and 119 to 125).
- `SearchRules.Matches` already ignores the case and the white space: `Matches("ColorGrading", "Color Grading")` is true
  (`SearchRulesTests.cs` line 51). It removes the spaces of the query too, so `filter blur` must be one run of letters in
  one text. A match on two texts by word does not exist yet.
- A search shows the header of a group with a match (`ShowEntries`, `headerShows`, line 355), in the order of the groups.
  There is no rank.
- Left with an empty field raises `Cancelled` (`ListGroupedSearchKeys.cs` lines 56 to 59). Right and Left open and close
  a group or a card (lines 46 to 54).
- The Add Filter button of a card (`ListCardModifier.OnAddRequested`, line 118) opens `PanelAdd` with one group with no
  header, whose items are the categories of `TreeAddCatalogue.CategoryEntries`.
- The modifiers of `PanelAddTypes` come from `AddableTypes.ForOwner`, which keeps only what the owner can hold
  (`AddableTypes.cs` line 30). This list is already the hidden model.
- `PanelAddTypes.Discover` runs when `PanelOwner` or `Interface` changes (`PanelAddTypes.axaml.cs` lines 37 and 38), at
  the load of the XAML, before the control is in a window. It runs once.
- The ids: `TreeAdd.Id` is `TreeAddIds.ForType(type)` for a filter, a source and a modifier (`TreeAddCatalogue.cs` lines 40
  and 53, `ListCardModifier.axaml.cs` line 130). `PanelAddTypes` picks a `Type`, so `TreeAddIds.ForType(type)` gives the
  same id. `ForType` uses `type.Name` (`TreeAddIds.cs` line 20).
- User settings: `StudioSettings.Interface` is an `InterfaceSettings` in `studio-settings.json`. `InterfaceState` is its live
  copy, made in `StudioServiceCollectionExtensions` line 63. The file saves on close (`MainWindow.axaml.cs` line 51,
  `SyncSetup.cs` lines 155 and 156).
- `PanelAdd` is one per window: `PanelAdd.Of` walks `PopupRoot.ParentTopLevel` to the window and keeps the panel in an
  attached value of the window (`PanelAdd.cs` lines 58 to 75). `MainWindow.axaml.cs` line 123 is the read of its `Main`.
- `AddPanelWidth` is 200 in `Geometry.axaml` line 153. `GeometryScaleTests` line 64 names its value.
- The muted brush exists: `TextMutedBrush` (`EntryContent.axaml` line 66).

## Comparison with the control that exists

The add browser is `ListGroupedSearch` with no card, not a new control. Part by part:

| Part | Today | After | Shared part |
|---|---|---|---|
| Frame | `PopupCard` with `PopupTitle` | same | `PopupCard` |
| Search field | `TextBoxSearch` (`PART_Search`) | same | `TextBoxSearch` |
| Openers of the tree panel | Shift+A, the + of the toolbar, the Add entry of the tree menu, Ctrl+Right | Shift+A only (Q2). The toolbar is hidden. | `TreeMenus` |
| Header | `HeaderEntry`, kind icon and name | name only | `ListGroupedSearchEntries.HeaderEntry` |
| Sub header | none (a card) | a header one step in | `HeaderEntry` |
| Entry | `EntryOfItem`, name, theme `ContentControlEntry` | kind square, name, muted label at the right end | `ContentControlEntry` (`Entry`), `AppIcon`, `TextMutedBrush` |
| Group entry with arrow | `GroupEntryOpensBeside`, `ItemEntryOpensBeside`, class `opens` | removed | none |
| Card beside | `ListGroupedSearchCard`, `CardEntry` | removed | none |
| Keys | `ListGroupedSearchKeys`: Right and Left open and close a group or a card | Up, Down, Enter, Escape, and Left with an empty field | `PickerKeys` |
| Search | `SearchRules.Matches` on the text, headers shown | each word on the text or the path, ranked, no header | `SearchRules` |
| Width | `AddPanelWidth` 200 | `AddPanelWidth` 240 | token `AddPanelWidth` |

## Names

The compiler does not check a name in XAML. Each new name follows the order of the words in CLAUDE.md.

| Name | Change | Reason |
|---|---|---|
| `ListGroupedSearch`, `PickerGroup`, `PickerItem` | keep | The control and its data stay. |
| `PickerItem.TypeLabel` | adds (Q4, decided) | The muted label at the right end. |
| `PickerItem.Path` | adds. Candidates: `Path`, `SearchPath`, `Keywords` | The text the search reads besides the name. It does not show. |
| `PickerGroup.IsSub` | adds. Candidates: `IsSub`, `Level` (an int), `IsCategory` | A sub header is one step in. |
| `PickerGroup.RanksFirst` | adds. Candidates: `RanksFirst`, `IsRecent`, `Pinned` | The matches of this group come first in a search. |
| `ListGroupedSearch.ShowRankedMatches` | adds (private) | Fills the visible entries of a search in the order of the rank. |
| `SearchRules.MatchesEveryWord` | adds. Candidates: `MatchesEveryWord`, `MatchesWords` | Each word of the query on one of two texts. |
| `RecentAddsState` | adds. Candidates: `RecentAddsState`, `AddHistoryState` | The live copy of the history ("...State" in CMiX). |
| `RecentAddsState.Remember` | adds (Q4, decided) | Puts a pick first. `AddItem` is the word of the lists, so it is not used. |
| `RecentAddsState.IdsAmong` | adds. Candidates: `IdsAmong`, `ShownIds` | The ids that the popup can take, newest first. |
| `InterfaceSettings.RecentAdds` | adds | The JSON key of the history. |
| `Main.RecentAdds` | adds | The window model gives the history to `MainWindow`. |
| `PanelAdd.RecentAddsProperty`, `PanelAdd.RecentAddsOf` | adds | The history as an attached value of the window, found as `PanelAdd.Of` finds the panel. |
| `PanelAdd.ToPickers` | adds, replaces `ToPicker` | Gives a header, its adds, and one sub header per item that holds a group. |
| `PanelAdd.AnchorEntry` | changes (Q1) | Gives the search field. |
| `PanelAdd.lastPickedId`, `IsPickedLast`, `HoldsPickedLast` | remove (Q1) | The anchor is the search field. |
| `ToolbarProjectTree`, `ToolbarProjectTreeTests` | keep, hidden (Q2) | The owner may show it again. |
| `MenuItemAddPanel`, `PanelAddHover`, `PanelAddHoverTests` | remove (Q2) | The tree menu has no Add entry. |
| `TreeAddBeside` | removes (Q8) | Ctrl+Right opens nothing. |
| `PanelAddOptions.PassThrough` | removes (Q2) | Its opener, the Add entry of the menu, goes in step 0.2. |
| `PanelAddOptions.ShowsTip` | removes (Q8) | Its last opener, Ctrl+Right, goes in step 0.4. |
| `PanelAddOptions.ShowsSearch` | keeps | The + of the hidden toolbar uses it. |
| `ContextMenuPrefab.DefaultAnchorOf` and its `addPanel` parameter | remove (Q2) | The menu has no Add entry. |
| `GroupsOpenBeside`, `OpensBeside`, `HighlightedOpensBeside`, `OpenCardFromKeys`, `NewCard`, `Card` | remove | No user is left after phase 3. |
| `ListGroupedSearchCard` | removes | No user is left after phase 3. |
| `ListGroupedSearchEntries.GroupEntryOpensBeside`, `ItemEntryOpensBeside`, `CardEntry`, `EntryOpensBeside` and the style class `opens` | remove | They serve the card only. |
| `PickerItem.Group`, `PickerItem.OpensGroup`, `PickerGroup.Leaves` | remove | `PanelAdd` makes the sub headers itself. |
| `TreeAdd.Group`, `TreeAddGroup.Leaves`, `TreeAddCatalogue.CategoryEntries` | keep | The catalogue keeps its shape. `PanelAdd.ToPickers` turns a group of an item into a sub header. |
| `AddPanelWidth` | keeps, value 200 to 240 | Only the value changes. |

## Phase 0: probes

CLAUDE.md asks for a probe test of each Avalonia claim before the owner reads the plan. These three probes run before the
go. They are tests in `CMiX.UI.Tests/Controls/Pickers/ListGroupedSearchProbeTests.cs`, removed at the end of the plan.

#### Step 0.1: three probes (complexity 2)

- `Probe_MoveAnEntryInTheStackPanel_KeepsItsClassesItsHandlerAndThePointerOver`: a `ContentControl` with the class
  `highlighted` and a pointer over it moves by `Children.Move`. The probe reads its classes, its `:pointerover` and a
  `PointerReleased` handler after the move. The risk is the state of the pointer, not the handler.
- `Probe_AttachOfAParent_RunsBeforeTheAttachOfItsChild`: a `UserControl` sets the `Groups` of its child list in its own
  `OnAttachedToVisualTree`. The probe proves that the list then builds its entries once, with those groups (step 4.2).
- `Probe_ANameAndALabelDockedRight_EndTheNameInAnEllipsisBeforeTheLabel`: a `DockPanel` of 240 holds a label docked right
  and a long name with `CharacterEllipsis`. The probe measures that the name ends before the left of the label.

Check: the three probes pass. Their results go into the plan before the go.

Results (2026-12-21, 3 passed):
- Move: `Children.Move` does not detach the child (0 `DetachedFromVisualTree`). The child keeps the class `highlighted`,
  and a click at its new place runs its handler once. The child loses `:pointerover` and gets it back only when the
  pointer moves onto it. So the list sets the highlight from the index, never from `:pointerover` (step 2.3).
- Attach: the parent attaches first, then the child. The list builds its entries once, with the groups that the parent
  set (step 4.2 holds).
- Ellipsis: in a dock of 240 with a gap of 8, the name box is x 0 to 152 and the label box is x 160 to 240. The name ends
  in an ellipsis (step 2.1 holds).

## Phase 0B: remove or hide the other openers of the tree (Q2)

After this phase, Shift+A is the one way to open the Add panel of the tree. The phase comes first, so phase 3 does not
change the tests of parts that go away.

#### Step 0.2: remove the Add entry of the tree menu (complexity 3)

Files: `Tree/Input/TreeMenus.cs`, `Views/Shell/Menus/ContextMenuPrefab.cs`, `MenuItemAddPanel.cs` (removed),
`PanelAddHover.cs` (removed), `PanelAddOptions.cs`, `PanelAdd.cs`, `PanelAddHoverTests.cs` (removed), `TreeMenusTests.cs`,
and the menu tests that a search for `ListAdd`, `addPanel` and `MenuItemAddPanel` finds.

```csharp
// TreeMenus.CreateMenu, today
addPanel: new MenuItemAddPanel(PanelAdd, () => project.GetAddGroups(node), Primary: true),
gestureOf: command => project.Shortcuts[command]);
// After
gestureOf: command => project.Shortcuts[command]);
```

```csharp
// ContextMenuPrefab, today
var builder = new ContextMenuTitled(entry, menuKey, title, DefaultAnchorOf(addPanel));
// After: the default goes in the task of the context menus (first item on the first open)
var builder = new ContextMenuTitled(entry, menuKey, title, ShortcutCommands.ListDuplicate);
```

`MenuItemAddPanel` and `PanelAddHover` have no user left. `PanelAddOptions.PassThrough` (the menu that kept the pointer)
and its use in `PanelAdd.ShowAt` go with them.

Studio check:
1. Right click a tree entry and the empty part of the tree: the menu has no Add entry.
2. Shift+A on a layer still opens the Add panel.

#### Step 0.3: hide the toolbar over the tree (complexity 1)

Decided by the owner (2026-12-21): the toolbar is hidden, not removed, so it can come back with one line. Its code and its
tests stay.

Files: `Views/Tree/PanelProjectTree.axaml`, `ToolbarProjectTreeTests.cs`, `TreeMenusTests.cs`.

```xml
<!-- PanelProjectTree.axaml, today -->
<ViewsTree:ToolbarProjectTree
    Background="{DynamicResource SurfaceToolbarBrush}"
    DockPanel.Dock="Top"
    Padding="{DynamicResource PaddingContent}" />
<!-- After -->
<ViewsTree:ToolbarProjectTree
    Background="{DynamicResource SurfaceToolbarBrush}"
    DockPanel.Dock="Top"
    IsVisible="False"
    Padding="{DynamicResource PaddingContent}" />
```

A hidden control takes no click, so the tests of the toolbar show it first:
- `ToolbarProjectTreeTests`: its scene sets `Toolbar.IsVisible = true` before a test. The tests keep their asserts.
- `TreeMenusTests.OpenAndCloseThePanelOfThePlus` (line 155) shows the toolbar first, the same way.
- `TreeMenusTests.Show_TheNewTree_HasTheToolbarOverTheEntriesAndTheIdleHintsInTheFooterUnderThem` (line 466) becomes
  `Show_TheNewTree_HidesTheToolbarAndShowsTheIdleHintsInTheFooter`.
- `CommandBindingTests.ToolbarProjectTree_ClearSoloButton_HoldsTheClearSoloCommand` (line 115) makes the view itself and
  runs with no change.

The + of the hidden toolbar keeps `ShowsSearch = false`. Step 3.1 makes its panel flat as every other opener, and its tests
stay in the tier 1 list.

Studio check:
1. The tree has no toolbar above it. The entries start at the top of the panel.
2. With a solo on, the lit S does not show (Q7, decided).

#### Step 0.4: remove Ctrl+Right (complexity 2, Q8 decided)

Files: `Views/Tree/Input/TreeAddBeside.cs` (removed), `Views/Tree/PanelProjectTree.axaml` (line 27), `TreeKeyInput.cs`
(line 60), the tests that a search for `TreeAddBeside` finds.

```csharp
// TreeKeyInput, today
Part<TreeAddBeside>().Open();
// After: the key does nothing
```

`PanelAddOptions.ShowsTip` loses its last user and goes. `PopupPlace.BesideEntry` stays for submenus.

Studio check: Ctrl+Right on a tree entry opens nothing.

## Phases and steps

Each step is one commit. Each step runs the tier 1 tests: the tests of every type that changed, plus `SizeLiteralTests`,
`ColorLiteralTests`, `TestNameTests` and `XmlnsPrefixTests`. A step that changes `ListGroupedSearch` or the Add popups
also runs `ListGroupedSearchTests`, `PanelAddTests`, `PanelAddTypesTests`, `PressReleaseTests`,
`PopupPressDragTests`, `TreeMenusTests`, `ToolbarProjectTreeTests`, `ListCardModifierTests` and
`SectionEntityModifiersTests`, the tests that name them. Before a build, check `Get-Process CMiX.Studio.Avalonia`. While the
Studio runs, build and test in `D:\scratch\CMiX\<session id>`.

### Phase 1: the search rule

#### Step 1.1: `SearchRules.MatchesEveryWord` (complexity 1)

Files: `CMiX.UI/Search/SearchRules.cs`, `CMiX.UI.Tests/Search/SearchRulesTests.cs`.

```csharp
// Today: one run of letters in one text
SearchRules.Matches("filter blur", "Blur")            // false
// After: each word in one of the texts
SearchRules.MatchesEveryWord("filter blur", "Blur", "Filter Blur")  // true
SearchRules.MatchesEveryWord("colorgrading", "Color Grading", "Filter Color")  // true
```

Each word uses `Matches`, so the case and the spaces inside the text do not count. An empty query matches.
`Matches` does not change: `ComboBoxSearch`, `ListPickerSearch`, `TextBlockHighlighted` and the tree search keep it.
`MatchesEveryWord` matches every query that `Matches` matches on the name.

Tests: `MatchesEveryWord_TwoWordsInTwoTexts_Matches`, `MatchesEveryWord_AWordInNoText_DoesNotMatch`,
`MatchesEveryWord_OneWordWithoutItsSpaces_Matches`, `MatchesEveryWord_EmptyQuery_Matches`.
Studio check: none. The tests prove it.

### Phase 2: the flat list in `ListGroupedSearch`

#### Step 2.1: `PickerItem.Path` and `PickerItem.TypeLabel` (complexity 2)

Files: `PickerItem.cs`, `ListGroupedSearchEntries.cs`, `ListGroupedSearch.axaml.cs`, `ListGroupedSearchTests.cs`.

```csharp
// Today
public sealed record PickerItem(string Text, object? Value = null, bool IsEnabled = true, PickerGroup? Group = null)
// After (Q4 decided)
public sealed record PickerItem(string Text, object? Value = null, bool IsEnabled = true, PickerGroup? Group = null)
{
    public string? Path { get; init; }
    public string? TypeLabel { get; init; }
}
```

```csharp
// Today
private bool Matches(PickerItem item) => !Searching || SearchRules.Matches(SearchText, item.Text);
// After
private bool Matches(PickerItem item) => !Searching || SearchRules.MatchesEveryWord(SearchText, item.Text, item.Path);
```

`EntryOfItem` adds a `TextBlock` with the type label, docked right, with `Foreground` `TextMutedBrush`. The name keeps
`TextTrimming.CharacterEllipsis`, so a long name ends in an ellipsis before the label (probe of step 0.1).

Tests: `Type_AWordOfThePath_ShowsTheItem`, `Show_AnItemWithATypeLabel_EndsTheLabelAtTheRightEdgeOfTheEntry`,
`Show_AnItemWithoutATypeLabel_ShowsNoLabel`, `Show_ALongNameAndATypeLabel_EndsTheNameBeforeTheLabel`.
Studio check: none yet. No popup gives a path or a type label before phase 3.

#### Step 2.2: the sub header, the kind square on the entry, and the dim rule (complexity 3)

Files: `PickerGroup.cs`, `ListGroupedSearchEntries.cs`, `ListGroupedSearchTests.cs`, `PanelAddTests.cs`, `PanelAddTypesTests.cs`.

```csharp
// Today
public sealed record PickerGroup(string Header, IReadOnlyList<PickerItem> Items, object? Kind = null)
// After 
public sealed record PickerGroup(string Header, IReadOnlyList<PickerItem> Items, object? Kind = null)
{
    public bool IsSub { get; init; }
}
```

The x of the four texts, from the left of the content of the entry, when the list has kind icons (as the mockup):

| Text | Today | After |
|---|---|---|
| Top header | `IconSize + SpacingIcon` (24), after the kind icon | 0, no icon |
| Sub header | none | `SpacingMD` (8) |
| Entry under a top header | `SpacingSM` (4), no icon | kind icon at 0, text at `IconSize + SpacingIcon` (24) |
| Entry under a sub header | none | the same as under a top header (24) |

The kind icon of an entry is `KindIconKey(group.Kind)`. `PanelAdd` gives each sub group the kind of its top group.
With no kind icons (`SelectorPreset`), nothing changes.

The dim rule: a header is dimmed when its group has items and none is enabled. A group with no item is the title of the
sub groups after it, and is not dimmed.

```csharp
// Today
if (group.HasEnabledItems) return;
// After
if (group.Items.Count == 0 || group.HasEnabledItems) return;
```

Tests: `Show_KindIcons_PutsTheIconOnTheEntryAndNotOnTheHeader`, `Show_ASubHeader_StartsItsTextSpacingMDIn`,
`Show_AnEntryUnderASubHeader_StartsItsTextWhereAnEntryUnderATopHeaderStarts`, `Show_AGroupWithNoItem_IsNotDimmed`,
`Show_AGroupWithOnlyDisabledItems_IsDimmed`. Each measures the box of the text.
The tests that change: `PanelAddTests.Open_TheAddPanel_ShowsAnIconOnEveryGroupRow` (line 362) and
`Open_TheRowsOfTheTopLevel_StartTheirTextAtTheSameX` (line 179) measure the icon and the text of the entries.
Studio check: Add Modulator shows Internal and External as plain headers, and a kind square on each modulator.

#### Step 2.3: the ranked flat search (complexity 4)

Files: `ListGroupedSearch.axaml.cs`, `PickerGroup.cs`, `ListGroupedSearchTests.cs`.

The flat search is the only search of the list: every view with a search field and headers is an Add popup. No new
property. While the user types:
- No header shows.
- The matches show in this order: the items of a group with `RanksFirst`, then the items whose name holds every word,
  then the other matches. The order inside one rank is the order of the groups.
- An item shows once. Two entries are the same when they hold the same `PickerItem` (by reference). The first wins.
- The highlight starts on the first match that can be picked.

```csharp
// Today: ShowEntries keeps the order of allEntries and shows the header of a group with a match
foreach (var groupEntries in allEntries.GroupBy(entry => entry.Group)) { ... }
// After
if (Searching)
{
    ShowRankedMatches();
    return;
}
```

`ShowRankedMatches` moves the visuals in `PART_Entries` in the new order with `Children.Move`, and puts them back in the
order of `allEntries` when the text is cleared. A move keeps the handlers and the classes, and drops `:pointerover`
(probe of step 0.1): the highlight comes from `highlighted` only, and an entry that moves under a still pointer is not
highlighted until the pointer moves. Test: `Type_AnEntryMovesUnderTheStillPointer_KeepsTheHighlightOnTheFirstMatch`.

The tests that change: every test of `ListGroupedSearchTests` that asserts a header during a search
(`git grep -n "Type_" CMiX.UI.Tests/Controls/Pickers/ListGroupedSearchTests.cs` lists them). Each asserts no header.
New tests: `Type_Text_ShowsNoHeader`, `Type_Text_ShowsTheRankedFirstMatchThenTheNameThenThePath`,
`Type_AnItemInTwoGroups_ShowsItOnce`, `Type_ThenClear_ShowsTheHeadersInTheirFirstOrder`,
`Type_TwoWordsOneInTheNameOneInThePath_RanksItAsAPathMatch`.
Studio check: none yet. Phase 3 shows it.

### Phase 3: the Add popups use the flat list

#### Step 3.1: `PanelAdd` hides and flattens (complexity 4)

Files: `PanelAdd.cs`, `Support/PanelAddEntries.cs`, `PanelAddTests.cs`, `PressReleaseTests.cs`, `TreeMenusTests.cs`,
`ToolbarProjectTreeTests.cs`, `ListCardModifierTests.cs`.

```csharp
// Today
private readonly ListGroupedSearch list = new() { Collapsible = false, GroupsOpenBeside = true };
private static PickerItem ToPicker(TreeAdd item) => new PickerItem(item.Header, item, item.Enabled);

// After
private readonly ListGroupedSearch list = new() { Collapsible = false, VisibleEntries = 16 };
// A group gives its header, its adds, then one sub header per item that holds a group. An add that the target cannot take is left out.
private static IEnumerable<PickerGroup> ToPickers(TreeAddGroup group, bool showsType) { ... }
```

Rules of `ToPickers`:
- An add with `Enabled` false is left out. A sub group with no add left is left out. A top group with no add left is left out.
- A top header has the kind of its group (`group.Category`). A sub header has `IsSub` true and the kind of its top group.
- A group with no header (the Add Filter button of a card) gives its categories as top headers.
- Each add gets `Path` = the top header and the sub header ("Filter Color").
- `TypeLabel` = the top header when the panel shows more than one top group (Tree Add). Else no type label.

The anchor (Q1, decided): `lastPickedId`, `IsPickedLast` and `HoldsPickedLast` are removed, and `AnchorEntry` gives the
search field.

The test helper: `PanelAddEntries.Reveal` (lines 20 to 39) opens cards today. It gives the visible entry with the text.
`TreeMenusTests` line 120 and `ToolbarProjectTreeTests` line 81 use it and keep working.

The tests that change, with the reason:
- `PanelAddTests.Open_AnyNode_OpensEveryGroupEvenALongOne` (122): the groups are headers, not entries.
- `Open_AtAnyTarget_ShowsTheKindsAsSubmenus` (152) and `Open_FromShiftA_TheFilterRowOpensTheCategories` (400): they assert the sub headers.
- `Open_ARowOfTheTopLevel_EndsAtTheRightEdgeOfTheSearchField` (191): it measures an entry.
- `Open_AtATargetWhereAnEntryCannotBeAdded_ShowsTheEntryGreyed` (202) becomes `..._HidesTheEntry`.
- `Open_AtAnyTarget_ShowsTheSameTopEntries` (214) becomes `Open_AtALayer_ShowsOnlyTheGroupsItCanTake`.
- `Pick_AFilterInItsCategory_ClosesThePanelThenAddsTheFilter` (425): the filter is an entry of the list.
- `Open_UnderCursorAfterAPickOfAFilter_PutsTheFilterRowUnderThePointer` (439), `AnchorEntry_BeforeAndAfterAPick_...` (450),
  `Open_TheAddPanelAfterAPickOfAComposition_...` (488), `Open_UnderCursorAfterAPickInASubmenu_...` (499),
  `Type_AFilterThatHidesTheAnchorEntry_KeepsTheCard` (532), `Type_AFilterThatMakesTheCardShorter_KeepsTheCard` (552): they follow Q1.
- `Scroll_TheListOfAPopupUnderCursor_KeepsTheCard` (512): it scrolls the flat list, with no card beside.
- `PressReleaseTests` lines 232 to 234: the helper opens the card of Composable. It gives the entries of the list.
- `ListCardModifierTests.Pick_AFilterInTheAddPanel_AddsItToTheManager` (590, lines 601 to 603): it clicks the Blur entry of the list.
- The tests of `PanelAddTests` that open the panel `BesideEntry` with a tip: Phase 0B removed their openers, so they open
  `UnderCursor` or go (a search for `BesideEntry` in `PanelAddTests` lists them).

Studio check:
1. Select a texture, press Shift+A in the tree: only Composable (Composition) and Filter with its sub headers show.
   No Layer and no Content. Nothing opens beside.
2. Select a layer, press Shift+A: Composable, Content, Filter and Modifier.
3. Type `media` with an entity selected: the Media sources show in one level, each with the label Texture.
4. Press Add Filter on the filter list of a texture: Color, Blur, Distortion, Stylize, Rendering and Blend are the headers.
   No label.

#### Step 3.2: `PanelAddTypes` with the path of the category (complexity 2)

Files: `PanelAddTypes.axaml`, `AddableTypes.cs`, `PanelAddTypesTests.cs`, `SectionEntityModifiersTests.cs`, `AddableTypesTests.cs`.

```xml
<!-- Today -->
<ui:ListGroupedSearch Collapsible="False" GroupsOpenBeside="True" Width="{DynamicResource AddPanelWidth}" />
<!-- After -->
<ui:ListGroupedSearch Collapsible="False" VisibleEntries="16" Width="{DynamicResource AddPanelWidth}" />
```

`AddableTypes.GroupOf` gives each item the path of its category, so `media` finds the Media sources and `external`
finds the external modulators. No type label: each of these popups shows one type. `VisibleEntries="16"` is a count, not a
size: `SizeLiteralTests` reads sizes only. If the test fails on it, the value becomes a token, as a question for the owner.

The tests that change:
- line 130 asserts `GroupsOpenBeside` true. It is removed.
- `Show_TheModulators_ShowsTheInternalThenTheExternalEntryThatOpenBeside` (126) becomes
  `Show_TheModulators_ShowsTheInternalThenTheExternalHeader`.
- `Press_TheExternalEntry_OpensTheRedisModulatorsBeside` (136) becomes `Show_TheModulators_ShowsTheRedisModulatorsUnderExternal`.
- `Click_AnEntryInTheCardOfTheDropdown_AddsTheTypeAndClosesTheDropdown` (151) becomes `Click_AnEntry_AddsTheTypeAndClosesTheDropdown`.

Studio check:
1. New Texture: Media, Noise, Pattern and Shape are headers, with their sources under them.
2. Add Modulator: Internal and External are headers. Type `redis`: the three Redis modulators.
3. Add Modifier on a camera: the list holds only what a camera can hold, with no header.

### Phase 4: Recent

#### Step 4.1: `InterfaceSettings.RecentAdds` and `RecentAddsState` (complexity 2)

Files: `Shell/Settings/InterfaceSettings.cs`, new `Shell/Settings/RecentAddsState.cs`, `StudioServiceCollectionExtensions.cs`,
`Shell/Windows/Main.cs`, new `Shell/Settings/RecentAddsStateTests.cs`, `Tree/Add/AddableTypesTests.cs`.

```csharp
// InterfaceSettings, after
[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
public List<string>? RecentAdds { get; set; }

// RecentAddsState, new
public sealed class RecentAddsState
{
    public const int Kept = 20;
    public const int Shown = 5;
    public RecentAddsState(StudioSettingsFile file) => this.file = file;
    // Puts the id first. An id that is in the list moves to the top. The list keeps Kept ids.
    public void Remember(string id) { ... }
    // The first Shown ids of the list that the popup can take, newest first.
    public IReadOnlyList<string> IdsAmong(IReadOnlySet<string> available) { ... }
}
```

The state writes into `file.Current.Interface`, as `InterfaceState.Change` does. The save on close writes the file
(`MainWindow.axaml.cs` line 51). It is a singleton in `AddCMiXStudio`. `Main` takes it in its constructor and gives it as
`RecentAdds`.

Tests: `Remember_AnIdTwice_KeepsItOnceAtTheTop`, `Remember_MoreThanKept_DropsTheOldest`,
`IdsAmong_IdsThePopupCannotTake_SkipsThem`, `IdsAmong_MoreThanShown_GivesShown`,
`Load_AFileWithoutRecentAdds_GivesAnEmptyHistory`, `SaveCurrent_AfterRemember_WritesTheKeyRecentAdds`, and
`AddableTypesTests.Names_EveryAddableType_IsUnique` (the ids use `type.Name`).
Studio check: none. The tests prove it.

#### Step 4.2: the Recent group in `PanelAdd` and `PanelAddTypes` (complexity 4)

Files: `PanelAdd.cs`, `PanelAddTypes.axaml.cs`, `MainWindow.axaml.cs`, `PanelAddTests.cs`, `PanelAddTypesTests.cs`.

How a popup finds the history: `MainWindow` sets `PanelAdd.RecentAddsProperty` on itself with `Main.RecentAdds`.
`PanelAdd.RecentAddsOf(control)` walks to the window as `PanelAdd.Of` does. A popup with no history shows no Recent group
and remembers nothing. A test sets the attached value on its own window with a `RecentAddsState` on a temp file.

```csharp
// PanelAddTypes, today: the groups are built once, when PanelOwner or Interface is set
private void Discover() { list.Groups = AddableTypes.GroupsOf(AddableTypes.ForOwner(PanelOwner)); }
// After: the groups are built again each time the popup shows, with the Recent group first
protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
{
    base.OnAttachedToVisualTree(e);
    Discover();
}
```

The list builds its entries on its own attach, after its parent (probe of step 0.1).

- `Open` (PanelAdd) and `Discover` (PanelAddTypes) put a group "Recent" first, with `RanksFirst` true, when `IdsAmong`
  gives at least one id. Its items are the same `PickerItem` objects as in their own groups.
- A pick calls `Remember` with the id: `TreeAdd.Id` in `PanelAdd`, `TreeAddIds.ForType(type)` in `PanelAddTypes`.
- `EntryOf(item)` gives the first entry of an item, so the Recent entry. No caller of the Add popups asks for another.

```csharp
// PanelAddTypes.OnPicked, today
if (DataContext is PrefabManager manager && e.Item.Value is Type type)
    manager.AddItemCommand.Execute(type);
// After
if (DataContext is PrefabManager manager && e.Item.Value is Type type)
{
    PanelAdd.RecentAddsOf(this)?.Remember(TreeAddIds.ForType(type));
    manager.AddItemCommand.Execute(type);
}
```

Tests: `Open_AfterAPickOfBlur_ShowsBlurInRecentFirst`, `Open_ARecentAddTheTargetCannotTake_LeavesItOut`,
`Open_NoRecentAddFits_ShowsNoRecentGroup`, `Type_ARecentAdd_ShowsItOnceAtTheTop`,
`Pick_TheSecondEntryOfARecentAdd_AddsIt`, `Open_InAWindowWithNoHistory_ShowsNoRecentGroup`, and the same for `PanelAddTypes`.
Studio check:
1. Add a Blur on a texture, then open Add Filter again: Recent shows Blur first.
2. Restart the Studio and open Add Filter: Blur is still in Recent.
3. Select a layer after a pick of Noise: Recent does not show Noise, a layer takes no texture.
4. Add an LFO, then open Add Modulator: Recent shows LFO.

### Phase 5: the width

#### Step 5.1: `AddPanelWidth` 200 to 240 (complexity 1)

Files: `CMiX.UI/Themes/Tokens/Geometry.axaml`, `GeometryScaleTests.cs` (the text of the value), `PanelAdd.cs` (the
fallback 200 of `TreeResources.Read`).

```xml
<!-- Today -->
<x:Double x:Key="AddPanelWidth">200</x:Double>
<!-- After -->
<x:Double x:Key="AddPanelWidth">240</x:Double>
```

Test: `PanelAddTypesTests` line 121 and `SectionEntityModifiersTests` line 122 read the token and pass with the new value.
Studio check: Shift+A with a layer selected, type `render`: Render Sequence Entity and its label Modifier fit on one line.
The popup has the same width before and after the typing.

### Phase 6: remove the card

#### Step 6.1: remove `GroupsOpenBeside`, `ListGroupedSearchCard` and `PickerItem.Group` (complexity 4)

Files: `ListGroupedSearch.axaml.cs`, `ListGroupedSearch.axaml` (the style of the class `opens`), `ListGroupedSearchCard.cs`
(removed), `ListGroupedSearchEntries.cs`, `ListGroupedSearchKeys.cs`, `PickerItem.cs`, `PickerGroup.cs`, `ListGroupedSearchTests.cs`.

```csharp
// Today
private sealed record EntryRef(PickerGroup Group, PickerItem? Item, ContentControl Visual, Chevron? Chevron, PickerGroup? Opens, bool InCard);
// After
private sealed record EntryRef(PickerGroup Group, PickerItem? Item, ContentControl Visual, Chevron? Chevron);
```

Before the step, a search proves that no user is left outside these files:

```
git grep -nw -e GroupsOpenBeside -e OpensGroup -e ListGroupedSearchCard -e OpensBeside -e HighlightedOpensBeside -e CardEntry -- "*.cs" "*.axaml"
git grep -n -e "List.Card\b" -e "list.Card\b" -e "\.Leaves" -e "item.Group\b" -- "*.cs"
```

`PanelAdd.Card` is the `PopupCard` of the panel, not the card of the list: its uses stay. `TreeAddGroup.Leaves` stays.
The tests of the card in `ListGroupedSearchTests` are removed, with the reason "the card is removed".
`ListGroupedSearchKeys`: the clause `Left when header is not null && !list.HighlightedOpensBeside` loses its card test.
Right opens a group only in a collapsible list. Left with an empty field still raises `Cancelled` (lines 56 to 59).

Studio check: none new. The tier 1 tests of `ListGroupedSearch`, `PanelAdd` and `PanelAddTypes` prove it.

### Phase 7: documentation and the end of the plan

#### Step 7.1: docs and CLAUDE.md (complexity 2)

- `docs/DEVELOPMENT.md`, section The Add panel (lines 1084 to 1116): rewrite the submenus, "the same groups for every
  entry", the greyed entries, `GroupsOpenBeside`, `ShowsSearch`, the anchor of the last pick, the openers that
  phase 0B removes or hides, and the lines 1346 and 1371 that name `TreeAddBeside`. Add the hidden entries,
  Recent, the search rule and the key `RecentAdds` of the settings file.
- `.claude/CLAUDE.md`, section Popups, `UnderCursor`: a context menu opens on its first item, then on the entry used
  last. An Add popup always opens on its first item, the search field. The owner approves the text first.
- `ARCHITECTURE.md` section 4: the word Recent, when the owner accepts it.

Check: `git grep -n -e GroupsOpenBeside -e "opens beside" -e "greyed" docs/DEVELOPMENT.md` gives no line of the Add panel.

#### Step 7.2: tier 2 tests and the removal of the probes and the mockups (complexity 1)

The four suites run once. The probe file of step 0.1 is removed. After the owner's Studio check and the owner's yes (Q6),
the three mockups and this plan are removed, and their links are fixed in the same commit.

## Risks

- The tree hides its toolbar and loses the Add entry of its menu and Ctrl+Right (Q2, Q8). A user who does not know
  Shift+A finds it in the key hints of the footer ("add").
- The hidden toolbar keeps its code and tests. Its tests show it first, so they still run and keep it working.
- The `UnderCursor` rule changes for the Add popups (Q1). `PopupPlace` and `MenuAnchor` do not change.
- A long flat list: Down walks over about 100 entries in Tree Add. The search field and Recent are the short path.
- `TreeAddIds.ForType` uses `type.Name`. Two types with one name share one Recent id. Step 4.1 adds a test that no two
  addable types share a name.
- The history holds ids. A type that is renamed leaves an id that no popup can take: `IdsAmong` skips it, and it drops out
  after 20 other picks.
