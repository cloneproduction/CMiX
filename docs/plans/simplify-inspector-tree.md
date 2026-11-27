# Cleanup of the inspector, the ComboBox, the side panels and the tree

Source: four review agents (reuse, simplification, efficiency, altitude) read the 123 commits of
`refactor/tree-structure` after `origin/refactor/tree-structure` on 2026-11-26. The code was read at `065c16d57`.
The plan does not touch the files of the other session in the working tree (`PopupPressDrag`, `TogglePopup`,
`OutsideClick`, `layer-cards.html`).

Status: phases 1 to 4 are built, 24 commits from `ef19af4e0` to `0467d0b41` (2026-11-27). Step 5.1 is built, six
commits from `1ef15ab52` to `cdffa6c9b` (2026-11-27). Step 5.2 is built, five
commits `9a7f76609`, `365d0a62f`, `17f21055c`, `e924b2ed8` and `9da8da83f` (2026-11-27). Step 5.3 is built, three commits `ba211fe3f`, `5558a360f` and `abca994bb`
(2026-11-27). Step 5.4 is built, two commits `8dfdf074d` and `bcacb9e05`, after the
picker fix `4b259a5c0` (2026-11-27). Step 5.5 is built, one commit `7368af951` (2026-11-27). Step 5.6 is skipped by the owner (2026-11-27): the search
field stays as it is. Step 5.13 is built, two commits `3b5548c0b` and `83f4423a8` (2026-11-27). Step 5.7 is built, one commit `cb560e48a` (2026-11-27). Step 5.8 is built, one commit `19ce6b34c` (2026-11-27). Step 5.9 is built, two commits `aa326dc56` and `39d68c309` (2026-11-27). Step 5.10 is built, two commits `8f188ceac` and `e77ec74f3` (2026-11-27). Step 5.11 is built, two commits `a4f4c058b` and `f343ca010` (2026-11-27). Step 5.12 is built, two commits `23b66f9aa` and `3540863ac` (2026-11-27).
Phase 5 is complete: every step is built or skipped. The three suites after the phase: 1092 UI tests pass, 1936 of 1937 Studio tests pass (the
one failure is `ScrollBarLookTests` of the inspector after `bcf643a69` of another session), 1427 Core tests pass and 2 skip. One decision per step was the way. Four steps changed on the way: 1.3 put the function in the new folder `CMiX.UI/VisualTree`;
2.1 moved the enum `PanelSidePosition` to the tests, which still use it; 3.1 and 3.2 keep the state surfaces in the
item themes, because `RowItem` holds only the highlighted and the disabled state; 3.3 sizes the menu icon in the new
style file `AppIcon.axaml`, because a ControlTheme cannot reach the icon of a menu row. Step 4.1 parses the geometries
at type load, not on first use, because a static class holds no state.

## 1. Findings

| Area | What the reviews found |
|---|---|
| Rules | The wheel step is written in `WheelStepRules`, `DragValue` and `SliderCMiX`. `RowPressRules.DragMoves` equals `ClickSelects`, `DoubleClickRenames` has no caller. `IsIn(visual, part)` exists in `PanelItem` and `RowListTree`. |
| Tokens | `RowIconMargin` equals `IconCellMargin`. `PanelSideBackground` and `TreeBackground` equal `Grey150`. `ListTreeToggleSize` and `ListTreeToggleGap` equal `ControlHeightXS` and `SpacingIcons`. `MarginItem` is an outer margin that `ExpanderIndented` sets on itself. |
| State | The defaults `Tree`, `Inspector` and `0.5` are in `InterfaceSettings`, `InterfaceState` and `PanelChoice`. `MainViewModel` copies `InterfaceState` into two fields. `PanelSide.Position` is read by one test only. |
| Themes | `ComboBoxWithButton` copies two setters of the default theme. `ListBoxItemCMiX` is BasedOn `RowItem` but its template ignores the Padding and the CornerRadius of `RowItem`. `ComboBoxItemCMiX` is not BasedOn `RowItem`. The menu icon helper exists as `WithIcon` and `Iconed`, with a literal `14`. |
| Hot paths | `AppIcon` builds a `Path` and a `Viewbox` for every icon and parses the geometry at every key change. `ListGroupedSearch` looks up four to six resources per row on every key press. `UniformGridPositioned` makes a LINQ list per arrange pass. `ValueMenu` builds three icons per value editor when the editor attaches. |
| Depth | The row header is built four times (inspector title, `RowComposable`, `ExpanderIndented`, `RowListTree`). `ListCardComposable` is a third card skeleton next to `PanelItem` and `ExpanderIndented`. The picker of `PanelSide` is a hand-built ComboBox with its own wheel. The tab views scroll themselves and the inspector undoes it. The `Allowed` list of `SizeLiteralTests` grew by 19 lines. |

## 2. Principles

- **Phases 1 to 4 change nothing on screen.** Each step is one commit, the tests of the touched types pass, and the
  owner sees the same Studio. A step that moves a pixel says so.
- **Phase 5 is a list of decisions.** Each step changes a mechanism and needs a yes of its own. The steps are
  independent. A no on one step does not block the others.
- **One rule, one place.** A rule that two controls share lives in CMiX.UI and both call it. No copy with a comment
  that says "the same as".

## 3. Phases

Complexity: 1 Sonnet, 2 to 4 Opus, 5 the main agent (CLAUDE.md).

### Phase 1. Rules and tokens

**Step 1.1 One wheel step. Complexity 2.** `WheelStepRules.SignedStep(e, step)` returns the signed step with the Shift
fine factor. `DragValue` and `SliderCMiX` call it. `Direction` and `WheelChangeOf` go. The `WheelChange` override of
`DragValueInteger` goes: `DragValue` returns 1 for an integer and never reads it. The integer keeps its exception:
no fine factor.

```csharp
// Before (SliderCMiX, and the same in DragValue)
var step = (Maximum - Minimum) / WheelStepsPerRange;
if (e.KeyModifiers.HasFlag(KeyModifiers.Shift))
    step *= WheelStepRules.FineFactor;
Value = Math.Clamp(Value + WheelStepRules.Direction(e.Delta.Y) * step, Minimum, Maximum);
// After
Value = Math.Clamp(Value + WheelStepRules.SignedStep(e, (Maximum - Minimum) / WheelStepsPerRange), Minimum, Maximum);
```

Tests: `WheelStepRulesTests`, `DragValueWheelTests`, `SliderCMiXWheelTests`.

**Step 1.2 One press rule. Complexity 1.** `DoubleClickRenames` goes. `DragMoves` calls `ClickSelects`, so the two
cannot drift. `PanelItem` names the part instead of deriving it.

```csharp
// Before (PanelItem)
var selectsOnly = RowPressRules.ClickSelects(part) && !RowPressRules.ClickOpensAndCloses(part);
// After
var selectsOnly = part == RowPart.Name;
```

Tests: `RowPressRulesTests`, `PanelItemTests`.

**Step 1.3 One containment test. Complexity 2.** `PanelItem.IsIn` and `RowListTree.IsIn` become one pure function in
CMiX.UI. The three older copies (`ListTreeFocus`, `ListTreeFocusKeeper`, `TextBoxEditable`) call it too. Name candidates:
`VisualContainment.Contains(part, visual)`, `visual.IsSelfOrDescendantOf(part)`. The folder is a question: CMiX.UI has
no folder for a visual tree helper yet.

```csharp
// Before (twice)
private static bool IsIn(Visual visual, Visual part) => ReferenceEquals(visual, part) || part.IsVisualAncestorOf(visual);
// After
if (source.IsSelfOrDescendantOf(name)) return RowPart.Name;
```

Tests: `PanelItemTests`, `ListTreeHoverAndSelectionTests`.

**Step 1.4 Token copies. Complexity 2.** `RowIconMargin` goes, its three uses take `IconCellMargin`.
`PanelSideBackground` and `TreeBackground` point at `Grey150`. `ListTreeToggleSize` and `ListTreeToggleGap` point at
`ControlHeightXS` and `SpacingIcons`. `GeometryTokenTests` then pins the alias, not two copies of a number.

```xml
<!-- Before -->
<x:Double x:Key="ListTreeToggleGap">4</x:Double>
<Color x:Key="PanelSideBackground">#FF18181B</Color>
<!-- After -->
<StaticResource x:Key="ListTreeToggleGap" ResourceKey="SpacingIcons" />
<StaticResource x:Key="PanelSideBackground" ResourceKey="Grey150" />
```

Tests: `GeometryTokenTests`, `ListTreeTokensTests`, `PanelSideTests`. The UI kit: run `Update-Tokens.ps1` only when the
owner asks.

**Step 1.5 No outer margin on ExpanderIndented. Complexity 3.** The setter and the token `MarginItem` go. Every parent
that stacks cards gets `Spacing="{DynamicResource SpacingItem}"`. The step lists the parents first (21 files use the
control) and reports a parent that has a Spacing already: there the gap shrinks by 1 px today, and the step says so.

```xml
<!-- Before (Expander.axaml) -->
<Setter Property="Margin" Value="{DynamicResource MarginItem}" />
<!-- After (the parent) -->
<StackPanel Spacing="{DynamicResource SpacingItem}">
```

Tests: `ExpanderIndentedTests` (the test of the margin becomes a test of the parent gap), `SizeLiteralTests`.
Look in the Studio: the groups of the inspector are 1 px apart as before, the last group ends at the padding of the panel.

**Step 1.6 One source of the interface defaults. Complexity 2.** `InterfaceSettings` takes its names from
`PanelChoice.Tree.Name` and `PanelChoice.Inspector.Name`. `InterfaceState` starts from `new InterfaceSettings()`.

```csharp
// Before (InterfaceState)
private string leftPanel = "Tree";
private const double DefaultLeftColumnShare = 0.5;
// After
private static readonly InterfaceSettings Defaults = new();
private string leftPanel = Defaults.LeftPanel;
private double leftColumnShare = Defaults.LeftColumnShare;
```

Tests: `InterfaceStateTests`, `MainViewModelTests`.

**Step 1.7 ComboBoxWithButton shares the base. Complexity 1.**

```xml
<!-- Before -->
<ControlTheme x:Key="ComboBoxWithButton" TargetType="ComboBox">
    <Setter Property="ui:ComboBoxWheel.IsSteppable" Value="True" />
    <Setter Property="ItemsPanel">...</Setter>
<!-- After -->
<ControlTheme x:Key="ComboBoxWithButton" TargetType="ComboBox" BasedOn="{StaticResource {x:Type ComboBox}}">
```

Tests: `ComboBoxWheelTests`.

### Phase 2. Dead code and derived state

**Step 2.1 PanelSide.Position goes. Complexity 2.** The property and the enum `PanelSidePosition` go. `MainWindow.axaml`
stops setting them. The one test that reads it finds the panel by its `x:Name` (`leftPanel`, `rightPanel`).

```csharp
// Before (TabSettingsTests)
window.GetVisualDescendants().OfType<PanelSide>().First(side => side.Position == PanelSidePosition.Right)
// After
window.FindControl<PanelSide>("rightPanel")
```

Tests: `TabSettingsTests`, `PanelSideTests`, `MainWindowLayoutTests`.

