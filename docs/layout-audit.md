# Layout and spacing audit

Date: 2026-11-26. Branch: `refactor/tree-structure`.

Scope: 249 `.axaml` files (without `prototypes/`) and the `.cs` files that set a `Margin`, a `Padding` or a `Spacing`.

## Result

The migration is done. `SizeLiteralTests` checks every `.axaml` file: a number in a `Margin`, a `Padding` or a `Spacing`
fails, unless the `Allowed` list of the test holds it with its reason. The rules are in `.claude/CLAUDE.md`,
section "Layout and spacing". The sections below are the audit as it was before the migration.

Left on purpose:

| Place | Why |
|---|---|
| `RowGapMargin` on `ExpanderIndented` | The card sets the 3 px under itself, as a tree row does. It is a token, the look of the inspector. |
| `ListGroupedSearch.axaml.cs`, `PopupCard.cs`, the tree C# | Indents, the tip of a popup and whole pixels per screen scale, set in code. The test reads only `.axaml`. |
| The `Allowed` entries | A part that hides with its gap, the room of a shadow, a cursor or a button, a column ratio. |

## 1. Base facts

| Fact | Value |
|---|---|
| Avalonia | 11.3.23 (all packages). The audit was made on 11.2.1. |
| Tokens | `CMiX.UI/Themes/Tokens/Geometry.axaml`, merged by `Tokens.axaml` into `CMiXTheme.axaml` |
| Control themes | `CMiX.UI/Themes/Styles/*.axaml`, `CMiX.Studio.Avalonia/Themes/Styles/*.axaml` |
| Use of tokens | `{DynamicResource Key}`. Tests read tokens through `CMiX.UI.Tests/Support/Tokens.cs` |
| UI kit copy | `docs/ui-kit/tools/Update-Tokens.ps1` writes `tokens.css` and `tokens.js` from the token files |

The spacing scale exists already, in the same file as `ControlHeight*`:

```xml
<x:Double x:Key="SpacingXXS">1</x:Double>
<x:Double x:Key="SpacingXS">2</x:Double>
<x:Double x:Key="SpacingSM">4</x:Double>
<x:Double x:Key="SpacingMD">8</x:Double>
```

There are also about 30 named Thickness tokens for one part each (`MarginCard`, `PopupCardPadding`,
`ListTreeMargin`, `ScrollBarGutter`, `SplitterRowOverlap`, ...).

### What the panels can do

| Property | 11.2.1 | 11.3 |
|---|---|---|
| `StackPanel.Spacing` | yes | yes |
| `Grid.RowSpacing`, `Grid.ColumnSpacing` | no | yes |
| `WrapPanel.ItemSpacing`, `LineSpacing` | no | yes |
| `UniformGrid.RowSpacing`, `ColumnSpacing` | no | yes |
| `DockPanel.HorizontalSpacing`, `VerticalSpacing` | no | yes |

The owner decided to upgrade to 11.3. See finding C1.

## 2. Counts

| | Count |
|---|---|
| All `Margin`, `Padding`, `Spacing` in XAML | 445 |
| Literal number | 271 |
| Token or `TemplateBinding` | 174 |
| In a ControlTheme or a Style | 96 |
| In a view | 349 |
| Set in C# | 31 (20 in `CMiX.UI.Gallery`) |
| With a `layout-exception` marker | 0 |

Literal values, most used first: `8` (54), `4` (20), `0` (18), `8,0` (18), `0,8` (17), `0,0,8,0` (12),
`0,8,0,0` (10), `1,0` (10), `4,0,0,0` (9), `0,0,0,8` (7), `0,1` (7). Every other value is used 6 times or less.

By area: `CMiX.UI/Themes/Styles` 84, `Views/Component` 77, `Views/Texturing` 64, `Views/Messenger` 43,
`Views/Modifiers` 30, `CMiX.UI/Controls` 38, `Views/Modulation` 18, others under 12 each.

## 3. Findings by category

### A. Outer margin in the theme of a control (doubles the gap)

Only two control themes set an outer `Margin` on the control itself. The others set `Margin=0` as a reset.

