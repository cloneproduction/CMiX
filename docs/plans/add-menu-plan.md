# Plan: Add one item after the other in the tree

## Purpose

An operator at Dataland builds or changes a look before a show, and sometimes during it. They add many items in a row: a
texture, a blur, a color filter, a scene. Each add must land at the right place and must be ready for the next one, with no
click in between and no move after it.

Mockup: `docs/ui-kit/mockups/add-menu.html` (the button "New"). The owner tried it and approved it on 2026-12-28.

Status: every design question is answered. It waits for the go of the owner. No code is changed.

## What the owner sees

The case: an Image in Group 1. The user presses Shift+A, types `blur`, Enter. Then Shift+A, `mosaic`, Enter.

```
BEFORE                                AFTER
Group 1                               Group 1
├── Image                             ├── Mosaic     <- selected
├── Checker Board                     ├── Blur
└── Blur     <- at the back           ├── Image
                                      └── Checker Board
Shift+A opens no menu now.
```

The menu:

```
BEFORE                                AFTER
┌─ Add ────────────────────┐          ┌─ Add ────────────────────┐
│ Search                   │          │ Search                   │
│ Recent                   │          │ Group         Composable │
│   Mosaic          Filter │          │ Scene         Composable │
│ Composable               │          │ Entity           Content │
│   Group       Composable │          │ Fullscreen Quad  Content │
│   Scene       Composable │          │ Text             Content │
│ Content                  │          │ Camera           Content │
│   Entity         Content │          │ Light            Content │
│ Texture                  │          │ Alpha           Modifier │
│   Media                  │          │ Ascii            Stylize │
└──────────────────────────┘          └──────────────────────────┘
```

| Key | What it does while the menu is open |
|---|---|
| Letters | Search. The same letters always give the same order |
| Enter, click | Adds at the line, and closes the menu |
| Ctrl+Enter, Ctrl+click | Adds at the line. The menu stays open with an empty field |
| Hold Shift | The line goes to the other place. Release Shift: it goes back |
| Shift+Enter, Shift+click | Adds at the other place |
| Ctrl+Z, with an empty field | Takes back the last add of this menu. The menu stays open |
| Escape | Clears the text. With an empty field: goes back from the sub list, else closes the menu |

A line in the tree shows where the highlighted entry lands. For an input of a filter, a small label says which: `Map`, `Match`.

## What was found

Each fault was run as a temporary probe test in a scratch copy on 2026-12-28. The probes are not in the repository. The steps
below add the real tests.

1. **Dead end.** With a filter selected, no entry can be added and Shift+A opens nothing. With a scene selected, the menu opens but it
   has no Scene and no Group, so a second scene can only be added with nothing selected or from a parent group. The cause:
   `TreeAddCatalogue.GroupsFor` reads only the lists of the target (`target.Lists`), never the lists of its parents.
2. **Wrong place.** In a group with three scenes, a new Blur lands at index 3, at the back. There a filter acts on nothing.
   `PrefabManager.AddItem` always adds at `ManagerData.Items.Count`.
3. **The two kinds of filter lists run in opposite orders.** In a stack the bottom filter runs first
   (`RenderStepProcessor.AddStack`). In the own filters of a scene or a texture the **top** filter runs first: the engine patch
   `TextureFXManager` loops over the items with no `Reverse`, and the comment of `Composition.MoveFiltersToTheStack` says the
   same. So "above" means "runs after" in a stack and "runs before" in an own list. See decision 3.
4. **Shift+A does nothing after a click in the inspector,** also with the pointer over the tree.
   `TreeViewSet.AllowsTreeKey` asks for `!IsFocusInOtherPanel()`.
5. **Ctrl+Z in the search field never reaches the project.** With no typed text it does nothing. After a text was typed and
   cleared, it brings the text back. So the menu must read this key before the field does.
6. **A new row can be hidden.** While the tree search is on, a new row that does not match does not show, but it is selected.
   A new modifier does not show either, because the Modifiers toggle of the tree is off by default. The next add would then
   start from a row that the user does not see.
7. **Every pick closes the menu.** `ListGroupedSearch.Pick` raises `PopupClose.Picked`, and `PopupSession` closes the popup on it.
   Ctrl+Enter needs a pick that does not raise it.
8. **Ctrl+Z after an add inside a row selects another row.** The undo restores the selection of the list, not of the tree. A Mosaic
   added in a top group and taken back selects an inner scene, or nothing when the group was empty.