**Step 2.2 The panel choices derive from InterfaceState. Complexity 3.** `MainViewModel` keeps no copy. The getter
reads `Interface`, the setter writes it, and a forward of `Interface.PropertyChanged` raises `LeftPanel` and
`RightPanel`. The constructor only assigns fields again.

```csharp
// Before
_leftPanel = PanelChoice.NamedOr(interfaceState.LeftPanel, PanelChoice.Tree);
public PanelChoice LeftPanel { get => _leftPanel; set { if (SetProperty(ref _leftPanel, value) && value != null) Interface.LeftPanel = value.Name; } }
// After
public PanelChoice LeftPanel
{
    get => PanelChoice.NamedOr(Interface.LeftPanel, PanelChoice.Tree);
    set => Interface.LeftPanel = value.Name;
}
```

Tests: `MainViewModelTests`, `PanelSideTests`, `SidePanelTests`.

**Step 2.3 The icon key is a property of the node. Complexity 2.** `TreeNode.RowIconKey` applies the group rule.
`ListTreeIcons.KeyOf(ListTreeRow)` reads it. `KeyOf(TreeNode)` and `ListTreeIconKeyConverter` go.

```xml
<!-- Before (PanelInspector) -->
IconKey="{Binding InspectedNode, Converter={StaticResource ListTreeIconKey}}"
<!-- After -->
IconKey="{Binding InspectedNode.RowIconKey}"
```

Tests: `PanelInspectorHeaderTests`, `IconKeyTests`.

**Step 2.4 TogglesComposable keeps the styles that show. Complexity 2.** No view uses the class-less variant. Both
classes set the slot transparent, so the Level2 fill and the Grey100 empty fill never show. The Grid with the
gap Border and the two column styles become a `StackPanel` with the mask first.

```xml
<!-- Before -->
<Grid ColumnDefinitions="Auto,Auto,Auto">
    <Border Classes="slot visibility" ...>   <!-- Grid.Column 2 by style -->
    <Border Grid.Column="1" Classes="gap" />
    <Border Classes="slot mask" ...>         <!-- Grid.Column 0 by style -->
<!-- After -->
<StackPanel Orientation="Horizontal" Spacing="{DynamicResource SpacingIcons}">
    <Border Classes="slot mask" ...>
    <Border Classes="slot visibility" ...>
```

The `row` class keeps its own size and its own gap (`TreeRowSpacing`). Tests: `RowComposableTests`,
`PanelInspectorHeaderTests`, `ListTreeHoverAndSelectionTests`. Look in the Studio: the eye and the mask of a tree row,
of the inspector title and of a composable row sit where they sat.

**Step 2.5 PanelInspector, one brush binding. Complexity 1.** The two group templates share one style for `IconBrush`.
The `Panel` around the header Grid goes.

```xml
<!-- Before (twice) -->
<Views:ListCardComposable IconBrush="{Binding $parent[Views:PanelInspector].DataContext.InspectedNode, Converter={StaticResource TreeTone}, ConverterParameter=KindSelected}" ... />
<!-- After (once, in UserControl.Styles) -->
<Style Selector="Views|ListCardComposable">
    <Setter Property="IconBrush" Value="{Binding $parent[Views:PanelInspector].DataContext.InspectedNode, Converter={StaticResource TreeTone}, ConverterParameter=KindSelected}" />
</Style>
```

Tests: `PanelInspectorStructureGroupTests`, `ListCardComposableTests`.

**Step 2.6 Two inline tests go. Complexity 1.** `MainWindow.axaml.cs` drops `if (total <= 0) return;`, `IsShare(NaN)`
is false. `RowListTree.axaml.cs` calls `ListTreeRowDrag.ChangesTheSelection(e)` instead of its inline Ctrl or Shift
test.

```csharp
// Before (RowListTree)
if (e.KeyModifiers.HasFlag(KeyModifiers.Control) || e.KeyModifiers.HasFlag(KeyModifiers.Shift))
// After
if (ListTreeRowDrag.ChangesTheSelection(e))
```

Tests: `MainWindowLayoutTests`, `ListTreeMultiSelectionTests`.

### Phase 3. Row and menu themes

**Step 3.1 ListBoxItemCMiX honours RowItem. Complexity 3.** The template binds the Padding and the CornerRadius of the
base theme. The `Panel` and the inner `Border` go, two elements less per row of every list. The surface matrix
(rest band, hover, selected, selected hover, the texts) comes from `RowItem` where `RowItem` has it, so a list row and a
tree row cannot drift. The `Allowed` line of the `8,0,0,0` moves to the setter.

```xml
<!-- Before -->
<Border Name="root" CornerRadius="{DynamicResource CornerRadiusAll}" ...>
    <Panel><Border Padding="8,0,0,0"><ContentPresenter ... /></Border></Panel>
<!-- After -->
<Setter Property="Padding" Value="8,0,0,0" />
<Border Name="root" Padding="{TemplateBinding Padding}" CornerRadius="{TemplateBinding CornerRadius}" ...>
    <ContentPresenter ... />
```

Tests: `ListBoxItemCMiXTests`, `RowItemTests`, `RowLookTests`, `ListRowHeightTests`, `SizeLiteralTests`.
Look in the Studio: the rows of the texture list of a layer, rest, hover and selected.

**Step 3.2 ComboBoxItemCMiX is a RowItem. Complexity 3.** `BasedOn="{StaticResource RowItem}"`, `Padding` through a
TemplateBinding as `ButtonItem` does. The own Height, CornerRadius and `.highlighted` setters go where `RowItem` has them.

```xml
<!-- Before -->
<ControlTheme x:Key="ComboBoxItemCMiX" TargetType="ComboBoxItem">
    <Setter Property="Height" Value="{DynamicResource ControlHeightMD}" />
    <Setter Property="CornerRadius" Value="{DynamicResource CornerRadiusAll}" />
<!-- After -->
<ControlTheme x:Key="ComboBoxItemCMiX" TargetType="ComboBoxItem" BasedOn="{StaticResource RowItem}">
```

Tests: `ComboBoxSearchTests`, `ComboBoxWheelTests`, `RowLookTests`. Look in the Studio: the drop down of a ComboBox of
the inspector, the highlighted row.

**Step 3.3 One menu icon. Complexity 3.** The MenuItem theme sizes the `AppIcon` in `PART_IconPresenter` with `IconSize`.
`ValueMenu.WithIcon` and `PrefabRowMenu.Iconed` become one function in CMiX.UI that only sets `IconKey`. The literal
`14` and the `GetResourceObservable` per icon go. `ValueMenu` sets the icons the first time the menu opens, not when
the editor attaches: today an inspector with 50 editors builds 150 icons for menus that rarely open.

```csharp
// Before (PrefabRowMenu)
row.Icon = new AppIcon { IconKey = icon, Size = _row.TryFindResource("IconSize", out var size) && size is double number ? number : 14 };
// After
row.Icon = new AppIcon { IconKey = icon };
```

```xml
<!-- ContextMenu.axaml -->
<Style Selector="^ /template/ ContentControl#PART_IconPresenter > ui|AppIcon">
    <Setter Property="Size" Value="{DynamicResource IconSize}" />
</Style>
```

Tests: `ContextMenuLookTests`, `MenuLookTests`, `PrefabRowMenuTests`, `RepositoryRowMenuTests`. Look in the Studio:
the right click menu of a value and of a tree row, the icon size.

### Phase 4. Hot paths

**Step 4.1 AppIcon builds the geometry on first use. Complexity 2.** The `Path` and the `Viewbox` are made when the
first geometry key arrives. `Icons` parses each geometry once and keeps the `Geometry`. The three bindings are made
once, with the box.

```csharp
// Before (the constructor, every icon of the app)
_geometryPath = new Path { Width = Icons.GeometryBox, Height = Icons.GeometryBox };
_geometryBox = new Viewbox { Child = _geometryPath };
// After (ShowGeometry)
_geometryBox ??= MakeGeometryBox();
_geometryPath.Data = Icons.GeometryOf(key);
```

Tests: `ChevronTests`, `IconKeyTests`.

**Step 4.2 ListGroupedSearch reads its tokens once per rebuild. Complexity 2.** A private record holds the theme,
`Spacing`, `IconSpacing`, `IconSize`, `ItemIndent` and `CornerRadiusAll`. `RebuildRows` reads it once and passes it to
`HeaderRow`, `ItemRow` and `Row`. The class `header` is added once.

```csharp
// Before (per row, per key press)
if (ThemeResource.Find<ControlTheme>(this, "ContentControlRow") is { } theme) row.Theme = theme;
// After
var look = RowLook.Read(this);
var row = new ContentControl { Content = content, Theme = look.Theme };
```

Tests: `ListGroupedSearchTests`.

**Step 4.3 UniformGridPositioned arranges without a list. Complexity 1.**

```csharp
// Before
var children = VisibleChildren();
// After
var count = 0;
foreach (var child in Children) if (child.IsVisible) count++;
```

Tests: `UniformGridPositionedTests`.

**Step 4.4 SelectionWheel steps on the list it has. Complexity 1.** Skip this step when step 5.3 gets a yes.

```csharp
// Before
return source.Cast<object?>().ToList();
// After
if (source is IList list) return list;
```

Tests: `SelectionWheelTests`.

### Phase 5. Decisions

Each step is a question for the owner. Blender first where the step is a UX decision.

**Step 5.1 One RowContent control. Complexity 5.** Blender draws one row widget for the outliner and for the header of
a properties panel. CMiX builds the row header four times: `PanelInspector` title, `RowComposable`,
`ExpanderIndented` header, `RowListTree`. The press part is computed twice (`RowListTree.PressPartOf`,
`PanelItem.HeaderPartOf`), and `RowComposable` starts a drag on any press, the toggles included. One templated
`RowContent` in `CMiX.UI/Rows` with the parts `PART_Disclosure`, `PART_KindIcon`, `PART_Name`, `PART_Toggles` and one
`PartOf(source)`. The memory rule says the inspector cards are nodes and must look like the tree: one control makes
that a fact, not a discipline.

```xml
<!-- Before (PanelInspector, and three more by hand) -->
<Grid Margin="{DynamicResource RowContentMargin}" ColumnDefinitions="Auto,*,Auto">
    <ui:AppIcon Margin="{DynamicResource RowIconMargin}" IconKey="..." />
    <TextBlock Padding="{DynamicResource RowNamePadding}" Text="..." />
<!-- After -->
<ui:RowContent IconKey="{Binding InspectedNode.RowIconKey}" Text="{Binding InspectedNode.Name}" Classes="inspected" />
```

#### Detail of step 5.1 (2026-11-27)

The owner chose the name `RowContent`: the content of a one line item, the host draws the surface around it. `RowHeaderPart` becomes `RowPart` in the same step, one commit for the rename.

**The control.** `CMiX.UI/Rows/RowContent.cs` is a `TemplatedControl`. Its theme is `CMiX.UI/Themes/Styles/RowContent.axaml`,
included in `CMiXTheme.axaml`. It draws the content of a row and nothing around it: no band, no surface, no indent, no
state. The host keeps those (`RowListTree` keeps `band`, `flash` and `cursorFrame`; `PanelInspector` keeps the tinted
`Border`). The geometry is the one of the tree row: `RowContentMargin`, `IconCellMargin`, `IconSize`, `RowNameBoxPadding`,
`RowNamePadding`, `StackPanelIcons`.