| File | Theme | Margin | Effect |
|---|---|---|---|
| `CMiX.UI/Themes/Styles/Expander.axaml:203` | `ExpanderIndented` | `MarginCard` (2,1) | Two cards one above the other have 2 between them, 1 at the top and the bottom of the stack. |
| `CMiX.UI/Themes/Styles/ScrollViewer.axaml:57` | `ScrollBar` | `ScrollBarMargin` | Inside `ScrollViewerOverlay`. Legitimate: a part of a template. |

Margins on an item inside an items control are the same problem in a list:

| File | Margin | Effect |
|---|---|---|
| `CMiX.UI/Themes/Styles/ComboBox.axaml:122` | item `Border` `0,0,0,1` | A gap after the last item. |
| `Views/Modifiers/ModifierManager.axaml:33` | `PanelItem` `0, 4` in the item template | 8 between items, 4 at the edges. |

Before and after:

```xml
<!-- Before: Expander.axaml -->
<Setter Property="Margin" Value="{DynamicResource MarginCard}" />
<!-- After: the stack of cards owns the gap -->
<StackPanel Spacing="{DynamicResource SpacingXS}">
```

```xml
<!-- Before: ModifierManager.axaml -->
<Views:PanelItem Margin="0, 4" />
<!-- After -->
<ItemsPanelTemplate><StackPanel Spacing="{DynamicResource SpacingMD}" /></ItemsPanelTemplate>
```

### B. Margin on a child that the parent Spacing must give

1. A margin added to a child inside a StackPanel that has `Spacing` already (gap becomes 16):
   `SettingsComposableMask.axaml:28`, `TextEntity.axaml:77`, `AmbientOcclusion.axaml:71`,
   `SettingsSync.axaml:148`, `SettingsSync.axaml:192`, `ListGroupedSearch.axaml:52`,
   `ListSearchableItemPicker.axaml:27`, `CMiX.UI.Gallery/MainWindow.axaml:18,24,40`.
2. A StackPanel without `Spacing` where each child carries `0,8`, so two neighbours give 16 and the
   edges give 8: `CameraSettings.axaml:16,52`, `LightSettings.axaml:19,30,34,42`, `LightPoint.axaml:18`,
   `LightSpot.axaml:14`, `MeshPlane.axaml:16,21`, `Mesh.axaml:25`, `Text3D.axaml:15,35`, `TypeWriter.axaml:22,43,60`,
   `TouchBlob.axaml:16`, `Threshold.axaml:30`, `Gradient.axaml:16,34`, `Invert.axaml:25`, `Pulse.axaml:39`,
   `Kuwahara.axaml:25`, `Easing.axaml:16`, `PanelMasterBeat.axaml:17`, `SplitModifier.axaml:15`,
   `ColorPickerSliders.axaml:35,70,109`, `ColorPickerFull.axaml:37`, `ListPanelItem.axaml:24`.
3. Rows of icon buttons with `1,0` on each button (gap 2): `PanelBeat.axaml:24`, `PanelMasterBeat.axaml:38,51`,
   `ListPrefabSlot.axaml:43,53,90`, `ComboBoxPath.axaml:15`, `RangeValue.axaml:37`, `AxisSelector2.axaml:26`,
   `AxisSelector3.axaml:33`, `ColorPickerSliders.axaml:27`, `SelectorPrefab.axaml:29`.
4. Label and value columns with margins on each cell: `PanelSync.axaml:29-47, 67-84, 113-203`,
   `SettingsSync.axaml:53,102-115,197-201`.
5. Icon before text with `0,0,8,0` or `0,0,4,0`: `PanelAddEntity.axaml:20,36,52`, `ListItemIcon.axaml:14`,
   `SettingsSync.axaml:64`, `SettingsShortcut.axaml:50`, `PanelInspector.axaml:46`.

```xml
<!-- Before: LightSettings.axaml -->
<StackPanel Margin="8">
  <ui:DragValue Margin="0,8" />
  <Views:LightPoint Margin="0,8,0,0" />
<!-- After -->
<StackPanel Spacing="{DynamicResource SpacingMD}">
  <ui:DragValue />
  <Views:LightPoint />
```

