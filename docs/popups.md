# Menus and popups

This file is a part of the development notes. The start is [DEVELOPMENT.md](DEVELOPMENT.md).

Every menu and popup has one look. The theme of `PopupSurface` (`PopupSurface.axaml`) holds it: the dark card of `SurfacePopupBrush`, the outline `OutlinePopupBrush`, the shadow `ShadowPopup` and the title row. `PopupFrame`, `DropdownFrame` and `PopupCard` are frames around a `PopupSurface`. Each frame sets the padding. An entry of a menu can show a shortcut, an arrow and a warning color (see `ContextMenu.axaml`).

| Popup | Theme | Use |
|---|---|---|
| Context menu | The theme of the type `ContextMenu` | A `<ContextMenu>` with no `Theme`. It opens `UnderCursor`. |
| Menu bar | The theme of the type `Menu` | A `<Menu>` with no `Theme`. |
| Menu popup | The theme of the type `MenuFlyoutPresenter` | A `MenuFlyout` with no `FlyoutPresenterTheme`. |

The themes and `PopupFrame` are in CMiX.UI. `CMiXTheme` comes after the Avalonia theme in `App.axaml`, so its type themes win. No view names a menu theme: `PopupThemeGuardTests` keeps it so.

The themes of the types `ContextMenu` and `MenuFlyoutPresenter` derive from the theme `MenuBasePanel`. An entry is a `MenuItem` with the theme `MenuItemContext`. An entry with the header `-` is a separator. An entry with `IsChecked` has the accent background.

A `MenuFlyout` whose entries come from a list needs one `ObservableCollection` that the code updates in place. A new `ItemsSource` does not refresh a menu that was shown before. `ButtonModulatorAssign` is an example.

`PopupThemeGuardTests` fails when a `ContextMenu`, a `Flyout` or a `MenuFlyout` in an AXAML file of the Studio or of CMiX.UI does not use one of these themes.

## Open a popup with a toggle button

A toggle that opens a dropdown is a `ToggleButtonPopup`. Its `Theme` and its `Content` give its look. Its `PopupContent` is the content of the dropdown:

```xml
<ui:ToggleButtonPopup x:Name="swapToggle" Theme="{DynamicResource ToggleButtonIconBoxed}" ui:PopupWidth.MatchesButton="False" ...>
    <ui:AppIcon IconKey="Swap" />
    <ui:ToggleButtonPopup.PopupContent>
        <ui:ListPickerSearch ... />
    </ui:ToggleButtonPopup.PopupContent>
</ui:ToggleButtonPopup>
```

The per-use options are set on the toggle, and the popup takes them: the width (`PopupWidth.MatchesButton`, true by default), the alignment (`PopupAnchoring.Alignment`), the tip (`PopupTip.Shows`), the title (`PopupTitle.Text`) and the close rule (`PopupClose`). `TogglePopup.DropdownOf` builds the popup with a `DropdownFrame`. The popup is a logical and a visual child of the toggle, so the events of its content reach the toggle and the window. Input from inside the dropdown does not toggle the button, as in a ComboBox.

The popup is open while the toggle is checked. `TogglePopup.Toggle` sets the placement target, switches the light dismiss off before the open and gives the popup the place of the toggle, so the close rules of the `PopupSession` close the popup. Avalonia reads `IsLightDismissEnabled` only in `Popup.Open()`. A value that is set after the open leaves the dismiss layer over the window. A submenu does the same. Only `TogglePopup.DropdownOf` sets `TogglePopup.Toggle`. A theme that holds its own popup (the ComboBox, an entry of the menu bar, an entry of a context menu) sets `PopupAnchoring.Place` on it. `PopupWiringGuardTests` fails on a `Popup` written by hand in a view outside the Themes folder.

