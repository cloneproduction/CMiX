# The project tree

This file is a part of the development notes. The start is [DEVELOPMENT.md](DEVELOPMENT.md).

The tree shows the project: groups, scenes, textures, filters, entities, cameras, lights and modifiers as entries. The modulators are not entries: the inspector of their owner shows and adds them. The user selects, searches, adds, removes, moves and drags entries.

Group and Scene are the words of the UI. The code keeps the names `Composition` (a group) and `Layer` (a scene) for now. A later rename gives the types the words of the UI.

## What the user sees

The tree shows the project as entries. The items of the root stack (`Project.CompositionManager`) are the top entries: there is no Project entry and no list entry. A stack is the list of composables of the project or of a group (`IStack.Stack`). It holds groups, scenes, textures and filters, in any order, and a group in a stack nests at any depth. The top of a stack is in front. A filter row acts on everything below it in its stack, and the bottom filter runs first. Each entry shows the items of its lists directly under it, list after list (`TreeGroup.GroupsOf` gives the kinds of lists, and one `TreeList` holds each list of an entry). A group shows its stack, then its modifiers. An older file keeps the filters of a group in a list of their own: the load moves them to the top of the stack. A scene shows its own filters directly under it, with no extra row, then its entities, its cameras, its lights, then its modifiers. In the filters of a scene, the top filter runs first. No row comes or goes when a filter is added or removed. An entity shows its textures, among them the groups and the scenes that it wears, then the textures of its mask, then the maps of its mesh in the order of the inspector (the explode map, then the displacement map), then its modifiers. A texture shows its own filters directly under it, with no extra row, and the top filter runs first there too. A filter shows the textures that it reads, selector after selector in the order of `TextureFilterBase.TextureSelectors`: the Map of a Displace, the Match then the Other of a Sift HSV. The mask, the maps of a mesh and the inputs of a filter are texture inputs (`TextureInputsGroup`). The tooltip of such a row gives its role: Map, Mask, Displacement Map (`TreeNode.Tooltip`). The words are in `TextureRoles`, and the selectors of the inspector read the same words. A filter with an input has a triangle, and the count badge of a texture when it is closed. The modifier rows show only when the Modifiers toggle of the area is on (see The toggles of an area). The eye of a scene hides the whole scene, and each row under it keeps its own eye. A drag keeps the content below the filters: an entity, a camera or a light moves only in its own list, so it cannot land among or above the filters, and a filter cannot land among the content. A drop inside an entry goes into its first list that takes the kind of the source (`TreeDropRules.ListInside`).

A new item in the root stack shows on output 1, and a new item in a group has output 0 (`StackRules.AddItem`). An entity, a fullscreen quad, a text, a camera or a light added to a stack comes in a new scene with the name of the content, as one undo step (`StackRules.AddItemInNewScene`). Such a new scene in the root stack shows on output 1. Ctrl+G puts the selected rows into a new group (see The keys of the tree).

Each entry has a kind: group, scene, entity, camera, light, texture, filter or modifier. The kind sets the color of the entry.

- The colors of the kinds are in `Colors.axaml`, with the names `Category` and the kind. Each kind has one color of its own, the same at every depth: a group is `CategoryComposition` and a scene is `CategoryLayer`. A move never changes the color of an icon.
- An entry has a look for each state: rest, hover, cursor, selected and inspected (the entry that the inspector shows). The one description is in The entries, folder `Views/Tree`, below.
- An entry is `ControlHeightMD` high, and every icon of an entry is `IconSize`. The parts of an entry are in its content panel (`DockPanelContent`, see The content panel of a box in [ui-library.md](ui-library.md)), and the icon buttons at its end are `SpacingIcons` apart. The entries of the lists, the menus and the headers of the groups and the cards of the inspector have the same height, icon size and bands as the entries of the tree. `EntryContent` (`CMiX.UI/Entries`) draws the content of an entry: the chevron, the kind icon, the name with its suffix and the toggles at the right end. The entries of the tree, the title of the inspector, the composable entries and the headers of the cards use it, and the host draws the surface around it.
- A click on the triangle of a card opens and closes the card. A click on the name selects the entry, and a double click on the name renames it. A click on the empty area after the name selects the entry. A double click on the icon or on the empty area opens or closes the card. A drag from the name or from the empty area moves the entry. A press on the eye, the mask or the triangle starts no drag. The header of a card in the inspector follows the same rule and has no drag handle (`EntryPressRules`).
- The fill of an entry starts at its indent, so no fill touches the left border of the tree. The space between two entries is 2 pixels (the token `SpacingItem`).
- A collapsed entry shows what it holds: a small square for each kind, in the color of the kind, with the number of items. An open entry shows none. A new entry, made by the user, starts open, and the entries above it open too. When a project opens, every entry starts collapsed.
- The toggles are icons inside the colored entry, at its right end, with no fill behind them. The mask toggle is the first, on a group and a scene. The visibility toggle is the last, at the right end. A place without a toggle (the mask of an entity) stays empty, so the icons of every entry line up. A new toggle is a new slot in `TogglesRow`. While an entry is hidden, the visibility toggles of every entry below it look greyed, as if disabled, but they still work (`TreeNodeVisibility.IsUnderHiddenParent`).
- The title bar of the inspector has the look of the inspected entry of the tree: the color of the kind at 18 %. It shows the icon of the entry, then its name. The name of an item can be edited there. At the right end are, for a group or a scene, the mask toggle, then the visibility toggle.
- The tabs behave as normal tabs: a click on an entry of the tree does not change the selected tab. Every icon has the one size `IconSize`, also in the menus. The triangle of a card or a group is the icon `Disclosure`, a filled triangle.
- The tooltips of the entries of the tree (the eye, the mask, the numbers of a collapsed entry) are opened by the tree itself (`TreeTooltips`), not by the tooltip service of Avalonia, which did not open them in the running app. The tooltips of the buttons still use the service.
- While an entry is dragged, the entries slide to the places of the moved tree, and the dragged entry sits at its landing place with a full width surface. One line under the entries says where the entry goes (`TreeDragSession`).
- A card (an entry with entries under it) has a card area behind its entries (`FrameTreeCard`). The area shows only the drop target.
- Every search field is a `TextBoxSearch`. A drop-down gets one with `ComboBoxSearch.IsSearchable`, or `IsSearchable` on a `ComboBoxCaptioned` (the blend modes use it). The field filters the entries, and Enter picks the first one left.
- Every panel (the tree, the lists, the inspector and the tabs) shows its scroll bar over the content (`ScrollViewerOverlay`). The content keeps a gutter for the bar, so it does not move when the bar appears. A tab view in the inspector does not scroll on its own: the inspector scrolls it.

