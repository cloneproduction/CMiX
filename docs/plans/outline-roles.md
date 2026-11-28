# Plan: outline roles

The findings are in `docs/outline-audit-2026-11-27.md`. This plan is a report. No edit before the owner says go.

## Principles

1. An outline means "this is a widget": you press it, type into it or drag it. Nothing else has an outline.
2. A widget has two looks. Raised: a fill and `OutlineWidgetBrush` or `OutlineInputBrush`. Flat: no fill and no outline, also under the pointer.
3. The place decides the look. Flat: a row, a card header, a toolbar of a list, the title bar. Raised: the content of a card or a panel, a text button, a value.
4. A text entry in edit mode has a darker fill. Its outline does not change.
5. A line that separates two areas is `SeparatorBrush`. A gap between two regions is a gap with a token thickness.
6. Every brush of a line is a role. Every thickness is a token. `SizeLiteralTests` and `OutlineLookTests` hold the rule.

This plan changes fill, outline and line only. The opacity of an icon belongs to `docs/plans/icon-roles.md`.

## Decisions

| # | Decision | Proposal | Needed by |
|---|---|---|---|
| A1 | A list toolbar is flat or raised | **Decided 2026-11-27: flat everywhere**, like the tree toolbar | Step 2.2 |
| A2 | The focus of a text entry | **Decided 2026-11-27: a darker fill**, the outline stays (mockup `text-focus.html`, B) | Step 3.1 |
| A3 | The name of the separator role | **Decided 2026-11-27: `SeparatorBrush`** | Step 1.1 |
| A4 | The Remove button of `SelectorPrefab` and of `ListBoxRepository` | **Decided 2026-11-27: it keeps the box.** It is joined to boxed fields, not a toolbar (mockup `remove-look.html`). The row is stitched (step 2.5) | Step 2.2, 2.5 |
| A10 | The structure of `SelectorPrefab` | **Decided 2026-11-28: A, one row** (mockup `prefab-selector.html`): the drop down, the name and Remove are one stitched row. `ListPrefabSlot` is two groups: the swap toggle and the type picker stitched, then a gap, then the flat toolbar | Step 2.5 |
| A9 | A row of joined controls has no gap | **Decided 2026-11-27: yes**, every horizontal row of joined controls is stitched (Blender `row(align=True)`) | Step 2.5 |
| A5 | `TextBoxKeyGesture` while it records a key | **Decided 2026-11-27: the look of a TextBox** (mockup `key-record.html`, B): `OutlineInputBrush` at rest, a darker fill while it records, no accent | Step 3.1 |
| A6 | The names of the gap tokens | **Decided 2026-11-27: `WindowGapThickness`, `PanelGapThickness`, `TabGapThickness`** | Step 1.1 |
| A8 | The name of the property that a container sets | **Decided 2026-11-27: `ButtonLook.Surface`** with `Flat` and `Raised`, the word of the `Surface...` tokens | Step 2.2 |
| A7 | The value of `Separator` | **Decided 2026-11-27: #414144**, the value of `Grey500`. The tab strip line does not move. The line of a menu gets one step darker, the line of a tooltip one step lighter (mockup `separator-line.html`) | Step 1.1 |

## Phase 1. The tokens

### 1.1 The separator role and the gap tokens (2)

`Colors.axaml`, `Brushes.axaml`, `Geometry.axaml`, `theme.json` if it lists the roles. No view changes in this step.

```xml
<!-- after, Colors.axaml -->
<Color x:Key="Separator">#FF414144</Color>
<!-- after, Brushes.axaml -->
<SolidColorBrush x:Key="SeparatorBrush" Color="{DynamicResource Separator}" />
<!-- after, Geometry.axaml -->
<Thickness x:Key="WindowGapThickness">2,0,2,2</Thickness>
<Thickness x:Key="PanelGapThickness">2,0</Thickness>
<Thickness x:Key="TabGapThickness">0,2</Thickness>
```

Test: `ThemeValueTests` reads `Separator`. A token change: run the tests of CMiX.UI and CMiX.Studio.Avalonia once.

## Phase 2. Flat and raised buttons