9. **A group that an entity wears has two rows, and the selection can jump.** An add in the row of the stack selects the new row under
   the worn copy.
10. **These parts work today and stay:**
    - The item that is added becomes the selected one.
    - After an undo of an add directly next to the selected row, that row is selected again.
    - A change of the lists while the menu is open leaves the menu open and the focus in the search field.
    - The search field gets the key down and the key up of Shift. After Shift+A, the first Shift event is a key up.

Counts today: 117 types in the menu (2 composables, 5 contents, 24 textures, 67 filters, 19 modifiers). A scene takes 74 of
them.

## How other software does it

- **Blender**, Add menu: categories with submenus. Typing in the open menu searches all of it. A new modifier goes to the
  bottom of the list, and the list runs from top to bottom.
- **Nuke**: a new node connects after the selected node. Shift adds it as a separate branch.
- **Fusion**: a new tool goes after the selected tool.
- **After Effects**: an effect goes on the selected layer and runs after the effects above it. The layers stack from the back to
  the front. So After Effects has the same two orders as CMiX.
- **Affinity**: a new adjustment goes directly above the selected image.
- **vvvv** and **TiXL**: a search field and one flat list of results.

## Decisions

Agreed with the owner in the mockup:

1. **One flat list.** The seven basic items first, then every other type from A to Z. A muted label at the right. No header, no
   submenu, no text at the bottom.
2. **Recent is off, not removed.** The popups show no Recent group. The adds are still remembered. One number turns it on again.
3. **A new item goes next to the selected one, or inside it.** The rule is in "The place". In a stack it goes above
   the selected row. In every other list it goes below, so the last filter added always runs last (finding 3). One order in the engine
   was the other way, but it changes the picture of every project that has two own filters in a list.
4. **Shift is the other place.** Not Tab. The Shift of Shift+A does not count until the user releases it.
5. **A texture goes into an empty input of the selected filter first.** A full input is the other place.
6. **The mask and the maps of an entity stay in the inspector.** The menu of the tree does not fill them.
7. **Existing Entity, Existing Camera and Existing Light are one entry each.** A pick shows the items of the project in the same menu,
   with a search by name. Escape, Left or Backspace goes back when the field is empty. The picked item goes into the nearest scene, with
   no Shift place. It stays shared: it is the same item in both scenes. An item that the scene already holds is not in the list.
8. **An add clears the search of the tree only when the new item does not match it.** Unity clears its search to show an object, and
   Zotero clears it after an add. In Unreal and Figma a new item stays hidden, and users reported it as a fault.
9. **Shift+A works while the pointer is over the tree,** also after a click in the inspector, but not while a text field has the
   focus. There it writes an A. The other tree keys keep their rule: the Delete key would remove a row while the user works on a slider.
10. **The Add buttons of the inspector get the same flat list and the same search order.**
11. **`TreeMenus` holds the state of the open menu.** It opens the menu today, so there is no new class for it.

Pattern of the place: walk from the selected item up through its parents, and take the first place that accepts the type.
Reference: `insertPoint` of ProseMirror. It is a plain loop over the parents, with no new framework.

## The place

The rule starts at the target row: the cursor row, else the selected row, as every key of the tree. With several selected rows it is the
same one row. For one type, it makes a list of places:

1. For the target row, then for each parent up to the root: **inside** the row, then **next to** it.
   A list gives one place only: the first one that the walk finds.
2. Exception: a filter with a texture of a stack selected. **Next to** comes before **inside**.
3. An input that holds a texture goes to the end of the list, so it is never the default.
4. The mask and the maps of an entity are never a place, also with a texture of a mask selected.
5. A modifier has only two places: inside the target row, or next to a selected modifier. It never goes to a parent.
6. An entity, a camera or a light in a stack comes in a new scene, as today.

The default is the first place. The Shift place is:

- The default is inside the target row: the first place that is not inside it.
- Else: the place inside the target row. With none: the second place of the list.

| List | Next to the selected row | Inside |
|---|---|---|
| Stack (root, group) | Directly above it | At the top |
| Own filters, modifiers, entities, cameras, lights, textures | Directly below it | At the end, as today |

With nothing selected, the item goes to the top of the root stack.

The cases. Each line is one row of the test of step 2.1. Group 1 is at the root. Planet is a scene in Group 1. Sphere is an entity in
Planet. The filters and Image are in the stack of Group 1.

