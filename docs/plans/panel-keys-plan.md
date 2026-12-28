# Plan: The panel under the pointer gets the keys

## Purpose

An operator at Dataland changes a look before a show, and sometimes during it. They move between the tree and the inspector all
the time, with one hand on the mouse and one on the keys. A key must act where they look, with no click first, and an add, a
menu or a remove must never leave the keys dead.

Mockup: `docs/ui-kit/mockups/panel-keys.html`, the behavior 4. The owner chose it on 2026-12-28, with the Delete key included.

Status: the owner approved it on 2026-12-28. All steps are done.

## What the owner sees

The case: the user moves a slider in the inspector, then adds a Blur in the tree, then goes down one row.

```
BEFORE                                   AFTER
Move the slider                          Move the slider
        ▼                                        ▼
Move the pointer over the tree           Move the pointer over the tree
        ▼                                        ▼
The inspector keeps the white frame      The tree has the white frame
        ▼                                        ▼
Shift+A, blur, Enter                     Shift+A, blur, Enter
        ▼                                        ▼
The inspector shows the old row          The inspector shows the Blur
        ▼                                        ▼
Down does nothing                        Down goes to the next row
```

The rules, in the words of the user:

1. The pointer goes into a panel: the panel gets the white frame and the keys. No click.
2. The pointer leaves the panel: the panel keeps the keys, also over the log, over the space around it and on another screen.
3. Ctrl+Tab, Ctrl+Shift+Tab, a click and Escape change the panel too. The last one wins. A pointer that rests takes nothing back.
4. A text box in edit, an open menu, a drag and every other temporary mode keep the keys. So does Preferences in front.
5. The Log, the Preview, the Network and the Tempo panels take nothing from the pointer. A click and Ctrl+Tab work as today.
6. Each panel knows its current item. When a menu closes, an edit ends or the item goes away, the keys go to the current item. A pointer
   into a panel with no current item picks no control.
7. An add, a duplicate or a group in the tree shows the new item in the inspector. When the shown item goes away, the inspector
   shows the row that is then selected.

## What was found

39 actions ran in a probe on the code of today, then 54 actions on a trial of this design. The probe and the trial are in a scratch
copy, not in the repository. The steps below add the real tests.

| Fault today | Actions |
|---|---|
| The arrow keys are dead | After an add by Enter or by a click, an undo of an add, Escape in the Add menu, Duplicate and Remove of the row menu, the + button, Close Level, Collapse All |
| Space is dead | After an add |
| The inspector shows the old item | After an add and after a duplicate |
| The inspector is empty | After a remove and after a group |
| A card of the inspector: the next Delete, Ctrl+Z and Shift+D do nothing | After Delete on the card |

Causes:

1. **Nobody owns the question "who has the keys now".** Five parts give the focus back, each for its own case: `PopupSession`,
   `TreeFocusKeeper`, `TreePressFocus`, `PanelFocusCycle` and `PanelAreas`. The cases between them are dead.
2. **`PopupSession.FocusOpener` gives the focus to the main window** when the opener cannot take it. The tree sees a focused control,
   so `TreeFocusKeeper` does nothing. The key then goes to the window and not to the tree.
3. **The inspector moves only on a middle click, the inspect key or a drag** (`ProjectTree.Inspect`). An add does not call it.
4. **The focus must move before the key.** Avalonia runs the key bindings of the focused control and of its parents before the
   `KeyDown` event (`KeyboardDevice.ProcessRawEvent`). All tree keys are bindings of the main window. So the focus moves when the
   pointer enters the panel, not at the next key. The user sees no difference: `CMiXTheme` turns off the scroll at a focus change, and
   the probe reads the scroll offset 600 before and 600 after.

The trial, measured:

- The keys work after all the actions of the table, in the tree and in the cards. With two trees, the tree under the pointer gets them.
- 5,013 existing Studio tests pass and 15 fail. 10 of them hold the old rule. 5 show a tree in a bare window with no panels, so
  nothing gives the focus back there. The steps name them all.
- The trial made two faults that the existing tests caught, and one that the probe caught. The steps have a test for each:
  Ctrl+Z reached the project behind Preferences, Ctrl+Tab did not come back to a text box, and a tree that was empty before kept the
  focus on its empty part.

Not measured: a file drop, Existing Entity, an add from a list of the inspector, New Project, a real popup window of Windows. Step 2.1
tests the first four. The owner checks the last one.

## How other software does it

- **Blender**: a key goes to the region under the pointer. A running mode comes first. With the pointer over no region, the key does nothing
  there. CMiX differs in rules 2 and 3: the last panel keeps the keys, and Ctrl+Tab works.
