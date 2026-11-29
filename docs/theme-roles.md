# Theme roles

This file is the vocabulary of the roles of the theme. It is a proposal. No rename before the owner says go.

## What a role is

A role is a token that has the name of what a value is for, not of the value. A style and a view read a role.
They never read a primitive, such as `Grey500` or `#FF414144`.

Two roles can have the same value. `SurfaceOn` and `SurfaceOpen` are both `#555555`. A theme can make them different.

Blender names its theme values by widget (`wcol_regular.inner`, `wcol_menu_back.outline`). Material 3 names them by role
(`surface`, `surfaceContainerHigh`, `onSurfaceVariant`). CMiX uses roles, with the values of Blender Dark Pro.

## The grammar

A role is **Family + Place + State**, in this order. Each word comes from a closed list below.

- The family says what the value paints: a fill, a line, a text, an icon.
- The place says where: a card, a row, a popup. A role that is the same in every place has no place: `Text`.
- The state says when: on, hover, selected. A role at rest has no state: `SurfaceCard`.
- A brush has the name of its color and the suffix `Brush`: `SurfaceCard` and `SurfaceCardBrush`.
- A new word goes into a list first, with one line that says what it means. A word means one thing in every family.

```
Surface  Card            the fill of a card at rest
Surface  Row     Hover   the fill of a row under the pointer
Outline  Popup           the line around a popup
Icon     Category Muted  the icon of a category in a muted row
```

## Families

| Family | What it paints |
|---|---|
| `Surface` | A fill: the background of an area, a control or a row. |
| `Outline` | A line: the border of a control, an area, or the line between two areas. |
| `Text` | The foreground of a text. |
| `Icon` | The foreground of an icon. |
| `Accent` | The one hue of the UI: the focus line, the drop line, a checked check box. |
| `Status` | The color of a status: good, needs attention, bad. |
| `Category` | The hue of a kind of item of the project, one for each `TreeCategory`. |

`Category` is a palette, not a role with places: `CategoryTexture`, `CategoryFilter`, `CategoryComposable0` to `5`.

## Places

| Place | What it is |
|---|---|
| `Window` | The back of the main window, behind the panels. |
| `Side` | A side panel and the project tree. |
| `Panel` | An area of the window that holds other controls. |
| `Card` | One item of a list on its own surface: a layer, a modulator, a filter. |
| `Row` | One row of a list, a tree or a menu. |
| `Control` | A button, a toggle, a drop down, a slider. Blender says widget. |
| `Input` | A text box and a number field. |
| `Section` | The body of an expander and the fill of a list inside a panel. Blender says panel_sub_back. |
| `Fill` | The filled part of a control: the fill of a slider, the accent as the fill of a checked box. |
| `Hint` | A text that helps and is not content: a shortcut, a key hint, a menu title, the empty line of a list. |
| `Toolbar` | A strip of controls or hints at the edge of a panel: the toolbar of the tree, the key hint strip. Blender says header. |
| `Popup` | A menu, a flyout, a drop down list, the Add panel. |
| `Tooltip` | The card of a tooltip. |
| `Separator` | The line between two areas. |
| `Category` | The icon of a category (icon roles, `docs/plans/icon-roles.md`). |
| `Label` | An icon next to a text: a tab, a menu row, a section. |
| `Button` | The icon of an icon button. |

## States

The states have the names of the pseudo classes of Avalonia, in the words of CMiX.

| State | Pseudo class | What it is |
|---|---|---|
| (none) | | At rest. |
| `Hover` | `:pointerover` | Under the pointer. |
| `Pressed` | `:pressed` | Held down. |
| `On` | `:checked` | A toggle, a checked button or a selected joined choice. |
| `Open` | `:open` | An open drop down or an open menu title. |
| `Selected` | `:selected` | A selected row. |
| `SelectedHover` | `:selected:pointerover` | A selected row under the pointer. |
| `Dragged` | | A row that the user drags. |
| `Muted` | `:muted` | An item that the user hid or turned off. Its icon and its text go grey. |
| `Disabled` | `:disabled` | A control that does not take input. |

## No strength words

A role has no word for a strength, such as Quiet, Raised, Secondary or Faint. `Muted` is only a state. Such a word does not say what
the value is for. A weaker or a stronger step is a place or a state: `TextRow` in place of `TextQuiet`,
`SurfaceControl` in place of `SurfaceRaised`, `TextHint` in place of `TextMuted`.

## Size tokens

The size tokens follow the same grammar, with no state: `PaddingControl`, `PaddingSection`, `SpacingItem`, `SpacingIcons`.

## The roles today and the proposal

`same` means the name already follows the grammar.

### Surface