```text
Properties                                   Parts
IconKey      string?   the kind icon         PART_Disclosure  Panel of IconSize that holds a Chevron
IconBrush    IBrush?   its brush             PART_KindIcon    AppIcon
Text         string?   two way               PART_Name        Panel: TextBoxEditable PART_NameBox or TextBlockHighlighted PART_NameText
IsEditable   bool      box or text           PART_Toggles     ContentPresenter of Toggles
HighlightText string?  the search match
CanOpen      bool      shows the chevron
IsOpen       bool      two way, the chevron
Toggles      object?   the content at the right edge
Suffix       object?   the badges after the name
```

```csharp
// One rule for the four rows. A row that can not open has no disclosure and its icon is a part of the empty area.
public RowPart PartOf(object? source)
{
    if (source is not Visual visual)
        return RowPart.Empty;

    if (_toggles != null && VisualContainment.Contains(_toggles, visual))
        return RowPart.Toggle;

    if (CanOpen && _disclosure != null && VisualContainment.Contains(_disclosure, visual))
        return RowPart.Disclosure;

    if (CanOpen && _kindIcon != null && VisualContainment.Contains(_kindIcon, visual))
        return RowPart.KindIcon;

    if (IsOnName(visual))
        return RowPart.Name;

    return RowPart.Empty;
}
```

**The four hosts.**

RowListTree. The `DockPanel` under `band` becomes one `RowContent`. `PressPartOf` and `IconPartOf` go away.

```xml
<!-- Before -->
<DockPanel Margin="{DynamicResource RowContentMargin}">
    <Views:TogglesRow x:Name="toggles" DockPanel.Dock="Right" />
    <Border x:Name="iconsHit" ...><ui:StackPanelIcons><Panel x:Name="chevronCell">...</Panel><ui:AppIcon x:Name="kindIcon" .../></ui:StackPanelIcons></Border>
    <Panel><ui:TextBoxEditable x:Name="nameBox" .../><StackPanel><ui:TextBlockHighlighted x:Name="groupName" .../>...</StackPanel></Panel>
</DockPanel>
<!-- After -->
<ui:RowContent x:Name="header"
    IconKey="{Binding IconKey, RelativeSource=...}" IconBrush="{Binding IconForeground, RelativeSource=...}"
    IsEditable="{Binding Item, Converter={x:Static ObjectConverters.IsNotNull}}"
    Text="{Binding Item.PrefabService.Name.Value, Mode=TwoWay}" HighlightText="{Binding SearchHighlight}"
    CanOpen="{Binding Place.CanToggle, RelativeSource=...}" IsOpen="{Binding IsExpanded}">
    <ui:RowContent.Suffix><Views:BadgesKindCount .../></ui:RowContent.Suffix>
    <ui:RowContent.Toggles><Views:TogglesRow x:Name="toggles" /></ui:RowContent.Toggles>
</ui:RowContent>
```

```csharp
// Before
internal RowPart PressPartOf(object? source) { ... 14 lines and IconPartOf ... }
// After
internal RowPart PressPartOf(object? source) => header.PartOf(source);
```

PanelInspector. The `Grid` in the title bar becomes one `RowContent` with `CanOpen="False"`. The two styles on
`#nameEditor` and `#title` become one style on `ui|RowContent#header`, `Foreground` set once.

RowComposable. The body becomes one `RowContent` with `CanOpen="False"`. The press reads the part, so a press on a toggle
no longer starts a drag. This is the fix the findings table names.

```csharp
// Before
if (sender is Control control && e.GetCurrentPoint(control).Properties.IsLeftButtonPressed)
    DragHandleIsPressed = true;
// After
if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
    DragHandleIsPressed = RowPressRules.DragMoves(header.PartOf(e.Source));
```

PanelItem. `PART_Header` becomes a `RowContent` with `Text="{TemplateBinding Title}"`, `CanOpen="False"` and the two
icon buttons in `Toggles`. The triangle of the card is the toggle of the `Expander`, outside the header, so `PanelItem`
keeps its one line `X < 0` for `Disclosure` and asks the header for the rest. The title gets a hit test surface in the
template, so the `Bounds` test goes away.

```csharp
// Before
private RowPart HeaderPartOf(Visual source, PointerEventArgs e)
{
    if (_toggles != null && VisualContainment.Contains(_toggles, source)) return RowPart.Toggle;
    if (_title != null && new Rect(_title.Bounds.Size).Contains(e.GetPosition(_title))) return RowPart.Name;
    if (_header != null && e.GetPosition(_header).X < 0) return RowPart.Disclosure;
    return RowPart.Empty;
}
// After
private RowPart HeaderPartOf(Visual source, PointerEventArgs e)
{
    if (_header != null && e.GetPosition(_header).X < 0)
        return RowPart.Disclosure;

    return _header?.PartOf(source) ?? RowPart.Empty;
}
```

**What changes on the screen.** The composable row and the card header take the geometry of the tree row: the icon cell
is `IconCellMargin` (5 px each side, was `SpacingIcon`), the name box has `RowNameBoxPadding` (6 px right, was 0), the
card title has `RowNamePadding` (4 px left, was 0). The row of `ListComposable` loses `PaddingControlTight` and takes
`RowContentMargin`. The tree row and the inspector title do not move.

**Commits.** Four, each with the build and the tests green:

1. `Renames RowHeaderPart to RowPart`, then `Adds RowContent with the parts of a row and PartOf` (control, theme, `RowContentTests`: one test per part, `CanOpen`
   false makes the icons empty, the box or the text shows).
2. `Draws the tree row and the inspector title with RowContent` (`RowListTree`, `PanelInspector`; `ListTreePickTests`,
   `ListTreeRowControlsTests`, `ListTreeSizesTests`, `PanelInspectorHeaderTests`, `TogglesComposableTests` adapted).
3. `Draws the composable row and the card header with RowContent` (`RowComposable`, `PanelItem.axaml`, `PanelItem.cs`;
   `RowComposableTests` gets `Press_OnAToggle_DoesNotStartTheDrag`; `PanelItemTests`, `RowLookTests` adapted).
4. `Removes the part finders that RowContent replaced`: not needed, each finder went with its host in 2 and 3.

Built as planned, with two more commits: `Keeps the template parent of the toggles and the icon cell rule in RowContent`
(a presenter takes over the template parent of a control that is not a logical child of the row, so `Toggles` and `Suffix`
are logical children; a two way `TemplateBinding` does not carry a local set back, so `Text` and `IsOpen` bind through
`RelativeSource TemplatedParent`; the whole icon cell is the kind icon, as before) and `Describes RowContent in the README`.
The name box is one read only `TextBoxEditable` for a group, so `TextBoxEditable` got `IsReadOnly` and `TreeNode.Header`
writes the name of the item. Tier 2 after the step: 959 and 1883 tests pass.

Then `SizeLiteralTests` and tier 2 of both UI projects. UI kit entries out of date after the step: `PanelItem`,
`RowComposable`, `RowListTree`, the inspector title. Steps 5.2 and 5.6 build on this control.

**Step 5.2 ListCardComposable on ListPanelItem. Complexity 4.** `ListCardComposable` builds a list of cards from
scratch (ItemsControl, StackPanel, reorder, add button, `HeaderedContentControlCard`). `ListPanelItem` with `PanelItem`
is the card list of CMiX and got `SelectedItem`, `IsSelected` and the press rules in this branch. One card look, or two
on purpose: the owner decides. A yes removes `HeaderedContentControlCard`.

```xml
<!-- Before -->
<ItemsControl ItemsSource="{Binding Items}" ui:ListBoxReorder.Service="..."><DataTemplate><HeaderedContentControl Theme="{StaticResource HeaderedContentControlCard}" Header="{Binding}" ...>
<!-- After -->
<ui:ListPanelItem ItemsSource="{Binding Items}" SelectedItem="{Binding SelectedItem}"><DataTemplate><ui:PanelItem Header="{Binding}" ...>
```

#### Detail of step 5.2 (2026-11-27)

**Blender.** The properties editor stacks one panel widget: a header with the disclosure, the name and the toggles, and a
body that folds. The modifier stack and the material slots use the same panel. CMiX has that panel: `PanelItem` in
`ListPanelItem`, used by `ModifierManager`. The layer and composition cards of the inspector use a second card,
`HeaderedContentControlCard`: a header that is a `RowComposable`, a body that never folds, no selection, no press rules.
Step 5.1 made the header of `PanelItem` a `RowContent`, so the two cards now differ only in the toggles, the editable
name and the folding body.

**Proposal.** The cards of `ListCardComposable` are `PanelItem` cards in a `ListPanelItem`. A variant is a theme: the
Studio theme `PanelItemComposable` puts `TogglesComposable` (mask, eye) in the toggles, makes the name editable and has
no close button. `PanelItem` gets `IconKey` and `IconBrush` for its `RowContent`. `ListPanelItem` gets a plain add
button for a list that adds one kind: `AddCommand` and `AddCommandParameter`, shown instead of the toggle and the popup.
`HeaderedContentControlCard` goes away.

```xml
<!-- Before (ListCardComposable) -->
<ItemsControl ui:ListBoxReorder.Service="{Binding ManagerReorderService}" ItemsSource="{Binding ManagerData.Items}">
    <DataTemplate>
        <HeaderedContentControl Theme="{StaticResource HeaderedContentControlCard}">
            <HeaderedContentControl.Header><Views:RowComposable DragHandleIsPressed="..." IconKey="..." IconBrush="..." /></HeaderedContentControl.Header>
            <Views:SettingsComposable />
<!-- After -->
<ui:ListPanelItem ReorderService="{Binding ManagerReorderService}" ItemsSource="{Binding ManagerData.Items}"
                  SelectedItem="{Binding SelectedItem, Mode=TwoWay}"
                  AddCaption="{Binding $parent[Views:ListCardComposable].AddCaption}"
                  AddCommand="{Binding AddItemCommand}" AddCommandParameter="{Binding $parent[Views:ListCardComposable].ItemType}">
    <DataTemplate>
        <ui:PanelItem Theme="{StaticResource PanelItemComposable}"
                      Title="{Binding PrefabService.Name.Value, Mode=TwoWay}"
                      IconKey="{Binding $parent[Views:ListCardComposable].IconKey}" IconBrush="{Binding $parent[Views:ListCardComposable].IconBrush}"
                      DragHandleIsPressed="{Binding $parent[ItemsControl].DataContext.ManagerReorderService.DragHandleIsPressed, Mode=TwoWay}">
            <Views:SettingsComposable />
```

```xml
<!-- PanelItem.axaml, the default theme: the title stays read only -->
<ui:RowContent Name="PART_Header" IsReadOnly="True" Text="{TemplateBinding Title}">
<!-- After: the icon comes from the item, the theme decides the read only -->
<ui:RowContent Name="PART_Header" IconKey="{TemplateBinding IconKey}" IconBrush="{TemplateBinding IconBrush}" IsReadOnly="True"
               Text="{Binding Title, RelativeSource={RelativeSource TemplatedParent}, Mode=TwoWay}">
```

