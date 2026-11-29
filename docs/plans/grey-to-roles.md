# Plan: from the grey scale to the roles

This plan is a report. No edit before the owner says go.

The vocabulary is in `docs/theme-roles.md`. This plan uses the role names of today (`SurfaceRaised`, `OutlineWidget`,
`TextQuiet`). The rename to the new names (`SurfaceControl`, `OutlineControl`, `TextRow`) is a separate plan.

## Status

Done 2026-11-28, steps 1.1 to 4.2: `b99af0690`, `eeaea36f0`, `33bf58e83`, `e46278c7a`, `7f6ac9077`, `6831a3877`,
`bb64fe225`, `bcf3c9406`, `66e2373e9`, `9ed7fcce0`, `18a68272a`, `0793e253b`, `fa1d1797d`. No code reads a grey key.
`ColorLiteralTests.Scan_AGreyKeyOutsideTheTests_IsNotFound` keeps it so. Step 4.3 (the UI kit) waits for the owner.

## Goal

No style, no view and no code reads `Grey100` to `Grey900`. Each place reads the role of its job. At the end the grey
scale goes away. The combo boxes all have the look of the `ComboBox` theme.

## Findings

1. `ComboBoxCaptioned` and `ComboBoxPath` put a `ComboBoxCMiX` in a `Border` with `Grey500Brush` (`#414141`). The
   `ComboBox` theme paints `SurfaceRaised` (`#303030`) on top, so the lighter grey shows only in the round corners.
   No other combo box has a wrapper. The other combo themes (`ComboBoxWithButton`, `ComboBoxIcon`, `ComboBoxToggle`,
   `ComboBoxIconToggle`) all read `SurfaceRaised`, `SurfaceRaisedHover`, `SurfaceRaisedPressed`, `SurfaceOpen` and
   `OutlineWidget`. They are the reference.
2. `PanelBackgroundLevel1Brush` to `3` are three names for `Grey200` to `Grey400`. Five places read them.
3. `ListBoxReorder` draws the drop line in `Grey600`. The comment of `Accent` says that the accent is the drop line.
4. The `BorderBrush` of `ExpanderItemHeader` (`Grey100Brush`, `Expander.axaml:173`) has a `BorderThickness` of 0. It draws nothing.
5. `ListTreeIconDimmedBrush` and `IconMutedBrush` are the same value and the same job.

## Phase 1: one look for the combo boxes

### Step 1.1 `ComboBoxCaptioned` has no wrapper. Complexity 2.

```xml
<!-- before, ComboBoxCaptioned.axaml:14 -->
<ui:ContentControlSlots ...>
    <Border x:Name="mainBorder" Background="{DynamicResource Grey500Brush}" BorderBrush="Transparent">
        <ui:ComboBoxCMiX x:Name="innerComboBox" ... />
    </Border>
</ui:ContentControlSlots>
<!-- after -->
<ui:ContentControlSlots ...>
    <ui:ComboBoxCMiX x:Name="innerComboBox" ... />
</ui:ContentControlSlots>
```

Tests: `ComboBoxLookTests` (new): a `ComboBox`, a `ComboBoxCaptioned` and a `ComboBoxPath` have the same Background
and the same BorderBrush, and no control between the combo and its caption paints a fill. `ComboBoxCMiXTests`, `ComboResetTests`, `CornerPixelTests`.

### Step 1.2 `ComboBoxPath` has no wrapper. Complexity 2.

```xml
<!-- before, ComboBoxPath.axaml:17 -->
<Border x:Name="mainBorder" Background="{DynamicResource Grey500Brush}" BorderBrush="Transparent" Classes="BorderMask">
    <ui:ComboBoxCMiX x:Name="pathComboBox" ui:PositionedControl.Position="Left" ... />
</Border>
<!-- after -->
<ui:ComboBoxCMiX x:Name="pathComboBox" ui:PositionedControl.Position="Left" ... />
```

The folder button and the combo stay stitched in the `DockPanelPositioned`.
Tests: `ComboBoxLookTests`, `VideoPlayerViewTests`, `MaskTextureViewTests`, `CornerPixelTests`.

## Phase 2: surfaces

### Step 2.1 The three panel levels become surfaces. Complexity 3.

```xml
<!-- before, Brushes.axaml:21 -->
<SolidColorBrush x:Key="PanelBackgroundLevel1Brush" Color="{DynamicResource Grey200}" />
<SolidColorBrush x:Key="PanelBackgroundLevel2Brush" Color="{DynamicResource Grey300}" />
<SolidColorBrush x:Key="PanelBackgroundLevel3Brush" Color="{DynamicResource Grey400}" />
<!-- after: the keys go away. Level1 reads SurfacePanel, Level2 SurfaceCard, Level3 SurfaceRaised. -->
<Setter Property="Background" Value="{DynamicResource SurfacePanelBrush}" />
```