| Today | Proposal |
|---|---|
| `SurfaceWindow`, `SurfaceSide`, `SurfacePanel`, `SurfaceCard`, `SurfaceInput`, `SurfacePopup` | same |
| `SurfaceRaised` | `SurfaceControl`: the fill of a button, a combo box, a radio |
| `SurfaceOn` | `SurfaceControlOn` |
| `SurfaceOpen` | `SurfaceControlOpen` |
| `SurfaceSelected` | `SurfaceRowSelected` |
| `SurfaceSubBand` | `SurfaceSection` |
| `RowRestBand` | `SurfaceRow` |
| `RowHover` | `SurfaceRowHover` |
| `RowSelected` | `SurfaceRowSelected` |
| `RowSelectedHover` | `SurfaceRowSelectedHover` |
| `ListTreeRowDragged` | `SurfaceRowDragged` |
| `ListTreeRowDimmedBand` | `SurfaceRowMuted` |
| `SliderFill` | `SurfaceFill` |
| `PanelBackgroundLevel1Brush` to `3` | remove, use `SurfacePanel`, `SurfaceCard`, `SurfaceControl` |
| `HintStripBackgroundBrush`, `ListTreeToolbarBackgroundBrush` | `SurfaceToolbar`, one value for both |

### Outline

| Today | Proposal |
|---|---|
| `OutlineInput`, `OutlinePopup`, `OutlineTooltip`, `OutlinePanel` | same |
| `OutlineWidget` | `OutlineControl` |
| `Separator` | `OutlineSeparator` |
| `PanelSideOutline` | `OutlineSide` |
| `ListTreeRowCursorFrame` | `OutlineRowCursor` (open: Cursor is not in a list yet) |
| `KeyCapBorderBrush` | open: a `KeyCap` place |

### Text

| Today | Proposal |
|---|---|
| `Text`, `TextOn` | same |
| `TextQuiet` | `TextRow`: the text of a row at rest (tree, list, Expander header) |
| (new) | `TextRowSelected`: the text of the selected row and of the cursor row, today `TextOn` |
| `TextMuted` on a hidden row (`RowListTree`, `ListItemIcon`) | `TextRowMuted` |
| `TextMuted` on a shortcut, a tooltip, a key hint, a menu title | `TextHint` |
| `TextQuiet` on the footer and the no-match line of `ListTreeProject` | `TextHint` |
| `ShortcutTextHoverBrush` | `TextHintHover` |
| `ActiveText` | remove, `TextOn` reads it |

### Icon

| Today | Proposal |
|---|---|
| `IconMutedBrush` | `IconCategoryMutedBrush` |
| `ListTreeIconDimmedBrush` | `IconCategoryMutedBrush`: the same value and the same meaning |
| `ModulatorUnassigned` | **Done 2026-11-28:** merged into `IconMutedBrush` (852e82fd2) |
| `CategoryBrush`, `IconState.IsMuted`, `:category`, `:muted` | same, decided in D1 of the icon roles plan |

The four icon roles of `docs/plans/icon-roles.md` (Label, Button, Category, Status) are the places of the family `Icon`.
Only Category has a color token of its own today. Label and Button take the Foreground of their parent.

### Accent and Status

| Today | Proposal |
|---|---|
| `Accent`, `StatusDanger`, `StatusWarning`, `StatusSuccess` | same |
| `AccentMuted` | `AccentFill`: the checked box of a toggle, the hover of `ButtonCaptioned` |
| `AccentMuted` on the caret of `TextBoxEditable` | `Accent`: a caret is a line |
| `WarningMuted` | `StatusRefused`: a target that refuses a drop, the mark of a conflict (open: a new status word) |
| `StatusConnectedBrush`, `StatusSyncedBrush` | point to `StatusSuccess` |
| `StatusDisconnectedBrush`, `StatusUnsyncedBrush` | point to `StatusDanger` |
| `StatusPendingBrush` | `StatusPending`, a new status word with a neutral value |

### Primitives

| Today | Proposal |
|---|---|
| `Grey100` to `Grey900` | Neutral values (R = G = B). No style and no view reads them. Remove them when nothing reads them. |

## Rules of a rename

- A role name is a key of `theme.json` (`ThemeSettings`): the family is the section, the place and the state are the key.
  A rename keeps the old key as a fallback, so that a saved theme keeps loading.
- A rename changes the UI kit: run `docs/ui-kit/tools/Update-Tokens.ps1` again.
- One family is one step and one commit. The tests that name a token get the new name.

## Decisions for the owner

| # | Decision | Proposal |
|---|---|---|
| R1 | `Muted` has two meanings: a state and a strength. | **Decided 2026-11-28:** `Muted` is only the state. There are no strength words. Each step is a place or a state. |
| R2 | `Widget` (Blender) or `Control` (CMiX) | **Decided 2026-11-28:** `Control`, the word of CMiX. |
| R3 | The places that are open: `Toolbar`, `KeyCap`, `Cursor` | One at a time. **Decided 2026-11-28:** `Toolbar`, one `SurfaceToolbar`. |