While you drag an entry, the entries where it can land and their direct children stay bright. Every other entry dims to a readable grey. The drop target has one outline in its kind colour (`FrameTreeOutline`). An entry dropped on a card goes to its list that takes that kind, so an entity dropped on a scene goes to its entities. The pointer picks the nearest place, and a move of 24 pixels to the right or to the left is one level (`TreePick`). An entry drag is a pointer drag of the tree, not a drag of the system: the tree captures the pointer, so the mouse wheel scrolls the tree during the drag, Escape ends the drag without a drop, and the cursor is the move cursor (`TreeEntryDrag`). The tree scrolls while the pointer of a drag is near its top or bottom edge, and faster when it is closer to the edge. A file drag from the file manager is a drag of the system; it scrolls the tree by the edge zone when the tree takes the files. A rest of half a second next to a closed card, or the key E, opens the card. E closes again a card that this drag opened. A tree that is higher than its view has room under its last entry, so its last entry can reach the top of the view. The places come from the rules of the drop itself (`TreeDropRules`), so a bright entry always takes the drop. An entry that refuses the drop onto it dims, takes no drop, and its tooltip gives the reason (`TreeDropRules.BlockReason`): another scene of the group also holds the entity, the owner cannot hold the modifier, a scene or an entity has no list for the kind, the item would go inside itself, or another stack holds the group or the scene already. The texts use the words of the UI: group, scene, entity, camera, light, texture, filter and modifier (`TreeDropText`). A refused place between two rows shows no bar and no text.

A collapsed entry that leads to a place for the dragged entry opens when the pointer rests on it for 0.5 s, so you can reach a place deep in the tree. A place before or after a row under the entry counts, also when the row itself refuses the drop onto it (`TreeDragState`). `Tree.Expand` (E) during a drag opens the entry under the pointer at once, and a second E closes it again. An entry that was open before the drag stays open. An entry that the drag opened stays open after the drop and after a cancel. Escape ends the drag without a drop, also when the search box has the focus.

An entry can move inside its list. A drop on another list follows this table (`TreeDropRules.PlaceAt`, pinned by `TreeDropRulesTests.Drop_EveryKindOnEveryRow_GivesTheResultOfTheTable`). A stack is the root or the list of a group. The end of a list is the index after its last item, and the top is index 0.

| Dragged | Between rows of a stack | Onto a group | Onto a scene | Onto an entity | Between rows of its own kind |
|---|---|---|---|---|---|
| Group, scene | moves there | end of its stack | refused | worn by the entity | as column 1 |
| Texture | moves there | end of its stack | refused | into its textures | moves there |
| Filter | moves there | top of its stack | into its own filters | refused | moves there |
| Entity, camera, light | new scene there, holding it | new scene at the end, holding it | into its list | refused | moves there |
| Modifier | refused | copied to the group | copied to the scene | copied to the entity | copied there |

- Each place has a `DropAction`, in `ListPlace.Action`: `Move`, `MoveInNewScene`, `Wear` or `Copy`. `TreeDrop.Drop` does it as one undo step.
- `Move` into another stack is `StackRules.MoveItem`: an item that goes to the root keeps the output that it showed on. An item that showed on no output gets output 1 (`OutputRules.OutputAfterMoveToTheRoot`).
- `MoveInNewScene` is `StackRules.MoveItemInNewScene`: the new scene has the name of the item. A block of entities goes into one new scene.
- `Wear` leaves the group or the scene in its stack and adds it to the textures of the entity (`AddExistingItem`), at the place of the drop.
- A group or a scene is in one stack only. Its worn row under an entity does not go into a second stack: the tooltip and the Log name the stack that holds it (`TreeDropText.AlreadyIn`). A move from one stack to another stays possible.
- `Copy` is a deep copy of the modifier (`DuplicateItem`). A drag inside the list of its own item reorders the modifier. The owner must be able to hold it (`ListRules.CanHold`).
- A group or a scene never goes inside itself, at any depth (`ComposableLoopRules`): the stack of a group refuses it (`Composition.LayerManager.CanAddExistingItem`).
- An entity that another scene of its group also holds does not leave the stack of that group.
- A row of a texture input moves inside its list, and it moves out to a stack or to the textures of an entity. A texture input takes only a texture, and no group or scene is worn there. A filter takes no texture from another list: `ListRules.CanHold` refuses it, and the tooltip says "Cannot put Texture in Filter". The mask and the maps of the mesh of an entity take a texture from another list, as `ListRules.CanHold` allows it.
- A file from the file manager (`TreeFileDropRules`): a scene takes it as an entity. A stack takes its texture, on output 1 at the root. A file with no texture (a geometry, a text) goes as an entity into a new scene of the stack. At the root the new scene shows on output 1, and no group is made.

## The places of an add

The Add panel (`List.Add`, Shift+A) adds from the target entry: the entry of the arrow keys, else the selected entry. `TreeAddPlaces` looks for the lists that take the type, from the target up to the root. At each row it takes the place inside the row first, then the place next to the row.

| List | Next to the row | Inside the row |
|---|---|---|
| A stack (the root or a group) | Directly above it | At the top |
| Every other list | Directly below it | At the end |

- The first place is the default. With nothing selected, it is the top of the root stack.
- One list gives one place only: the first one.
- A filter with a texture of a stack as the target goes above the texture first, then into it.
- A texture goes into the inputs of a filter too. An input that holds a texture is the last place, so an add fills an empty input first. The mask and the maps of an entity are never a place: the inspector adds them.
- A modifier goes only into the target, or next to a target that is a modifier. It never goes to a parent.
- An existing item goes at the end of its list in the nearest scene: the target, else the nearest parent that is a scene. It has no other place.
- Shift gives the other place. When the default is inside the target, it is the first place that is not inside it. Else it is the place inside the target, or the second place when there is none. With one place only, Shift changes nothing.