Users: `Expander.axaml` (2), `ExpanderIndentedDepth.axaml` (2), `SectionEntityTexture.axaml` (1).
Change of look: `#212121` to `#1E1E1E`, `#2B2B2B` to `#282828`, `#363636` to `#303030`. All are small.
Tests: `ExpanderLookTests`, `ExpanderIndentedTests`, `ThemeKeyTests`.

### Step 2.2 The tabs read surfaces. Complexity 3.

```xml
<!-- before, Tab.axaml:52 -->
<Setter Property="Background" Value="{DynamicResource Grey300Brush}" />
<Setter Property="BorderBrush" Value="{DynamicResource Grey700Brush}" />
<!-- after -->
<Setter Property="Background" Value="{DynamicResource SurfaceCardBrush}" />
<Setter Property="BorderBrush" Value="{DynamicResource OutlineWidgetHoverBrush}" />
```

| Line | Today | After |
|---|---|---|
| 42, 52, 60 | `Grey300` (a tab, the `TabControl`) | `SurfaceCard` |
| 53 | `Grey700` (the line under the selected tab) | `OutlineWidgetHover` |
| 108, 147 | `Grey200` (the strip of the tabs) | `SurfacePanel` |
| 192 | `Grey400` (`TabControlMain`) | `SurfaceRaised` |

Tests: `TabLookTests` if it exists, else a new one that measures the four fills.

### Step 2.3 The window edges read `SurfaceWindow`. Complexity 1.

```xml
<!-- before, GridSplitter.axaml:38 and :41, ComposableListBox.axaml:35 -->
<Setter Property="Background" Value="{DynamicResource Grey100Brush}" />
<Setter Property="Background" Value="{DynamicResource Grey600Brush}" />
<!-- after -->
<Setter Property="Background" Value="{DynamicResource SurfaceWindowBrush}" />
<Setter Property="Background" Value="{DynamicResource OutlineWidgetHoverBrush}" />
```

The dead `BorderBrush` of `ExpanderItemHeader` (finding 4) goes in this step.
Tests: `GridSplitterThemeTests`.

### Step 2.4 One `SurfaceToolbar`. Complexity 2.

```xml
<!-- before, Brushes.axaml:46 and :91 -->
<SolidColorBrush x:Key="ListTreeToolbarBackgroundBrush" Color="{DynamicResource Grey300}" />
<SolidColorBrush x:Key="HintStripBackgroundBrush" Color="{DynamicResource Grey200}" />
<!-- after, Colors.axaml and Brushes.axaml -->
<Color x:Key="SurfaceToolbar">#FF282828</Color>
<SolidColorBrush x:Key="SurfaceToolbarBrush" Color="{DynamicResource SurfaceToolbar}" />
```

`theme.json` gets the key `Surface.Toolbar` (`ThemeSurfaces`). The value is `#282828` (G1).
Tests: `KeyHintStripTests`, `ListTreeTokensTests`, `ThemeSettingsTests`.

### Step 2.5 The cards of a filter and of a modulator read `SurfaceCard`. Complexity 2.

```xml
<!-- before, PanelFilter.axaml:19 and PanelModulatable.axaml:18 -->
PanelBackground="{DynamicResource Grey400Brush}"
<!-- after -->
PanelBackground="{DynamicResource SurfaceCardBrush}"
```

Change of look: `#363636` to `#282828`. The cards get darker and match the layer cards. Decision G2.
Tests: `PanelItemTests`, `MaskPanelColorTests`.

## Phase 3: lines, icons and text

### Step 3.1 The drop line and the key cap. Complexity 2.

```csharp
// before, ListBoxReorder.cs:295
var brush = this.TryFindResource("Grey600Brush", out var resource) && resource is IBrush greyBrush
// after
var brush = this.TryFindResource("AccentBrush", out var resource) && resource is IBrush accentBrush
```

```xml
<!-- before, Brushes.axaml:89 -->
<SolidColorBrush x:Key="KeyCapBorderBrush" Color="{DynamicResource Grey600}" />
<!-- after: the key goes away, KeyCap.axaml reads OutlineWidgetBrush. Decision G3. -->
```

Tests: `ListBoxReorderTests` if it exists, `KeyHintStripTests`.

### Step 3.2 The grey icons read `IconMuted`. Complexity 2.

```csharp
// before, KindIconBrushConverter.cs:33
return Resource("Grey700Brush");
// after
return Resource("IconMutedBrush");
```