A toggle sets the place of its popup with `PopupAnchoring.Place`. `UnderButton` is the default: it joins the toggle and the `DropdownFrame`. With `PopupTip.Shows` they do not join: the frame floats (position All) under the toggle, the toggle keeps all its corners, and the tip points at the middle of the toggle. With `UnderCursor` the frame floats (place All), the toggle keeps all its corners, and the card takes the width of its content. The popup opens at the press on the toggle: `PopupAnchoring` keeps the press point for a button that is the target of a popup `UnderCursor`. The add menus (`ListCard` and the toggles that hold a `PanelAddTypes`) use `UnderCursor`. The search field is the anchor entry. The Add Filter button of a `ListCardModifier` (`AddPanelInterface`) is a plain `Button`: its press raises `ListCard.AddRequested`, and the list opens the Add panel of the window. The other add menus (the sources, the modifiers and the modulators) keep `PanelAddTypes` in a `ToggleButtonPopup`. Near the top edge the card stays inside the window, so the search field can sit below the pointer.

## A click outside only closes

`OutsideClick` holds one rule for the whole application: a press outside the open popups (a popup, a dropdown, a menu, a flyout) only ends them. The control under the pointer gets neither the press nor its release, so a click outside does not select an entry, and a right click outside opens no menu. A press outside a popup with a value in edit mode only ends the edit, and the next press outside closes the popup. A press in a popup closes the popups that opened after it, such as a submenu. A tooltip does not count. The Studio, the Gallery and the UI tests install it at start (`OutsideClick.Install`). A control whose press only ends what it does takes the press with `OutsideClick.Take`: a right click while a name is renamed cancels the rename and does nothing else.

`PopupPressDrag` holds the rule of the press, the drag and the release, as in Blender. A press opens a ComboBox, a toggle popup, a flyout of a button, a menu of the menu bar or a context menu (on the right press). Drag to an entry and release to pick it: a ComboBoxItem or a ListBoxItem is selected, a MenuItem or a Button is clicked, and the popup closes. A release before the pointer moved `PickDistance` (4) keeps the popup open, so a click opens it and a second click picks. The entries under the dragged pointer get the class `highlighted` (a MenuItem is selected). A right press that opened a menu opens no second menu on its release. Install it after `OutsideClick` (`PopupPressDrag.Install`).

## Press and release

A control that opens a popup on a press declares it with `PopupPressDrag.Opens`. The property sets `ClickMode.Press`. The hook of `Button.Flyout`, `TogglePopup` and the style of the ComboBox use it. A press opens the popup. A release after a move of `PickDistance` (4) picks the entry under the pointer. A release before that keeps the popup open.

An entry of a popup has `PopupPressDrag.IsEntry`. The theme `Entry` does not set it. The themes based on it do: `EntryWithContent`, `MenuItemContext` and the theme of the type `ListBoxItem`. A release on an entry raises `PopupPressDrag.PickEvent` on it, and the owner of the entry handles the pick.

`PressReleaseTests` keeps the contract. It opens every opener of the Studio, presses it, drags to an entry and releases, and clicks it twice. A new opener goes into `OpenerNames` of the test. `PopupWiringGuardTests` finds each `PopupAnchor.Button(name)` in C# and fails when the control of that `x:Name` does not set `PopupPressDrag.Opens`.

A tooltip never blocks the pointer. `ToolTipDefaults` closes a tooltip on `PointerEntered` of the tooltip and on a press on it.

## Close when the pointer goes away

A popup, a flyout or a context menu that `PopupAnchoring` places at a `PopupPlace` closes when the pointer moves away from it. The `PopupSession` of the popup holds this rule. `PopupClose` holds the options: set `PopupClose.ClosesOnPointerAway` to false to switch the rule off. A `ToggleButtonPopup` sets it on itself, and its popup takes it. A click on a button in the popup also closes it. `OutsideClick` owns the press outside the popup.

The session uses the class `PointerAwayCloser`. A popup that the session watches is a child of the popup that holds its target, so the pointer on the child is near the parent, and a pick in the child closes both.

The pointer is away when it is farther than `PopupClose.PointerAwayDistance` from the content and from the control that opened it. The default is 64. The pointer on the control that opened the popup is never away, also when the control is much wider than the popup. After the user types in a text box of the popup, the popup stays open, because a close would lose the text. The rule only checks the distance when the pointer moves.

A press on the entry of a submenu, or on the entry that a flyout opens beside, counts as a press in that popup, so the popup stays open. `OutsideClick` handles `PopupSessions.OpenedEvent` and `ClosedEvent`. It turns off the light dismiss of that popup while it is open and gives it back when it closes, so `OutsideClick` is the one rule that closes it. A top entry of the menu bar is the exception: a press on it still closes its menu, and its popup keeps its light dismiss.