While the Add panel is open, a line in the tree shows the place of the highlighted entry (`FrameTreeAdd`). It has the full width of the tree and the color `OutlineActiveBrush` for every kind. A label on the line gives the role of a texture input, as Map. When the place is under a closed entry, the line is below the nearest entry that shows. The tree scrolls to the target when the panel opens, and to the line when the highlight or Shift changes it (`TreeAddScreen`).

What the panel shows and its keys are in [popups.md](popups.md), The Add panel.

## The two hubs

The tree has two halves. Each half is a hub that owns small parts. A part has one job and its own state.

```
 MainWindow key bindings, search box, inspector
            |  bind to
            v
 +------------------------------+     requests (hook calls)   +-------------------------------+
 |  ProjectTree  (state hub)    | --------------------------> |  PanelProjectTree (screen hub) |
 |  Tree                        | <-------------------------- |  Views/Tree                    |
 |  one class, it makes         |     hooks (TreeViewHooks,   |  one UserControl,              |
 |  the parts                   |      one set per view)      |  behaviors in Views/Tree/Input |
 +------------------------------+                             +-------------------------------+
            |  owns                                                       |  owns
            v                                                             v
   TreeSearch, TreeOpenState, ...                           TreeKeyInput, TreeEntryClick, TreeMenus, ...
            |  read and write                                             |  read
            v                                                             v
   Project, PrefabManager lists, UndoManager (CMiX.Core)      PanelTreeEntries, EntryTree entries
```

- `ProjectTree` is the state hub. It is the one object that XAML binds. It holds the root entry and the parts, and it connects the parts. The parts hold the bound state, the logic and the commands. The view uses the commands, the gate `TreeKeyRules.CanRunTreeKey`, the `Tree.*` shortcuts and the requests. The view has no state of its own.
- `PanelProjectTree` is the screen hub. It builds one `TreeContext` and attaches its `TreeViewHooks` to the tree while it is in the visual tree. Its XAML declares the behaviors that do the work. It holds no logic.
- The state hub never touches the screen. When it needs the screen (reveal an entry, open a menu, start a rename, start a grab), it calls a hook action of the active view (`TreeViewSet.ActiveView`). `TreeScreenRequests` answers. `TreeSearchCommands.SearchFocusRequested` stays an event, because `TextBoxSearchTree` also answers when no tree view is attached.
- `TreeViewState` holds what the view knows: the pointer is over the tree, the tree has the focus, a text box has the focus, the panel has the focus. The view pushes these values. Each view gives its own set of hooks. `TreeViewSet` holds them, picks the active view and reads the values. Two views can show one tree.
- Every key command goes through one gate, `TreeKeyRules.CanRunTreeKey`, also `List.Add`.

## Where the data comes from

A `TreeNode` is one entry. It wraps one `IControl` item of a `PrefabManager` list (a scene, an entity, a filter). The row knows its list (`TreeNode.List`), and an entry holds one `TreeList` for each list that it shows (`TreeNode.Lists`). The entries follow their lists: an add, a remove or a move in the list changes the children of the entry. The tree never writes a model and never saves. It changes the project through the edits of the list (`ListEdits`: `AddItem`, `RemoveItem`, `MoveItemTo`, `DuplicateItem`). The undo goes through `UndoManager`, so a move in the tree is one undo step, as a move in a list.

An entry has small types: `EntryCounts` (the kind counts, the hidden count and the missing count, each one bubbles up to the parent), `DragLook` (the look of an entry during a drag), `TreeNodeSearch` (`TreeNode.Search`, the marks of the search), `TreeNodeVisibility` (`TreeNode.Visibility`, the eye, the solo of a sibling and the hidden parents) and `TreeNodeChildren` (it fills `TreeNode.Children` from the lists). The entry reports to the hub through the methods of `ITreeNodeOwner`, so the entry never holds the whole tree.

## The folders

- `Tree`: the hub `ProjectTree` and its parts. The rules, the layout math and the drag snapshots have one subfolder for each job. `Nodes` holds `TreeNode`, its search marks (`TreeNodeSearch`), its hidden and solo state (`TreeNodeVisibility`), the part that makes its children follow its lists (`TreeNodeChildren`), the lists (`TreeList`, and the kinds of lists of `TreeGroup`) and the counts. `Kinds` holds the kinds, their colours and icons, and their converters. `Add` holds the add catalogue. `Commands` holds the commands of the items, of the open state, of the hide, of the search and of the view, and the condition of the keys. `Drag` holds one drag, its entries, its look, its note and the steps of a grab. `Drop` holds the drop rules. `Layout`, `Move` and `Entries` are the pure core of the view.
- `FileDrop`: the rules of the files from disk (`TreeFileDropRules`). The behavior, `TreeFileDropInput`, is in `Views/Tree/Input`.
- `Views/Tree`: the view `PanelProjectTree`, the entry `EntryTree`, the search field, the panel of the entries and the shared parts. `Views/Tree/Input`: the behaviors, with `Drag` (the drag, the grab and the drop of entries), `Focus` (the focus, the keys and the clicks) and `Scroll` (the scroll and the reveal of entries); the shared parts, the menus and the hints stay at its root. `Views/Shell/Menus`: the Add panel.

The hub, `ProjectTree`, holds the constructor, the root entry, the parts, `Roots`, `Shortcuts`, `Interface`, `VisibleNodes`, `ShownEntries`, the hook queries, the file drop, the order when an entry leaves the tree (the selected entries, the inspector, the cursor, the selected entry) and `Dispose`.

The parts of the hub, by what the user does:

| Group | Part | One job |
|---|---|---|
| Navigate | `TreeSelection` | The selected entries (`SelectedNode`, `SelectedNodes`), the origin, the clicks that select, and the cursor (`CursorNode`, `TargetNode`). The selection raises first, then the cursor goes to the selected entry. The hub holds it as `Selection`. |
| Navigate | `TreeInspector` | The entry that the inspector shows (`InspectedNode`, `Inspect`), its Output setting (`InspectedOutput`) and its Worn by section (`IsInspectedItemWorn`, `WornByIsExpanded`). When the entry leaves the tree, the selected entry takes its place. It is the data of `PanelInspector`. The hub holds it as `Inspector`. |
| Navigate | `TreeWalk` | Walks the entries: all entries, visible entries, parents, depth, find. |
| Navigate | `TreeOpenState` | Expands a branch, opens or closes a level, collapses all, collapses others, opens the parents of an entry. |
| Navigate | `TreeSearch` | The text of the search (`SearchText`, `IsSearchActive`), the matches in tree order (`SearchMatches`) and the search marks of the entries. The hub holds it as `Search`. |
| Navigate | `TreeSearchCursor` | The cursor goes to the first, the next or the previous match, and stays on a shown entry when a list, a name or the language changes, when an entry closes and when an entry leaves the tree. The hub holds it as `SearchCursor`. |
| Navigate | `TreeViewSet` | The attached views, the active view, the answers of all the hooks. |
| Navigate | `TreeKeyRules` | `CanRunTreeKey`, the one condition of every tree key. |
| Navigate | `TreeOpenCommands` | The commands of the open state: open or close the target entry (`ToggleExpandTarget`), expand its branch, open or close a level, collapse all, collapse others (`CloseOtherEntries`). The hub holds it as `OpenCommands`. |
| Navigate | `TreeSearchCommands` | The commands of the search: focus the field (`FocusSearch`, `SearchFocusRequested`), clear or leave the search, next and previous match, and `FocusTree`. The hub holds it as `SearchCommands`. |
| Navigate | `TreeViewCommands` | The commands that act in the active view: add, open the menu, grab, reveal the selected entry, inspect the cursor entry, and select the cursor entry (`OpenSelected`). The hub holds it as `ViewCommands`. |
| Edit | `TreeItemCommands` | The commands of the items: duplicate, group, rename, remove and move. It finds the place of the target entry (`TargetPlace`). The hub holds it as `ItemCommands`. |
| Edit | `TreeHideCommands` | The commands of the hide: hide or show the target entry (`ToggleHideTarget`), show all hidden entries as one undo step (`ShowAll`). The hub holds it as `HideCommands`. |
| Edit | `ListEdits` (CMiX.Core) | Duplicates, removes and moves one item: move up, move down, move to the top, move to the bottom. The entry menu uses the same edits. |
| Edit | `TreeAddCatalogue` | What the Add panel offers for a target (`GroupsFor`), and the add itself (`AddAt`). |
| Edit | `TreeAddEdit` | One add from the Add panel (`AddItemAndSelect`): the new item and the selection of its row are one undo step. `TakeBackAdd` undoes the add only while it is the last step. It also gives the panel its adds and their places (`GetAddGroups`, `PlacesOf`). The hub holds it as `Adds`. |
| Edit | `TreeAddPlaces` | Where a new item goes from a target: the default place and the place with Shift. |
| Edit | `TreeAddIds`, `AddableTypes`, `TreeIcons`, `TreeCategory`, `TreeGroup` | The fixed tables: add ids, labels, icons, kinds, the kinds of lists of an entry. |
| Drag | `TreeDragState` | Whether a drag runs (`IsDragging`, `BeginDrag`, `EndDrag`), what can move and where (`CanDrag`, `CanDrop`), and the `DragLook` of every entry while a drag runs. The hub holds it as `Drag`. |
| Drag | `TreeDropRules` | The rules: where an entry can drop, what the drop does there (`DropAction`), and the text of a refusal. |
| Drag | `TreeDropText` | The words of a blocked move. |
| Drag | `TreeDrop` | The drop itself (move, new scene, wear, copy) as one undo step, the holders opened, the log entry on a block. |
| Drag | `TreeDropEdit` | One drop of an entry (`Drop`) or of a block (`DropBlock`): the move and the selection of the moved entries are one undo step. A refused block and an error take the whole drop back. The hub holds it as `Drops`. |
| Drag | `TreeEntryOrder` | The last visible entry, the stack above an entry. |
| Drag | `TreeFileDropRules` | Files from disk: which entry takes them and what they add. |

## The pure core, folders `Tree/Layout`, `Tree/Move` and `Tree/Entries`

The core has no Avalonia type. Most of it is records and static classes of pure functions.

- Snapshot. `TreeSnapshot.Of(roots)` copies the live `TreeNode` entries into `TreeEntry` records: key, node, depth, card, open, children, the list of the item and the lists that the entry shows. `TreeSnapshot.Root` is the entry of the root node: the tree draws no row for it, and it is the holder of a drop among the top entries. A `TreeEntryKey` identifies an entry: the item of the entry, the list that holds the item and the key of its parent entry. A top entry has no parent key. The `TreeNode` is not the identity, because a move to another list builds new nodes, and one item can show under several scenes. The list is a part of the key, because one item can be in two lists of one owner: the texture and the mask of one entity can hold the same texture.
- Layout. `TreeLayout.Of(snapshot, sizes)` gives a `TreePlace` for each visible entry: the top, the entry height, the height of its card area, the depth and the indent. An entry is full width, so a place has no x. `TreeSizes.Default` is an entry of 24, a gap of 2 (a pitch of 26) and an indent of 20 for each level. Each entry takes half of the gap above and below its box, so a press in the gap goes to the nearest entry.

## The drag