- **Unreal** (Dataflow editor): the panel under the pointer takes the focus at the next key, but not from a text box.
- **WPF**: a focus scope remembers its focused control. A menu gives the focus back to it. This is the pattern of the plan.
- **WAI-ARIA** (the rules for web lists and trees): a list has one current item, apart from the focus. After a remove, the focus goes to a
  neighbor and never to nothing.

Pattern: a focus scope per panel, with a current item. Reference: Focus Scopes in the WPF Focus Overview. `PanelFocusCycle` is
almost that today, so no new framework is needed.

## Decisions

1. **`PanelFocusCycle` is the only part that gives the keys back.** It knows the active panel. The other copies go.
2. **A panel says where its keys go through one small role.** The tree answers with the cursor row, a card list with the selected card.
   A panel with no such part gives its last focused control, else its first control. A text box is never picked by the pointer.
3. **A rest of the hand is not a move.** After Ctrl+Tab, the pointer takes the keys back only when it goes into another panel or moves
   more than 12 px, as in the mockup. 4 px, the distance of a drag, is a shake of the hand.
4. **The keys move only while the main window is in front.**
5. **Delete follows the same rule.** This replaces the last sentence of decision 9 in `add-menu-plan.md`.
6. **After an edit in the inspector, the keys stay in the inspector** until the pointer moves.
7. **A redo and an undo of a remove do not move the inspector.** Only an item that goes away moves it.
8. **A change from a peer never moves the keys to another panel.** When a peer removes the current row, the keys go to the row that is
   then selected.
9. **The toolbar buttons of the tree take no focus.** Each one has a key. Tab does not stop on them any more.

## Names

| Name | Change | Reason |
|---|---|---|
| `IFocusTarget`, `CMiX.UI/Areas` | New. The owner approved the name | The role of decision 2. `ListCard` is in CMiX.UI, so the role is there too. Other candidates: `IFocusHome`, `IKeyTarget` |
| `IFocusTarget.FocusTarget(Control? last)` | New | `last` is the control that had the focus last. A card list keeps it, the tree does not read it |
| `PanelFocusCycle` | Kept | It gets the pointer rule and gives the keys back |
| `PanelFocusCycle.MoveDistance` | New, 12 | Decision 3 |
| `PanelChoice.TakesKeysFromPointer` | New, true by default | Rule 5. The Log, Preview, Network and Tempo choices say false |
| `TreeFocusKeeper` becomes `TreeCursorFocus` | Renamed | It no longer gives the focus back. The focus follows the cursor row |
| `focusIsInTree`, `GiveTheFocusBack`, `CheckTheLostFocus`, `EntryToFocus` | Removed | `PanelFocusCycle` does it for all panels |
| The main window fallback of `PopupSession.FocusOpener` | Removed | Cause 2 |
| `TreeViewSet.AllowsAddKey`, `IsFocusInOtherPanel`, `TreeViewHooks.IsInModeOrPopup` | Removed | One condition for all tree keys |
| `ProjectTree.CanAddAtTarget` | Removed | It becomes the same as `CanRunTreeKey` |
| `TreePressFocus`, `PanelAreas.KeepFocusInMaximized` | Kept | They answer a press and a maximize. The trial works with them |
| `EntryMenuContext.DuplicateItem` | New | The row menu runs the command of the tree, as it does for `GroupItems` |

No name of a VL patch, of a file or of the wire changes. Old `.cmix` files do not break. No new token.

The copies that merge, and what each one does alone:

| Copy | Alone it does | Test that keeps it |
|---|---|---|
| `TreeFocusKeeper` | Gives the focus to the row after a rename, a move and a rebuild | `TreeRenameTests`, `TreeSearchFilterTests` |
| `PopupSession` | Gives the focus to the opener. This part stays | `PopupCloseTests` |
| `PanelFocusCycle.FocusFirst` | Has a special case for the tree | `PanelFocusCycleTests` |

## Phases

Each step is one commit. Complexity: 1 is Sonnet, 2 to 4 is Opus, 5 is the main agent.

### Phase 1: the inspector shows the new item

**1.1 An add, a duplicate and a group show the new item.** Complexity 2.

```csharp
// before, AddItemAndSelect
CursorNode = row;
// after
CursorNode = row;
Inspect(row);
```

```csharp
// before, the row menu
() => ListEdit.DuplicateItem(context.Place!)
// after: the same command as the key and the toolbar
() => context.DuplicateItem.Execute(null)
```

Files: `ProjectTree.cs`, `ProjectTree.Commands.cs`, `EntryMenuActions.cs`, `EntryMenuContext.cs`, `ContextMenuPrefab.cs`, `TreeMenus.cs`.
A card of the inspector has no tree command: its menu keeps `ListEdit.DuplicateItem`, and the inspector does not move.
Tests: `AddItemAndSelect_ANewRow_ShowsItInTheInspector`, `DuplicateItem_FromTheKeyAndTheRowMenu_ShowsTheCopy`,
`GroupItems_TwoRows_ShowsTheGroup`, `Duplicate_ACardOfTheInspector_KeepsTheInspector`.