### C. Margin on the first or last child that the parent Padding must give

The largest group. The content of `ExpanderIndented` has no padding in its template
(`Expander.axaml:227`), so every view puts `Margin="8"` or `Margin="8, 0, 8, 8"` on its only child. 24 places:
`Composition.axaml:20,30,40`, `LightEntity.axaml:18`, `Mesh.axaml:77,119`, `ModelEntity.axaml:25,44`,
`TextEntity.axaml:15,22`, `AmbientOcclusion.axaml:28`, `LocalReflection.axaml:23`, `TabLayerPostFX.axaml:18,31`,
`PanelSync.axaml:100`, `Texture.axaml:32`, `SectionEntityModifiers.axaml:12`, `SectionEntityTexture.axaml:50`,
`PanelInspector.axaml:89,98,122,131`.

The root of a panel does the same: `StackPanel Margin="8"` as the only child of a `UserControl` in
`CameraSettings.axaml:10`, `LightSettings.axaml:10`, `PanelOutputMappings.axaml:7`, `PanelRedisAddresses.axaml:16`,
`SettingsSync.axaml:12`, `SettingsShortcut.axaml:9`, `CharWriterModifier.axaml:6`, `Material.axaml:13`,
`TextureSlot.axaml:15`, `EditorPrefabSlot.axaml:15`, `ListComposable.axaml:22`.

Tab headers: `AppIcon Margin="8"` in 11 `TabItem.Header`: `Layer.axaml:18,25,32,39`, `TabRepository.axaml:29`,
`PanelMainTabs.axaml:32,46,60,74,87,181`.

```xml
<!-- Before: Composition.axaml -->
<ui:ExpanderIndented Header="Modifiers">
  <Views:ModifierManager Margin="8, 0, 8, 8" />
<!-- After: the theme of ExpanderIndented sets Padding to PaddingSection -->
<ui:ExpanderIndented Header="Modifiers">
  <Views:ModifierManager />
```

### D. Literal value that must be a token

271 literal values. 205 of them are 0, 1, 2, 4 or 8 and map to the scale without a visual change.
The others are in section 4. In the control themes, 33 literal margins are on parts inside a template
(for example `ComboBox.axaml:22,64,83,129`, `Expander.axaml:15,25,92,106,178`, `ContextMenu.axaml:39,59,67,96`,
`ToolTip.axaml:46`, `ToggleButton.axaml:97`, `DragValue.axaml:170`, `PanelItem.axaml:49`, `ContentCaptioned.axaml:19`).
These margins are the inside of the control. They are correct in principle but need tokens.

C# sets literal values in `PanelAddTypes.axaml.cs:63,78`, `DialogMessage.axaml.cs:40`,
`ListGroupedSearch.axaml.cs:206,235` and `CMiX.UI.Gallery/MainWindow.axaml.cs` (20).

```xml
<!-- Before: ComboBox.axaml:129 -->
<ContentPresenter Margin="8,0" />
<!-- After -->
<ContentPresenter Margin="{DynamicResource PaddingControl}" />
```

### E. Legitimate exceptions

These stay. They get the marker, or the check script accepts their token by name.