- `TreeSlots` lists every place in the visible tree where the dragged entry can land, from the rules of `TreeDropRules`, one slot for each list and index.
- `TreeCandidates` keeps the slots that the real drop takes for every entry of the block. It gives each one a `TreeCandidate`: the slot, the place of the moved entry, and the moved tree.
- `TreeLiveEntries` finds the entries of the live snapshot by key and by node, and the node of an item or a list. A drag makes it once for each set of candidates.
- `TreePick` picks the nearest candidate. The pointer x gives the depth: 24 px of pointer movement is one level, with a weight of 1.5 on x (`TreeDragNumbers`). The current candidate stays until another one is 6 px closer. A drag starts after 4 px.
- `TreeMove` gives the snapshot as if the block drops on the slot. An entry that the move does not change is the same object as in the live snapshot. A row that the drop makes (the new scene, the copy of a modifier) is a marker entry with no node: `TreeEntry.NewItemType` is the type of the new item. `TreeCandidate` builds this snapshot and its layout only for the candidate that the drag shows, then keeps them.
- `TreeDrag` holds one drag: the candidates and the one that the pointer picks. `TreeDragLook` is the tree during the drag: the entries, the layout of the candidate, the light of each entry (`TreeEntryLight`) and the drop target.
- The entries slide to their places in the moved layout. The dragged entry snaps into its landing place. The entries where the drop can land, and their direct children, stay bright (`TreeBrightEntries`, `TreeLight`). The other entries dim to a fixed grey, never to an opacity. The line under the entries says where the entry goes (`TreeDragNote`).
- A rest of 500 ms next to a closed card, or the key `Tree.Expand`, opens the card (`TreeNearCard`, `TreeDragRest`). The key closes again a card that this drag opened (`TreeDragSession.ToggleNearCard`). The card stays open after the drop and after a cancel. The mouse wheel scrolls the tree during a drag, and the tree scrolls at its edges.
- A drag follows a change of the project, as an undo or a message of a peer (`TreeDragSession`, on `PanelTreeEntries.Rebuilt`). A removed item leaves the entries and the places at once. The drag ends when a dragged item leaves the project. When the place of a key leaves, the mark goes to the nearest place.
- A block: a drag of several selected entries moves them as one block (`TreeBlock`, `TreeDragNodes`). A slot is a candidate only when the drop takes every entry of the block. `TreeDrop.MoveBlock` reads every entry against the target before an entry moves, so a refused entry refuses the whole block. `TreeDropEdit.DropBlock` is one undo step.
- The drop selects the moved entries. After a drop that makes a new scene, the selected entry is the row under the new scene (`DropOutcome.NewScene`), also when another scene holds the item too. A dropped card gets back the open state that it had before the drag, and the cards under it too (`TreeCardOpenState`). Escape cancels, and every entry slides back.
- The keyboard grab (`Tree.Grab`) steps through the same candidates with the keys (`TreeGrabSteps`). A pointer move past a distance gives the mark to the pointer (`TreeGrab.MouseTakeOver`).
- The tree has no Alt copy. A copy is Shift+D, then a drag.

## The entries, folder `Views/Tree`

- `PanelTreeEntries` is the panel of the entries. It builds an `EntryTree` control only for the entries in its entry window (`TreeEntryWindow`): the view of the scroller, and half a view above and below it. A scroll that stays inside a quarter of a view keeps the controls. `EntryOf` builds the control of an entry outside the window on demand, so a reveal, a focus or a rename finds it.
- `TreeEntryScroll` finds the scroller while the panel is attached. It gives the entry window and hears each scroll.
- `TreeEntryPlaces` says where each child of the panel goes and how high it is. Its attached property `Top` is the top of an entry in the layout. A new `Top` arranges the panel again.
- `TreeEntriesWatch` follows the rows (`TreeNodeWatch`) and the toggles of the view while the panel is attached. A change posts one rebuild (`TreeRebuildQueue`). A row that hides or shows changes only the marks, except with Visible Only on.
- `TreeEntryControls` holds the entry controls by key. An entry slides with a render offset (`TreeEntrySlide`): the entry gets its new top in the layout at once, and only its render moves for 160 ms, so a frame of the slide needs no layout.
- `TreeSurfaces` holds the card areas (`FrameTreeCard`) in the entry window, in tree order. The ZIndex of an area is `TreeLayers.CardArea` plus its depth, so an inner area draws over its outer area. It keeps the area of a card across the looks of a drag. An area whose card leaves the window waits hidden in `TreeSpareControls` for the next card. A card area shows only the drop target state: the hover and the selection mark the entry only. `FrameTreeOutline` is the one outline of the drop target, full width, in the kind colour.
- `TreeLayers` gives the ZIndex of each layer, from the bottom: card areas, entries, the cursor entry, the dragged entry, the drop outline. The entries take it from the styles of `EntryTree`.
- The entry uses the shared parts `TogglesRow`, `BadgesKindCount` (the icon of each kind with its count at its bottom right, white with an outline, and the orange Warning icon for a missing asset) and `TreeEntryBrush`. `TogglesRow` keeps its name: it is a horizontal strip of toggles inside an entry, not an entry.
- The other shared parts: `AnchoredEntry` and `FrameHold` keep an entry still while entries close, over a few frames. `TreeKeyHints` gives the key hints of each mode of the tree. `TreeTooltips` gives the tooltips of the entries. `TreeViewLifetime` runs a posted action only while the view is attached. `TextBoxSearchTree` is the search field of the side panel.

The look of an entry is in `Views/Tree/EntryTree.axaml`. The converters `CategoryTone` and `KindIconBrush` are resources of `Shell/Themes/Converters.axaml`. The states of an entry come from the tokens `Entry...` and `Tree...` in `CMiX.UI/Themes/Tokens`. The lists and the menus share the `Entry...` tokens. The bands are the tokens `EntryRestBand`, `EntryHover`, `EntrySelected` and `EntrySelectedHover`. `CategoryPalette` holds the strengths of the kind colour, and a test checks the contrast of the text on every kind, level and state. An entry is ControlHeightMD (24) high. Each icon is in a square cell of the entry height. An entry with a state has its surface at full width. The classes `cursor`, `inspected` and `searchparent` come from bindings to the node, because the entries are reused.

- Rest: a faint band from the indent. Only the icon has the kind colour.
- Hover: the hover surface and a 3 px left mark in the kind colour at 45 %. A card header gets the same marks as an item. The children of a card stay at rest.
- Cursor (`TreeNode.IsCursor`): the rest band at full width and a neutral frame of 1 px inside the entry (`OutlineActiveBrush`), also on a selected entry. The frame and the drop outline frame the box of the entry, not the gap. The frame hides while the view has the class `dragging`.
- Selected: the selected surface, a 3 px left mark in the full kind colour, and a white name.
- Inspected (`TreeNode.IsInspected`): the kind colour at 18 % as the surface, 25 % on hover (`CategoryPalette.ListTreeEntryInspectedStrength`), and white text and toggles. A selected inspected entry keeps its left mark. The header of `PanelInspector` has the same tint.
- Search parent (`TreeNodeSearch.IsSearchParent`): a parent that the search shows only for a match below it has the dimmed look of a drag. A selected or inspected parent keeps its own look.
- Match letters: a match keeps its look, and the matched letters of its name have `AccentHoverBrush`. `TextBlockHighlighted` (`CMiX.UI`) draws them from `TreeNodeSearch.SearchHighlight`, in the name box of an item.
- Drag: an entry that cannot take the drop is dimmed, and the dragged entry has the dragged surface. The hover and the selection marks hide. The dimmed text and icon have a fixed grey, never an opacity.
- Text: `TextQuietBrush` at rest, `ForegroundBrush` under the pointer, `ActiveForegroundBrush` when selected, and `TextMutedBrush` when hidden or dimmed.