## Move a menu by its title

A popup that opens `UnderCursor` or `CenterOfWindow` and has a title moves by a drag of its title, as a window does. `PopupMove` holds this rule. The application installs it once. Its handlers sit on `PopupSurface`, the control that holds the title. A move past `DragStartRules.Distance` starts the drag. Then the title holds the pointer and the open submenus close. `PopupMove` calls `MoveBy` of the `PopupSession` of the popup, in device independent pixels. The card stays inside the working area of the screen, as it does on open. A click on the title does nothing. `Close` clears the move, so the next open is at the cursor or in the middle of the window. `PopupMoveTests` keeps the contract.

## Test a press on a popup

A test of a press or a drag uses the headless mouse on the top level (`MouseDown`, `MouseMove`, `MouseUp`), so the hit test runs. `RaiseEvent` on a part skips the hit test. The headless platform draws a popup inside the window, so a handler on the window never sees a press inside a popup. To test `OutsideClick`, route the press to the top level, as `PopupCloseTests` and `OutsideClickTests` do. `PopupMoveInputTests` holds the real input tests of the move.

## The four places of a popup

Every popup, flyout, menu and context menu opens with `PopupAnchoring` at one `PopupPlace`. The place is the strategy;
`PopupAnchoring.Use(host, place, anchor)` is the one entry point. A style or a view can set `PopupAnchoring.Place`
on a popup, a flyout or a `ToggleButtonPopup`. On a `ContextMenu` it has no effect: `ContextMenuTitled.OpenUnderCursor` places the menu.

| Place | Anchor | Where the card goes | Users |
|---|---|---|---|
| `UnderButton` | `PopupAnchor.Button` | Joined under the button, its left edge on the left edge of the button (`PopupAnchoring.Alignment` End: the right edges). Up only when there is no room below. With `PopupTip.Shows`, the card is not joined: it keeps its corners and its tip points at the middle of the button. | ComboBox lists, toggle popups, the main menu bar, the + of the tree, the modulator dot, the Shown Rows button of the tree and Resolve Sync (with a tip) |
| `UnderCursor` | `PopupAnchor.Point` | The anchor entry on the point. A menu: the entry used last (`MenuAnchor`), else the first entry. An Add popup: always the search field. | Context menus, Shift+A, W, the Add popups |
| `BesideEntry` | `PopupAnchor.Entry` | Beside the card that holds the entry, the first entry (or the search field) at the height of the entry. Left when there is no room on the right. | Submenus |
| `CenterOfWindow` | `PopupAnchor.Button` | The middle of the card on the middle of the window of the anchor. For a control in a popup, the window is the window that opened the popup. A press outside closes it and does nothing else (`OutsideClick`). With a title, a drag of the title moves it (`PopupMove`). | The About screen, the error dialog of the Log |

The options are set per use: `PopupTitle.Text` (a title row), `PopupWidth` (`MatchesButton`, `LeastWidth`, at most
`PopupMaxWidth`), `PopupTip.Shows` (a tip that points at the anchor; the gap grows by `PopupTip.Depth`) and the close
rule of `PopupClose`. An `UnderButton` popup has the width of its content, from `LeastWidth` (`PopupMinWidth` when not set) to
`PopupMaxWidth`. A `CenterOfWindow` popup has no most width: its content sets its own size. `PopupWidth.MatchesButton` makes the popup as wide as its button, for a list. It is the default of a `ToggleButtonPopup`; a toggle with a narrow button sets it to false. A new place is a question for the owner. `PopupWiringGuardTests` fails on a popup with no place,
on a `new Popup`, `new Flyout`, `new MenuFlyout` or `new ContextMenu` outside the folders `CMiX.UI/Popups` and `CMiX.UI/Menus` and the file `PanelAdd.cs`, and on a
`Placement` or an offset on a popup.

The rules that the shared parts keep:

1. The anchor entry is placed after the layout: a second placement runs after the arrange.
2. The side is chosen on open and held while the popup is open. A new `Use` on the same host replaces the old place.
3. A card that does not fit gets a max height and scrolls. The bounds are the working area of the screen under the middle of the anchor
   (the point, for `UnderCursor`). `ScreenRuleTests` fails on `ScreenFromVisual`: Avalonia 11.3 gives the wrong screen there.