| Place | Why |
|---|---|
| `SplitterRowOverlap`, `SplitterColumnOverlap` (`MainWindow.axaml:137`, `TabLayers.axaml:34`, `TabComposition.axaml:37`) | Negative margin: the splitter lies over the edge. |
| `TreeKindCountOffset` (`BadgesKindCount.axaml:21`), `ColorPickerWheel.axaml:129` (`-1,-5`) | Negative offset of a part. |
| `ScrollBarGutter`, `ScrollBarMargin`, `ListScrollMargin` | Room for the scroll bar. |
| `RowListTree.axaml:184` `IndentMargin`, `ExpanderIndented.IndentationMargin` | Indentation computed from the depth. |
| `PopupCard.cs:88-103` | Position of the tip of a popup. |
| `TreeRowGap`, `ListTreeToggleSizes` (C#) | Whole pixels per screen scale. |
| `TextBoxSearch.axaml:20` `28,0,6,0` | Room for the search icon inside the text box. Needs a token, stays a padding. |

## 4. Proposed token scale

Keep the existing family `Spacing*`. The task proposes `Space1` to `Space5`. CMiX uses `Spacing*` in 135 places
and the rule of CLAUDE.md is to follow the family. Add one step:

| Token | Value | Status |
|---|---|---|
| `SpacingXXS` | 1 | exists |
| `SpacingXS` | 2 | exists |
| `SpacingSM` | 4 | exists |
| `SpacingMD` | 8 | exists |
| `SpacingLG` | 12 | new |

Semantic Thickness tokens, kind first as `SpacingXS`, `ControlHeightMD`, `IconSizeXS`:

| Token | Value | Use | Replaces |
|---|---|---|---|
| `PaddingPanel` | `8` | root of a panel, a tab, a settings page | `Margin="8"` on the only child of a UserControl (11) |
| `PaddingSection` | `8` | content of `ExpanderIndented`, `PanelFilter`, `PanelModulatable` | `Margin="8"`, `"8,0,8,8"` on the content (24) |
| `PaddingControl` | `8,0` | text inside a control: header, menu item, combo item | `8,0` (18), `Padding="8,0"` on `MenuItem` (4) |
| `PaddingControlTight` | `4,0` | text in a small control: key cap, badge, name field | `4,0`, `6,0` (9) |

The word Padding is the Avalonia word. The task proposes `Inset...`. Inset is a new word for CMiX:
a question for the owner, see section 7.

Mapping of the other literal values:

| Value now | Token | Visual change |
|---|---|---|
| 0 | none, remove the attribute | no |
| 1, `1,0`, `0,1` | `SpacingXXS` | no |
| 2 | `SpacingXS` | no |
| 3 (`TextBoxEditable` `3,1`) | `SpacingXS` | yes, 1 px |
| 4, `4,0`, `0,4` | `SpacingSM` | no |
| 5 (`ColorPickerWheel`, `EditableValue`) | `SpacingSM` | yes, 1 px |
| 6 (`DragValueInlineCaption`, `ListBoxEditable`, `TextBoxKeyGesture`, `PanelSide`) | `SpacingSM` | yes, 2 px |
| 8 and its sides | `SpacingMD` or a semantic token | no |
| 12 (`ToolTip`, Gallery) | `SpacingLG` | no |
| 16 (`ContextMenu.axaml:39`, `SettingsSync.axaml:88`) | `SpacingLG` | yes, 4 px |
| 24, 28 (icon column of a menu, `ListGroupedSearch`, `TextBoxSearch`) | derived token: `IconSizeMD` plus `SpacingMD` | no |
| 64 (`MenuMain.axaml:34`) | `MenuShortcutGap`, a part token | no |
| 20 (Gallery) | `SpacingLG` | yes, Gallery only |

Result: 5 spacing steps and 4 semantic Thickness tokens cover the 271 literal values. 9 places change by 1 to 4 px.

## 5. Proposed layout controls

Prefer a default in an existing theme over a new control. A new control only where no CMiX type exists.

| # | Pattern | Count | Proposal |
|---|---|---|---|
| L1 | Content of a section card | 24 | `ExpanderIndented` theme: `Padding` = `PaddingSection`, bound to the `ContentPresenter`. No new type. |
| L2 | Parameters column: `StackPanel Spacing="{SpacingMD}"` as root of a modifier, modulator, filter, source | 45 | New `StackPanelParameters : StackPanel` with `Spacing` = `SpacingMD` in its theme. Same pattern as `StackPanelPositioned`. |
| L3 | Joined fields: `StackPanelPositioned Spacing="{SpacingXXS}"` | 50 | Default `Spacing` = `SpacingXXS` in the theme of `StackPanelPositioned`. All 50 use this value. No new type. |
| L4 | Row of icon buttons with `1,0` on each | 12 | `DockPanelPositioned` gets `HorizontalSpacing` = `SpacingXS` in its theme. |
| L5 | Label and value rows | 25 cells | `Grid ColumnSpacing` and `RowSpacing` in `PanelSync.axaml` and `SettingsSync.axaml`, or the existing `ContentCaptioned` for one row. `UniformGrid ColumnSpacing` for the button pairs. |
| L6 | Tab header icon | 11 | Done: `TabItemHorizontal` is a fixed square that centers its icon. The margin squeezed the icon to 14 px and is removed. |
| L7 | Section header text `TextBlock Margin="8,0"` in a `DockPanel` | 5 | Header template of `ExpanderIndentedHeader` sets `PaddingControl`. Files: `AmbientOcclusion.axaml:22`, `LocalReflection.axaml:19`, `PanelFilter.axaml:43`, `SectionEntityTexture.axaml:34`, `MainWindow.axaml:85`. |

L2 names, kind first: `StackPanelParameters` (recommended), `StackPanelSettings`, `StackPanelSection`.

```xml
<!-- Before: LFOModulator.axaml -->
<StackPanel Spacing="{DynamicResource SpacingMD}">
<!-- After -->
<ui:StackPanelParameters>
```

## 6. Conflicts with the current structure

| # | Conflict |
|---|---|
| C1 | Solved: Avalonia is now 11.3.23. Every panel of CMiX has a gap property. 11.3 marks the old drag and drop and clipboard API obsolete (`IDataObject`, `DragEventArgs.Data`, `IClipboard.GetTextAsync`): build warnings, not part of this work. |
| C2 | `ExpanderIndented` decides its own outer space (`MarginCard`). The inspector cards are nodes: the node graph must keep the same look (see the memory note on inspector cards). |
| C3 | 33 literal margins inside control templates are the inside of the control. The rule "no Margin in a leaf theme" must forbid only the `Setter Property="Margin"` on the control, not the parts of its template. |
| C4 | The tree and the list tree set spacing in C# in whole pixels (`ListTreeToggleSizes`, `TreeRowGap`). The check script can not read C#. |
| C5 | CLAUDE.md says already "A size, a color or a margin comes from a token". The 271 literal values are open findings of that rule. |
| C6 | Many named part tokens (`ListTreeIconMargin`, `ListTreeNamePadding`, `KeyCapPadding`, `HintStripPadding`) hold the same values as the semantic tokens. Phase 2 can point them to `Spacing*` values or keep them as part tokens. |
| C7 | Each token change makes `docs/ui-kit/tokens.css` out of date: run `Update-Tokens.ps1`. Each theme change makes UI kit entries out of date. |

## 7. Questions for the owner

1. Decided: Avalonia 11.3.
2. Token names: `Padding...` (recommended, the Avalonia word), `Inset...` (the word of the task), or `Space...`.

## 8. Migration order

Smallest blast radius first. One commit per row. After each row: the check script, the build, the tests of the
changed project.

| # | Area | Usages | Visual risk |
|---|---|---|---|
| 0 | Avalonia 11.3: done | 0 | low |
| 1 | Tokens and check script (Phase 2) | 0 | none |
| 2 | Control themes: `ExpanderIndented` (L1, outer margin), `StackPanelPositioned` (L3), `TabItemCMiX` (L6), `ComboBox` items, template literals to tokens | 84 | high: every section card |
| 3 | Views that depend on row 2: remove the child `Margin="8"` of the 24 sections, the 50 `Spacing` of L3, the 11 tab icons | 85 | follows row 2 |
| 4 | `Views/Beat`, `Views/Dialogs`, `Views/Menus`, `Views/Tree` | 22 | low |
| 5 | `Views/Messenger` (`PanelSync`, `SettingsSync`, L5) | 43 | medium |
| 6 | `CMiX.UI/Controls` (Vector, String, Collection, ColorPicker, Path, Number) | 38 | medium: shared controls |
| 7 | `Views/Modulation`, `Views/Modifiers` (L2) | 48 | low: mostly tokens already |
| 8 | `Views/Texturing` | 64 | medium |
| 9 | `Views/Component` | 77 | medium |
| 10 | `Views/Managers`, `Views/Panels`, `Views/Inspector`, `MainWindow` | 40 | medium |
| 11 | C# margins (`PanelAddTypes`, `DialogMessage`, `ListGroupedSearch`) | 6 | low |
| 12 | `CMiX.UI.Gallery` | 27 | none for users |