Owner check: add a Blur, then move one of its sliders at once. The same after Shift+D and after a group.

**1.2 An item that goes away gives its place to the selected row.** Complexity 3.

```csharp
// before, NodeRemoved
Inspect(IsTop(node.Parent) ? null : node.Parent);
// after
Inspect(SelectedRowBeside(node) ?? ParentRowOf(node));
```

An undo removes the row first and restores the selection after it. So during an undo (`UndoManager.IsApplying`), the tree inspects the
selected row again at `UndoManager.Changed`. `ProjectTree` gets the `UndoManager` in its constructor and unsubscribes in `Dispose`.
`TakeBackAdd` selects its own row after the undo, so it inspects that row.
Tests: `NodeRemoved_TheShownRow_ShowsTheNeighbor`, `Undo_AnAddTwoTimes_ShowsTheRowBeforeEachTime`, `Undo_AGroup_ShowsTheSelectedRow`,
`TakeBackAdd_TwoAdds_ShowsTheTarget`, `Undo_WithAnotherRowShown_KeepsTheInspector`.

Owner check: remove a scene, the inspector shows its neighbor. Add, then Ctrl+Z: it shows the row before.

### Phase 2: the keys never get lost inside a panel

**2.1 `PanelFocusCycle` gives the keys to the current item.** Complexity 5.

```csharp
// before, PopupSession
var mainWindow = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
mainWindow?.Focus();
// after: nothing. No control has the focus, and PanelFocusCycle answers.
```

```csharp
// before: TreeFocusKeeper, for the tree only
Context.Entries.EntryOf(target)?.Focus(NavigationMethod.Tab);
// after: PanelFocusCycle, for the active panel
FocusTargetOf(active)?.Focus(NavigationMethod.Tab);
```

When: the focus is on no control or on the window, seen at a lost focus, at a focus of the window and at a layout. It runs posted. It waits while
`KeyHintPointer.IsHeld` is true, and while the main window is not in front. When the panel has no target, it does not try again until a
control had the focus.

The tree gives its cursor row, else its first row. An empty tree gives its scroller, and the scroller can take the focus only while
the tree is empty.

The 5 tests in a bare window get a test screen with panels: `TreeRenameTests` (2), `TreeSearchFilterTests` (1),
`TreeKeyCommandsTests` (`ShiftA_FocusInTheInspector...`, `ShiftA_APopupIsOpen...`).
`PanelFocusFrameTests.Frame_AfterTheFocusLeavesForTheWindow_StaysOnTheActivePanel` changes: the panel keeps its frame and gets the focus back.

New tests: one theory `Action_InTheTree_KeepsTheArrowKeys` with every action of the probe table, a file drop, Existing Entity, an add from the
inspector and New Project. Also `CloseMenu_TwoTimes_GivesTheFocusBackEachTime`, `LostFocus_WithPreferencesInFront_TakesNothing`,
`Escape_AddMenuOfATreeThatWasEmpty_FocusesTheRow`, `LostFocus_APanelWithNoTarget_TriesOnce`, `NextPanel_BackToATextBox_FocusesTheTextBox`.

Owner check: add with Enter, then Down. Escape in the Add menu, then Down. Right click, Duplicate, then Down.

**2.2 The focused row is the cursor row.** Complexity 2. After an add, the cursor is on the new row and the focus is still on the old one.
`TreeCursorFocus` moves the focus when `TargetNode` changes, only while the focus is in the rows of that tree.
Tests: `Add_FocusInTheRows_FocusesTheNewRow`, `PeerSelects_FocusInTheInspector_KeepsTheFocus`.

**2.3 The toolbar buttons of the tree take no focus.** Complexity 1. One style in `ToolbarProjectTree.axaml`, not one line per button.

```xml
<!-- after -->
<Style Selector="ui|ButtonIcon">
    <Setter Property="Focusable" Value="False" />
</Style>
```

`ToolbarProjectTreeTests.Space_OnTheFocusedAdd_OpensThePanelUnderTheButton` goes.
`TreeKeysTests.ShiftTab_FromOutsideTheTree_ComesBackToTheTreeInOneStep` uses another control outside the tree.
Test: `Click_AToolbarButton_KeepsTheFocusOnTheRow`.

**2.4 A card list has a current card.** Complexity 3. `ListCard` implements the role: the last control when it is still there, else the header of
the selected card. The role is the nearest one around the last focused control, because the inspector has several lists. After a
duplicate, the header of the new card gets the focus. With no card left, the add button gets it.
Tests: `Delete_ACardTwoTimes_RemovesTwoCards`, `Undo_AfterDeleteOfACard_Works`, `Duplicate_ACard_FocusesTheCopy`,
`Delete_TheLastCard_FocusesTheAddButton`.