4. The point under the cursor is never stale: `CursorPoint.Of` (a context request), `OfPointer` (a key while the
   pointer is over the control), `OfFocus` (a key with no pointer).
5. A popup opened from a popup is its child: the pointer on the child is near the parent, and a pick closes the chain.
6. A close gives the focus back to the control that opened the popup. When that control cannot take it, `PanelFocusCycle` gives it to the current item of the active panel.
7. A pick closes the popup (`PopupClose.RaisePicked`). After a pick with Enter, no control gets Enter until the key goes up (`PopupHeldEnter`), so a held Enter picks once. Avalonia runs a `KeyBinding` before the key event, so a `KeyBinding` on Enter still runs.
8. The close rules are set per use (`PopupClose.ClosesOnPointerAway`, `PointerAwayDistance`, `ClosesOnClick`).
   With `ClosesOnClick` false, a click on a button in the popup does not close it, as the preset list of `SelectorPreset`. A click in a child closes only the child. A pick still closes it.
   A click on an entry of a context menu closes the menu and its submenus, never the popup that holds the owner of the menu, so Copy and Paste reach a value in a popup.
9. A button opens its menu on the press (`PopupPressDrag`).
10. An entry that replaces data (`MenuAnchor.ReplacesData`) is never the anchor entry.
11. A popup stays where it opens. After the first arrange, the offset of the anchor entry is fixed. A scroll or a filter moves the entries, not the card. A popup `UnderCursor` keeps its position, and a drag of its title changes it. A popup `CenterOfWindow` stays in the middle of the window when its size changes, until a drag of its title gives it a position.
12. The main menu bar is one target: a move along the bar keeps the menu open.

## The card, the tip and the place of a popup

A tooltip and the Add panel use one card. A menu uses the same colors. These parts are in CMiX.UI:

- `PopupCard` is the content of a tooltip or a panel: a dark card with an outline of `OutlineThickness`, the room of `PopupFrame.ShadowMargin` around it for the shadow and the tip, and a tip that is hidden until the placement shows it. Its colors are the tokens `SurfacePopupBrush` and `OutlinePopupBrush` (`OutlineTooltipBrush` for a tooltip). Its padding is the token `PaddingSection`. With the class `entries`, as in the Add panel, it is `PaddingPopup`, the padding of `PopupFrame`.
- `PopupTip` is the small triangle on one edge of the card. `PopupCard.Place` puts it on the edge that faces the anchor, at the offset that the placement gives. With `PopupTip.Shows`, `PopupAnchoring` gives the tip through `PopupDecorations`: it calls `PopupCard.Place` on the card of a flyout and `PopupFrame.Place` on the frame of a menu or a dropdown (`DropdownFrame` is a `PopupFrame`). Without it, the card or the frame hides its tip.
- `PopupPlacement.Place` is the one rule that puts a card next to an anchor. It has no UI, so a test can check numbers. It takes the anchor, the size of the card, the room that the card may use, the wanted side (top, bottom, left or right), the gap (8) and the margin (8). The card goes on the wanted side. With no room there, it goes on the opposite side. With room on neither side, it goes on the side with more room. Along the side, the card follows a point (`Along`), stops at the margin, and the tip keeps pointing at the point.
- `PopupAnchoring` holds the configuration of one host: a popup, a flyout or a context menu. At each open it makes a `PopupSession`. The session owns the open popup: the placement state and the close rules. `Dispose` ends it in one place. The XAML names stay `PopupAnchoring.Place` and `PopupAnchoring.Alignment`. `PopupAnchoring` forwards them to `PopupAnchoringOptions`.
- A context menu is built at each request and never kept, as a menu of Blender runs its `draw()` at each opening. So a menu always shows the names, the greyed entries and the shortcuts of that moment. `ContextMenuOpener.Attach(control, build)` gives a control its menu: a bubble handler of `ContextRequested` builds it, sets `ContextMenu`, and opens it with `ContextMenuTitled.OpenUnderCursor`. The menu of an inner control wins, and a build that gives null leaves the request to the parents. `ContextMenuOpener.HasMenu` tells `RightClickRules` and the key hints that a control has a menu. The tree (`TreeMenus`) and the areas (`AreaMenuOpener`) build their menus in their own handler, because they need the place of the request. A test opens a menu with `ContextMenuRequest.Open`.
- One entry of a context menu is a `MenuAction`: the id, the label, the icon, `Run`, `CanRun`, `Gesture` and `ReplacesData`. `ContextMenuTitled.Add` makes its `MenuItem`. A click runs it after the menu closes, and only when `CanRun` is true. The card keys (`CardMenuKeys`) run the same actions as the menu of the card.
- `PopupSource` gives the parts of one kind of host (`PopupSourcePopup`, `PopupSourceFlyout`, `PopupSourceMenu`): the popup, the content, the opener, and the events. Every close goes through the source.
- `PopupSessions` keeps the open popups of a window in the order that they opened. It has the one class handler of `Popup.IsOpen`. It raises `PopupSessions.OpenedEvent` and `ClosedEvent` on the window, with a `PopupEventArgs`. `OutsideClick` and `PopupPressDrag` handle them. `PopupSessions.Of(popup)` is null for a popup that `PopupAnchoring` did not place.
- `ToolTipAnchoring` places the tooltips. Avalonia asks for the place with a callback and gives the size of the popup and the control. The class turns them into a request, runs the rule, and gives the corner of the card back. The coordinates are those of the window of the control, in device independent pixels. For a control inside a menu, the window is the popup of the menu. The room is the working area of the screen under the point that the card follows. A popup is larger than its card by the room around the card (`PopupFrame.ShadowMargin`, where the tip lies), and the placement takes that room out. A popup, a flyout and a context menu use the same rule in `PopupSession`.

