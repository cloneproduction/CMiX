# The new look of the inspector and of the shared controls

Source: `docs/ui-kit/mockups/inspector.html`, the After column (examples Layer 1 and Cube), and
`docs/ui-kit/mockups/inspector-with-tree.html`. The owner accepted the design on 2026-11-26.

Status: done. Phases 1 to 9 are built, except step 5.3, which the owner skipped. Step 7.1 (the UI kit) is not done: the owner said no UI kit change. The code was read at `39532efac`.

## 1. Findings

The inspector shows the views of the other tabs (`Classes="hosted"`), so its look is the look of shared controls:

| Part of the mockup | Control of today | Use today |
|---|---|---|
| Title row | `PanelInspector` header (ControlHeightXL, fill of the kind at 55 %, `BadgeCategory`) | the inspector only |
| Section of the item values | `SettingsComposable` on Grey200 | 3 views |
| Group (Texture Filters, Transform) | `ExpanderIndented` (ControlHeightXL header, a chevron, depth backgrounds) | 84 uses in 21 files |
| Card (Blur, Rotation) | `PanelItem` in `ListPanelItem` (ControlHeightXL header, chevron, eye, close, drag handle) | `ModifierManager`, 47 uses in 8 files, the modulators too |
| List rows (Texture) | `ListPrefabSlot` with `ListBoxCMiX` and `ListBoxItemCMiX` (ControlHeightMD rows) | 14 uses in 5 files |
| Panel bar | none: the inspector is a tab of `PanelMainTabs` | |

So every step below changes the inspector and every tab that shows the same control. The owner accepts this.

## 2. Principles of the change

- **One look per control, changed in place.** No second theme next to the old one. A theme variant is a class
  only where the mockup has two looks of one control. Pattern: the ControlTheme per control of Avalonia, as the Fluent
  theme does it. Simple, and good enough here: two looks of one control would double the work of every later change.
- **The tree row language is shared.** The group header, the card header and the list row use the sizes and the
  surfaces of the tree row (26 px, the icon cell, the rest band, the selected surface, the 3 px left border).
  Today those tokens have the `ListTree` prefix. Step 1.1 gives the shared ones a neutral `Row` family name, and the
  tree keys point to them. One search for `Row...` finds every row of CMiX.
- **A control knows no kind of the app.** CMiX.UI gets plain properties (`IconKey`, `IconBrush`, `Summary`, `Count`).
  The Studio sets them from the tree category with the converters it has (`KindMark`, `TreeTone`).
- **Each step is visible and checkable.** Each step ends at a point where the owner opens the Studio and looks.
  Each step has a test that measures a size, a colour or a position.

## 3. Phases

Complexity: 1 Sonnet, 2 to 4 Opus, 5 the main agent (CLAUDE.md).

### Phase 1. Shared row tokens

**Step 1.1 The Row token family. Complexity 3.** A rename of tokens: it needs the owner's OK and `git grep` in both
repositories.

```xml
<!-- Before -->
<Color x:Key="ListTreeRowRestBand">#0DFFFFFF</Color>
<Color x:Key="ListTreeRowSelected">#FF202023</Color>
<!-- After -->
<Color x:Key="RowRestBand">#0DFFFFFF</Color>
<Color x:Key="RowSelected">#FF202023</Color>
<StaticResource x:Key="ListTreeRowRestBand" ResourceKey="RowRestBand" />
```

The same for the hover, the selected hover, the texts, the icon cell margin and the left border width. Nothing changes
on screen. Check: the tree looks the same.

### Phase 2. The inspector title

**Step 2.1 The title row of PanelInspector. Complexity 2.**

```xml
<!-- Before -->
<Border Name="header" Height="{DynamicResource ControlHeightXL}" Padding="8,0"
        Background="{Binding InspectedNode, Converter={StaticResource TreeTone}, ConverterParameter=FillSelected}">
    <Views:BadgeCategory ... />
<!-- After: the inspected row of the tree, the 3 px left border in the kind colour -->
<Border Name="header" Height="{DynamicResource ControlHeightMD}"
        Background="{Binding InspectedNode, Converter={StaticResource KindMark}, ConverterParameter=Inspected}">
    <ui:AppIcon Margin="{DynamicResource RowIconMargin}" IconKey="{Binding InspectedNode.IconKey}" ... />
```