### 2.1 A plain ButtonIcon is flat (2)

`Button.axaml`. Today a `ButtonIcon` with no class gets the raised fill of `Button` under the pointer. After, it has no fill in every state. `.window` keeps its fill under the pointer: the title bar of Windows has it.

```xml
<!-- before, Button.axaml:82: no hover rule, the hover of Button gives SurfaceRaisedHoverBrush -->
<!-- after -->
<Style Selector="^:pointerover /template/ Border#border, ^:pressed /template/ Border#border">
    <Setter Property="Background" Value="Transparent" />
</Style>
<Style Selector="^.window:pointerover /template/ Border#border">
    <Setter Property="Background" Value="{DynamicResource SurfaceRaisedHoverBrush}" />
</Style>
```

The `Transparent` hover styles of `.quiet` and `.handle` go: the default does it now. Test: `OutlineLookTests.Show_AButtonIcon_HasNoFillUnderThePointer`.

### 2.2 The toolbar sets the look of its buttons (3)

**Decided 2026-11-27:** every list toolbar has the look of the tree toolbar (mockup `toolbar-look.html`, After). The container sets the look once, not each button (Blender `layout.emboss`). An inherited attached property `ButtonLook.Surface` (A8) with the values `Flat` and `Raised`. The pattern is the same as `IconState.IsMuted` of the icon roles plan.

```csharp
// after, CMiX.UI/Controls/ButtonLook.cs
public static readonly AttachedProperty<ButtonSurface> SurfaceProperty =
    AvaloniaProperty.RegisterAttached<Control, ButtonSurface>("Surface", typeof(ButtonLook), ButtonSurface.Flat, inherits: true);
```

```xml
<!-- after, Button.axaml, ButtonIcon theme: today the class filled -->
<Style Selector="^[(ui:ButtonLook.Surface)=Raised]">
    <Setter Property="Background" Value="{DynamicResource SurfaceRaisedBrush}" />
    <Setter Property="BorderThickness" Value="{DynamicResource OutlineThickness}" />
</Style>
```

`Flat` is the default and has the look of `quiet` today. The list toolbars lose their class. `PanelBeat` and `PanelMasterBeat` sit next to values and set `Raised` on their container. The classes `filled` and `quiet` go.

```xml
<!-- before, ListPrefabSlot.axaml:27 -->
<ui:ButtonIcon Classes="filled" IconKey="Remove" />
<!-- after -->
<ui:ButtonIcon IconKey="Remove" />
```

```xml
<!-- before, PanelBeat.axaml:13 -->
<ui:ButtonIcon Classes="filled" IconKey="Add" />
<!-- after: the container of the beat values sets the look -->
<StackPanel ui:ButtonLook.Surface="Raised">
    <ui:ButtonIcon IconKey="Add" />
```

The places: `ListBoxEditable`, `ListPrefabSlot`, `ToolbarComposable`, `ToolbarProjectTree`, `PanelItem`, `PanelBeat`, `PanelMasterBeat`, `TextBoxSearch`. `SelectorPrefab` and `ListBoxRepository` set `Raised` on their row (A4).
Tests: `ButtonLookTests.Surface_Inherits_FromTheContainer`, `OutlineLookTests.Show_AListToolbar_IsFlat`, `OutlineLookTests.Show_ARaisedContainer_GivesItsButtonsTheWidgetOutline`.

### 2.3 ToggleButtonPopup gets the widget outline (1)

```xml
<!-- before, ToggleButton.axaml:88 -->
<Border Name="border" Background="{DynamicResource SurfaceRaisedBrush}">
<!-- after -->
<Border Name="border" Background="{DynamicResource SurfaceRaisedBrush}"
        BorderBrush="{DynamicResource OutlineWidgetBrush}" BorderThickness="{DynamicResource OutlineThickness}">
```

The hover rule lightens the outline as on `Button`. Test: `OutlineLookTests.Show_AToggleButtonPopup_HasTheWidgetOutline`.

### 2.4 Two ComboBoxes keep the outline of the theme (1): SKIPPED 2026-11-27

