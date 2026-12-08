# Plan: one session object per open popup

The owner opens the Add panel of the tree (Shift+A) and scrolls the list. The whole menu moves with the scroll. The cause
is in the design of the popup code, not in one line. This plan gives one open popup one owner.

Source: an architecture review of `CMiX.UI/Popups` (read only), checked by the main agent on three claims.

## Decision of the owner (2026-12-05)

After a popup opens, it stays where it is. A scroll, a filter or a collapsed group moves the entries, not the card.
This is how Blender does it. The test `PopupAnchoringTests.Use_UnderCursorAndAnEntryIsAddedAboveTheAnchorEntry_PlacesTheCardAgain`
pins the old contract and changes in step 1.1.

## Findings

- **F1. The placement has no end of the open.** `PopupAnchoring` subscribes to `LayoutUpdated` and places the popup
  again each time the offset of the anchor entry changes (`PlaceAgainWhenTheEntryMoved`, `EntryOffset`). The anchor
  entry of the Add panel is in the `ScrollViewer` of `ListGroupedSearch`, so a scroll moves the card. The same shape: a
  filter that hides entries above the anchor, a group that collapses, and `BesideEntry`, which reads the first entry live.
- **F2. Six registries of open popups.** `ConditionalWeakTable` fields in `PopupAnchoring` (`placed`), `PopupClose`
  (`watches`, `openPopups`), `PopupOwner` (two), `TogglePopup` (`hooks`), plus the per window lists of `OutsideClick` and
  `PopupPressDrag`. Three class handlers on `Popup.IsOpen` depend on the install order. `IsTargetOfAPopupUnderCursor`
  scans `placed` on every press of every `Button`. CLAUDE.md does not list these tables as allowed static state.
- **F3. One popup lifetime has seven owners.** Place: `PopupAnchoring`. Width, title, tip: `PopupDecorations`. Pointer
  away, pick, Escape: `PopupClose` and `PointerAwayCloser`. Press outside: `OutsideClick`. Press and drag:
  `PopupPressDrag`. Move: `PopupMove`. Toggle: `TogglePopup`. The cleanup at close is in five places.
- **F4. The three host kinds are copied.** `PopupAnchoring.Use` three times, `Release` with a switch, `PopupClose.Attach`
  three times, `Detach` with a switch. `PopupClose.ClosePopup` and `OutsideClick.Close` hold the same rule.
- **F5. Two rules close on a press outside.** The Avalonia light dismiss is turned off in three places (`TogglePopup`,
  `PopupSubmenu`, `OutsideClick` with `LightDismissOffProperty`). A menu closes itself first, so `OutsideClick.ClosedNow`
  guesses it with a dispatcher post.
- **F6. The move fights the placement.** `MoveBy` adds to `moved`, then the rule runs again and `MovedResult` computes
  `moved` back. F1 also moves a card that the user dragged.
- **F7. The placement callback has side effects.** `PlaceAtThePlace` calls `JoinButton` and `Publish` on every call:
  attached properties, `MaxHeight`, `MinWidth`, `MaxWidth`, the title, the tip and the `LayoutUpdated` subscription.
  Only equality guards stop a loop.
- **F8. Code left from an earlier design.** The static constructor of `MenuAnchor` calls `PopupFrame.InvalidateArrange`,
  and `PopupFrame` has no arrange code (dead). `PopupClose.Governs` is used only by tests. `PopupAnchoring` forwards the
  attached properties of `PopupAnchoringOptions`. `PopupAnchoring` holds the tooltip rule and the place rule in one class.
  `PanelAdd` has three ways to name the anchor entry.

## The target architecture

Pattern: a session object that owns the lifetime of one open popup, with an explicit state. Reference: Avalonia
`Popup.PopupOpenState` (one private object per open, one `Dispose` that undoes all). For the placement: Floating UI, where
`computePosition` is pure and `autoUpdate` names the triggers. Phase 1 alone is good enough to remove the bug class. The
session is worth it for F2, F3 and F4.

| Type | Folder | Owns |
|---|---|---|
| `PopupAnchoring` (stays) | Placement | The entry point `Use(host, place, anchor)` and the options `Place`, `Alignment`. The configuration of one host. It makes a `PopupSession` at each open. No open state. |
| `PopupSource` (new, abstract), `PopupSourcePopup`, `PopupSourceFlyout`, `PopupSourceMenu` | Placement | The differences of the host kinds: `Options`, `Popup`, `Content`, `Opener`, `IsOpen`, `Close()`, `Opened`, `Closed`, `UseCustomPlacement`, `ClearCustomPlacement`. |
| `PopupSession` (new) | Placement | One open popup. States: `Opening`, `Placed`, `Moved`, `Closed`. The frozen anchor, the bounds, the side, the settled entry offset, the position, the joined button, the `PointerAwayCloser`, the content handlers. `Dispose` clears all. |
| `PopupSessions` (new) | Input | The open popups of one window, in open order, in a private attached property on the window. `Of(Popup)`, `OpenIn(window)`, `Opened`, `Closed`. One class handler on `Popup.IsOpen`. |
| `PopupPlacement` (stays) | Placement | The pure rule. |
| `PopupClose` (stays, smaller) | Input | The options `ClosesOnPointerAway`, `PointerAwayDistance`, `PickedEvent`. No tables. |
| `OutsideClick`, `PopupPressDrag`, `PopupMove`, `PopupOwner` (stay) | Input | Their input rule only. They read `PopupSessions`. |