| Selected | Add | Default | With Shift |
|---|---|---|---|
| Image in Group 1 | Blur | Above Image | In Image |
| Blur in Group 1 | Mosaic | Above Blur | Above Group 1 |
| Group 1 | Blur | In Group 1 | Above Group 1 |
| Group 1 | Group | In Group 1 | Above Group 1 |
| Planet | Blur | In Planet | Above Planet |
| Planet | Scene | Above Planet | Above Group 1 |
| Mosaic, own filter of Planet | Scene | Above Planet | Above Group 1 |
| Planet | Entity | In Planet | Above Planet, in a new scene |
| Sphere | Noise | In Sphere | Above Planet |
| Sphere | Blur | In Planet | Above Planet |
| Lava, a texture of Sphere | Blur | In Lava | In Planet |
| Camera in Planet | Light | In Planet | Above Planet, in a new scene |
| Displace, Map empty | Noise | In Displace, `Map` | Above Displace |
| Displace, Map full | Noise | Above Displace | In Displace, `Map` |
| Sift HSV, Match full | Noise | In Sift HSV, `Other` | Above Sift HSV |
| Sift HSV, both full | Noise | Above Sift HSV | In Sift HSV, `Match` |
| Lava, the Match of Sift HSV | Noise | In Sift HSV, `Other` | Above Sift HSV |
| Lava, the Map of Displace | Noise | Above Displace | Above Group 1 |
| Lava, the mask of Sphere | Noise | In Sphere | Above Planet |
| Group 2, worn by Sphere | Noise | In Group 2 | Below Group 2, in Sphere |
| Blur, own filter of Planet | Mosaic | Below Blur | Above Planet |
| Image | Alpha | No place | No place |
| Group 1 | Alpha | In Group 1 | The same |
| Nothing | Blur | Top of the root stack | The same |

A type with no place is not in the list. When the search finds only such types, the list says why: "Orbit: select a camera first".

## The search order

An entry gets the first rank that fits. Inside one rank, the order of the list holds.

1. The whole name. 2. The start of the name. 3. The start of its words. 4. The initials, from two letters: `bg` gives Blur Glow.
5. A part of the name. 6. The label or the kind: `noise`, `filter`.

Ranks 1 to 5 read the shown name and the English name, so a Chinese interface finds both.

## Names

| Name | Change | Reason |
|---|---|---|
| `PrefabManager.AddItem(Type)`, `AddItem(Type, Action)` | Kept | The inspector uses them. They add at the end |
| `PrefabManager.AddItemAt(Type, int, Action)` | New | The place needs an index. `AddItemUndoCommand` already takes one |
| `StackRules.AddItem`, `AddItemInNewScene` | Now take an index | Only the tree catalogue calls them in the application |
| `TreeAddPlace` | New, `Tree/Add` | A `ListPlace` (the list and the index, shared with a drop) plus what an add needs: the owner row, the role, and if it comes in a new scene |
| `TreeAddPlaces` | New, `Tree/Add` | The pure rule: the places of a type from a row |
| `TreeAdd.Execute` | Kept | It adds at the default place. The Add Filter button makes a `TreeAdd` with no tree row, and `ProjectTree.AddItem` runs it |
| `TreeAdd.Places` | New | The places of the entry. Empty for the Add Filter button |
| `TreeAddCatalogue.GroupsFor` | Kept | It fills `Places` and no longer reads only the target |
| `TreeViewSet.AllowsAddKey` | New | The condition of Shift+A alone |
| `FrameTreeAdd` | New, `Views/Tree` | The line and its label |
| `PickerItem.Kind`, `PickerItem.EnglishText` | New | `PickerGroup.Kind` gives one icon for a whole group, and one flat list mixes the kinds. The rank reads the two names |
| `PickerPickedEventArgs.KeyModifiers` | New | Ctrl and Shift at the pick |
| `ListGroupedSearch.HighlightChanged` | New event | The line follows the highlight |
| `ListGroupedSearch.StaysOpenWithControl` | New, off by default | Only the Add menu of the tree turns it on. Ctrl+Enter in the preset list still closes it |
| `IPickerEntries.TryActivate` | Now takes the key modifiers | `ListPickerSearch` and `ComboBoxSearch` ignore them |
| `SearchRules.RankOf` | New | The one order of the matches |
| `RecentAddsState.Shown` | 5 becomes 0 | Recent off |
| The ids of `TreeAddIds` | Kept | They are in the settings of the user |