## The behaviors, folder `Views/Tree/Input`

Each part of the view is a `TreeBehavior : Behavior<PanelProjectTree>`. `PanelProjectTree.axaml` declares them in `Interaction.Behaviors`, in the order that they watch the tree. A behavior watches the `ProjectTree` of the DataContext while the view is in the visual tree (`OnWatch`, `OnUnwatch`). It finds a peer with `TreeContext.Part<T>()`.

| Group | Behaviors |
|---|---|
| Input and focus | `TreeViewStateInput`, `TreeScreenRequests`, `TreeCursorFocus`, `TreePressFocus`, `TreeEntryClick`, `TreeKeyInput`, `TreeLastPointer` |
| Menus | `TreeMenus`, `TreeHints`, `TreeEntryTooltips` |
| File drop | `TreeFileDropInput` |
| Drag and grab | `TreeDragSession`, `TreeDragRest`, `TreeDroppedEntries`, `TreeEntryDrag`, `TreeGrab`, `TreeGrabInput`, `TreeAutoScroll` |
| Scroll | `TreeEntryReveal`, `TreeScrollAnchor`, `TreeEndRoom` |

## The clicks

The shared rule of an entry header is `EntryPressRules` in CMiX.UI. The keys of the tree are in `TreeEntryPressRule`.

- A click on the name selects the entry.
- A click on the empty area after the name or the badges selects the entry. A double click there opens or closes a card once.
- Ctrl and a click adds the entry to the selection or takes it out. Shift and a click selects the shown entries from the anchor of the selection to the entry. A Ctrl or Shift click does not open or close a card.
- A click on the chevron of a card opens or closes the card. A double click on the icon of a card opens or closes it. Neither changes the selection. The icons of an item are a part of the empty area.
- A double click on the name, or `List.Rename` (Ctrl+R), renames in place.
- A middle click selects and inspects.
- A right click on an entry outside the selection selects only that entry, then its menu opens (`TreeSelection.SelectByRightClick`). A right click on an entry of the selection keeps the selection and moves the cursor to the entry. So the entry Group of the menu always takes the clicked entry. The menu closes when its item leaves the project.

## Where to go

| To change | Open |
|---|---|
| What a key does | `TreeItemCommands`, `TreeOpenCommands`, `TreeHideCommands`, `TreeSearchCommands` or `TreeViewCommands`, then the part that the one-line method calls. Keys with the focus in the entries: `TreeKeyInput`. |
| The search | `TreeSearch`. Nothing else holds search state. Where the cursor goes in a search: `TreeSearchCursor`. |
| Which entry can drop where | `TreeDropRules`. The words of a refusal: `TreeDropText`. |
| How an entry looks during a drag | `DragLook` and `TreeDragLook`, then `EntryTree.axaml`. |
| What the Add menu shows | `TreeAddCatalogue` and `TreeAddIds`. |
| Where a new item goes | `TreeAddPlaces`. |
| The line of the Add menu | `TreeAddLine` (the place), `FrameTreeAdd` (the look) and `TreeAddScreen` (the scroll). |
| Where a menu or the Add panel opens | `TreeMenus`. |
| The focus after a click or a change of the cursor | `TreeCursorFocus` and `TreePressFocus`. `PanelFocusCycle` gives a lost focus back. |
| The size or the pitch of the entries | `TreeSizes` and the `Tree...` tokens in `Geometry.axaml`. |

## The rules of the tree code

- No boolean flag parameter. Two named methods, or a small record such as `DragLook`.
- No tuple across a method boundary. A small record, such as `TargetPlace` or `TreeSizes`. A test helper may return a tuple.
- A part gets what it needs in its constructor. The constructor only assigns fields.
- The tests are the contract. A moved member keeps its name, or the tests take the new name in the same commit.

## The tree view

One view shows the `ProjectTree`: `PanelProjectTree`, a flat list of entries with a declarative drag. The entry Tree of the combo box of a side panel shows it (`PanelChoice.Tree`). Two side panels can show the tree side by side.

- The commands, the gate `TreeKeyRules.CanRunTreeKey`, and the search state are in `ProjectTree` and its parts. The view uses them and has no state of its own.
- During a drag the entries show the tree as if the entry were dropped on the nearest place (`TreeMove`). A rest next to a closed card opens it (`TreeDragRest`), and the line under the entries says where the entry goes (`TreeDragNote`).

## The toggles of an area

The funnel button at the right end of the bar of a tree area opens the popover Shown Rows, as the filter popover of the Outliner of Blender. Its rows: Filters, Entities, Cameras, Lights, Modifiers and Visible Only. Groups, scenes and textures always show. Modifiers is off in a new area. The others are on. Visible Only hides a hidden row, and a row that a solo mutes. A row that a toggle hides takes the rows under it with it. So Filters off also hides the texture rows under a filter, and the texture rows under an entity follow the entity.

- Each area keeps its own toggles. Two tree areas can show other rows of the one `ProjectTree`. The selection and the open state stay shared.
- `TreeViewSettings` holds the toggles. `PanelSide` reads it from the `PanelSettings` text of its `AreaLeaf`, and a change of a toggle writes the text. `AreaSettings` saves it in the layout. A split copies it. No text, or a text that does not parse, gives the defaults.
- `PanelProjectTree.ViewSettings` gives the toggles to `PanelTreeEntries`. `TreeSearchFilter` applies the toggles and the search. A view with no settings shows every kind.
- A hidden row keeps its place in its list. The arrow keys, the Shift range, `Tree.CloseLevel` and `Tree.OpenLevel` use only the shown rows (the hook `ShownEntries` of the active view). A drag builds its places on the shown rows, and the preview counts only the shown items of the list before the drop place (`TreeMovePlan.ShownIndexAmong`).

## The keys of the tree

The keys of the tree are key bindings of `MainWindow`, not of the tree, so a click on another control does not stop them.