Avalonia asks for the place again when an offset of a tooltip or a popup changes. A change of `ToolTipAnchoring.Along` alone moves nothing. A tooltip sets `Along` from the pointer until it opens, then it stays where it opened.

## Tooltips

A tooltip is a dark card with a tip that points at the pointer. It shows a title and, for the buttons of the toolbar, the shortcut. A disabled button says why in its tooltip.

A view sets `ToolTip.Tip` and nothing else. `ToolTipDefaults` gives the control the placement when it gets a tip:

- The tooltip opens 8 pixels from the control and never covers it. It opens at the pointer along the control and its tip points at the pointer. It stays where it opened. Near the edge of the screen it stops 8 pixels from the edge. With no room below, it opens above.
- A control that has its own `ToolTip.Placement` keeps it. `ToolTipSourceTests` fails when an AXAML file sets the placement or an offset of a tooltip.
- A plain string shows as a title. A `TipContent` shows a title, a shortcut, a description, and the reason why a control is disabled. A line that is null is not shown. The reason has its own color.
- `ButtonIcon` builds the `TipContent` from `Tip`, `TipShortcut` and `DisabledReason`. The reason shows while the button is disabled, also when a command disables it, and the tooltip then shows on a disabled button. The toolbar of the tree binds `TipShortcut` to the shortcut map, so a changed shortcut shows in the tip.

## The Add panel

The Add panel adds something to the tree. One `PanelAdd` serves a window: every place that opens it finds it with `PanelAdd.Of(control)`. It is in the Studio, and it uses the list `ListGroupedSearch` of CMiX.UI. `PanelAddTypes` is the Add popup of one type: the sources, the modifiers and the modulators of a card. It uses the same list and the same rules. The places where the panel of the tree adds are in [tree.md](tree.md), The places of an add.

An Add popup is one flat list under a search field, with no header and no submenu (`PanelAdd.ItemsOf`). In the tree, the basic items come first, in a fixed order: Group, Scene, Entity, Fullscreen Quad, Text, Camera, Light, Existing Entity, Existing Camera, Existing Light. Every other type follows from A to Z by its shown name. An Add popup of the inspector has only its types, from A to Z.

Each entry shows its kind icon, its name, and a muted label at its right end (`PickerItem.TypeLabel`): the category of a texture, a filter or a modulator, as Blur, else its kind, as Modifier. A type with its own row icon in the tree has the same icon here (`TreeKinds`). Every other type has the icon of its kind. The icon has the color of its kind, as in the tree (`PanelAdd.IconBrushOf`, the tone `KindSelected`). The modifiers of a card have no icon. An entry with no place is hidden. A long list scrolls: 16 entries show (`VisibleEntries`). The popup is `AddPanelWidth` (240) wide, at rest and while the user types.

