# Outline audit, 2026-11-27

This is a report. Nothing is changed in the code.

## 1. How Blender does it

- An outline draws the shape of a widget: a thing that you press, type into or drag. Every `wcol_*` colour set has its own `outline`.
- A widget has one of two looks, the emboss of the layout: embossed (fill and outline) or not embossed (no fill, no outline, only the icon or the text).
- The place decides the emboss, not the button. The restriction toggles of the outliner and the toggles in the header of a modifier are not embossed. The `+` and `-` buttons next to a list, and a button in the properties, are embossed.
- A row, a tab, a list and a menu title have no outline. A region and a panel are separated by the gap between them, not by a line.
- Text fields show the editing state with a change of fill. The outline does not change colour on focus.

## 2. What CMiX has today

The Dark Pro plan (phase 3.2) gave the widgets an outline role: `OutlineWidget`, `OutlineInput`, `OutlinePopup`, `OutlineTooltip`, `OutlinePanel`, and `OutlineThickness` 1. `OutlineLookTests` checks one control of each kind. The roles are good. The problem is where each button family falls.

| Family | Fill | Outline | Where |
|---|---|---|---|
| `Button`, `ToggleButton` (no theme) | raised | `OutlineWidget` | text buttons: New Camera, Push, Pull, TAP, X Y Z |
| `ButtonIcon.filled` | raised | `OutlineWidget` | `ListBoxEditable`, `ListPrefabSlot`, `SelectorPrefab`, `ListBoxRepository`, `PanelBeat`, `PanelMasterBeat` |
| `ButtonIcon` (no class) | none, fill on hover | none | `ToolbarComposable` |
| `ButtonIcon.quiet` | none, also on hover | none | `ToolbarProjectTree`, close of `PanelItem` |
| `ButtonIcon.input` | input | the field draws it | sub and add of `DragValue` |
| `ToggleButtonPopup` | raised | none | the add button of `ListPanelItem` |
| `ToggleButtonIcon`, `...Visibility`, `...Mask` | none | none | rows, cards, inspector header |
| `CheckMark`, `RadioButton`, `ComboBox`, `TextBox`, `DragValue`, `Slider` | yes | yes | values |

## 3. Findings

### F1. The same toolbar has three looks

Add, Duplicate, Up, Down and Remove act on a list in three places. Each place has a different look.

| Place | Class | Fill | Outline | Hover |
|---|---|---|---|---|
| `ListPrefabSlot`, `ListBoxEditable` | `filled` | raised | yes | lighter fill |
| `ToolbarComposable` (layers, compositions) | none | none | none | raised fill appears |
| `ToolbarProjectTree` | `quiet` | none | none | icon lights only |

```xml
<!-- Before, ToolbarComposable.axaml:12 and ListPrefabSlot.axaml:27 -->
<ui:ButtonIcon IconKey="Add" />
<ui:ButtonIcon Classes="filled" IconKey="Remove" />

<!-- After: one class per place. A toolbar of a list is one look, here the quiet look -->
<ui:ButtonIcon Classes="quiet" IconKey="Add" />
<ui:ButtonIcon Classes="quiet" IconKey="Remove" />
```

Which look a toolbar takes is a question for the owner (section 5).

### F2. A plain ButtonIcon is a third look between flat and embossed

`ButtonIcon` with no class has no outline, but it gets the raised fill of `Button` under the pointer. So a box with no line appears on hover. Blender has no such state: a widget is embossed or not.

```xml
<!-- Before, Button.axaml:88 -->
<Setter Property="Background" Value="Transparent" />
<Setter Property="BorderThickness" Value="0" />
<!-- no hover rule: the hover of Button gives SurfaceRaisedHoverBrush -->

<!-- After: the default ButtonIcon is the flat look, quiet becomes the default -->
<Style Selector="^:pointerover /template/ Border#border">
    <Setter Property="Background" Value="Transparent" />
</Style>
```

### F3. ToggleButtonPopup is filled with no outline

It is the add button of a card list, a raised box, but its template has no `BorderBrush`. Next to an outlined text button it looks lighter and softer.

```xml
<!-- Before, ToggleButton.axaml:88 -->
<Border Name="border" Background="{DynamicResource SurfaceRaisedBrush}">
<!-- After -->
<Border Name="border" Background="{DynamicResource SurfaceRaisedBrush}"
        BorderBrush="{DynamicResource OutlineWidgetBrush}" BorderThickness="{DynamicResource OutlineThickness}">
```

### F4. Lines that are not outlines use greys, not roles