- `List.Rename`, `List.Remove`, `List.Duplicate`, `List.MoveUp` and `List.MoveDown` run `RenameSelectedByKeyCommand`, `RemoveItemByKeyCommand`, `DuplicateItemByKeyCommand`, `MoveItemUpByKeyCommand` and `MoveItemDownByKeyCommand` of `TreeItemCommands`. Each `...ByKey` command has `CanRunTreeKey` in its condition. The menu of a row uses `DuplicateItemCommand`, which has no `CanRunTreeKey`.
- `Tree.Group` runs `GroupItemsByKeyCommand` on `SelectedNodes`, with `SelectedNode` as the active row. Its condition is only `CanRunTreeKey`, so a refused selection writes the text of `GroupItemsRules.RefusalOf` to the Log. The entry Group of the menu of a row runs `GroupItemsCommand`, which is greyed when `RefusalOf` gives a text. `StackRules.GroupItems` makes the group and moves the items as one undo step, and the new group is selected. At the root the group shows on the output of its first item from the front that shows on an output. In a group it has output 0.
- `TreeKeyRules.CanRunTreeKey` is the condition of the tree keys of the window: `List.Add`, `Tree.Menu`, `Tree.Expand`, `Tree.CollapseOthers`, `Tree.Search` and the keys of the target entry. It is true when no drag runs (`IsDragging`), no text box has the focus (`IsTextBoxFocused`), and the panel of a tree has the focus (`IsPanelFocused`). The view gives the answers through `TreeViewHooks`. The panel under the pointer gets the focus (`PanelFocusCycle`), so a key acts in the tree that the user points at. With two views, one view whose panel has the focus is enough. During a drag, only `Tree.Expand` runs, with the focus anywhere but in a text box. A key binding checks the command at each key press, so no change event is needed.
- `List.Add` opens the Add panel in the active view.
- `Tree.Open` stays in the view, with Enter and the arrow keys (`TreeKeyInput`). They need the focus in the tree.
- `Tree.CollapseOthers` (Alt+E) runs `TreeOpenCommands.CollapseOthersCommand` with the same conditions and a target. The target is `TreeSelection.TargetNode`: the cursor entry, else the selected entry. The edit commands, `List.Add`, `Tree.Menu` and `Tree.Expand` use the same target (`TargetPlace`). The command calls the hook `CollapseOthers` of the active view. The view runs `CloseOtherEntries` itself (`TreeOpenState.CollapseOthers`). It opens the parents of the target (`TreeWalk.ParentsOf`), closes every other open entry that has children, and returns the closed entries. The target keeps its state. `TreeScreenRequests` calls `TreeScrollAnchor.CaptureEntry` for the target. When the entry is fully in view, `KeepStill` keeps it at its place while the entries close. Else `RevealEntry` runs after the close.
- `TreeCursorFocus` keeps the focus on the cursor entry while the focus is in the entries: when the target entry changes, the focus goes to it. A text box keeps the focus. Only an empty tree takes the focus on its scroller. `PanelFocusCycle` gives a lost focus back: `PanelProjectTree` is an `IFocusTarget` and gives the cursor entry, else the first entry, else the scroller. `TreePressFocus` gives the focus back after a press on a toggle, and a press beside the entries focuses the cursor entry.
- `Tree.Expand` (E) during a drag runs `TreeOpenCommands.ToggleExpandTargetCommand`, as outside a drag. While `TreeDragState.IsDragging` is true, the command calls `TreeViewSet.ToggleDragEntry`, which the view sets to `TreeDragSession.ToggleNearCard`. It opens the closed card next to the landing place at once, or it closes the card of the landing place when this drag opened it. A card open before the drag stays open. A card that the drag opened stays open after the drop and after a cancel.

## The search of the tree

The search field is always shown while the panel shows the tree: it is in the bar of the panel, at the right, on the line of the button that picks what the panel shows. `Tree.Search` (Ctrl+F) puts the focus in the field and selects its text. It works on the condition of every tree shortcut (see Keyboard shortcuts in [DEVELOPMENT.md](DEVELOPMENT.md)). An entry matches when its name or its kind holds the text, with no regard to case, so a renamed Echo filter is found by "Echo". In a Chinese Studio, the Chinese and the English names are found. While the field holds text, the tree shows only the matches and their parents, and a match has a mark. A cross inside the field at its right empties it.

The parents of the matches show open, but the search does not open or close any entry. When the text is empty again, every entry shows its own open state again. The selection does not change. The parents of the selected entry and of the cursor entry open then, and the tree shows the cursor entry, so you can go on with it. With no match, the tree shows the line "No match".

Enter in the field moves the cursor entry of the tree to the next match, and Shift+Enter to the match before. At the last match, the next one is the first. The selection does not change, and the focus stays in the field. Down puts the focus in the tree on the cursor entry, and Enter there selects the entry. Escape clears the text, and Escape in an empty field gives the focus back to the entries.

Text in the field means that the search is on. Down, a click on an entry or a move to another panel keeps the text, and the tree stays filtered. While the focus is not in the field, its border has the accent color, and with the focus in the tree the footer shows "Esc clear search" and "Ctrl+F edit search". Escape in the tree clears the search: the focus and the cursor entry stay, and the parents of the cursor entry stay open. A grab, an open menu and a rename take Escape first. With no search, Escape in the tree does nothing. `Tree.ClearSearch` (Alt+F) clears the search from anywhere and puts the focus on the cursor entry.

There is no search during a drag of an entry. The box takes no text and Ctrl+F does nothing. During a search, no entry drag and no grab starts, but you can still drop a file on the shown entries.

The state hub holds the search. The view shows it.