```xml
<!-- ListPanelItem.axaml: a list that adds one kind has a button, not a popup -->
<Button Grid.Row="1" Command="{Binding AddCommand, ElementName=listPanelItem}" CommandParameter="{Binding AddCommandParameter, ElementName=listPanelItem}"
        Content="{Binding AddCaption, ElementName=listPanelItem}" IsVisible="{Binding AddCommand, ElementName=listPanelItem, Converter={x:Static ObjectConverters.IsNotNull}}" />
<ToggleButton x:Name="addToggle" ... IsVisible="{Binding AddCommand, ElementName=listPanelItem, Converter={x:Static ObjectConverters.IsNull}}" />
```

**What changes on the screen.** A layer card gets the chevron and folds, open by default. A click on its header selects
the layer in the manager, and the card shows the selected look of a modifier card. The surface stays `Grey300`, the one
of `ExpanderItem`. The name is edited in the card as before. A layer has no saved open state: the card opens each time
the inspector shows the group. A saved state is a model change (`Composition` keeps such flags for its sections) and a
decision of its own.

**Commits.** Five, each with the build and the tests green. Complexity 4: a `cmix-step-executor` on Opus per commit, the
main agent checks each one.

1. `Gives PanelItem the kind icon of its row` (`IconKey`, `IconBrush`, the title two way; `PanelItemTests`).
2. `Adds a plain add button to ListPanelItem` (`AddCommand`, `AddCommandParameter`; `ListPanelItemTests`).
3. `Adds the theme PanelItemComposable` (`CMiX.Studio.Avalonia/Themes/Styles/PanelItemComposable.axaml`, `BasedOn` the
   default theme; a test in `ListCardComposableTests`).
4. `Shows the cards of ListCardComposable with ListPanelItem` (`ListCardComposable.axaml`; `ListCardComposableTests`,
   `PanelInspectorStructureGroupTests` adapted; `RowComposable` stays for `ListComposable`).
5. `Removes HeaderedContentControlCard` (the theme, its include, `HeaderedContentControlCardTests`).

Then `SizeLiteralTests` and tier 2 of both UI projects. UI kit entries out of date after the step: `HeaderedContentControlCard`
(removed), `PanelItem`, `ListCardComposable`.

Built as planned. Two things to know: `ListPanelItem` got the event `CardPrepared`, and `ListCardComposable` attaches the
row menu to each card with it, so the right click menu now covers the whole card and not only its header. The shared
index of the checkout put the two `git rm` of commit 5 into the commit `3d3a817b5` of another session: that commit removes
the theme file while `CMiXTheme.axaml` still includes it, so it does not build on its own; `9da8da83f` completes it. A
rewrite of the two commits is the decision of the owner. Tier 2 after the step: 980 and 1888 tests pass.

**Step 5.3 The picker of PanelSide is a ComboBox. Complexity 4.** Blender picks the editor of an area with one drop
down. `PanelSide` builds a ToggleButton, a Popup, a `ListItemPicker` and a `PickCommand`, and `SelectionWheel` exists
only for it. A `ComboBox` with an icon theme gives the drop down, the wheel (`ComboBoxWheel`), the keyboard and the
close. `SelectionWheel` and its tests go.

```xml
<!-- Before -->
<ToggleButton x:Name="pickToggle" .../><Popup ...><ui:ListItemPicker ... /></Popup>
<!-- After -->
<ComboBox Theme="{StaticResource ComboBoxIcon}" ItemsSource="{Binding PanelChoices}" SelectedItem="{Binding Choice}" />
```

#### Detail of step 5.3 (2026-11-27)

**Blender.** The header of an area has one drop down with the icon of the editor. A click opens the list of the editors,
each with its icon and its name, a pick changes the area. Ctrl and the wheel over the header step through the editors.
`PanelSide` does the same with four parts of its own: a `ToggleButton` (icon and chevron), a `Popup` with a
`DropdownFrame` and a `ListItemPicker`, a `PickCommand` that the rows run, and `SelectionWheel`, an attached behaviour
that exists only for this button. A `ComboBox` of CMiX has all of it: the toggle, the chevron, the popup with the
`DropdownFrame`, the rows (`ComboBoxItemCMiX`, a `RowItem`), the keyboard, the close on a pick and the Ctrl wheel
(`ComboBoxWheel`, on in the default theme).

**Proposal.** A theme `ComboBoxIcon` in `CMiX.UI/Themes/Styles/ComboBox.axaml`, `BasedOn` the default theme: the closed
box shows the icon of the selected item and the chevron, `ControlHeightMD` high with `PaddingControlTight`; the popup has
no width bound, so it is as wide as its widest row. `PanelSide` uses it with an item template of icon and name.
`PickCommand`, `OnPicked` and `SelectionWheel` go away.

```xml
<!-- Before (PanelSide) -->
<ToggleButton Name="pickerToggle" ... ui:SelectionWheel.ItemsSource="{Binding Choices, ElementName=panelSide}"
              ui:SelectionWheel.SelectedItem="{Binding Choice, ElementName=panelSide, Mode=TwoWay}">
    <StackPanel ...><ui:AppIcon IconKey="{Binding Choice.IconKey, ElementName=panelSide}" ... /><ui:Chevron ... /></StackPanel>
</ToggleButton>
<Popup Name="pickerPopup" ui:TogglePopup.Toggle="{Binding ElementName=pickerToggle}" ...>
    <ui:DropdownFrame><ui:ListItemPicker Name="pickerList" IconPath="IconKey" ItemCommand="{Binding PickCommand, ElementName=panelSide}" ItemsSource="..." Picked="OnPicked" TextPath="Name" /></ui:DropdownFrame>
</Popup>
<!-- After -->
<ComboBox Name="picker" Theme="{StaticResource ComboBoxIcon}" DockPanel.Dock="Left"
          ItemsSource="{Binding Choices, ElementName=panelSide}" SelectedItem="{Binding Choice, ElementName=panelSide, Mode=TwoWay}"
          ToolTip.Tip="{Binding Choice.Name, ElementName=panelSide}">
    <ComboBox.SelectionBoxItemTemplate>
        <DataTemplate DataType="StudioViewModels:PanelChoice"><ui:AppIcon IconKey="{Binding IconKey}" Size="{DynamicResource IconSize}" /></DataTemplate>
    </ComboBox.SelectionBoxItemTemplate>
    <ComboBox.ItemTemplate>
        <DataTemplate DataType="StudioViewModels:PanelChoice">
            <StackPanel Orientation="Horizontal" Spacing="{DynamicResource SpacingIcon}">
                <ui:AppIcon IconKey="{Binding IconKey}" Size="{DynamicResource IconSize}" /><TextBlock Text="{Binding Name}" />
            </StackPanel>
        </DataTemplate>
    </ComboBox.ItemTemplate>
</ComboBox>
```

```csharp
// Before (PanelSide.axaml.cs)
public ICommand PickCommand { get; }
public PanelSide() { PickCommand = new RelayCommand<PanelChoice>(choice => Choice = choice); InitializeComponent(); }
private void OnPicked(object? sender, EventArgs e) => pickerToggle.IsChecked = false;
// After
public PanelSide() => InitializeComponent();
```

**What changes on the screen.** The picker has the surface of a ComboBox (`StateIdleBrush`) instead of the one of a
ToggleButton, and the icon sits `PaddingControlTight` from three sides. The rows of the list are `ComboBoxItemCMiX`
rows instead of `ButtonItem` rows: the same `RowItem` look, the highlight follows the keyboard and the pointer as in every
drop down. The list is as wide as its widest name. New: Up and Down on the focused closed picker change the panel at
once, as in every ComboBox. The Ctrl wheel, the tooltip, the chevron turn and the close on a pick stay.

**Commits.** Three, each with the build and the tests green. Complexity 4: a `cmix-step-executor` on Opus per commit.

1. `Adds the theme ComboBoxIcon` (`ComboBox.axaml`; `ComboBoxIconTests` in CMiX.UI.Tests: the box shows the icon of the
   selected item and no text, it is `ControlHeightMD` high, the popup is wider than the box when a row is).
2. `Picks the choice of PanelSide with a ComboBox` (`PanelSide.axaml`, `PanelSide.axaml.cs`; the tests that know
   `pickerToggle`, `pickerPopup`, `pickerList` and `PickCommand` get the ComboBox named `picker`: `SidePanelTests`,
   `PanelSideTests`, `PanelFocusCycleTests`, `PanelFocusLineTests`, `MainWindowLayoutTests`, `TextBoxSearchTreeTests`).
3. `Removes SelectionWheel` (`CMiX.UI/Controls/Parts/SelectionWheel.cs`, `SelectionWheelTests`; `ListItemPicker` stays,
   `ListSearchableItemPicker` uses it).

Then `SizeLiteralTests` and tier 2 of both UI projects.

Built as planned. One change on the way: the icon of the picker sits `IconCellMargin` (5) from three sides, not
`PaddingControlTight`, so the picker keeps the look of the old button; `ComboBoxIcon` has that padding. The focus test of
the panel cycle now says what it checks: a click on the picker gives its panel the focus, and the ComboBox does that as
the old button did. Tier 2 after the step: 1001 UI tests pass; 1887 of 1888 Studio tests pass, the one failure is
`ScrollBarLookTests` for the inspector, which another session broke on purpose with `bcf643a69 Hides the scroll bar of
the inspector`.

**Step 5.4 ComboBoxWheel without the Handled flip. Complexity 3.** The tunnel handler sets `Handled`, the bubble
handler resets it through the `HeldWheel` state. Every handler between sees a false value. A `ComboBoxCMiX` subclass
overrides `OnPointerWheelChanged` and does not call the base on a plain wheel. Cost: the XAML of CMiX uses
`ComboBox` in many views, so the subclass needs `StyleKeyOverride` and the theme keys stay. The owner weighs the
subclass against the flip.

```csharp
// Before
e.Handled = true;   // tunnel
e.Handled = false;  // bubble, through HeldWheel
// After
protected override void OnPointerWheelChanged(PointerWheelEventArgs e) { if (WheelStepRules.IsStep(e)) Step(e); }
```

#### Detail of step 5.4 (2026-11-27)

**The problem.** The ComboBox of Avalonia changes its selection on a plain wheel when it has the focus. CMiX wants the
panel around to scroll instead, and Ctrl with the wheel to step the selection. `ComboBoxWheel` gets that with two
handlers on every ComboBox (the default theme sets `ui:ComboBoxWheel.IsSteppable`): the tunnel handler marks the event
handled, so the ComboBox does nothing, and the bubble handler clears the mark through the `HeldWheel` state, so the
ScrollViewer around scrolls. Every control between the two sees a handled event, and the mark and the clear must stay in
step. A subclass does the same in one method: the ComboBox decides for itself.

**Proposal.** `ComboBoxCMiX : ComboBox` in `CMiX.UI/Controls/ComboBoxCMiX.cs`, next to `ListBoxCMiX`, with
`StyleKeyOverride => typeof(ComboBox)` as `ToggleButtonCMiX` does, so every theme stays (`ComboBoxIcon`,
`ComboBoxWithButton`, the default). The nine `<ComboBox` of four XAML files become `<ui:ComboBoxCMiX`
(`ComboBoxCaptioned.axaml`, `ComboBoxPath.axaml`, `SelectorPrefab.axaml`, `PanelSide.axaml`). `ComboBoxWheel`, the theme
setter and `ComboBoxWheelTests` go; the six tests move to `ComboBoxCMiXTests` on the new class. A scan test keeps the
views on the subclass.