Keep as it is: `PopupPlacement`, `PlacementRequest`, `PlacementResult`, `PopupPlace`, `PopupAnchor`, the options per use,
`CursorPoint`, `PointerAwayCloser`, the per window state of `OutsideClick` and `PopupPressDrag`, `ToggleButtonPopup`,
`TogglePopup.DropdownOf`, `ContextMenuTitled`, the memory of `MenuAnchor`, `PopupWiringGuardTests`, `PressReleaseTests`,
and `PlaceAgain` (in one method of the session).

## Phase 1: the popup stays where it is

### Step 1.1: settle the entry offset after the first arrange (complexity 2, Opus)

- `PopupAnchoring`: measure the entry offset while the popup opens. After the first valid arrange, keep it, place once
  more if it changed, and stop listening to `LayoutUpdated`. `OnClosed` clears it.

```cs
// Before
AnchorEntryOffset: EntryOffset(popup?.Child, card)
private void PlaceAgainWhenTheEntryMoved()
{
    if (used is not { } request || followed == null) return;
    if (EntryOffset(followedChild, request.Card).Equals(request.AnchorEntryOffset)) return;
    PlaceAgain(followed);
}
// After
private double? settledOffset;
AnchorEntryOffset: settledOffset ?? EntryOffset(popup?.Child, card)
private void SettleTheEntryOffset()
{
    if (settledOffset != null || used is not { } request || followed == null) return;
    if (followedChild is not { IsArrangeValid: true } child || request.Card.Height <= 0) return;
    settledOffset = EntryOffset(child, request.Card);
    child.LayoutUpdated -= OnLayoutUpdated;
    if (!settledOffset.Value.Equals(request.AnchorEntryOffset)) PlaceAgain(followed);
}
```