No change needed. `BorderBrush="Transparent"` is on a wrapper `Border` with no `BorderThickness`, so it draws nothing. The inner `ComboBoxCMiX` has its outline. Finding F5 of the audit was wrong.

```xml
<!-- before, ComboBoxCaptioned.axaml:17 and ComboBoxPath.axaml:20 -->
<ComboBox ... BorderBrush="Transparent">
<!-- after -->
<ComboBox ...>
```

The executor checks first that the transparent line does not hide a double line with a parent. If it does, it stops and asks. Test: `ComboBoxCaptionedTests`.

### 2.5a Buttons follow the stitched edges (3)

**Decided 2026-11-27** (mockup `stitched-row.html`, After). Today only `ComboBox` and `DragValue` read `PositionedControl.Stitched` through `PositionToBorderThickness`. `Button`, `ToggleButton` and a raised `ButtonIcon` always draw four edges, so joined controls would show a 2 px seam. They take the converter too. It covers a row and a column (`Middle` and `Bottom` drop the top edge), as Blender `row(align=True)` and `column(align=True)`.

```xml
<!-- before, Button.axaml:14 (ToggleButton.axaml:97 and :137 the same) -->
<Setter Property="BorderThickness" Value="{DynamicResource OutlineThickness}" />
<!-- after, on the template Border#border -->
<Border.BorderThickness>
    <MultiBinding Converter="{StaticResource PositionToBorderThickness}">
        <Binding Path="(ui:PositionedControl.Position)" RelativeSource="{RelativeSource TemplatedParent}" />
        <Binding Path="(ui:PositionedControl.Stitched)" RelativeSource="{RelativeSource TemplatedParent}" />
    </MultiBinding>
</Border.BorderThickness>
```

A flat `ButtonIcon` keeps no outline. Outside a stitched group nothing changes. A shared base: run tier 2. `ComboBoxPath` loses its seam today.

### 2.5 A row of joined controls is stitched (3)

Blender `layout.row(align=True)`: the controls of the row touch and share one line. Only the outer corners are round. CMiX has the parts: `SpacingStitched` (0) and `PositionedControl.Stitched`. Today only the vectors, `RangeValue` and `ComboBoxPath` use them.

After, `DockPanelPositioned` is stitched by default, in a theme style. A row of raised controls has no gap. A flat toolbar in a `DockPanelPositioned` (`ListPrefabSlot`) sets its own gap, `SpacingIcons`: its buttons have no line to share. The vertical `StackPanelPositioned` of the rows of a list keeps `SpacingXXS`.

```xml
<!-- after, DockPanelPositioned.axaml (new theme style) -->
<Style Selector="ui|DockPanelPositioned">
    <Setter Property="HorizontalSpacing" Value="{DynamicResource SpacingStitched}" />
    <Setter Property="(ui:PositionedControl.Stitched)" Value="True" />
</Style>
```

```xml
<!-- before, PanelBeat.axaml:11 -->
<ui:DockPanelPositioned HorizontalSpacing="{DynamicResource SpacingItem}">
<!-- after -->
<ui:DockPanelPositioned>
```

```xml
<!-- before, SelectorPrefab.axaml:8: the ComboBox is in a plain DockPanel, the name and Remove in a DockPanelPositioned -->
<DockPanel Height="{DynamicResource ControlHeightMD}" HorizontalSpacing="{DynamicResource SpacingItem}">
    <ui:ComboBoxCMiX ... />
    <Panel> ... <ui:DockPanelPositioned> ... </ui:DockPanelPositioned> ... </Panel>
<!-- after: one stitched row, the ComboBox, the name and Remove share their lines -->
<ui:DockPanelPositioned Height="{DynamicResource ControlHeightMD}" ui:ButtonLook.Surface="Raised">
```

The places: `ListBoxRepository:17`, `PanelBeat:11`, `PanelMasterBeat:28`, `SelectorPrefab:8` and `:32`, `ListPrefabSlot:25` (flat, keeps a gap), `ComboBoxPath:10` (loses its local setters). The executor checks each row: a row that holds two separate things, not one group, stops the step and goes to the owner. The step needs 2.2 first (`ButtonLook.Surface`).
Tests: `StitchedGroupTests.DockPanelPositioned_Default_HasNoGapAndSharesTheLine`, `SizeLiteralTests`.