The toggles take the `row` class of `TogglesComposable`, as in the tree. The name is SemiBold, white.
The icon comes from `ListTreeIcons.KeyOf(node)`, as on the tree row: a group title shows `Folder` (owner, 2026-11-26). Built in `dbb99e969`.
Check in the Studio: 1. the title has the same tint as the inspected row; 2. the icon has 5 px on each side;
3. the eye lines up with the eye of the tree rows; 4. a group row (no item) shows its header and no toggle.

### Phase 3. The group: ExpanderIndented

**Step 3.1 The header look. Complexity 4.** The header is a row of 26 px: the rest band, the name in SemiBold
`RowTextRest`, a hover with the 45 % left border. Open: the header and the body on Grey200, closed: the rest band.
The depth backgrounds of `ExpanderIndentedDepth.axaml` stay for the body.
The chevron stays on every header, before the icon (owner, 2026-11-26), as the disclosure triangle of a Blender panel.

```xml
<!-- Before: ExpanderIndentedHeader -->
<Setter Property="Background" Value="{DynamicResource PanelBackgroundLevel1Brush}" />
<Border Height="{DynamicResource ControlHeightXL}"> <ui:Chevron Name="image" Margin="4,0" ... />
<!-- After -->
<Setter Property="Background" Value="{DynamicResource RowRestBandBrush}" />
<Border Height="{DynamicResource ControlHeightMD}"> <ui:Chevron Name="image" Margin="{DynamicResource RowChevronMargin}" ... />
    <ui:AppIcon Name="icon" Margin="{DynamicResource RowIconMargin}" IsVisible="{TemplateBinding IconKey, Converter={x:Static ObjectConverters.IsNotNull}}" ... />
```

**Step 3.2 Icon, summary and count. Complexity 3.** `ExpanderIndented` gets `IconKey`, `IconBrush`, `Summary`
(text at the right, shown when closed) and `Count` (the number at the bottom right of the icon, drawn with
`TextOutlined` and the `BadgeCount...` tokens). All are optional: a header with none of them is the name alone.

**Step 3.3 The inspector sets them. Complexity 2.** `TabLayerPostFX`, `ModelEntity` and the group templates of
`PanelInspector` set the icon and the kind colour of each group, and the count of a list group.
Check in the Studio: 1. Layer 1: Texture Filters and Modifiers show their icon and count; 2. Ambient Occlusion and
Geometry show their summary when closed; 3. the tabs that use `ExpanderIndented` (Camera, Light, Material) still
read well with a 26 px header; 4. nested groups keep the depth backgrounds.

### Phase 4. The card: PanelItem

**Step 4.1 The card header. Complexity 4.** 26 px on Grey300, the name, the Menu button and the eye at the right.
The close button goes into the menu (Duplicate, Move up, Move down, Remove), with the commands of `ModifierManager`.

```xml
<!-- Before -->
<ui:ButtonIcon ... Command="{TemplateBinding CloseCommand}" IconKey="Close" />
<ui:ButtonIcon ... ui:DragHandle.IsEnabled="True" IconKey="DragHandle" />
<!-- After -->
<ui:ButtonIcon Name="menuButton" IconKey="Menu" />   <!-- opens a PopupFrame with the four actions -->
```

The drag to reorder stays (owner, 2026-11-26). The handle icon goes: the whole header starts the drag, as a row of the
tree does, with `ListBoxReorder` and `DragHandle` on the header. A click on the header still opens and closes the card,
so the drag starts only after the pointer moves past the drag threshold. Check first that `DragHandle` can sit on a
control that also takes a click; if not, stop and ask.

**Step 4.2 The selected card. Complexity 3.** The selected card has the 1.5 px outline in the kind colour, inside
the card at its edge (`ListTreeDropOutlineThickness`). It needs a selected item in
`ModifierManager`: check first that the manager has one.
Check in the Studio: 1. a filter card and a modifier card; 2. a modulator card in a `PanelModulatable`;
3. the menu of a card opens next to the button; 4. Remove in the menu is one undo step, as the close button was.