```csharp
// Before (ComboBoxWheel, two static handlers and the HeldWheel state)
private static void OnTunnel(object? sender, PointerWheelEventArgs e)
{
    ...
    e.Handled = true;
    if (!WheelStepRules.IsStep(e)) { comboBox.SetValue(HeldWheelProperty, e); return; }
    ...
}
private static void OnBubble(object? sender, PointerWheelEventArgs e)
{
    ...
    comboBox.ClearValue(HeldWheelProperty);
    e.Handled = false;
}
// After (ComboBoxCMiX)
// Ctrl and the wheel over the closed box step the selection by one item. A plain wheel goes on to the panel around.
protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
{
    if (IsDropDownOpen)
    {
        base.OnPointerWheelChanged(e);
        return;
    }

    if (!WheelStepRules.IsStep(e))
        return;

    e.Handled = true;
    if (ItemCount > 0)
        SelectedIndex = WheelStepRules.Next(SelectedIndex, ItemCount, e.Delta.Y);
}
```

```xml
<!-- Before (four views, nine tags) -->
<ComboBox Name="picker" Theme="{StaticResource ComboBoxIcon}" ... />
<!-- After -->
<ui:ComboBoxCMiX Name="picker" Theme="{StaticResource ComboBoxIcon}" ... />
```

**What changes on the screen.** Nothing. The wheel does what it does today: Ctrl steps, plain scrolls the panel, an open
list keeps the behaviour of Avalonia.

**Commits.** Two, each with the build and the tests green. Complexity 3: a `cmix-step-executor` on Opus per commit.

1. `Adds ComboBoxCMiX and steps its selection with Ctrl and the wheel` (the class; the nine XAML tags; the type of the
   inner box of `ComboBoxCaptioned` and `ComboBoxPath` where the code names it; `ComboBoxCMiXTests` in CMiX.UI.Tests with
   the six wheel tests on the new class, and `Scan_EveryComboBoxOfTheViews_IsAComboBoxCMiX` that reads the .axaml files
   of CMiX.UI and CMiX.Studio.Avalonia and fails on a `<ComboBox ` tag). `ComboBoxWheel` still runs in this commit: its
   tunnel handler marks the event, so the subclass is not called twice.
2. `Removes ComboBoxWheel` (the class, the setter `ui:ComboBoxWheel.IsSteppable` of the default theme, `ComboBoxWheelTests`).

Then `SizeLiteralTests` and tier 2 of both UI projects.

Built as planned. Before it, the owner saw that the picker of 5.3 had lost the look of the old button: `4b259a5c0` gives
`ComboBoxIcon` the toggle theme `ComboBoxIconToggle` (the corner `CornerRadiusAll` closed and open), opens its list at
the left edge one pixel up (`BottomEdgeAlignedLeft`, offset -1) and puts the chevron `SpacingSM` after the icon. Tier 2
after the step: 1017 UI tests pass; 1893 of 1895 Studio tests pass, the two failures belong to other sessions
(`ScrollBarLookTests` of the inspector after `bcf643a69`, `AddPanelHoverTests` after `49051bd17`).

**Step 5.5 The host scrolls. Complexity 3.** `Composition`, `TabLayerPostFX`, `TabLayerCamera`, `TabLayerEntity` and
`TabLayerLight` carry their own `ScrollViewer`. `PanelInspector` undoes it with the `.hosted > ScrollViewer` styles,
and every new host must copy them. A view has no ScrollViewer. `PanelMainTabs` and `PanelSide` wrap the view once.

```xml
<!-- Before (TabLayerPostFX) -->
<ScrollViewer Theme="{StaticResource ScrollViewerOverlayKeepOffset}"><StackPanel>...</StackPanel></ScrollViewer>
<!-- After -->
<StackPanel>...</StackPanel>
```

#### Detail of step 5.5 (2026-11-27)

**The problem, in plain words.** Five views bring their own scroll bar: `Composition`, `TabLayerEntity`, `TabLayerCamera`,
`TabLayerLight` and `TabLayerPostFX`. Each starts with `<ScrollViewer Theme="{StaticResource ScrollViewerOverlayKeepOffset}">`.
The inspector shows these views inside its own scroll bar. Two scroll bars in one another do not work, so the inspector
switches the inner one off with two styles on the class `hosted`, and every view it hosts carries `Classes="hosted"`.
A new host has to know and copy that trick.

**The rule after the step.** A view does not scroll. The box that shows it scrolls, once. Blender does the same: a
panel region scrolls, the panels in it do not. Three boxes show the five views:

- `PanelInspector` already has its scroll bar (`scroller`). Its two `hosted` styles and the five `Classes="hosted"` go.
- `TabComposition` shows `Composition` in the Composition tab. It gets one `ScrollViewer` around the view.
- `Layer` shows the four layer tabs in a `TabControl` with the theme `TabControlVertical`. The theme is used only there,
  so the theme gets one `ScrollViewer` around the content of the selected tab. One scroll bar serves the four tabs.

```xml
<!-- Before (each of the five views) -->
<ScrollViewer Theme="{StaticResource ScrollViewerOverlayKeepOffset}">
    <StackPanel Spacing="{DynamicResource SpacingItem}">...</StackPanel>
</ScrollViewer>
<!-- After -->
<StackPanel Spacing="{DynamicResource SpacingItem}">...</StackPanel>
```

```xml
<!-- Before (PanelInspector) -->
<Style Selector=".hosted > ScrollViewer"><Setter Property="VerticalScrollBarVisibility" Value="Disabled" /></Style>
...
<Views:TabLayerPostFX Classes="hosted" />
<!-- After -->
<Views:TabLayerPostFX />
```

```xml
<!-- TabComposition, after -->
<ScrollViewer Theme="{StaticResource ScrollViewerOverlayKeepOffset}">
    <Views:Composition DataContext="{Binding Project.CompositionManager.SelectedItem}" />
</ScrollViewer>
<!-- TabControlVertical, after: the content of the selected tab scrolls -->
<ScrollViewer Theme="{StaticResource ScrollViewerOverlayKeepOffset}">
    <ContentPresenter Name="PART_SelectedContentHost" ... />
</ScrollViewer>
```

**What changes on the screen.** Nothing that the eye sees. The scroll bars sit where they sat: at the right of the
inspector, at the right of the composition editor, at the right of the content of a layer tab. A layer tab keeps its
scroll position when the tab changes only as far as the one bar does: the four tabs share one offset now, the theme
`KeepOffset` keeps it. If that bothers, the offset can go back to zero on a tab change in a later step.

**Commits.** One, with the build and the tests green. Complexity 3: a `cmix-step-executor` on Opus.

1. `Moves the scroll of the tab views into their hosts`: the five views lose their `ScrollViewer`; `PanelInspector` loses
   the two `hosted` styles and the five classes; `TabComposition` and the theme `TabControlVertical` (`CMiX.UI/Themes/Styles/Tab.axaml`)
   get one `ScrollViewer` each. `ScrollBarLookTests` shows the hosts instead of the views for `Composition`, `LayerPostFX`
   and `LayerLight` (the `Inspector` case is failing since `bcf643a69` of another session, it stays as it is). The tests
   that show one of the five views in a small window get the room they need or the host.

Then `SizeLiteralTests` and tier 2 of both UI projects.

Built as planned. `PanelInspectorTabTests.HostedView_Show_DoesNotScrollOnItsOwn` now checks that a view has no
ScrollViewer of its own and that its nearest one is the `scroller` of the inspector. Tier 2 after the step: 1045 UI
tests pass; 1901 of 1902 Studio tests pass, the one failure is `ScrollBarLookTests` of the inspector after `bcf643a69`
of another session.

**Step 5.6 TextBoxSearch uses an inner part. Complexity 3.** The icon lies over the text with `Padding="28,0,6,0"` and
`Margin="8,0,0,0"`, and the code behind holds the same numbers. The CMiX TextBox theme gets `InnerLeftContent` and
`InnerRightContent` presenters. A `TextBoxSearchField` theme with semantic brushes replaces the `#PART_Search` styles
and the `ButtonIcon.quiet:pressed` override. Two `Allowed` lines go.

```xml
<!-- Before -->
<TextBox Padding="28,0,6,0" .../><ui:AppIcon Margin="8,0,0,0" IconKey="Search" />
<!-- After -->
<TextBox Theme="{StaticResource TextBoxSearchField}"><TextBox.InnerLeftContent><ui:AppIcon IconKey="Search" /></TextBox.InnerLeftContent></TextBox>
```

#### Detail of step 5.6 (2026-11-27)

**The problem, in plain words.** The search field is a text box with a magnifier drawn over it. The box keeps room for
the magnifier with the padding `28,0,6,0`, the magnifier sits at `8,0,0,0`, and the code behind holds the same numbers
again to make room for the clear button (`28,0,28,0`). Three places must agree on the numbers, and two lines of
`SizeLiteralTests.Allowed` excuse them. A TextBox of Avalonia has two slots for exactly this: `InnerLeftContent` and
`InnerRightContent`. The CMiX theme of the TextBox does not show them yet.

**Proposal.** The default TextBox theme (`CMiX.UI/Themes/Styles/TextBox.axaml`) shows the two slots: a `ContentPresenter`
`PART_InnerLeft` docked left and `PART_InnerRight` docked right, each with the margin `IconCellMargin`, the text
between them. An empty slot takes no room, so no other TextBox changes. A theme `TextBoxSearchField`, `BasedOn` the
default, carries the look of the search field (the fill `Grey200`, the outline `Grey500`, brighter under the pointer and
with the focus, the dark fill with the focus) that the `#PART_Search` styles hold today. `TextBoxSearch` puts the
magnifier in the left slot and the clear button in the right slot, and holds no number.

```xml
<!-- Before (TextBoxSearch.axaml) -->
<Panel x:Name="PART_Panel">
    <TextBox x:Name="PART_Search" Height="{DynamicResource ControlHeightMD}" Padding="28,0,6,0" ... />
    <ui:AppIcon x:Name="PART_SearchIcon" Margin="8,0,0,0" HorizontalAlignment="Left" IconKey="Search" IsHitTestVisible="False" ... />
</Panel>
<!-- After -->
<TextBox x:Name="PART_Search" Theme="{StaticResource TextBoxSearchField}" ...>
    <TextBox.InnerLeftContent>
        <ui:AppIcon x:Name="PART_SearchIcon" IconKey="Search" IsHitTestVisible="False" Size="{DynamicResource IconSize}" />
    </TextBox.InnerLeftContent>
</TextBox>
```

```csharp
// Before (TextBoxSearch.axaml.cs)
private static readonly Thickness TextPadding = new(28, 0, 6, 0);
private static readonly Thickness TextPaddingWithClear = new(28, 0, 28, 0);
...
PART_Search.Padding = ShowsClear ? TextPaddingWithClear : TextPadding;
if (ShowsClear && clear == null) clear = CreateClear();
...
PART_Panel.Children.Add(button);
// After: the slot keeps its width while the button hides, so the text does not move
if (ShowsClear && clear == null)
{
    clear = CreateClear();
    PART_Search.InnerRightContent = clear;
}
```