| File | Line | Value |
|---|---|---|
| `TextBoxSearch.axaml:18,24` | hover and focus of the search box | `Grey700Brush`, while `TextBox` uses `OutlineInputHoverBrush` and `AccentBrush` |
| `ListBox.axaml:70` | a list | `Grey600Brush` |
| `Tab.axaml:53,76` | tab underline and tab strip line | `Grey700Brush` 0,0,0,3 and `Grey500Brush` 0,0,0,1 |
| `SelectorPrefab.axaml:43` | the prefab box | `Grey300Brush` 0.5 |
| `TypeWriter.axaml` (theme and view) | the editor box | `Grey400Brush` 0.5, `StaticResource OutlineWidgetBrush` 0.5 |
| `ColorPickerWheel.axaml:116` | the cursor | `Black` 1 |
| `ComposableListBox.axaml:8` | the list | `Shadow` |
| `Expander.axaml:44` | the top line of a section | `SurfaceSubBandBrush` |

```xml
<!-- Before, TextBoxSearch.axaml:18 -->
<Setter Property="BorderBrush" Value="{DynamicResource Grey700Brush}" />
<!-- After: the search box is a TextBox, it takes the TextBox roles -->
<Setter Property="BorderBrush" Value="{DynamicResource OutlineInputHoverBrush}" />
```

A line that separates two parts (a tab strip, a section) is not an outline. It needs its own role, for example `SeparatorBrush`. The name is a question for the owner.

### F5. Local styles cancel the outline

`ComboBoxCaptioned.axaml:17` and `ComboBoxPath.axaml:20` set `BorderBrush="Transparent"` on a ComboBox. These two ComboBoxes have no outline, every other ComboBox has one.

```xml
<!-- Before, ComboBoxCaptioned.axaml:17 -->
<ComboBox ... BorderBrush="Transparent">
<!-- After: the theme decides -->
<ComboBox ...>
```

### F6. The focus outline is not one rule

`TextBox` and `TextBoxKeyGesture` turn the outline to `AccentBrush` on focus. `TextBoxSearch` turns it to `Grey700Brush`. `DragValue` in edit mode keeps `OutlineInputHoverBrush`. Blender changes the fill, not the outline.

```xml
<!-- After: one rule for every text entry, in TextBox.axaml -->
<Style Selector="^:focus-within /template/ Border#border">
    <Setter Property="BorderBrush" Value="{DynamicResource AccentBrush}" />
</Style>
```

Accent outline or darker fill is a question for the owner.

### F7. Thicknesses are numbers, and no test sees them

`0.5` (three places), `2,0,2,2`, `0,2`, `2,0` (the window gutters with `SurfaceWindowBrush`), `0,0,0,3`, `0,0,0,1`. `SizeLiteralTests` checks `Margin`, `Padding` and `Spacing` only.

```csharp
// Before, SizeLiteralTests.cs:22
@"\b(Margin|Padding|Spacing)\s*=\s*"""
// After
@"\b(Margin|Padding|Spacing|BorderThickness)\s*=\s*"""
```

The gutters become a token, for example `GutterThickness`. A `0.5` line becomes `OutlineThickness`.

## 4. The principle (proposal)

1. An outline means "this is a widget": you press it, type into it or drag it. Nothing else has an outline.
2. A widget has two looks only. Embossed: fill and `OutlineWidget` or `OutlineInput`. Flat: no fill and no outline, also on hover; the icon is dim at rest and lit under the pointer.
3. The place decides the look, not the button. Flat: in a row, in a card header, in a panel toolbar, in a title bar. Embossed: in the content of a card or a panel, next to value fields, and every text button.
4. A line that separates two areas is a separator, not an outline. It has its own role. A gap between regions is a gap (`SurfaceWindowBrush`), with a token thickness.
5. Every brush of a line is a role. Every thickness is a token. `SizeLiteralTests` and `OutlineLookTests` hold the rule.

In code, rule 2 and 3 become: `ButtonIcon` with no class is flat (today `quiet`); `ButtonIcon.filled` is embossed. The classes `quiet` and the plain hover go.

## 5. Questions for the owner, one at a time

1. DECIDED 2026-11-27: a toolbar that acts on a list (Add, Duplicate, Up, Down, Remove) is flat everywhere, like the tree toolbar.
2. DECIDED 2026-11-27: a text entry in edit mode has a darker fill and keeps its outline, like Blender. Mockup `docs/ui-kit/mockups/text-focus.html`, look B.
3. DECIDED 2026-11-27: the separator role is `SeparatorBrush`, the family of `SeparatorSize`.