No name of a VL patch, of a file or of the wire changes. An add already sends its index (`MessageAddItem`). Old `.cmix` files do
not break.

`FrameTreeAdd` next to `FrameTreeOutline`, the nearest control:

| Part | `FrameTreeOutline` | `FrameTreeAdd` |
|---|---|---|
| Shows | The target of a drag | The place of an add |
| Shape | A frame around a row | A line between two rows, from the indent of the item to the right edge |
| Color | The kind color of the target | The kind color of the new item. For a new scene, the color of a scene |
| Thickness | `TreeDropOutlineThickness` | `TreeDropLineThickness` (1). It exists and no control uses it |
| Label | None | The role of an input |
| Shared | `TreeKindBrushConverter`, the layer `TreeLayers.DropOutline`, the arrange in `PanelTreeEntries` | The same |

## Phases

Each step is one commit. Complexity: 1 is Sonnet, 2 to 4 is Opus, 5 is the main agent.

### Phase 1: add at an index (Core)

**1.1 `PrefabManager.AddItemAt`.** Complexity 2.

```csharp
// before
public void AddItem(Type type, Action<IControl> afterAdd)
{
    ...
    Transactions.Run(new AddItemUndoCommand(_list, item, ManagerData.Items.Count));

// after
public void AddItem(Type type, Action<IControl> afterAdd) => AddItemAt(type, ManagerData.Items.Count, afterAdd);

public void AddItemAt(Type type, int index, Action<IControl> afterAdd)
{
    ...
    Transactions.Run(new AddItemUndoCommand(_list, item, index));
```

Tests: `AddItemAt_IndexInTheList_PutsTheItemThere`, `AddItemAt_UndoThenRedo_PutsTheItemAtTheSameIndex`,
`AddItemAt_Peer_GetsTheSameIndex`. Owner check: none, the tests prove it.

**1.2 `StackRules` takes the index.** Complexity 2. The output rule stays: 1 at the root, 0 in a group.

```csharp
// before
stackRules.AddItem(manager, type);
// after
stackRules.AddItem(manager, type, index);
```

This step passes the count of the list, so nothing changes yet for the user. Tests: `StackRulesTests`, and the three calls in
`TwoPeerTests`.

### Phase 2: the place

**2.1 `TreeAddPlaces`, the pure rule.** Complexity 4. No caller yet. What a list takes comes
from the table per kind of list that `TreeAddCatalogue.AddsOf` has today: it moves into the rule. `ListRules.CanHold` is not enough,
because it says yes to a Group in any list. One theory test with every line of the table above, one test per list kind for
the index, and one test that walks all types over all rows of a filled project against the table of the kinds.

**2.2 The catalogue uses the rule.** Complexity 4.

```csharp
// before: only the lists of the target
var available = AvailableFor(target.Lists);
Add(id, () => manager.AddItem(type));

// after: the places from the target up to the root
var places = TreeAddPlaces.For(target, type);
new TreeAdd(id, header, () => AddAt(places[0], type), category, Enabled: true) { Places = places };
```

The tests that pin the old behaviour change:

- `GetAddGroups_AnEntityOrAFilterNode_OffersNoGroup`, `GetAddGroups_ACameraOrALightNode_EnablesOnlyModifiers`,
  `GetAddGroups_ANodeThatTakesNoFilter_DisablesEveryCategoryEntry`, `GetAddGroups_AFilterWithAnInput_OffersNoTexture`: these rows
  now offer what a parent takes.
- The tests of `ProjectTreeAddGroupsTests` for a scene (no Composable, no Texture) and for an entity (no Content, no Filter): the same.
- Its tests that read the new item at the end of a stack: it is at the top.
- Its test of Existing Camera outside a scene: an entry is there when the row or a parent is a scene.

New: `Add_ThreeFiltersInARow_RunInTheOrderOfTheAdds`, in a stack and in the own filters of a scene.

Owner check: select an Image, add Blur, then Mosaic, then Color Grading. Each one is above the last and the picture shows all three.
Select a Displace, add Noise: it is its Map. Ctrl+Z three times: each step goes back and the old row is selected.

After this phase the dead end is gone, with the old menu.

### Phase 3: the flat list

**3.1 The search order.** Complexity 3. `SearchRules.RankOf`, used by `ListGroupedSearch`.

```csharp
// before
if (SearchRules.MatchesEveryWord(SearchText, entry.Item!.Text)) return 1;
return 2;
// after
return SearchRules.RankOf(SearchText, item.Text, item.EnglishText);
```

