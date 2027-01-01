---
title: Split the enormous classes, phase 2, the commands of a list
status: done
created: 2026-12-31
summary: The eight commands of a list leave PrefabManager in Core and go into ListCommands in the Studio. The buttons do the same as today.
---

# Phase 2: the commands of a list

Overview: `2026-12-31-class-size.md`.

## Purpose

The operator at Dataland sees no change: each button of a list does what it does today. The engine no longer loads the commands of the buttons,
and `PrefabManager` has one job less.

## The design

```
BEFORE                              AFTER
┌──────────────────────┐            ┌──────────────────────┐
│ Button "Remove"      │            │ Button "Remove"      │
└──────────┬───────────┘            └──────────┬───────────┘
           ▼                                   ▼
┌──────────────────────┐            ┌──────────────────────┐
│ PrefabManager, Core  │            │ ListCommands, Studio │
│ command and edit     │            │ command              │
└──────────────────────┘            └──────────┬───────────┘
                                               ▼
                                    ┌──────────────────────┐
                                    │ PrefabManager, Core  │
                                    │ edit                 │
                                    └──────────────────────┘
```

- The pattern is MVVM: `ListCommands` is the view model of the buttons of one list.
- **One `ListCommands` per list.** All the buttons of a list share it. It lives as long as its list, so its subscription needs no end. A weak table
  (`ConditionalWeakTable`, as in `VisibleItemsProcessor`) holds it. So a closed list still leaves the memory.
- **The view gets a command through a converter**, as it gets the reorder target today with `PrefabManagerToReorderTargetConverter`.
- **A wrong name stops the build.** The XAML word `ListCommand` takes a value of an enum. Today a wrong binding gives no error.

Refused: one `ListCommands` per view. Each view must then make it and end it, and the add buttons of `PanelMainTabs` are outside the view that holds it.

## Proof

A probe in a scratch copy of commit `e21dea634`, with all the views of steps 2.2 and 2.3 changed:

| Claim | Result |
|---|---|
| The buttons work with the new class | 186 tests of the list views passed, 0 failed |
| A list that no one holds leaves the memory, while the converter lives | Passed |
| The Move up button is grey on the first item, and follows the selection and a move | Passed |
| The Studio builds with no command in `PrefabManager` | Passed |
| `{StudioPrefabs:ListCommand RemoveItm}` | The build stops |

`PrefabManager` goes from 356 to 326 lines. That is a small step: the edits leave it in phase 4.

## Names

| Name | Change | Reason |
|---|---|---|
| `ListCommands` | New, `CMiX.Studio.Avalonia/Prefabs` | "List" is the word of `ARCHITECTURE.md` for a `PrefabManager` |
| `ListAction` | New enum | The commands of a list. `ListCommand` is the XAML word, so the enum needs its own name |
| `ListCommandExtension` | New | The XAML word, as `ItemNameExtension` |
| `PrefabManagerToListCommandConverter` | New | `<Input>To<Output>Converter`, beside `PrefabManagerToReorderTargetConverter` |
| `AddItemCommand` and the 7 others | Leave `PrefabManager`, same names in `ListCommands` | One search still finds the whole chain |
| `AddItem`, `RemoveItem`, `CanRemoveItem`, `MoveItemUp` and the other methods | Stay in `PrefabManager` | Core and the tree call them. Phase 4 moves them |

No VL patch uses a command: zero hits in the two patches of `CMiX.Engine` and in `dl_pm.vl` of `dl_performance_mode`.

`ListCommands` has 8 commands, and the advice of `ARCHITECTURE.md` is 7. It has one job, so it stays one class.

## Parts check

| Piece | Nearest part | Answer |
|---|---|---|
| `ListCommands` | `PrefabManager` | New: the commands move, nothing is copied |
| The converter | `PrefabManagerToReorderTargetConverter` | New, same form. It gives one object per list, and the other gives one per view |
| The XAML word | `ItemNameExtension` | New, same form |

## The research gate

| # | Question | Answer | Proof |
|---|---|---|---|
| 1 | A choice | Yes, done | MVVM and the operators of Blender: "Sources" of the overview |
| 2 | A library or a platform | No | The probe proves the converter, the memory and the build error |
| 3 | Published knowledge | No | No algorithm |
| 4 | The owner | Yes, done | References asked on 2026-12-31 |