```xml
<!-- before, StatusIndicators.axaml:10 and Brushes.axaml:51 -->
<SolidColorBrush x:Key="StatusPendingBrush" Color="{DynamicResource Grey800}" />
<SolidColorBrush x:Key="ListTreeIconDimmedBrush" Color="{DynamicResource Grey800}" />
<!-- after: StatusPendingBrush reads IconMuted. ListTreeIconDimmedBrush goes away, its users read IconMutedBrush. -->
<SolidColorBrush x:Key="StatusPendingBrush" Color="{DynamicResource IconMuted}" />
```

`IconMutedBrush` gets a color key `IconMuted` in `Colors.axaml`, so a theme can change it.
Tests: `BadgeSyncStatusTests`, `ListTreeTokensTests`, `ListTreeHiddenLookTests`.

### Step 3.3 The grey texts read a text role. Complexity 2.

```xml
<!-- before, ToolTip.axaml:49, ListGroupedSearch.axaml:18, Brushes.axaml:88 -->
Foreground="{DynamicResource Grey900Brush}"
<SolidColorBrush x:Key="ShortcutTextHoverBrush" Color="{DynamicResource Grey900}" />
<!-- after -->
Foreground="{DynamicResource TextQuietBrush}"
<SolidColorBrush x:Key="ShortcutTextHoverBrush" Color="{DynamicResource TextQuiet}" />
```

The description of a tooltip, the header of a group of the search list, and a shortcut under the pointer. Change of
look: `#B1B1B1` to `#CCCCCC`, a little brighter. Decision G4.
Tests: `ShortcutTextLookTests`, `ListGroupedSearchTests`, `ToolTipTests` if it exists.

### Step 3.4 The BPM box of `PanelBeat`. Complexity 2.

It waits for Step 3.4 of `docs/plans/corner-radius.md`, which edits the same file first.
It is not a combo box. It shows the BPM, and a flash on the beat. Its border is `OutlineInput`, so it has the look of an input.

```xml
<!-- before, PanelBeat.axaml:26 and :38 -->
Background="{DynamicResource Grey500Brush}"
Background="{DynamicResource Grey700Brush}"
<!-- after -->
Background="{DynamicResource SurfaceInputBrush}"
Background="{DynamicResource SurfaceOnBrush}"
```

Change of look: the box gets darker (`#414141` to `#1D1D1D`). The flash is `#555555` in place of `#606060`.
Tests: `BeatButtonsLookTests`.

## Phase 4: the grey scale goes away

### Step 4.1 The checkerboard has its own two colors. Complexity 1.

```xml
<!-- before, Brushes.axaml:70 and :75 -->
<GeometryDrawing Brush="{DynamicResource Grey300Brush}">
<GeometryDrawing Brush="{DynamicResource Grey100Brush}">
<!-- after, Colors.axaml: CheckerLight #FF2B2B2B, CheckerDark #FF0F0F0F -->
<GeometryDrawing Brush="{DynamicResource CheckerLightBrush}">
<GeometryDrawing Brush="{DynamicResource CheckerDarkBrush}">
```

The checkerboard is the back of a transparent image. It is not a role of the UI.

### Step 4.2 Remove `Grey100` to `Grey900`. Complexity 2.

```xml
<!-- before, Colors.axaml:5 and Brushes.axaml:27 -->
<Color x:Key="Grey100">#FF0F0F0F</Color>
<SolidColorBrush x:Key="Grey100Brush" Color="{DynamicResource Grey100}" />
<!-- after: the 10 colors and the 10 brushes go away -->
```

`ColorLiteralTests` gets a check: no `.axaml` and no `.cs` outside the tests names `Grey` and three digits.
The tests that name a grey key get the role.
Tests: `ColorLiteralTests`, `ThemeColorsTests`, `ThemeBrushesTests`, `ThemeValueTests`, then tier 2 for the phase.

### Step 4.3 The UI kit. Only when the owner asks.

Run `docs/ui-kit/tools/Update-Tokens.ps1`. The entries of the tabs, the expander, the combo boxes, the tooltip, the
hint strip and the beat panel are out of date.

## Decisions for the owner

One at a time, before the step that needs it.

| # | Decision | Proposal | Needed by |
|---|---|---|---|
| G1 | The value of `SurfaceToolbar` | **Decided 2026-11-28:** `#282828`, the value of `SurfaceCard`. | Step 2.4 |
| G2 | The cards of a filter and of a modulator get darker | **Decided 2026-11-28:** yes, to `SurfaceCard`, the same as the layer cards. | Step 2.5 |
| G3 | The line of a key cap | **Decided 2026-11-28:** `OutlineWidget`, the line of a button (mockup `keycap-line.html`). | Step 3.1 |
| G4 | The grey texts | **Decided 2026-11-28:** `TextQuiet` (mockup `grey-texts.html`). | Step 3.3 |

## Order

Phase 1 first: the owner asked for one look for the combo boxes. Phases 2 and 3 can run in any order. Phase 4 is last.
A change of a theme token counts as a phase: run tier 2 after each phase.