### 2.6 The last seams and the assign button (4)

**Decided 2026-11-28** (mockups `stitched-seams.html` and `assign-button.html`, A).

1. A control inside a `ContentControl` of a stitched row (the AddContent of `ListPrefabSlot` and `SelectorPrefab`) takes the position of its slot, so it drops the shared edge.
2. `DockPanelPositioned` gives positions to its visible children only, and again when a child shows or hides. The drop down of `SelectorPrefab` is `All` when it is alone.
3. The BPM value of `PanelBeat` and the name box of `SelectorPrefab` draw the input outline at rest, as every field.
4. `ButtonModulatorAssign` is flat: no fill and no outline, as the decorator of Blender. It stays `SpacingSM` after the field.

```xml
<!-- before, ButtonModulatorAssign.axaml -->
<Button Theme="{StaticResource ButtonRoundedRightNoHover}" Background="Transparent" ...>
<!-- after: a flat button, no outline in any state -->
<Button Theme="{StaticResource ButtonFlat}" ...>
```

```csharp
// before, DockPanelPositioned: every child gets a position
// after: hidden children are skipped, and a change of IsVisible gives the positions again
var visible = Children.Where(child => child.IsVisible).ToList();
```

### 2.7 No gap at the slots of a field (3)

**Decided 2026-11-28:** `ContentControlSlots` has no gap before its trailing slot and after its leading slot. The flat modulator dot touches the field. A slot is a square cell of `ControlHeightMD`, and its content is centered in it: the check box of `Quantize` sits in the middle of its cell, as the modulator dot in its cell (decided 2026-11-28).

```xml
<!-- before, ContentControlSlots.axaml:9 -->
<DockPanel HorizontalSpacing="{DynamicResource SpacingSM}">
<!-- after -->
<DockPanel HorizontalSpacing="{DynamicResource SpacingStitched}">
```

## Phase 5. The on states take roles, not the accent

**Decided 2026-11-28** (mockup `on-roles.html`, A for the CMiX theme). Blender gives each widget kind its own `inner_sel`. CMiX gets three roles in the Surface group of the theme, so a theme can be grey (CMiX) or blue (like Blender default) with no code change.

| Role | For | CMiX value |
|---|---|---|
| `SurfaceOn` | a toggle that is on, a checked button, a radio, a joined choice of a list | #555555 |
| `SurfaceOpen` | an open drop down, an open menu title | #555555 |
| `SurfaceSelected` | a selected row of a list | the row band of today |

```xml
<!-- before, RadioButton.axaml:51 -->
<Setter Property="Background" Value="{DynamicResource AccentMutedBrush}" />
<!-- after -->
<Setter Property="Background" Value="{DynamicResource SurfaceOnBrush}" />
```

The accent stays for the text selection, the focus of a panel and the press of a flat button.

## Phase 3. Focus and lines

### 3.1 A text entry in edit mode has a darker fill (3)

`TextBox.axaml` (the default theme, `TextBoxInput`, `TextBoxNumbersOnly`) and `TextBoxSearch.axaml`. The focus sets the fill `SurfaceInputPressedBrush` and no outline. The `Grey700Brush` and `AccentBrush` lines go. `TextBoxKeyGesture` is a `UserControl`, not a `TextBox`: its `Border#frame` takes the same roles (A5), `OutlineInputBrush` at rest in place of `Transparent`, `SurfaceInputPressedBrush` while it records in place of `AccentBrush`. Test: `OutlineLookTests.Show_TextBoxKeyGesture_HasTheLookOfATextBox`. The executor checks the edit mode of `DragValue` and `NumericInput` and gives them the same rule.

```xml
<!-- before, TextBox.axaml:101 -->
<Style Selector="^:focus /template/ Border#border">
    <Setter Property="BorderBrush" Value="{DynamicResource AccentBrush}" />
</Style>
<!-- after -->
<Style Selector="^:focus /template/ Border#border">
    <Setter Property="Background" Value="{DynamicResource SurfaceInputPressedBrush}" />
</Style>
```