The preset list uses the same control, so its matches get the same order. The search of the tree does not change.
Tests: `SearchRulesTests` with one row per rank, `ListGroupedSearchTests`.

**3.2 One flat list and Recent off.** Complexity 3. `PanelAdd.ToPickers` gives one group with an empty header. `PickerItem.Kind`
gives the icon of each entry.

```csharp
// before
public const int Shown = 5;
// after: 0 shows no Recent group. The adds are still remembered.
public const int Shown = 0;
```

The header and sub header tests of `PanelAddTests` and `PanelAddTypesTests` go. The five tests of the Recent group change to `Open_WithAHistory_ShowsNoRecentGroup` and `Pick_AnEntry_IsStillRemembered`.

The Add Filter button and the hidden toolbar button use the same `PanelAdd`, so they get the flat list in this step.

**3.3 The reason of an entry with no place.** Complexity 2. It shows only when the search has no other match.
The words are in the English and the Chinese texts. Tests: `Search_OrbitOnAnImage_SaysToSelectACamera`.

Owner check: open the menu, look at the order and the labels. Type `bg`, `noise`, `orbit`. Do it once in Chinese.

**3.4 The sub list of the existing items.** Complexity 3. The entry holds the group that `TreeAddCatalogue.Existing` makes today. A pick of it
shows the items of that group in the same `ListGroupedSearch` and does not raise `PopupClose.Picked`. The muted label of an item is
the name of a scene that holds it. The place comes from the nearest scene, no longer only from the target.

Tests: `Pick_ExistingEntity_ShowsTheEntitiesInTheSameMenu`, `Escape_InTheSubList_GoesBackToTheEntry`,
`Pick_AnItemOfTheSubList_AddsTheSameItemToTheNearestScene`, `SubList_AnItemOfTheScene_IsNotInTheList`,
`SubList_NothingToAdd_SaysThatTheSceneHoldsThemAll`.

Owner check: select an entity in a scene, pick Existing Entity, then an entity of another scene. Change its color: it changes in both scenes.

### Phase 4: the add without a break

**4.1 Ctrl keeps the menu open.** Complexity 4. `TreeMenus` holds the state of the open menu. After an add it reads the places again from the
new selected row. Today a pick closes the panel, then posts the add. That stays for a pick with no Ctrl.

```csharp
// before
Close();
Dispatcher.UIThread.Post(() => add?.Execute?.Invoke());
// after
if (e.KeyModifiers.HasFlag(KeyModifiers.Control))
    AddAndStayOpen(add);
else
    CloseThenAdd(add);
```

With `StaysOpenWithControl` on, a pick with Ctrl raises `Picked` and not `PopupClose.Picked`. A press and drag pick carries no key, so it
always closes. `PopupCloseTests` stays as it is.

`TreeMenus` does every add of the tree menu, with and without Ctrl. After the add it selects the new row under the owner row that it used, so a worn
group does not take the selection (finding 9). When a toggle hides the new row, it selects the row before again (finding 6).

Tests: `Pick_WithControlTwice_AddsTwoItemsAndStaysOpen`, `Pick_WithControlInThePresetList_Closes`,
`ShiftA_AfterAPickByEnter_OpensAgainWithNoClick`, `Add_InAGroupThatAnEntityWears_SelectsTheRowUnderTheUsedOwner`,
`Add_AModifierWithTheToggleOff_KeepsTheSelectedRow`.

**4.2 Shift is the other place.** Complexity 3. The panel reads the key down and the key up of Shift, and the modifiers of a pointer
move, so a Shift released in another window does not stay on. Shift counts after the first moment it is up.
Tests: `Shift_HeldSinceTheOpen_KeepsTheDefaultPlace`, `Shift_PressedAgain_GivesTheOtherPlaceThenTheDefault`,
`Shift_AnEntryWithOnePlace_KeepsThatPlace`.

**4.3 The line.** Complexity 4. `HighlightChanged` and Shift change the place that `TreeMenus` shows. `TreeSurfaces` draws it.

- The owner row is closed, or the list is hidden by a toggle: the line is directly under the owner row, one step in.
- The selected row is out of view when the menu opens: the tree scrolls to it.
- The menu opens on the selected row or under the pointer, so it covers a part of the line in the usual case. The label of an input is at
  the right end of the line, as in the mockup. In the probe the tree is 440 wide and the menu is 266 wide with its shadow, and the
  right end shows. In a narrow tree the menu can cover all of it. The owner checks it at the usual width of the tree, with the
  pointer on the selected row. If the line does not show, another place for the menu is a new question.