**Step 4.3 One selection path for the cards. Complexity 3.** `ListPanelItem` gets a `SelectedItem`, as a `ListBox` has.
A click on a card header raises `PanelItem.HeaderClicked`, and the list sets its `SelectedItem`.
`SelectItemCommand`, `PanelItem.SelectCommand` and `ReferenceEqualsConverter` go.

```xml
<!-- Before: ModifierManager -->
<ui:PanelItem SelectCommand="{Binding $parent[ItemsControl].DataContext.SelectItemCommand}" IsSelected="{MultiBinding ReferenceEqualsConverter}" />
<!-- After -->
<ui:ListPanelItem SelectedItem="{Binding SelectedItem, Mode=TwoWay}" />
```

### Phase 5. The list: ListPrefabSlot

**Step 5.1 The list row. Complexity 3.** `ListBoxItemCMiX` takes the tree row look: 26 px, 3 px apart, the rest
band, the kind icon in its cell, the eye at the right; selected: the selected surface and the 3 px left border.

```xml
<!-- Before -->
<ControlTheme x:Key="ListBoxItemCMiX" BasedOn="{StaticResource ListBoxItemBasic}" TargetType="ListBoxItem">
<!-- After: the same key, the row tokens -->
<Setter Property="Background" Value="{DynamicResource RowRestBandBrush}" />
<Style Selector="^:selected"> <Setter Property="Background" Value="{DynamicResource RowSelectedBrush}" />
```

**Step 5.2 The buttons of the list. Complexity 2.** The swap toggle (⇄) stays at the left (owner, 2026-11-26), then the
order of `ToolbarProjectTree`: add, duplicate, move up, move down, and remove at the right.

```xml
<!-- Before: ListPrefabSlot, left to right -->
swap, add, ... move down, move up, duplicate, remove
<!-- After -->
swap, add, duplicate, move up, move down, ... remove
```

**Step 5.3 The editor of the selected row. Skipped (owner, 2026-11-26): a Grey300 frame behind the cards of an editor breaks the rule of MainWindowLayoutTests that nothing behind the cards is lighter than the window. The editor stays as it is.** Old text: `EditorPrefabSlot` and `DiffuseTexture`: the editor
under the list on Grey300 with the 3 px left border in the kind colour.
Check in the Studio: 1. Cube, Texture: the rows look like tree rows; 2. the selected row and its editor share the
border colour; 3. the Camera and Light tabs, which use the same list; 4. the resize handle of `ListBoxCMiX` still works.

### Phase 6. The panel bar

Decided (owner, 2026-11-26): the Blender way. Every area of the Blender window has the same editor type menu, and any
area can show any editor. In CMiX every side panel has the same picker with the same list: Tree, Tabs, Assets,
Inspector, Settings. A panel shows the tools of its choice in its bar: the search for the tree, nothing for the
inspector.

**Step 6.1 Audit. Complexity 2.** Read `PanelSide`, `PanelMainTabs`, `PanelFocusCycle` and the layout of the main
window. Report: how the picker list is built, what holds one view per panel, what two panels that show the same choice
would share (one `ProjectTree`, two views, as the tree already allows), and what the window layout saves today.
Stop and report before step 6.2.

**Step 6.2 Inspector and Settings in the picker. Complexity 5.** The picker lists the five choices. `PanelInspector`
and `TabSettings` become choices of `PanelSide`. `PanelMainTabs` loses its two tabs. The focus cycle and the saved
layout follow.

```xml
<!-- Before: PanelMainTabs -->
<TabItem x:Name="inspectorTab"> <Views:PanelInspector DataContext="{Binding ProjectTree}" /> </TabItem>
<!-- After: a choice of PanelSide, as the tree -->
<Views:PanelInspector DataContext="{Binding Context.ProjectTree, ElementName=panelSide}" />
```

Check in the Studio: 1. the left and the right panel show the same picker list; 2. the inspector panel shows the
inspected item, with no search in its bar; 3. a panel can switch from the tree to the inspector and back;
4. the layout and the choices come back after a restart.

### Phase 8. One row height, one icon size, the triangle

Decided by the owner on 2026-11-26. The one row height is ControlHeightMD of refactor/tree-structure (24). The one icon
size is the size of IconSizeXS (14). Blender: a filled disclosure triangle in its own column before the icon.