```xml
<!-- before, TextBoxSearch.axaml:18 and :24 -->
<Setter Property="BorderBrush" Value="{DynamicResource Grey700Brush}" />
<!-- after: no setter, the TextBox theme decides -->
```

Test: `OutlineLookTests.Show_ATextBoxWithTheFocus_HasADarkerFillAndTheSameOutline`.

### 3.2 The separators take SeparatorBrush (2)

The tab strip line (`PanelMainTabs`, `Layer`), the line of a menu (the context menus, `MenuMain`), the line above the footer of a tooltip, and the top line of the default `Expander` theme. No view uses the default `Expander` theme today: the cards use `ExpanderItem`, which has no line. The underline of the selected tab stays: the tabs do not change (Dark Pro decision).

```xml
<!-- before, Tab.axaml:76, ContextMenu.axaml:100, Expander.axaml:44, ToolTip.axaml:59 -->
BorderBrush="{DynamicResource Grey500Brush}"
Background="{DynamicResource Grey600Brush}"
BorderBrush="{DynamicResource SurfaceSubBandBrush}"
BorderBrush="{DynamicResource OutlinePopupBrush}"
<!-- after, in the four places -->
BorderBrush="{DynamicResource SeparatorBrush}"
Background="{DynamicResource SeparatorBrush}"
```

Test: `OutlineLookTests.Show_ASeparator_HasTheSeparatorBrush` for the menu and the section.

### 3.3 The last loose lines (2)

```xml
<!-- before, SelectorPrefab.axaml:42: a frame around a text box that has its own outline -->
<Border BorderBrush="{DynamicResource Grey300Brush}" BorderThickness="0.5">
    <ui:TextBoxEditable ... />
</Border>
<!-- after -->
<ui:TextBoxEditable ... />
```

```xml
<!-- before, TypeWriter.axaml (theme :24 and view :13) -->
BorderBrush="{DynamicResource Grey400Brush}" BorderThickness="0.5"
<!-- after -->
BorderBrush="{DynamicResource OutlineInputBrush}" BorderThickness="{DynamicResource OutlineThickness}"
```

Dead code goes: the `BorderBrush` setter of `ListBoxItemComposableBorder` (no thickness is set) and the commented style in `ListBox.axaml:69`. Tests: `TypeWriterTests`, `SelectorPrefabTests` if they exist, else the literal scan.

### 3.4 The gaps take the tokens (1)

`MainWindow.axaml:101`, `PanelMainTabs.axaml:164`, `TabComposition.axaml:22`, `TabLayers.axaml:19`.

```xml
<!-- before, TabLayers.axaml:19 -->
BorderThickness="0,2"
<!-- after -->
BorderThickness="{DynamicResource TabGapThickness}"
```

## Phase 4. The guard

### 4.1 SizeLiteralTests checks BorderThickness (1)

```csharp
// before, SizeLiteralTests.cs:22
@"\b(Margin|Padding|Spacing)\s*=\s*"""
// after
@"\b(Margin|Padding|Spacing|BorderThickness)\s*=\s*"""
```

The same for the setter pattern. `Allowed` gets the lines that stay, each with its reason: the cursor of `ColorPickerWheel` (`Black`, 1: it must show on every hue), the `0` of a template that has no line, the underline of the selected tab. Test: `SizeLiteralTests`.

### 4.2 The end of the plan

The three suites once. The UI kit entries that are out of date: `ButtonIcon`, `ToggleButtonPopup`, `ListBoxEditable`, `TextBox`, `TextBoxSearch`, `ComboBoxCaptioned`, `ComboBoxPath`, `TabItemCMiX`, `ContextMenu`, `ExpanderIndented`, `ToolTip`. Run `Update-Tokens.ps1` after the owner asks for the kit.

## What to look at in the Studio after the plan

- The toolbars of the layers, the compositions, the prefab slots and the tree: one look, no box under the pointer.
- A text field while you type: darker, the outline does not change.
- The add button of a card list: it has the outline of a button.
- The line under the tabs, between menu items and at the top of a section: one grey.