```xml
<!-- TextBox.axaml, the default theme, inside Border#border -->
<DockPanel>
    <ContentPresenter Name="PART_InnerLeft" Content="{TemplateBinding InnerLeftContent}" DockPanel.Dock="Left"
                      Margin="{DynamicResource IconCellMargin}" VerticalAlignment="Center" />
    <ContentPresenter Name="PART_InnerRight" Content="{TemplateBinding InnerRightContent}" DockPanel.Dock="Right"
                      Margin="{DynamicResource IconCellMargin}" VerticalAlignment="Center" />
    <ScrollViewer Name="PART_ScrollViewer" ... />
</DockPanel>
```

The clear button sits in a `Panel` of `ControlHeightXS` by `ControlHeightXS` that stays while the button hides, so the
text keeps its end. The style `ui|ButtonIcon.quiet:pressed` stays in `TextBoxSearch.axaml`: it is about the button, and a
ControlTheme cannot reach the content of a slot. The two `Allowed` lines go.

**What changes on the screen.** The magnifier moves 2 px to the left (from 8 to 6 from the edge of the field). The text
starts where it starts today (29) and ends where it ends with the clear button (28 before the edge); without the clear
button it ends 1 px nearer the edge. The colours of the field do not change. The plan line "semantic brushes" is not in
this step: the greys stay the greys, a name for them is a decision of its own.

**Commits.** Two, each with the build and the tests green. Complexity 3: a `cmix-step-executor` on Opus per commit.

1. `Shows the inner content of a TextBox in its theme` (the two presenters in the default template of TextBox.axaml;
   `TextBoxInnerContentTests` in CMiX.UI.Tests: an empty slot takes no room, a left content sits `IconCellMargin` from the
   border and the text starts after it, a right content keeps the text before it).
2. `Puts the magnifier and the clear button of TextBoxSearch in the slots of the field` (the theme `TextBoxSearchField`,
   `TextBoxSearch.axaml` and `.axaml.cs`; `TextBoxSearchTests` and `TextBoxSearchTreeTests` adapted, the two
   `SizeLiteralTests.Allowed` lines removed).

Then `SizeLiteralTests` and tier 2 of both UI projects.

**Decision on 5.6 (2026-11-27): skipped.** The owner keeps the search field as it is: the magnifier does not move, and
the three numbers stay in `TextBoxSearch` with their two `Allowed` lines.

**Step 5.7 ListPrefabSlot, one gap. Complexity 2.** The swap toggle and two buttons carry `1` px margins because the
Popup is a direct child of the `DockPanelPositioned`. The toggle and its Popup go into one `Panel`, as `ButtonPopup`
does, and the row sets `HorizontalSpacing`. Two `Allowed` lines go.

```xml
<!-- Before -->
<ToggleButton x:Name="swapToggle" Margin="0,0,1,0" .../><Popup ui:TogglePopup.Toggle="swapToggle" .../>
<!-- After -->
<Panel DockPanel.Dock="Left"><ToggleButton x:Name="swapToggle" .../><Popup .../></Panel>
```

#### Detail of step 5.7 (2026-11-27)

**The problem, in plain words.** The toolbar of a slot list (swap, add, duplicate, move up, move down, remove) is a
`DockPanelPositioned`: it joins the corners of its children into one bar. The buttons sit 1 px apart. The gap is not set
once on the row, it is spread over three margins (`Margin="1,0"` on the add box and on move up, `Margin="0,0,1,0"` on
move down), because the Popup of the swap toggle is a child of the row too: a `HorizontalSpacing` of the row would add a
gap next to that Popup, which has no size. Two lines of `SizeLiteralTests.Allowed` excuse the margins.

**Proposal.** The swap toggle and its Popup go into one `Panel`, as `ButtonPopup` does. Then the row has one
`HorizontalSpacing="{DynamicResource SpacingItem}"` and no child has a margin. The `Panel` takes the position of the
first child, and the toggle inside it binds to that position, as the toggle of `ButtonPopup` does, so its corners stay.

```xml
<!-- Before -->
<ui:DockPanelPositioned>
    <ui:ButtonIcon x:Name="moveDownButton" Margin="0,0,1,0" ... />
    <ui:ButtonIcon x:Name="moveUpButton" Margin="1,0" ... />
    ...
    <ToggleButton x:Name="swapToggle" ... DockPanel.Dock="Left" />
    <Popup ui:TogglePopup.Toggle="{Binding ElementName=swapToggle}" ...>...</Popup>
    <ContentControl Margin="1,0" Content="{Binding AddContent, ElementName=listPrefabSlot}" DockPanel.Dock="Left" />
</ui:DockPanelPositioned>
<!-- After -->
<ui:DockPanelPositioned HorizontalSpacing="{DynamicResource SpacingItem}">
    <ui:ButtonIcon x:Name="moveDownButton" ... />
    <ui:ButtonIcon x:Name="moveUpButton" ... />
    ...
    <Panel x:Name="swapHost" DockPanel.Dock="Left">
        <ToggleButton x:Name="swapToggle" ui:PositionedControl.Position="{Binding (ui:PositionedControl.Position), ElementName=swapHost}" ... />
        <Popup ui:TogglePopup.Toggle="{Binding ElementName=swapToggle}" ...>...</Popup>
    </Panel>
    <ContentControl Content="{Binding AddContent, ElementName=listPrefabSlot}" DockPanel.Dock="Left" />
</ui:DockPanelPositioned>
```

**What changes on the screen.** Nothing. The six parts of the bar stay 1 px apart, the test
`DuplicateButtonTests.Show_TheButtonsOfASlot_ReadSwapAddDuplicateMoveUpMoveDownRemove` measures every gap, and the swap
list still opens at the left edge of the toggle. The two `Allowed` lines go.

**Commits.** One, with the build and the tests green. Complexity 2: a `cmix-step-executor` on Opus.

1. `Sets the gap of the slot toolbar once on its row` (`ListPrefabSlot.axaml`; the two `Allowed` lines of
   `SizeLiteralTests`; `DuplicateButtonTests`, `ListPrefabSlotSwapToggleTests` and `ListPrefabSlotItemButtonsTests` must
   pass as they are; one new test in `DuplicateButtonTests` or the swap tests: the swap toggle has the position of the
   first child of the bar).

Then `SizeLiteralTests` and tier 2 of both UI projects.

Built as planned, nothing moved: the gap test, the popup test and the button tests pass as they were. Tier 2 after the
step: 1069 UI tests pass; 1903 of 1904 Studio tests pass, the one failure is `ScrollBarLookTests` of the inspector after
`bcf643a69` of another session.

**Step 5.8 Gap tokens for a part that hides. Complexity 3.** Seven `Allowed` lines are scale values written as a
margin (`0,0,8,0`, `8,0,0,0`, `12,0,0,0`, `4,0,0,0`, `24`). Six Thickness tokens (`GapStartSM`, `GapStartMD`, `GapStartLG`,
`GapStartControl`, `GapEndMD`, `GapEndControl`), pinned to the doubles in `GeometryTokenTests`. The `Allowed` list is again a list of true exceptions.

```xml
<!-- Before (ToolTip) -->
<Setter Property="Margin" Value="12,0,0,0" />
<!-- After -->
<Setter Property="Margin" Value="{DynamicResource GapStartLG}" />
```

#### Detail of step 5.8 (2026-11-27)

**The problem, in plain words.** `SizeLiteralTests.Allowed` is the list of numbers that may stay in a `Margin` or a
`Padding` of a view. It should hold true exceptions only: a drawn cursor, a shadow, a thumb that is larger than its
track. Nine of its lines are not exceptions: they are steps of the spacing scale written as a margin on one side,
because the part hides and takes its gap with it (a shortcut, an arrow, a conflict mark), or because a column keeps its
share, or because a button lies over the end of a value. The rule of the project allows such a margin, but from a
token. The tokens do not exist yet, so the numbers stay in the views and the list grows.

**Proposal.** Six `Thickness` tokens in `Geometry.axaml`, each pinned to a step of the spacing scale or to
`ControlHeightMD` in `GeometryTokenTests`, and the nine lines leave the `Allowed` list. `Gap` is the room a part takes
with it, `Start` and `End` say the side, the size says the step. A name says the step, not the site: one token serves
every site with the same value, as `SpacingMD` does. A `Top` or a `Bottom` gap comes when the first site needs it. The
24 is not a step of the scale: it is the width of a part that lies there, so its name is `Control`.

```text
Token             Value       Pinned to        Where
GapStartSM        4,0,0,0     SpacingSM        SettingsShortcut: the conflict mark
GapStartMD        8,0,0,0     SpacingMD        ContextMenu: the arrow of a row; ListBoxItemCMiX: the text of a row
GapStartLG        12,0,0,0    SpacingLG        ToolTip: the shortcut
GapStartControl   24,0,0,0    ControlHeightMD  ContextMenu: the shortcut of a row; DragValue: the button over the start
GapEndMD          0,0,8,0     SpacingMD        ContentCaptioned: the caption column; ContextMenu: after the icon cell
GapEndControl     0,0,24,0    ControlHeightMD  DragValue: the button that lies over the end of the value
```

```xml
<!-- Before (ToolTip.axaml) -->
<TextBlock Grid.Column="1" Margin="12,0,0,0" ... />
<!-- After -->
<TextBlock Grid.Column="1" Margin="{DynamicResource GapStartLG}" ... />
```

```xml
<!-- Before (DragValue.axaml) -->
<Setter Property="Padding" Value="24, 0, 0, 0" />
<!-- After -->
<Setter Property="Padding" Value="{DynamicResource GapStartControl}" />
```

```csharp
// GeometryTokenTests, after
[AvaloniaFact]
public void Gaps_EachToken_IsAStepOfTheSpacingScaleOrAControlHeight()
{
    Assert.Equal(new Thickness(Size("SpacingSM"), 0, 0, 0), Space("GapStartSM"));
    ...
    Assert.Equal(new Thickness(0, 0, Size("ControlHeightMD"), 0), Space("GapEndControl"));
}
```

**What changes on the screen.** Nothing: every token has the number it replaces. The tooltip keeps 12 before its
shortcut and the menu row 24 before its shortcut, as today; one gap for both is a decision of its own.

**Commits.** One, with the build and the tests green. Complexity 3: a `cmix-step-executor` on Opus.

1. `Names the gaps of the parts that hide as tokens` (`Geometry.axaml`, six tokens; the nine sites in `SettingsShortcut.axaml`,
   `ContentCaptioned.axaml`, `ContextMenu.axaml`, `ToolTip.axaml`, `ListBox.axaml`, `DragValue.axaml`; the nine
   `Allowed` lines; `GeometryTokenTests`; the look tests of the menu, the tooltip, the rows and the drag value pass as they
   are).

Then `SizeLiteralTests` and tier 2 of both UI projects.

**Step 5.9 The interface settings save on close. Complexity 3.** Each change reads, parses, serialises and writes
the settings file on the UI thread, the splitter on every move of the pointer. `StudioSettingsFile` keeps `Current`,
the last settings read or saved. `InterfaceState` changes `Current` in memory. The window writes the file once when it
closes, and the crash handler writes it with the emergency project.

```csharp
// Before (InterfaceState.Save)
var settings = file.Load(); change(settings.Interface); file.Save(settings);
// After
change(file.Current.Interface);
```

#### Detail of step 5.9 (2026-11-27, save on close)