## Cases

Step 2.1 writes one test per row.

| Case | Result |
|---|---|
| Remove: an item of the list, an item of another list, no item | Can run, cannot, cannot |
| Move up: the first item, another item, no item | Cannot, can, cannot |
| Move down: the last item, another item, no item | Cannot, can, cannot |
| Duplicate: an item, no item | Can, cannot |
| Remove everywhere with no item | Removes the selected item from every list |
| Add existing: an item of another list | The list holds it and selects it |
| Add: a type | One new item, one undo step |
| Clear the selection | Nothing is selected |
| The selection changes, an item is added, removed or moved | Remove, Duplicate, Move up and Move down ask again if they can run |
| The converter: the same list two times | The same command |
| The converter: two lists | Two commands |
| The converter: null, or an item that is not a list | No command |
| A list that no one holds | Leaves the memory |

## Steps

### - [x] Step 2.1. The new classes (complexity 3)

Commit: `Adds ListCommands, the commands of a list for the views` (e92ef2585)

Files: `ListAction.cs`, `ListCommands.cs`, `ListCommandExtension.cs`, `PrefabManagerToListCommandConverter.cs` (new, in `CMiX.Studio.Avalonia/Prefabs`),
`Shell/Themes/Converters.axaml`, `ListCommandsTests.cs` and `PrefabManagerToListCommandConverterTests.cs` (new, in the `Prefabs` folder of the tests).

After:

```csharp
// The commands of one list for its views. It lives as long as its list.
public sealed partial class ListCommands
{
    public ListCommands(PrefabManager list)
    {
        this.list = list;
        list.ManagerData.PropertyChanged += OnManagerDataChanged;
        list.ManagerData.Items.CollectionChanged += OnItemsChanged;
    }

    [RelayCommand(CanExecute = nameof(CanRemoveItem))]
    private void RemoveItem(IControl? item) => list.RemoveItem(item);

    private bool CanRemoveItem(IControl? item) => list.CanRemoveItem(item);
```

```csharp
// The converter
if (value is PrefabManager list && parameter is ListAction action)
    return commands.GetValue(list, key => new ListCommands(key)).Of(action);
```

### - [x] Step 2.2. The slot, the repository and the selector (complexity 2)

Commit: `Gives the list views their commands from ListCommands` (c14066dad)

Files: `ListPrefabSlot.axaml`, `ListRepository.axaml`, `SelectorPrefab.axaml`, `CommandBindingTests.cs`, `TabRepositoryTests.cs`.

Before, in `ListPrefabSlot.axaml`:

```xml
Command="{Binding RemoveItemCommand}"
ItemCommand="{Binding DataContext.AddExistingItemCommand, ElementName=listPrefabSlot}"
```

After:

```xml
Command="{StudioPrefabs:ListCommand RemoveItem}"
ItemCommand="{StudioPrefabs:ListCommand AddExistingItem}"
```

New tests in `CommandBindingTests`: the Duplicate button, and the list of the existing items in the popup. No test names these two bindings today.

### - [x] Step 2.3. The cards, the add buttons and the addresses (complexity 2)

Commit: `Gives the cards and the add buttons their commands from ListCommands` (617f98990)

Files: `ListCardModifier.axaml`, `ListCardModifier.axaml.cs`, `ColorPaletteModifier.axaml`, `PanelMainTabs.axaml`, `PanelRedisAddresses.axaml`,
`PanelAddTypes.axaml.cs`, `CommandBindingTests.cs`, `PanelRedisAddressesTests.cs`.

Before:

```xml
CloseCommand="{Binding $parent[ItemsControl].DataContext.RemoveItemCommand}"
MoveUpCommand="{Binding AddressManager.MoveItemUpCommand}"
```

After:

```xml
CloseCommand="{Binding $parent[ItemsControl].DataContext, Converter={StaticResource PrefabManagerToListCommand}, ConverterParameter={x:Static StudioPrefabs:ListAction.RemoveItem}}"
MoveUpCommand="{StudioPrefabs:ListCommand MoveItemUp, List=AddressManager}"
```

The two places in code call the method, with no command between:

```csharp
// Before
type => manager.AddItemCommand.Execute(type)
// After
type => manager.AddItem(type)
```

New tests in `CommandBindingTests`: New Entity, New Camera, New Light and New Color hold their command. No test names these four today.

Added in the step: the test helper `Support/ViewListCommands.cs`, because three test classes need the command of a view.

### - [x] Step 2.4. The tests call the methods (complexity 1)

Commit: `Calls the methods of PrefabManager in the tests in place of its commands` (50e59c8ea)

Files: `ModifierTests.cs`, `RemoveItemTests.cs`, `SwapListUndoTests.cs`, `ReorderThroughManagerTests.cs`, `SelectorPrefabSelectionTests.cs`,
`RepositoryEntryMenuTests.cs`, `ListCardModifierTests.cs`, `PanelAddTypesTests.cs` (a comment).

```csharp
// Before
manager.RemoveItemCommand.Execute(manager.SelectedItem);
// After
manager.RemoveItem(manager.SelectedItem);
```

`ListCardModifierTests` binds a button to `AddItemCommand` to prove that a popup gets its data early. It binds to `ManagerData` with `CommandParameter` in place of it.

### - [x] Step 2.5. The commands leave Core (complexity 2)

Commit: `Removes the commands from PrefabManager` (7f37a539d)

Files: `PrefabManager.cs`, `MoveItemTests.cs`, `RemoveItemTests.cs`, `DuplicateItemTests.cs`, `ClassSizeTests.cs`, `ARCHITECTURE.md`, `docs/parts.md`, `docs/DEVELOPMENT.md`.

Before:

```csharp
    [RelayCommand(CanExecute = nameof(CanRemoveItem))]
    public void RemoveItem(IControl control) => RemoveFrom(Collection, control);
```

After:

```csharp
    public void RemoveItem(IControl control) => RemoveFrom(Collection, control);
```

- `_duplicateItemCommand`, `DuplicateItemCommand`, `NotifyItemCommands` and `OnItemsChanged` go. `OnManagerDataChanged` still tells that `SelectedItem` changed.
- The tests of the commands go from Core: step 2.1 has them for `ListCommands`. The tests of `CanMoveItemUp`, `CanMoveItemDown`, `CanRemoveItem` and `CanDuplicateItem` stay.
- The ceiling of `PrefabManager` goes from 375 to 350.
- `ARCHITECTURE.md` says "with its commands" and "The view calls a command of `PrefabManager`". Both sentences change.

### - [x] Step 2.6. Compare and combine (complexity 1)

Read `ListCommands`, `ListEdit`, `ManagerReorder` and the two converters side by side. Report what is the same. `ListEdit` waits for phase 4.
A commit only when something can go.

Result: no commit. The two converters, the two XAML words, and `ListCommands` with `ListEdit` have two uses each, so they stay. `ListEdit` waits for phase 4.

## End of the phase

`PrefabManager` is in Core. So one time at the end: the Core suite and the Studio suite. Then `build/structure-signs.ps1`.

Done on 2026-12-31. Core: 5872 passed, 0 failed, 3 skipped. Studio: 5646 passed, 0 failed, 32 skipped. `PrefabManager` has 325 lines, `ListCommands` 87.

What the owner looks at in the Studio:

- In a texture slot: Remove, Move up, Move down and Duplicate. Move up is grey on the first item, Move down on the last one.
- The Swap button of the slot: pick an existing texture.
- In the repository tabs: New Entity, New Camera and New Light add an item. The remove button takes the item out of every list.
- A modulator card: its close button. The Add Modulator button.
- Preferences, the Redis addresses: move one up and down.

## The review gate

| # | Question | Answer | Proof |
|---|---|---|---|
| 1 | Presets | No | No model changes |
| 2 | Sync | No | The edits and their messages stay as they are |
| 3 | VL patches | No | No patch uses a command |
| 4 | The engine in a show | No | The engine has no button. No edit changes |
| 5 | A new shared part | No | The new part is in the Studio only. The probe and the build error guard it |

Five no. The owner said no review on 2026-12-31.

## Answers of the owner, 2026-12-31

1. The names `ListCommands` and `ListAction`, and the XAML word `ListCommand`: yes.
2. The parked split opens for the lists only: yes.