Existing Entity, Existing Camera and Existing Light open a second list in the same popup (`PickerItem.Group`, `ListGroupedSearch.OpenGroup`). It shows the items of that kind in the project from A to Z, and the label of an item is a scene that holds it. An item that the nearest scene holds or refuses is not in the list. When no item is left, the list says so (`PickerGroup.EmptyText`). A pick adds the same item to the scene, not a copy (`PrefabManager.AddExistingItem`).

The Recent group is off: `RecentAddsState.Shown` is 0. A higher number turns it on: that many of the last adds that the popup can take show at the top of every Add popup, newest first, under the header Recent. The adds are remembered also while it is off. A pick moves its id to the top (`Remember`), and `RecentAddsState` keeps the last 20 different ids (`Kept`). One history serves every Add popup. It is in `studio-settings.json`, key `Interface.RecentAdds`, and it stays after a restart. `MainWindow` sets it on the window with `PanelAdd.RecentAddsProperty`, and an Add popup finds it with `PanelAdd.RecentAddsOf`. The id of an add is `TreeAdd.Id`, and `TreeAddIds.ForType(type)` for a type, so the tree and the cards share one history.

While the user types, the best matches come first (`SearchRules.RankOf`). An entry gets the first rank that fits:

1. The text is the whole name.
2. The name starts with the text.
3. A word of the name starts with the text, or each word of the text starts a word of the name.
4. The initials of the name start with the text, from two letters: `bg` finds Blur Glow.
5. Each word of the text is in the name.
6. A word of the text is only in the path (`PickerItem.Path`): the kind and the category of the entry, or the scene of an existing item. `filter` finds every filter.

A name is the shown name or the English name (`PickerItem.EnglishText`). The path holds the two languages too. The English name and the path do not show. The case and the spaces do not count: `colorgrading` finds Color Grading. Inside one rank, the entries keep the order of the list. The Recent group does not change the ranks, and an entry shows once. When only entries with no place match, the Add panel says what to select, as "Orbit: select a camera first" (`TreeAddText.SelectFirst`).

The search field has the focus when the popup opens. The keys of every Add popup:

- Down and Up move over the entries.
- Enter picks the entry. A held Enter picks once.
- Right with an empty field opens the list of an Existing entry, as Enter does. Left, Escape or Backspace with an empty field goes back.
- Escape clears the text, then closes the popup. Left with an empty field closes it too.

The keys of the Add panel of the tree only:

- Shift with Enter or a click adds at the other place (see The places of an add in [tree.md](tree.md)). The Shift of Shift+A counts only after it is released.
- Ctrl with Enter or a click adds, and the panel stays open with an empty field. The new row is selected, and the next add starts from it.
- The `Edit.Undo` key with an empty field takes back the last add of this open panel and selects the target of that add again. It never undoes older work. With a text in the field, the key is the undo of the text.

The panel opens in two ways:

- The shortcut `List.Add` (Shift+A) is the one opener in the tree. It opens the Add panel `UnderCursor`, with the title Add. Its condition is in Keyboard shortcuts in [DEVELOPMENT.md](DEVELOPMENT.md).
- The Add Filter button of a filter list opens it `UnderCursor`, with the title Add Filter (`TreeAddCatalogue.GroupOf`). A pick adds the filter at the end of that list.

An Add popup always opens with its search field under the pointer, never with the entry picked last. A context menu keeps its own rule: the first entry on the first open, then the entry used last.

The toolbar over the tree is hidden (`IsVisible="False"` in `PanelProjectTree.axaml`). It keeps its code, and its tests show it first. Its + opens the panel `UnderButton` with no search field, as the Add menu in the header of the Blender 3D view. The menu of an entry has no Add entry.