**The problem, in plain words.** Every change of an interface setting (a side panel, the key hints, the splitter)
reads the settings file from the disk, parses it, changes one value, serialises it and writes it back, all on the UI
thread. The splitter writes `LeftColumnShare` on every move of the pointer, so a drag is tens of disk writes a second
while the window lays out. The Settings panel reads the file three more times per click. And a save of the connection
reads the file to keep the interface part: a change of the interface that is not yet on the disk is lost at that
moment.

**Practice.** Blender saves the preferences on quit (Auto-Save Preferences, on by default) and the layout only on Save
Startup File. Chrome keeps the preferences in memory and flushes them on exit. VS Code and Bitwig save the window state
on close. The four interface settings are layout and view state, so they save on close. The Redis connection is a
preference with a user action and an error to show: it keeps its save at once.

**Design.** `StudioSettingsFile` keeps `Current`, the last settings read or saved. `InterfaceState` changes
`Current.Interface` in memory and touches no disk. `MainWindow` writes the file once on `Closed`: the cross button,
Alt+F4 and the Quit row all end there. The crash handler of `App` writes it next to the emergency project, so a crash
loses no layout. `SaveCurrent` is the new verb; the candidates were `SaveCurrent`, `Flush` and `Write`. It says what
it writes.

```csharp
// StudioSettingsFile, after
// The last settings read or saved. The first call reads the disk.
public StudioSettings Current => current ??= Load();

public StudioSettings Load() => current = JsonSettingsFile.Load<StudioSettings>(FilePath);

public void Save(StudioSettings settings) { current = settings; JsonSettingsFile.Save(FilePath, settings); }

// A disk that refuses the write loses the change, the Studio closes in every case.
public void SaveCurrent();
```

```csharp
// Before (InterfaceState)
private void Save(Action<InterfaceSettings> change)
{
    if (loading || file == null) return;
    var settings = file.Load();
    settings.Interface ??= new InterfaceSettings();
    change(settings.Interface);
    try { file.Save(settings); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
}
// After
private void Change(Action<InterfaceSettings> change)
{
    if (file == null) return;
    file.Current.Interface ??= new InterfaceSettings();
    change(file.Current.Interface);
}
```

The `loading` flag goes: a change during `Load` writes the value that was just read.

```csharp
// MainWindow, after
public MainWindow(PanelFocusCycle panelFocus, StatusNotice notifications, StudioSettingsFile settingsFile) : this()
{
    ...
    Closed += (_, _) => settingsFile.SaveCurrent();
}
```

```csharp
// Before (SettingsSyncViewModel, three places)
var saved = _file.Load();
// After
var saved = _file.Current;
```

`App.axaml.cs` reads `Current` for the first start of the peer and keeps the file in `_crashSaveSettings` next to
`_crashSaveProject`; `EmergencySave` calls `SaveCurrent` after the project. `Connect` writes the interface part from
`Current`, so a side panel picked before the connect stays.

**What changes on the screen.** Nothing to see. The splitter drag no longer writes the disk. The file changes once,
when the Studio closes. A connection saved right after a change of a side panel keeps that change.

**The cost.** A kill of the process (Task Manager, power off) loses the layout changes of that run. Blender accepts
the same.

**Tests.** `StudioSettingsFileTests`: `Current_BeforeAnyLoad_ReadsTheDisk`, `Save_Called_MakesTheSettingsCurrent`,
`SaveCurrent_AfterAChangeOfCurrent_WritesTheDisk`. `SettingsSyncViewModelTests`:
`Connect_AfterAChangeOfTheInterface_KeepsTheChange`. `MainWindowLayoutTests`: `Close_TheWindow_WritesTheInterfaceSettings`.
The tests that read the disk after a change of `InterfaceState` call `file.SaveCurrent()` first, or read
`file.Current`: `InterfaceStateTests`, `MainViewModelTests`, `MainWindowLayoutTests`, `TreeKeyHintStripTests`.

**Commits.** Two, with the build and the tests green. Complexity 3: a `cmix-step-executor` on Opus.

1. `Keeps the last settings in StudioSettingsFile` (`StudioSettingsFile`: `Current`, `SaveCurrent`;
   `SettingsSyncViewModel` and `App.axaml.cs` read `Current`; `StudioSettingsFileTests`, the `Connect` test).
2. `Saves the interface settings when the window closes` (`InterfaceState.Change`; `MainWindow` on `Closed`;
   `AddCMiXStudio` if the window registration changes; `EmergencySave`; the five test files).

Then tier 2 of the Studio tests.

Built as detailed, with two additions: `SaveCurrent` writes nothing when the text equals the last read or saved text,
so a close with no change touches no disk; the test factory removes the settings folder of a test window when it
closes. Tier 2 after the step: 1909 of 1910 Studio tests pass, the one failure is `ScrollBarLookTests` of the
inspector after `bcf643a69` of another session.

**Step 5.10 The Shortcuts section is a state. Complexity 3.** `MainViewModel.IsShortcutsSectionRequested` is a one-shot
flag, and `TabSettings` watches `PropertyChanged` for it in 45 lines. `ShortcutSettings.IsSectionOpen` is a property
that the Expander binds, with a `BringIntoView` behaviour.

```xml
<!-- Before -->
IsShortcutsSectionRequested = true;   // and the watcher in TabSettings.axaml.cs
<!-- After -->
<Expander IsExpanded="{Binding ShortcutSettings.IsSectionOpen}" ui:BringIntoView.When="{Binding ShortcutSettings.IsSectionOpen}">
```

#### Detail of step 5.10 (2026-11-27)

**The problem, in plain words.** The Shortcuts row of the Edit menu must open the Settings panel, open its Shortcuts
section and scroll it into view. Today `MainViewModel` raises a flag, `IsShortcutsSectionRequested`. `TabSettings`
watches the flag in 45 lines of code behind: it subscribes on attach, unsubscribes on detach, re-subscribes when the
data context changes, and when it sees the flag it opens the expander, posts a scroll and lowers the flag. A flag
that one side raises and the other side lowers is a message, not a state. Four tests check that the flag is down
again.

**Blender.** Edit > Preferences > Keymap opens the Preferences window on the Keymap section. The active section is a
state of the window: it stays until the user picks another one, and a second call shows the same section. No request,
no flag.

**Design.** `ShortcutSettings.IsSectionOpen` is the state of the section. The expander binds it two-way, so a click on
the header changes the state too. `MainViewModel.ShowShortcuts` sets it true. An attached property `BringIntoView.When`
in `CMiX.UI/AttachedProperties` scrolls its control into view when the bound value becomes true, and when the control
is attached with the value already true (the Settings panel is built after the menu row runs). The scroll is posted at
`Background` priority, after the layout, as today. The code behind of `TabSettings` keeps `InitializeComponent` only.

The name follows `ScrollStep`, `ToggleDrag` and `PopupOwner` of the same folder: the thing first, then the property.
Candidates: `BringIntoView.When`, `ScrollIntoView.When`, `Reveal.When`. `BringIntoView` is the Avalonia verb.

```xml
<!-- Before (TabSettings.axaml) -->
<ui:ExpanderIndented x:Name="shortcutsExpander" Header="Shortcuts" IsExpanded="False">
<!-- After -->
<ui:ExpanderIndented Header="Shortcuts"
    IsExpanded="{Binding ShortcutSettings.IsSectionOpen, Mode=TwoWay}"
    ui:BringIntoView.When="{Binding ShortcutSettings.IsSectionOpen}">
```

```csharp
// Before (MainViewModel)
private void ShowShortcuts()
{
    ShowChoice(PanelChoice.Settings);
    IsShortcutsSectionRequested = true;
}
// After
private void ShowShortcuts()
{
    ShowChoice(PanelChoice.Settings);
    ShortcutSettings.IsSectionOpen = true;
}
```

```csharp
// BringIntoView, after
public static class BringIntoView
{
    public static readonly AttachedProperty<bool> WhenProperty = ...;

    // A control that is attached with When true, or whose When becomes true, scrolls into view after the layout.
    static BringIntoView() => WhenProperty.Changed.AddClassHandler<Control>(OnWhenChanged);
}
```

**What changes on the screen.** Nothing when the section is closed: the menu row opens the Settings panel and the
Shortcuts section and scrolls it into view, as today. One difference: when the section is already open and scrolled out
of view, the menu row scrolls it into view today, and after the step it does not, because the state does not change.
Blender behaves the same. The section stays open when the user leaves the Settings panel and comes back, as today.

**Tests.** `CMiX.UI.Tests/BringIntoViewTests`: `When_BecomesTrue_ScrollsTheControlIntoView`,
`When_TrueOnAttach_ScrollsTheControlIntoView`, `When_BecomesFalse_ScrollsNothing`. `TabSettingsTests`: the checks of
the flag become checks of `ShortcutSettings.IsSectionOpen`, plus `Click_TheHeaderOfAnOpenSection_ClosesTheState`.
`MainViewModelTests` and `MenuMainClickTests`: `IsSectionOpen` true after Show Shortcuts, false after Show Settings.

**Commits.** Two, with the build and the tests green. Complexity 3: a `cmix-step-executor` on Opus.

1. `Adds BringIntoView.When for a control that opens on a state` (`CMiX.UI/AttachedProperties/BringIntoView.cs`,
   `BringIntoViewTests`).
2. `Makes the Shortcuts section a state of ShortcutSettings` (`ShortcutSettings.IsSectionOpen`; `MainViewModel`
   without the flag; `TabSettings.axaml` and `.axaml.cs`; the three test files).

Then tier 2 of both UI projects.

Built as detailed. Tier 2 after the step: 1084 UI tests pass; 1913 of 1914 Studio tests pass, the one failure is
`ScrollBarLookTests` of the inspector after `bcf643a69` of another session.

**Step 5.11 Two shared looks. Complexity 3.** `ListBoxItemInline` copies the state matrix of `RadioButton` state by
state. The count badge of `ExpanderIndented` re-sets the six properties of `BadgesKindCount`. One theme per look in
CMiX.UI, both places use it.

```xml
<!-- Before (Expander.axaml) -->
<ui:TextOutlined Classes="count" FontSize="{DynamicResource BadgeCountFontSize}" Foreground="..." OutlineBrush="..." ... />
<!-- After -->
<ui:TextOutlined Theme="{StaticResource TextOutlinedCount}" />
```

#### Detail of step 5.11 (2026-11-27)

**The problem, in plain words.** Two looks are written twice.

1. The inline list box item (`ListBoxItemInline`, the row of joined buttons of a `ListBoxCaptioned`) and the
   `RadioButton` have the same four states: idle, hover, on, on and hover, with the same four brushes. Each theme
   writes its own four styles.
2. The count badge, the small white number with an outline at the bottom right of an icon, is written once in
   `Expander.axaml` (seven attributes on the `TextOutlined`) and once in `BadgesKindCount.axaml` (a style of seven
   setters). The two must change together, and nothing says so.

**Look 1: the simplest option is good enough.** A `ControlTheme` has one target type, and the two controls have
different pseudo classes (`:checked` and `:selected`), so one theme cannot serve both. The one way to write the four
states once is a style file with `/template/` selectors that reach into both templates from outside. That spreads the
look of a control over two files, against the one theme per control of CMiX.UI. The four brushes are already tokens,
and `ListBoxInlineTests.SelectedItem_Set_HasTheAccentOfACheckedRadioButton` pins the on state. The step pins the other
three states to the radio button in the same test class and leaves the two themes as they are.