- The `BesideEntry` offset settles the same way.
- Tests first, with real input (headless mouse wheel and keys), and see them fail:
  - `Scroll_TheListOfAPopupUnderCursor_KeepsTheCard` (the Add panel after a pick)
  - `Type_AFilterThatHidesTheAnchorEntry_KeepsTheCard`
  - `Open_TheAddPanelAfterAPick_PutsThePickedEntryUnderThePointer` (the open still works)
  - The old test at `PopupAnchoringTests` "AnEntryIsAddedAboveTheAnchorEntry_PlacesTheCardAgain" becomes
    `..._KeepsTheCard` (the owner's decision).
- Filters: `PopupAnchoringTests`, `PanelAddTests`, `PanelAddTypesTests`, `PopupMoveInputTests`, `ContextMenuTitledTests`,
  `ContextMenuSubmenuTests`, `SectionEntityModifiersTests`.
- Commit: `Keeps a popup in place after it opens`.

### Step 1.2: a moved card keeps an explicit position (complexity 2, Opus)

```cs
// Before
private Vector moved;
moved += distance;
if (moved != default) result = MovedResult(result, card);
// After
private Point? movedTo;
movedTo = (movedTo ?? Last!.Position) + distance;
if (movedTo is { } at)
    result = result with { Position = KeepInside(at) };
```

- Tests: `PopupMoveTests`, `PopupMoveInputTests`, the `MoveBy_` tests of `PopupAnchoringTests`, plus
  `Drag_TheTitleThenScroll_KeepsTheMovedCard`.
- Commit: `Keeps a moved popup at its position`.

### Step 1.3: remove the dead static constructor of MenuAnchor (complexity 1, Sonnet)

- `CMiX.UI/Menus/MenuAnchor.cs`: remove the static constructor that calls `PopupFrame.InvalidateArrange`.
- Tests: `MenuAnchorTests`, `PopupAnchoringTests`, `PanelAddTests`.
- Commit: `Removes the arrange call of MenuAnchor`.

## Phase 2: one adapter per host kind

### Step 2.1: PopupSource and its three classes (complexity 2, Opus)

```cs
// Before: three copies in PopupAnchoring.Use
flyout.Placement = PlacementMode.Custom;
flyout.CustomPopupPlacementCallback = anchoring.PlaceAtThePlace;
flyout.Opened += anchoring.OnOpened; flyout.Closed += anchoring.OnClosed;
// After
public static PopupAnchoring Use(PopupFlyoutBase flyout, PopupPlace place, PopupAnchor anchor) =>
    Attach(new PopupSourceFlyout(flyout), place, anchor);
```

- The keyed `ContextMenu` placement and the close of the menu bar move into their source class.
- Tests: `PopupAnchoringTests`, `ContextMenuTests`, `TogglePopupTests`, `PopupWiringGuardTests`.
- Commit: `Adds one PopupSource per host kind`.

### Step 2.2: PopupClose and OutsideClick close through the source (complexity 2, Opus)

```cs
// Before
new Watch(popup, () => popup.Child, () => popup.PlacementTarget ?? popup.Parent as Control, () => popup, () => popup.IsOpen, () => ClosePopup(popup), () => BarOf(popup));
// After
new Watch(source);
```

- `PopupClose.ClosePopup` and `OutsideClick.Close` become `source.Close()`.
- Tests: `PopupCloseTests`, `OutsideClickTests`, `TogglePopupTests`, `MenuMainClickTests`.
- Commit: `Closes every popup through its source`.

## Phase 3: the session

### Step 3.1: extract PopupSession (complexity 3, Opus)

- The open state of `PopupAnchoring` (the frozen fields, `Publish`, `OnClosed`) moves into `PopupSession`. Width, title
  and the joined class are set once at the open. The callback returns the numbers and updates the tip and `MaxHeight`.

```cs
// Before
private Rect? frozenAnchor; private Rect frozenBounds; private double frozenGap; private PopupSide? lockedSide;
// After
private PopupSession? session;
session ??= PopupSession.Open(source, place, anchor ?? AnchorAtTarget(target), target);
var result = session.Place(placement.PopupSize);
```

- Tests: all `PopupAnchoringTests`, `PopupMoveTests`, `ToggleButtonPopupTests`, `CornerPixelTests`.
- Commit: `Moves the open state of a popup into PopupSession`.

### Step 3.2: the session owns the close rules (complexity 3, Opus)

- `PopupClose.Watch` moves into the session. The tables `watches` and `openPopups` go away. The tests that use
  `Governs` read the session.
- Tests: `PopupCloseTests`, `PanelAddHoverTests`, `PopupMoveInputTests`.
- Commit: `Lets PopupSession hold the close rules`.

### Step 3.3: PopupSessions, the one registry (complexity 3, Opus)

- `OutsideClick`, `PopupPressDrag`, `PopupMove` and the press point read `PopupSessions`. One class handler on
  `Popup.IsOpen`. The scan on each button press becomes a property read.

```cs
// Before
if (HasAPlacedFlyout(button) || IsTargetOfAPopupUnderCursor(button))
// After
if (button.GetValue(OpensUnderCursorProperty))
```

- Tests: `OutsideClickTests`, `PopupPressDragTests`, `PressReleaseTests`, `PopupMoveTests`.
- Commit: `Keeps the open popups of a window in PopupSessions`.

### Step 3.4: PopupOwner listens to PopupSessions (complexity 2, Opus)

- Its two tables go away.
- Tests: the tests of `PopupOwner`, `PopupLookTests`.
- Commit: `Lets PopupOwner follow PopupSessions`.

## Phase 4: the wiring

### Step 4.1: TogglePopup keeps its hook in a private attached property (complexity 1, Sonnet)

- The table `hooks` goes away.
- Tests: `TogglePopupTests`, `ToggleButtonPopupTests`.
- Commit: `Keeps the hook of TogglePopup on the popup`.

### Step 4.2: the session owns the light dismiss (complexity 3, Opus)

```cs
// Before: three places, plus TurnOffLightDismiss and GiveBackLightDismiss
popup.IsLightDismissEnabled = false;
// After: PopupSourcePopup only
public override void Opened() { hadLightDismiss = popup.IsLightDismissEnabled; popup.IsLightDismissEnabled = false; }
public override void Closed() { popup.IsLightDismissEnabled = hadLightDismiss; }
```

- `OutsideClick.ClosedNow` stays for the menus.
- Tests: `OutsideClickTests`, `PopupCloseTests`, `PopupMoveInputTests`, and a check in the Studio.
- Commit: `Turns off the light dismiss in one place`.

### Step 4.3: optional, needs a rename decision

- Move the tooltip rule out of `PopupAnchoring` into `ToolTipAnchoring`, and remove the forwards of
  `PopupAnchoringOptions`. A new name is a question for the owner.

### Step 4.4: the documentation (complexity 1, Sonnet)

- `docs/DEVELOPMENT.md`, the popup section: the session, its states, the one registry, "a popup stays where it opens".
- `.claude/CLAUDE.md`, section Popups: one bullet, `A popup stays where it opens. PopupSession owns one open popup.`

## Risks that the headless tests cannot show

- Headless popups are overlays inside the window. The Studio uses real popup windows. The time of the first arrange
  against `Opened` differs per host kind, so step 1.1 can settle too early. After 1.1, check Shift+A, a context menu and
  a ComboBox in the Studio.
- The light dismiss and the order of a press differ between an overlay and a real window. Do 4.2 last and check it in
  the Studio.
- `Window.Deactivated` does not occur in headless tests: check a click in another application after 3.2.
- The pointer capture across popup windows (the title drag): check after 1.2 and 3.3.
- One screen at scaling 1 in the tests.

## End of the plan

- The three suites once, in the scratch copy.
- Things to look at in the Studio: a scroll in the Add panel after a pick, a filter in the Add panel, a drag of the title
  then a scroll, a context menu with a submenu, a press outside every kind of popup, a ComboBox, a click in another
  application.
- This plan file is deleted when the work is done.