Owner check: click the title of a modifier card. Delete, Delete, Ctrl+Z, Shift+D, with no click in between.

### Phase 3: the pointer gives the keys

**3.1 The panel under the pointer becomes active.** Complexity 4.

```csharp
// before: only a press
private void OnPointerPressedTunnel(object? sender, PointerPressedEventArgs e) => ...
// after: also a move
private void OnPointerMovedTunnel(object? sender, PointerEventArgs e)
{
    if (KeysAreHeld(e) || PanelUnder(e) is not { } panel || !panel.Choice.TakesKeysFromPointer)
        return;

    if (HasEntered(panel) || MovedSinceKeyboard > MoveDistance)
        FocusPanel(panel);
}
```

`KeysAreHeld` is true for: a captured pointer, `KeyHintPointer.IsHeld`, a text box with the focus, a main window that is not in front.

Tests that change: `PanelFocusFrameTests.Frame_PointerOverAnotherPanel_...`, `PanelFocusCycleTests.Wheel_OverOtherPanel_KeepsTheFocus`.
New: `PointerMove_IntoTheTree_GivesItTheKeys`, `PointerMove_OutOverTheLog_KeepsTheTree`, `PointerMove_ThreePixelsAfterControlTab_TakesNothing`,
`PointerMove_AfterControlTab_TakesTheKeysBack`, `PointerMove_WithATextBoxInEdit_KeepsTheTextBox`, `PointerMove_WithAMenuOpen_KeepsTheMenu`,
`PointerMove_BetweenTwoTrees_GivesTheKeysToTheTreeUnderThePointer`, `PointerMove_IntoTheTree_KeepsTheScroll`.

**3.2 One condition for all tree keys.** Complexity 3.

```csharp
// before, TreeViewSet
public bool AllowsTreeKey() => !IsTextBoxFocused() && (IsTreeFocused() || IsPointerOverTree() && !IsFocusInOtherPanel());
public bool AllowsAddKey() => AllowsTreeKey() || !IsTextBoxFocused() && PointedView() is { } pointed && !pointed.IsInModeOrPopup();
// after
public bool AllowsTreeKey() => !IsTextBoxFocused() && IsPanelFocused();
```

Tests that change: `TreeViewHooksTests` (2 of the add key, and `IsFocusInOtherPanel_TwoViews_...` goes),
`ProjectTreeAddGroupsTests.AddAtTargetCommand_PointerOverTheTree_...`, `TreeKeyCommandsTests.Press_ShiftAWithThePointerBesideTheTree_DoesNothing`,
`Press_WBesideTheTree_OpensNoMenu`, and `Press_TheOtherTreeKeysWithTheFocusInTheInspector_ChangeNoEntry`: it becomes
`Press_DeleteOverTheTreeAfterASlider_RemovesTheCurrentRow`.

Owner check: move a slider, put the pointer over the tree, press Shift+D, then Delete, then Ctrl+Z two times. Then Ctrl+Tab and do not touch the
mouse: the arrows act in the next panel. Then rename a row and move the pointer over the inspector: the letters stay in the name.

### Phase 4: documents and end tests

**4.1** Complexity 1. `docs/DEVELOPMENT.md` (the active area, the condition of the tree shortcuts, the focus after a rename), `docs/tree.md` (the keys of the
tree, `TreeFocusKeeper`), `docs/popups.md` (rule 6 of the popups), decision 9 of `add-menu-plan.md`.

**4.2** The UI and Studio suites, once.

## Risks

- **Delete with the pointer over the tree removes the current row,** also directly after a slider. The white frame shows it first, the Log says
  what was removed, and Ctrl+Z brings it back. If it happens in a show, Delete alone can ask for a click again: one condition on one command.
- **The way to another panel crosses a third one.** The keys go through it and end in the last one. Nothing is selected on the way.
- **A text box keeps the keys until Enter, Escape or a click.** The pointer over the tree does not end an edit. This is on purpose.
- **Real popup windows.** The headless tests draw the popups inside the window. In the Studio, a popup can be a window of Windows. The owner
  checks the Add menu and a list of choices at step 2.1.

## What does not change

- A click on a row selects it and does not move the inspector. A middle click does.
- The shortcuts, their gestures and the Keymap page.
- The frames: white for the active panel, subtle under the pointer over a panel that takes no keys.
- Escape backs out one level, then goes to the tree.

## To check in the Studio at the end

1. Slider, pointer over the tree, Shift+A, `blur`, Enter, Down. No click.
2. Add three items in a row. Each one is in the inspector.
3. Delete on a card of the inspector, two times, then Ctrl+Z.
4. Ctrl+Tab with a mouse that rests, then move the mouse.
5. A name in edit, a menu open, a drag: the pointer over another panel changes nothing.