The menu of an entry shows Duplicate, Rename, the moves and Remove with an icon each. The menu of a row of the tree also shows Group (see The keys of the tree in [tree.md](tree.md)), and the menu of a group or a scene says Delete for Remove. An entry that cannot do one of them shows it greyed, and the menu of the empty space of the tree shows all of them greyed. The entries of the entry menu are one table, `EntryMenuActions`. `EntryMenuActions.Of(kind, context)` gives the `MenuAction` list of each `EntryMenuKind` at the opening, for the item, the name box and the card of the `EntryMenuContext`. An entry that does not apply is not in the list, as Save Preset on a card that is not a shader. A new entry is one line in that table. An entry with no target is greyed: that is how the menu of the empty space of the tree (`EntryMenuKind.Group`) is greyed. The id of an entry (`MenuAnchor`) is its command name of `ShortcutCommands`. The label comes from `ShortcutCommands.LabelOf`, in title case, and Preferences shows the same label.

A right click opens the menu of an entry with the entry used last under the pointer, else its first entry. A right click on an entry outside the selection selects only that entry first. A right click on an entry of the selection keeps the selection and puts the cursor on that entry (`ProjectTree.SelectByRightClick`). A key opens the menu under the entry, at the left edge of its name: `Tree.Menu` (W) opens the menu of the target entry, and the Menu key opens the menu of the entry with the keyboard focus.

- `ProjectTree.GetAddGroups` gives the adds of a target (`TreeAddCatalogue.GroupsFor`), in groups: Composable, Content, Texture, Filter and Modifier. `IsBasic` marks the groups whose adds come first. Each `TreeAdd` holds its places (`TreeAddPlaces`). `Enabled` is false for an add with no place, and `PanelAdd` hides it. The header of the nearest group is the label of the entry.
- The key `List.Add` is bound in the main window to `ProjectTree.AddAtTargetCommand`. It runs on `CanRunTreeKey` (see The keys of the tree in [tree.md](tree.md)), and it calls the hook `AddAtTarget` of a view (`TreeViewHooks`). `TreeMenus` opens the Add panel. The search field is on the point. The point is the pointer while the pointer is over the tree (`TreeLastPointer.IsOverTree`), else the middle of the target entry, else the middle of the focused control.
- `TreeMenus` follows the open Add panel. It holds the target, the Shift state and the adds that the undo key can take back (`TreeAddStep`). An add is taken back only while its step is `UndoManager.LastStep`. When a peer removes the target, the nearest parent that is still in the tree is the target.
- The key `Tree.Menu` (W) is bound in the main window to `ProjectTree.OpenMenuAtTargetCommand`. It runs on the condition of the tree keys (`CanRunTreeKey`). The view opens the menu of the target entry, or the menu of the project when there is no target, `UnderCursor` on the same point as `List.Add`. The entry used last is on the point. The Menu key raises `ContextRequested` with no pointer place, and the menu of the focused entry opens on the middle of the entry. A right click opens the menu with the entry used last on the pointer. It selects the clicked entry when the entry is outside the selection, else it puts the cursor on it. The key `Tree.Expand` (E) runs `ProjectTree.ToggleExpandTargetCommand` on the same condition.
- `ListGroupedSearch` shows a search field and the groups. A header only names its group, every group is open, and a group with an empty header shows no header. The list knows no type of the app: the owner gives `PickerGroup` and `PickerItem` and gets the picked entry back. The keys of the search field and the cursor over the entries are in `PickerKeys`, the part that `ListGroupedSearch` and `ListPickerSearch` share.
- `PanelAdd.Open(PopupPlace, PopupAnchor, groups, PanelAddOptions)` opens the panel at a place of `PopupAnchoring`. Only `UnderCursor` marks an anchor entry: the search field (`PanelAdd.AnchorEntry`). A pick closes the panel, then runs `PanelAddOptions.Add`. With `StaysOpenWithControl`, a pick with Ctrl runs it and the panel stays open. Only the tree sets that option, and `PanelAdd.ShowGroups` then shows the adds of the new target.
- `PanelAddOptions.ShowsSearch` (default true) shows the search field. Only the + of the hidden toolbar sets it to false.

A class with the attribute `[HiddenInMenu]` is not in the add menus. A saved project can still hold it, and it still works. To show the class again, remove the attribute.

These classes are hidden now: `RenderRandomEntityModifier`, `RenderSequenceEntityModifier` and `BillboardModifier`.

A test that opens a menu at the pointer must put the pointer at the left of the window first, so that the popup stays inside the window. A click on an entry of a popup in a headless test needs a pointer move onto the entry first.
