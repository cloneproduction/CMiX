# Plan: the word Row becomes Entry

Decided 2026-12-05. The owner cannot place the word Row. A Row is one horizontal line of the UI: a layer in the
project tree, a composition in a list, an entry of a menu. The new word is Entry. Item stays the word of the
thing in a list (`AddItem`, `Items`, `TreeNode.Item`): an entry shows an item.

## Rules of the rename

- Whole words and compound names: `Row` to `Entry`, `Rows` to `Entries`, `row` to `entry`, `rows` to `entries`.
  Never a plain text replace of "Row": use a word-boundary regex on identifiers and check every hit.
- These stay, they are not a UI line: `Grid.Row`, `RowDefinitions`, `RowSpacing`, `UniformGrid.Rows`,
  `SplitterRowOverlap`, `EdgeRowHeight`, `AreaSplitGrid.CreateRow`, `TempoRowShare`, the `...Row` methods of
  `Positioning` (a row of joined controls), `TogglesRow` (a horizontal strip of toggles), the x:Names `buttonRow`,
  `loopRow`, `displayRow`, the `row` of `UpdateOrderProcessor`, the theory-table rows of CMiX.Core.Tests,
  `CornerPixelTests.Row`, the Engine README.
- Names that hold both words get a plain name: `RowItem` to `Entry` (the base theme), `RowItemContent` to
  `EntryContent`, `ItemsPanelRows` to `ItemsPanelEntries`, `ItemRow` to `EntryOfItem`.
- CMiX.Core has no Row name. The vvvv patches read nothing of this plan.
- The tests that carry the old name get the new one in the same commit as their type.
- docs/ui-kit is not updated (the rule of the kit). The tokens of the kit keep the old names.
- The user-visible strings change too ("Select a row" to "Select an entry"): one word for one thing.
- Each step runs its filters. The three suites run once at the end of the discussion.

## Phases