Tests measure the top, the left and the color of the line for: above, below, inside, a closed owner, an input, a new scene. Also:
no line after the menu closes.

**4.4 Ctrl+Z in the menu.** Complexity 3. The panel reads the key before the field does, only when the field is empty. `TreeMenus` keeps, for each
of its adds, the target row and `UndoManager.StepCount`. It takes an add back only when the count is still the same, then it
selects that target row again (finding 8). With no add left it does nothing, so it never undoes older work.
Tests: `ControlZ_AfterTwoAdds_TakesThemBackOneByOne`, `ControlZ_AThirdTime_ChangesNothing`,
`ControlZ_AfterAnAddInAGroup_SelectsTheGroupAgain` (empty and full group, at the root),
`ControlZ_AfterATypedAndClearedText_TakesBackTheAdd`, `ControlZ_WithText_KeepsTheProject`.

**4.5 An add that the tree search would hide clears the search.** Complexity 2. A new item that matches keeps it. Tests:
`Add_AnItemThatTheSearchHides_ClearsTheSearch`, `Add_AnItemThatMatchesTheSearch_KeepsTheSearch`.

Owner check: Shift+A, then `blur` Ctrl+Enter, `mosaic` Ctrl+Enter, Ctrl+Z, Escape. Hold Shift on an Image with `blur`: the line goes
from above to inside. Search the tree for `blur`, click a row, add a Mosaic: the search clears. Add a Blur Glow: it stays. With the Chinese input method on, hold and release Shift: see "Risks".

### Phase 5: the key and the inspector

**5.1 Shift+A works while the pointer is over the tree.** Complexity 2. Only this key changes.

```csharp
// before
[RelayCommand(CanExecute = nameof(CanRunTreeKey))]
private void AddAtTarget() => ...
// after
[RelayCommand(CanExecute = nameof(CanAddAtTarget))]
private void AddAtTarget() => ...

// TreeViewSet
public bool AllowsAddKey() => !IsTextBoxFocused() && (IsTreeFocused() || IsPointerOverTree());
```

Tests: `ShiftA_FocusInTheInspectorPointerOverTheTree_OpensTheMenu`, `ShiftA_FocusInATextBox_OpensNoMenu`.

**5.2 The other Add buttons of the inspector get the same flat list.** Complexity 2. `AddableTypes.GroupsOf` gives one flat list for the
textures, the modifiers and the modulators. No line, no Shift place and no Ctrl there: the list of the button is the place, at its end, as today.
Tests: `PanelAddTypesTests`, `ListCardModifierTests`.

Owner check: click a slider, put the pointer over the tree, Shift+A. Then Add Filter of a scene, and Add Modulator.

### Phase 6: documents and end tests

**6.1** Complexity 1. `docs/popups.md` (The Add panel), `docs/tree.md` (the Add panel, the keys of the tree), `docs/DEVELOPMENT.md`
(`RecentAdds`, the shortcut). `tree.md` says two times that the filter nearest the content or the source is at the bottom of the own
filters. Replace the two sentences: the top one runs first.

**6.2** The Core, UI and Studio suites, once.

## Risks

- **Shift and the Chinese input method.** The Microsoft Pinyin input method can switch between Chinese and English when Shift is
  pressed and released alone. This is not tested here, and a headless test cannot show it. If it happens at step 4.2, hold Alt
  is the second choice. Shift+Enter and Shift+click do not press Shift alone.
- **Windows Sticky Keys.** Five presses of Shift open its question. Windows can turn it off.
- **A peer removes the selected row while the menu is open.** The tree selects the parent. `TreeMenus` reads the places again from
  that row at the next highlight and at the pick. Step 4.1 tests it: `Pick_AfterAPeerRemovedTheTarget_AddsAtTheParent`, called twice.

## What does not change

- The Modifiers toggle. A new modifier is still hidden while the toggle is off.
- The toolbar over the tree is still hidden. Its button gets the same entries.
- A drop in the tree keeps its own rules.

## To check in the picture

The engine patch shows that the top own filter runs first. No test can prove it, because it is in the patch. The owner checks it once at
step 2.2: a scene with Mosaic, and Blur below it. Soft blocks are right. Sharp blocks mean that the rule "below" must turn over.