```csharp
// ListBoxInlineTests, after
[AvaloniaFact]
public void Item_InEachState_HasTheFillOfARadioButtonInThatState()
{
    // idle, pointer over, selected, selected and pointer over: the fill of the item equals the fill of the radio button.
}
```

**Look 2: one theme.** `TextOutlinedCount` in a new `CMiX.UI/Themes/Styles/TextOutlined.axaml`, included from
`CMiXTheme.axaml`. It holds the six setters that are the same at both sites. The `OutlineBrush` stays at the site: the
badge in the tree outlines in the tree background, the badge of a card in the background of the card.

```xml
<!-- TextOutlined.axaml, new -->
<ControlTheme x:Key="TextOutlinedCount" TargetType="ui:TextOutlined">
    <Setter Property="HorizontalAlignment" Value="Right" />
    <Setter Property="VerticalAlignment" Value="Bottom" />
    <Setter Property="Margin" Value="{DynamicResource BadgeCountOffset}" />
    <Setter Property="FontSize" Value="{DynamicResource BadgeCountFontSize}" />
    <Setter Property="Foreground" Value="{DynamicResource ActiveForegroundBrush}" />
    <Setter Property="OutlineThickness" Value="{DynamicResource BadgeCountOutline}" />
</ControlTheme>
```

```xml
<!-- Before (Expander.axaml) -->
<ui:TextOutlined Name="count" HorizontalAlignment="Right" VerticalAlignment="Bottom"
    Margin="{DynamicResource BadgeCountOffset}" FontSize="{DynamicResource BadgeCountFontSize}"
    Foreground="{DynamicResource ActiveForegroundBrush}" OutlineBrush="{Binding #mainBorder.Background}"
    OutlineThickness="{DynamicResource BadgeCountOutline}" Text="..." IsVisible="..." />
<!-- After -->
<ui:TextOutlined Name="count" Theme="{StaticResource TextOutlinedCount}"
    OutlineBrush="{Binding #mainBorder.Background}" Text="..." IsVisible="..." />
```

```xml
<!-- Before (BadgesKindCount.axaml): the style of seven setters on ui|TextOutlined.count, and -->
<ui:TextOutlined Classes="count" Text="{Binding Count}" />
<!-- After: the style goes, and -->
<ui:TextOutlined Theme="{StaticResource TextOutlinedCount}" OutlineBrush="{DynamicResource TreeBackgroundBrush}" Text="{Binding Count}" />
```

The `Margin` in the theme is the offset by which the count sticks out of the icon cell, not a gap to a sibling. The
layout rule says a theme sets no outer margin because the parent sets the gaps; here there is no gap and the two
parents set the same offset, so the offset is the look of the badge. One line in the theme says so.

**What changes on the screen.** Nothing: the count badge of the tree and of the cards keeps every value. The inline
list box keeps its look.

**Tests.** `ListBoxInlineTests`: the four states. New `CMiX.UI.Tests/TextOutlinedCountTests`:
`Theme_Applied_HasTheBadgeTokens` (alignment, offset, font size, foreground, outline thickness from the tokens).
`ExpanderIndentedTests.Count_Set_ShowsTheNumberAtTheBottomRightOfTheIcon` and
`BadgesKindCountTests.Badge_AKindCount_ShowsTheIconAndTheCountAtItsBottomRight` pass as they are: they measure the
result.

**Commits.** Two, with the build and the tests green. Complexity 2: a `cmix-step-executor` on Opus.

1. `Pins the four states of the inline item to the radio button` (`ListBoxInlineTests`).
2. `Shares the look of the count badge as TextOutlinedCount` (`TextOutlined.axaml`, `CMiXTheme.axaml`,
   `Expander.axaml`, `BadgesKindCount.axaml`, `TextOutlinedCountTests`).

Then tier 2 of both UI projects.

Built as detailed. Tier 2 after the step: 1089 UI tests pass (`ContextMenuTests.PointerAway_ABiggerDistance_KeepsTheMenuOpenFartherAway`
is flaky, it fails in about one run of three and passes alone); 1933 of 1934 Studio tests pass, the one failure is
`ScrollBarLookTests` of the inspector after `bcf643a69` of another session.

**Step 5.12 The row number comes from the container. Complexity 2.** `ItemToNumberConverter` runs `IndexOf` per
item and again at every count change. The number comes from `ContainerIndexChanged` or `IndexFromContainer`.

#### Detail of step 5.12 (2026-11-27)

**The problem, in plain words.** The Output Mapping row of the composition settings shows its items as numbered
buttons, 1 2 3. Each button gets its number from `ItemToNumberConverter`: a multi binding of the item, the list and
the item count, and the converter searches the item in the list (`IndexOf`) for every button, and again for every
button when the count changes. The number is a fact of the container: Avalonia tells the index of each container when
it is prepared (`ContainerPrepared`) and when it moves (`ContainerIndexChanged`). `ListBoxEditable` already does it
this way: it sets `ListBoxEditable.RowNumber` on each container, and the Step row of the beat modulator reads it as
`$parent[ListBoxItem].(ui:ListBoxEditable.RowNumber)`. The same fact is found in two ways.

**Design.** The row number leaves `ListBoxEditable` and becomes the attached property `RowNumber` of CMiX.UI in
`CMiX.UI/AttachedProperties/RowNumber.cs`, next to `PositionedControl`. `RowNumber.Track`, set on an `ItemsControl`,
subscribes the two container events and sets `RowNumber.Value` on each container, from 1. `ListBoxEditable` sets `Track`
on its inner list, `ListBoxInline` sets it in its theme. The Output Mapping template reads the value; the converter, its
resource and the multi binding go.

Names for the family: `RowNumber.Value`, `ItemNumber.Value`, `ContainerNumber.Value`. `RowNumber` is the word the code
has today.

```xml
<!-- Before (SettingsComposition.axaml) -->
<TextBlock>
    <TextBlock.Text>
        <MultiBinding Converter="{StaticResource ItemToNumber}">
            <Binding />
            <Binding Path="$parent[ListBox].ItemsSource" />
            <Binding Path="$parent[ListBox].ItemCount" />
        </MultiBinding>
    </TextBlock.Text>
</TextBlock>
<!-- After -->
<TextBlock Text="{Binding $parent[ListBoxItem].(ui:RowNumber.Value)}" />
```

```xml
<!-- Before (BeatStepModulator.axaml) -->
Caption="{Binding $parent[ListBoxItem].(ui:ListBoxEditable.RowNumber), StringFormat='Step {0}'}"
<!-- After -->
Caption="{Binding $parent[ListBoxItem].(ui:RowNumber.Value), StringFormat='Step {0}'}"
```

```csharp
// Before (ListBoxEditable)
itemsList.ContainerPrepared += (s, e) => SetRowNumber(e.Container, e.Index + 1);
itemsList.ContainerIndexChanged += (s, e) => SetRowNumber(e.Container, e.NewIndex + 1);
public static readonly AttachedProperty<int> RowNumberProperty = ...;
// After
RowNumber.SetTrack(itemsList, true);
```

```xml
<!-- ListBox.axaml, ListBoxInline, after -->
<Setter Property="ui:RowNumber.Track" Value="True" />
```

**What changes on the screen.** Nothing: the Output Mapping buttons keep their numbers, also after an add, a remove
and a move; the Step captions of the beat modulator keep theirs.

**Tests.** New `CMiX.UI.Tests/RowNumberTests`: `Track_Set_NumbersTheContainersFromOne`,
`Track_AnItemRemoved_RenumbersTheOthers`, `Track_AnItemMoved_FollowsTheMove`. `ListBoxInlineTests` reads the value
instead of the converter (its `Show` loses the multi binding), `Items_AnItemRemoved_RenumbersTheOthers` stays.
`ListBoxEditableTests` reads `RowNumber.GetValue`. `ItemToNumberConverter.cs`, its line in `Converters.axaml` and any
converter test go.

**Commits.** Two, with the build and the tests green. Complexity 2: a `cmix-step-executor` on Opus.

1. `Adds RowNumber for the containers of a list` (`RowNumber.cs`, `RowNumberTests`; `ListBoxEditable` and
   `BeatStepModulator.axaml` use it; `ListBoxEditableTests`).
2. `Numbers the inline list from its containers` (`ListBox.axaml`; `SettingsComposition.axaml`; `ListBoxInlineTests`;
   `ItemToNumberConverter.cs` and `Converters.axaml`).

Then tier 2 of both UI projects.

Built as detailed. Tier 2 after the step: 1092 UI tests pass; 1936 of 1937 Studio tests pass, the one failure is
`ScrollBarLookTests` of the inspector after `bcf643a69` of another session.

**Step 5.13 A right click cancels the search. Complexity 2.** The rule of CMiX: a right click on a control in an edit
ends the edit without a write, and it does what Escape does there. `NumericInput`, `DragValue`, `SliderCMiX` and
`TextBoxEditable` each hold a copy of it. `TextBoxSearch` has none. One shared part, `CancelOnRightClick` in
`CMiX.UI/Controls/Parts`, is installed on a TextBox: while the field has the keyboard focus, a right press on it is taken
and raises Escape on the field. Each host keeps its Escape meaning: the tree search leaves the search, a ComboBox search
clears the text and then closes the list, a grouped search list clears the text and then closes the panel. The four
controls can use the part later, in a step of their own.

```csharp
// Before (TextBoxSearch): nothing on a right click
// After
CancelOnRightClick.Install(PART_Search);
```

One commit, `Cancels the search with a right click`: the part, its install in `TextBoxSearch`, `CancelOnRightClickTests`
in CMiX.UI.Tests (a right press on the focused field raises Escape and is handled, a right press without the focus is
not taken, a left press is not taken), and `RightClick_InTheField_LeavesTheSearch` in `TextBoxSearchTreeTests`.

Built as planned. Two things the step showed: `SelectOnFocus` of the TextBox theme takes a press on a field without the
focus first and gives it the focus, so the part never sees such a press; and the tunnel route runs the handler added
last first, so the tests raise the press on the text presenter as a real click does. Tier 2 after the step: 1059 UI
tests pass; 1902 of 1903 Studio tests pass, the one failure is `ScrollBarLookTests` of the inspector after `bcf643a69`
of another session. The owner saw that the first right click only cleared the text and left the field in its edit:
`83f4423a8` gives a field that keeps the focus after the first Escape a second one, so the tree search gives the focus
back to the tree, a ComboBox search closes its list and a grouped list closes its panel.

## 4. Tests

- Tier 1 per step: the tests named in the step.
- Tier 2 per phase: `CMiX.UI.Tests` and `CMiX.Studio.Avalonia.Tests` once. Phase 1 touches tokens, so it runs tier 2
  at once after step 1.4 and 1.5.
- Every UI step ends with `SizeLiteralTests`.
- End of the plan: the three suites once.

## 5. Order and checkpoints

1. Phase 1, then tier 2. The owner looks at the inspector, the tree and a drop down.
2. Phases 2 to 4, then tier 2.
3. Phase 5, one decision at a time, step 5.1 first: it carries the memory rule, and steps 5.2 and 5.6 build on it.

Out of scope: the files of the other session in the working tree, the UI kit (update only when the owner asks),
`ListTreeSizes.Default(24, 1, 16)` (a known pinned copy).