| Step | C | Files | Tests |
|---|---|---|---|
| 1.1 CMiX.UI tokens and keys: `RowRestBand`, `RowHover`, `RowSelected`, `RowSelectedHover`, `TreeRow...` colors and brushes; `RowContentMargin`, `RowNamePadding`, `RowNameBoxPadding`, `TreeRowGap`; themes `RowItem` to `Entry`, `RowItemContent` to `EntryContent`, `ContentControlRow` to `ContentControlEntry`, `ItemsPanelRows` to `ItemsPanelEntries`; the classes `.row` and `.rows`, `PART_Rows`; the Gallery | 3 | CMiX.UI/Themes, CMiX.UI.Gallery, every .axaml and .cs that names a key | ThemeKeyTests, RowItemTests to EntryTests, RowLookTests, RowThemeTests, ColorLiteralTests, SizeLiteralTests, StyleCopyTests |
| 1.2 The folder CMiX.UI/Rows to CMiX.UI/Entries, namespace and XmlnsDefinitions: `RowContent`, `RowState`, `RowPart`, `RowNumber`, `RowPressRules`, `RowIcon` | 2 | CMiX.UI/Rows, XmlnsDefinitions.cs, the views that use `ui:RowState` | RowContentTests, RowIconTests, RowNumberTests, RowPressRulesTests, OneTypePerFileTests |
| 1.3 CMiX.UI popups and menus: `PopupPressDrag.IsRow`, `PopupAnchor.Row` and `AnchorRow`, `PopupPlace.BesideRow` (also the XAML string), `AnchorRowOffset`, `MenuRowsRequestedEventArgs`, `RowsRequested`, `AddRow`, `MenuAnchor.RowIn`, `AreaOptionsMenu` members | 3 | CMiX.UI/Popups, CMiX.UI/Menus, CMiX.UI/Areas, the views with `Place="BesideRow"` | PopupAnchoringTests, PopupPlacementTests, PopupPressDragTests, ContextMenuTitledTests, MenuAnchorTests, AreaOptionsMenuTests, PopupWiringGuardTests, PressReleaseTests |
| 1.4 CMiX.UI pickers and lists: `IPickerRows`, `ListGroupedSearchRows`, `RowRef`, `CardRow`, `RowLook`, `VisibleRows`, `RowVisuals`, `RowOf`, `ListBoxCMiX.HeightOfRows`, `ListPicker.Row` | 3 | CMiX.UI/Controls/Pickers, CMiX.UI/Controls/Collection | ListGroupedSearchTests, PickerKeysTests, ListPickerSearchTests, ListBoxCMiXTests, ListBoxEditableTests, ComboBoxSearchTests |
| 2.1 Studio Tree/Rows to Tree/Entries and its pure core: `TreeRow`, `TreeRowKey`, `TreeCountedRow`, `TreeLiveRows`, `TreeBrightRows`, `TreeRowPress...`, `TreeRowIcons`, `TreeRowLists`, `RowCounts`, `TreeRowOrder`, `TreeRowWindow`, `TreeRowLight`, `TreeRowBrush`, the members `RowOf`, `RowsOf`, `AllRows`, `VisibleRows`, `HasHiddenRows`, `RowIconKey` | 4 | CMiX.Studio.Avalonia/Tree, ViewModels/Tree, the test folder Tree/Rows | TreeSnapshotTests, TreeWalkTests, TreeCountedTreeTests, TreeBrightRowsTests, TreeLayoutTests, BadgesKindCountTests, RepositoryBindingTests |
| 2.2 Studio Views/Tree: `PanelTreeRows` to `PanelTreeEntries`, `TreeRowControls`, `TreeRowSlide`, `AnchoredRow`, `RowTree` to `EntryTree`, `TreeLayers.Row`, the Input behaviors `TreeRow...`, `TreeDroppedRows`, the members `RowHeight`, `RowGap`, `RevealRow`, `FocusRow`, `CloseRowsInView`, `ToggleDragRow` | 4 | CMiX.Studio.Avalonia/Views/Tree, Views/Controls/Tree, the tree tests | PanelTreeRowsTests, PanelTreeRowsWindowTests, TreeRowControlsTests, TreeRowDragTests, TreeRowDragDropTests, TreeRowDragOpenTests, PanelTreeRowsDragTests, TreeHoverAndSelectionTests, TreeFocusTests, TreeRenameTests, TreeMenusTests |
| 2.3 Studio menus, lists and strings: `RowMenuKind`, `RowMenu` property of `ListPrefabSlot`, `ListRepository`, `TabRepository`; `ContextMenuPrefab` (`_addRow`, `AddPanelRow`, the ids `row.*` to `entry.*`), `RowComposable` to `EntryComposable`, `ModulatorAssignRows`, `ShortcutRow`, `ShortcutScope.Rows`, `IRowCloser`, the strings of `ShortcutTable`, `TreeDragNote`, `ToolbarProjectTree`, `TreeKeyHints` | 3 | CMiX.Studio.Avalonia/Views/Menus, Views/Lists, Views/Controls, Views/Modulation, ViewModels | ContextMenuPrefabTests, RepositoryRowMenuTests, SlotRowMenuTests, RowMenuInEditModeTests, RowComposableTests, ListRowHeightTests, ButtonModulatorAssignTests, CommandBindingTests, ShortcutTableTests |
| 3.1 Docs and rules: docs/DEVELOPMENT.md (186 lines, the headings of Tree/Rows and Views/Tree), ARCHITECTURE.md, .claude/CLAUDE.md (the rule sentences, the list of kinds: Row to Entry, "Item (for a row)" to "Item (for an entry)"), .claude/agents/color-system.md | 2 | the docs | none |

Phase 4: the three suites once, with the other held items at the end of the discussion.

## Held after the plan

- TogglesRow keeps its name: it is a strip of toggles, not an entry. Say so in DEVELOPMENT.md.
- The kit docs/ui-kit keeps the old token names until the owner asks.