- `TreeSearch.SearchText` holds the text. `Refresh` walks the tree and sets `TreeNodeSearch.IsSearchMatch` and `TreeNodeSearch.HasSearchMatchBelow` (`ShowSearchLook`, `TreeSearch.ShowLooks` and `ClearSearchLook` raise only the properties that change). It runs when the text changes, from `ListChanged` (an add, a remove, a move or a replace of a list), and after a rename (`TreeNode.OnHeaderChanged`). After a change of the language (`LanguageWatcher.Changed`), `RefreshNames` finds the matches again, and the cursor stays on its entry when it still matches. With an empty text and no match before, it returns at once.
- An entry matches when one of its names holds the whole query (`TreeNodeSearch.ShowSearchLook`): the `Header`, the shown name, or the English or the shown name of its kind. `SearchRules` (`CMiX.UI/Search`) holds the rules of every search field. `ListPickerSearch` and `ComboBoxSearch` use `MatchesEveryWord`: each word of the query, in any order. `ListGroupedSearch` ranks its matches with `RankOf` (see The Add panel in [popups.md](popups.md)). Case and white space in a text do not count. The kind is `AddableTypes.LabelOf` of the type of the item, the name of its entry in the Add panel. `TreeNodeSearch` keeps the names in `searchNames`, with no white space (`SearchRules.RemoveWhiteSpace`), until its name or the language changes. `SearchMatches` holds the matches in tree order, and `SearchMatchCount` their number.
- The entries are reused. An entry control whose entry leaves the entry window goes to `TreeSpareControls<EntryTree>`, hidden (`IsVisible` is false, `DataContext` is null). An entry that comes into the window takes a spare control first, and a new control only when no spare is left. A focused control is not kept as a spare. The card frames use the same pool (`TreeSpareControls<FrameTreeCard>`) and paint by depth: `ZIndex` is `TreeLayers.CardArea` plus the depth, so an inner card is over an outer card. The spares go with the panel. The pattern is the recycle pool of the Avalonia `VirtualizingStackPanel`. Every reader of the panel children skips a hidden spare.
- While a search runs, every parent of a match has `HasSearchMatchBelow`, up to the root entries. A match has it only when an entry under it matches too. Every entry takes part, also an entry under a closed entry. `TreeSearchFilter.Matches` reads them: the view shows only the matches and their parents, and shows the parents open.
- The look of the search. A match keeps its normal look. `TreeNodeSearch.SearchHighlight` is the trimmed text for a match, else null. `TextBlockHighlighted.HighlightText` (`CMiX.UI/Controls/Texts`) takes it, finds the letters with `SearchRules.MatchIn` in its text, white space ignored, and draws them in `AccentHoverBrush`, in the name box of an item (`TextBoxEditable.HighlightText`). A match on the kind only, or on a name in the other language, has no matched letters. The edit of a name shows no highlight. `TreeNodeSearch.IsSearchParent` is true for a parent that holds a match and does not match itself. The entry binds it to the class `searchparent` and takes the dimmed look of a drag, unless it is selected or inspected. The kind count badges (`BadgesKindCount`) follow `IsExpanded` of the node, not the open state of the filter: a closed parent that the search shows open keeps its badges.
- `TreeSearch` holds the matches, and `TreeSearchCursor` moves the cursor. The search never changes `IsExpanded`. When the search text changes the matches, the cursor goes to the first match (`MoveCursorTo`, which calls the hook `RevealEntry` of the active view). After a change of a list or of a name, the cursor stays on its entry when the search still shows it, else it goes to the nearest match (`TreeSearch.NearestMatch`): a match under the same parent first, then under a higher parent. So a second Delete does not jump to the first match of the project. With no match, the cursor stays. The selection never changes. `MoveCursorToNextMatch` and `MoveCursorToPreviousMatch` move the cursor through the matches. When the search ends, `KeepTargetsInView` opens the parents of the selected entry and of the cursor entry (`TreeOpenState.OpenParents`), and the view reveals the cursor entry. The other entries show their own open state again. A focused entry that the filter hides loses its control, and `PanelFocusCycle` gives the focus to the cursor entry.
- The view: `TextBoxSearchTree` is the field, in the bar of `PanelSide` at the right, before the funnel button of the toggles. The bar shows it only for the `TreePanelChoice` (a data template of the choice), with the `ProjectTree` as its data context. Its width is the token `SearchFieldWidth`. The field is the shared `TextBoxSearch` with `ShowsClear`: a clear button with the theme `ButtonIconInField` (no background) is inside the field at its right while it holds text, and the text always stops before its place. A click empties the text and keeps the focus in the field. There is no number of matches in the view. `TreeSearchCommands.FocusSearch` (`FocusSearchCommand` on `Tree.Search`, Ctrl+F) raises `SearchFocusRequested`, and the field takes the focus and selects its text. The window binding runs on the condition of every tree key (`CanRunTreeKey`). Enter runs `MoveCursorToNextMatch`, and Shift+Enter `MoveCursorToPreviousMatch`. The cursor goes to the match, and the hook `RevealEntry` brings its entry into view. The selection does not change, and the field keeps the focus. Down runs `TreeSearchCommands.FocusTreeCommand`. Escape runs `TreeSearchCommands.LeaveSearch`: it clears the text, and in an empty field it runs `FocusTree`. `FocusTree` gives the focus to the target entry (the hook `FocusTree` of the active view).
- The way out of the search: `TreeSearch.IsSearchActive` is true while the text holds more than spaces. `ClearSearchText` empties the text. Escape in the entries runs it (`TreeKeyInput`, after the drag check and the name box check; a grab and a menu take Escape before the tree sees it). `ClearSearchCommand` on `Tree.ClearSearch` (Alt+F) runs `ClearSearchText` and `FocusTree`. It does not have the condition of the tree keys: it runs while `IsSearchActive` and not `IsDragging`, also from a text box. A grab handles every key at the window, so Alt+F does nothing during a grab. `TreeHints.Mode` is `Filter` while `IsSearchActive` and the focus is in the view: the key hints start with Esc "clear search" and `Tree.Search` "edit search". The main menu has no access key on F (`ProjectTreeSearchExitTests`).
- An add from the Add panel of the tree clears the search text when the search does not show the new row (`TreeAddEdit.AddItemAndSelect`). The toggles of the area do not change, and an undo does not bring the text back. Any other add keeps the search.
- During a search, no entry drag and no grab starts. A file drop still works on the shown entries. A search with no match shows the line "No match" (`TreeSearch.HasNoSearchMatch`).
- No search during a drag: the setter of `TreeDragState.IsDragging` raises `IsDragging`, then the `CanExecuteChanged` of `FocusSearchCommand` and of `ClearSearchCommand`. During a drag, the command cannot run, `FocusSearch`, `MoveCursorToNextMatch` and `MoveCursorToPreviousMatch` do nothing, the field is read-only (`TextBoxSearch.IsReadOnly`), and so its clear button is disabled. Escape in the field ends the drag through `LeaveSearch` and `TreeViewSet.CancelDrag`, which the view sets to the cancel of `TreeEntryDrag` and `TreeGrab`.

## The tests of the tree

The tests of the tree have `Tree` in their name. Run them with:

    dotnet test CMiX.Studio.Avalonia.Tests\CMiX.Studio.Avalonia.Tests.csproj --filter "FullyQualifiedName~Tree"
    dotnet test CMiX.UI.Tests\CMiX.UI.Tests.csproj --filter "FullyQualifiedName~TreeTokensTests"

The second line runs the tests of the tokens of the tree.