**Step 8.1 The triangle. Complexity 2.** A new icon `Disclosure`, a filled triangle, replaces `ChevronDown` in
`ui:Chevron`. The sub menu arrow of `ContextMenu` uses it too. The rotation stays.

```xml
<!-- Before: Chevron.axaml -->
<ui:AppIcon Name="PART_Icon" IconKey="ChevronDown" Size="{DynamicResource IconSizeXS}" />
<!-- After -->
<ui:AppIcon Name="PART_Icon" IconKey="Disclosure" Size="{DynamicResource IconSize}" />
```

**Step 8.2 One icon size. Complexity 2.** `IconSizeXS` becomes `IconSize` in every use. `IconSizeSM`, `IconSizeMD`
and `IconSizeLG` go away. A place that reads one of them takes `IconSize`, and the step reports each one.

**Step 8.3 One row height. Complexity 3.** The tree row and its toggles read `ControlHeightMD`. `ListTreeRowHeight`,
`ListTreeToggleSize` and the old `TreeRowHeight` go away. `ListTreeSizes` reads the token, not a number.
The tabs (`TabItemHorizontal`) and the card header (`ExpanderItemHeader` of `PanelItem`) take `ControlHeightMD`
(owner, 2026-11-26). Nothing else of the card header changes.

```xml
<!-- Before -->
RowHeight="{DynamicResource ListTreeRowHeight}"
<!-- After -->
RowHeight="{DynamicResource ControlHeightMD}"
```

**Step 8.4 The row theme. Complexity 3.** `ListBoxItemCMiX` is BasedOn `RowItem` (CMiX.UI/Themes/Styles/Row.axaml) and
names its root `Border#root`, as the other rows. Its look of step 5.1 does not change.

**Step 8.5 The warning sign. Complexity 1.** In `BadgesKindCount`, the warning sign is `SpacingMD` after the kind
badges, as the badges are from each other. Today it is `SpacingXS`.

**Step 8.6 The tree chevron. Complexity 4.** A `ui:Chevron` in a column of `IconSize` before the kind icon of each
card row of the tree. An item row keeps an empty column, so the names line up. A click on the triangle opens and
closes the card. The click on the kind icon keeps working as today.

### Phase 9. One click and drag rule for a tree row and a card header

Decided by the owner on 2026-11-26. A closed card looks like a tree row, so it behaves like one. Blender: the Outliner
row has no handle; a click selects, the triangle opens and closes, a drag from the row moves it. The CMiX card header
has only the name, the eye and the close button, so its empty space carries the click and the drag.

| Press on | Click | Double click | Drag past the threshold |
|---|---|---|---|
| Triangle or kind icon | opens and closes | nothing more | nothing |
| Name | selects | renames | moves the item |
| Empty area after the name or the badges | selects, and opens and closes | nothing more | moves the item |
| Eye, mask, close | their action | | nothing |

**Step 9.1 The shared rule and the tree. Complexity 3.** One class in CMiX.UI holds the rule. The tree row
(`RowListTree`, `ListTreeRowPressRule`) reads it. A single click on the empty area opens and closes a card; the double
click on the empty area no longer does.

**Step 9.2 The card header. Complexity 4.** `PanelItem` reads the same rule. The drag handle goes; the name and the
empty area start the drag with the threshold of the tree. The eye and the close button stay.

### Phase 7. Documents and the UI kit

**Step 7.1 Complexity 1.** README.md and docs/DEVELOPMENT.md describe the new controls. Run `Update-Tokens.ps1`.
The UI kit entries of `ExpanderIndented`, `PanelItem`, `ListPanelItem`, `ListBoxCMiX`, `ListPrefabSlot`,
`EditorPrefabSlot` and `PanelInspector` get the new look. `inspector.html` loses its Before column.

## 4. Tests

- Tier 1 per step: the tests of the types of the step. Each look step adds a test that measures a value:
  the header height, the icon cell, a colour.
- Step 1.1 and step 3.1 change shared bases: tier 2 at once.
- Tier 3 at the end of phase 5 and at the end of the plan.
- New command bindings (the menu of a card) get a test in `CommandBindingTests`.

## 5. Order and checkpoints

Phases 2 to 5 each end with a Studio check by the owner. Phase 1 has no visible change. Phase 6 starts with its
audit. A phase starts only after the owner says that the check of the phase before is good.
