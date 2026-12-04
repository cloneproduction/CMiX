# The project tree

The tree shows the project: compositions, layers, entities, cameras, lights, textures, filters and modifiers as rows. The modulators are not rows: the inspector of their owner shows and adds them. The user selects, searches, adds, removes, moves and drags rows. This page says how the code is organized. Read it before you change the tree.

The view is `PanelProjectTree`, described in `../../Views/Tree/README.md`. This page describes the model half and the parts of the folder `Views/Tree` that the view shares.

## The one pattern

The tree has two halves. Each half is a hub that owns small parts. A part has one job and its own state.

```
 MainWindow key bindings, toolbar, search box, inspector
            |  bind to
            v
 +------------------------------+     requests (8 events)     +------------------------------+
 |  ProjectTree  (model hub)    | --------------------------> |  PanelProjectTree (screen hub)|
 |  ViewModels/Tree             | <-------------------------- |  Views/Tree                  |
 |  one ObservableObject,       |     hooks (TreeViewHooks,   |  one UserControl,            |
 |  six partial files           |      one set per view)      |  parts in Tree/Input         |
 +------------------------------+                             +------------------------------+
            |  owns                                                       |  owns
            v                                                             v
   TreeSearch, TreeEdit, TreeOpenState, ...                 TreeKeyInput, TreeRowClick, TreeMenus, ...
            |  read and write                                             |  read
            v                                                             v
   Project, PrefabManager lists, UndoManager (CMiX.Core)      PanelTreeRows, RowTree rows
```

- `ProjectTree` is the model hub. It is the one object that XAML binds. Its surface is split into partial files, one per concern. It holds the bound state and the commands. The logic is in the parts.
- `PanelProjectTree` is the screen hub. It builds one `TreeContext`, and its XAML declares the behaviors that do the work. It holds no logic.
- The model never touches the screen. When it needs the screen to do something (reveal a row, open a menu, start a rename, start a grab) it calls a hook action of the active view (`TreeViewSet.ActiveView`). `TreeScreenRequests` answers. `SearchFocusRequested` stays an event, because `TextBoxSearchTree` also answers when no tree view is attached.
- The screen tells the model facts (is the pointer over the tree, is the tree focused, is a text box focused) through `TreeViewHooks`. Each view gives its own set. `TreeViewSet` holds them and picks the active view. Two views can show one tree.
- Every key command goes through one gate, `CanRunTreeKey`, in `ProjectTree.Commands.cs`.

## Where the data comes from

A `TreeNode` is one row. It wraps one `IControl` item of a `PrefabManager` list (a layer, an entity, a filter) or one `TreeGroup` (a list such as "Entities"). The rows follow their lists: an add, a remove or a move in the list changes the children of the row. The tree never writes a model and never saves anything. It changes the project through the list methods (`AddItem`, `RemoveItem`, `MoveItemTo`, `DuplicateItem`) and the undo goes through `UndoManager`, so a move in the tree is one undo step like a move in a list.

## The model half, folder `ViewModels/Tree`

`ProjectTree` and `TreeNode` stay in this folder. The root folder `Tree` holds `Nodes` (the kinds and the groups), `Drop` (the drop rules) and `Add` (the add catalogue), each one namespace. The pure core of the view is in `Layout`, `Move` and `Rows`, described in `../../Views/Tree/README.md`.

The hub, `ProjectTree`, in six partial files:

| File | Holds |
|---|---|
| `ProjectTree.cs` | The constructor, the root row, the parts, `Roots`, `Shortcuts`, `Interface`, the hook queries, `Dispose`. |
| `ProjectTree.Commands.cs` | Every command as a `[RelayCommand]` method with its `Can...` method, `CanRunTreeKey`, `RefreshCommands`. |
| `ProjectTree.Cursor.cs` | `CursorNode`, `TargetNode`, `SelectedNode`, `InspectedNode`, the cursor moves, the selection, and the order rule: the selection raises first, then the cursor moves. |
| `ProjectTree.Search.cs` | `SearchText`, `IsSearchActive`, `SearchMatches`, the calls into `TreeSearch`. |
| `ProjectTree.Drag.cs` | `IsDragging`, `BeginDrag`, `EndDrag`, `CanDrag`, `CanDrop`, `DropAsync`. |
| `ProjectTree.Requests.cs` | The eight `...Requested` events, `FocusTree`, `FocusSearch`. |

The parts, grouped by what the user does:

| Group | Part | One job |
|---|---|---|
| Navigate | `TreeWalk` | Walks the rows: all rows, visible rows, parents, depth, find. |
| Navigate | `TreeOpenState` | Expand a branch, open or close a level, collapse all, collapse others, open the parents of a row. |
| Navigate | `TreeSearch` | The matches in tree order, the search marks of the rows, the move to the next or previous match. |
| Navigate | `TreeViewSet` | The attached views, the active view, the aggregate hook answers. |
| Edit | `TreeEdit` | Hide, show all. `ListEdit` duplicates, removes and moves one item. |
| Edit | `ListEdit` | Move up, move down, move to the top, move to the bottom. The row menu uses the same moves. |
| Edit | `TreeAddCatalogue` | What can be added under a row: `GroupsFor` for the Add panel, `ChoicesFor` for the toolbar. |
| Edit | `TreeAddIds`, `AddableTypes`, `TreeIcons`, `TreeCategory`, `TreeGroup` | The fixed tables: add ids, labels, icons, kinds, the groups of a row. |
| Drag | `TreeDragState` | Marks every row with a `DragLook` while a drag runs. |
| Drag | `TreeDropRules` | The rules: where a row may drop, and the drop itself. |
| Drag | `TreeDropText` | The words of a blocked move. |
| Drag | `TreeDrop` | The move as one undo step, the holders opened, the notice on a block. |
| Drag | `TreeDropSlots` | The places a grab can step through with the keys. |
| Drag | `TreeRowOrder` | The last visible row, the row above, the composition of a row. |
| Drag | `TreeFileDropRules` | Files from disk: which row takes them and what they add. |

A row, `TreeNode`, with its small types: `RowCounts` (the kind counts, the hidden count, the missing count, each bubbling to the parent) and `DragLook` (how a row looks during a drag). The row computes its own search look. The row reports to the hub through the six methods of `TreeNodeHost`, so the row never holds the whole tree.

## The shared parts, folder `Views/Tree`

The view is in `Views/Panels` and its rows and toolbar are in `Views/Controls`. Its behaviors are in `Views/Tree/Input` (see `../../Views/Tree/README.md`). These parts of `Views/Tree` and `Views/Controls` serve the rows and the panels around them:

| Group | Part | One job |
|---|---|---|
| Rows | `TogglesRow`, `BadgesKindCount`, `TreeRowBrush` | The toggles, the kind squares and the colours inside a row. |
| Rows | `AnchoredRow`, `FrameHold` | A row kept still while rows close, over a few frames. |
| Menus | `AddPanel`, `TreeKeyHints`, `TreeTooltips` | The Add panel, the keys of each mode of the hint strip, the tooltips of the rows. |
| Panel | `ToolbarProjectTree`, `TextBoxSearchTree` | The toolbar over the rows and the search field of the side panel. |
| Lifetime | `TreeViewLifetime` | Runs a posted action only while the view is attached. |

The look of a row is in `Views/Controls/RowTree.axaml`. The tokens of the tree are the `Tree...` tokens in `CMiX.UI/Themes/Tokens`. The converters `CategoryTone` and `KindIconBrush` are resources of `Themes/StudioConverters.axaml`.

## Where to go

| To change | Open |
|---|---|
| What a key does | `ProjectTree.Commands.cs`, then the part the one-line method calls. Keys with the focus in the rows: `TreeKeyInput`. |
| The search | `TreeSearch`. Nothing else holds search state. |
| Which row may drop where | `TreeDropRules`. The words of a refusal: `TreeDropText`. |
| How a row looks during a drag | `DragLook` and `TreeDragLook`, then `RowTree.axaml`. |
| What the Add menu offers | `TreeAddCatalogue` and `TreeAddIds`. |
| Where a menu or the Add panel opens | `TreeMenus` and `TreeAddBeside`. |
| The focus after a click or a layout | `TreeFocusKeeper` and `TreePressFocus`. |
| The size or the pitch of the rows | `TreeSizes` and the `Tree...` tokens in `Geometry.axaml`. |

## Rules of this folder

- No boolean flag parameter. Two named methods, or a small record such as `DragLook`.
- No tuple across a method boundary. A small record, such as `TargetPlace`, `RowSizes`.
- A comment says why, in one or two lines. A name says what.
- A part gets what it needs in its constructor. The constructor only assigns fields.
- The tests are the contract. A moved member keeps its name, or the tests take the new name in the same commit.

The next step after this structure, not done yet: each view pushes a small state object (pointer over, focused, text box focused) that `TreeViewSet` reads, in place of the `Func` hooks it calls.
