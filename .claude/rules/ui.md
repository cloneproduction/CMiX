---
paths:
  - "**/*.axaml"
  - "CMiX.UI/**/*.cs"
  - "CMiX.Studio.Avalonia/Views/**/*.cs"
---

# UI rules for CMiX

## Layout and spacing

A control never sets the space around itself. Its parent sets it.

- A control theme sets no outer `Margin` on the control. A part inside a box of 24 has no margin and no padding. The box
  pads its content with `PaddingContent`, and `DockPanelContent` spaces the parts with `SpacingContent`.
- The parent sets the gap between children: `Spacing` (StackPanel), `RowSpacing` and `ColumnSpacing`
  (Grid, UniformGrid), `HorizontalSpacing` (DockPanel), `ItemSpacing` (WrapPanel), or a spaced `ItemsPanel`.
  Good: `<StackPanel Spacing="{DynamicResource SpacingMD}"><A /><B /></StackPanel>`.
  Bad: `<StackPanel><A Margin="0,8" /><B Margin="0,8" /></StackPanel>`.
- The parent sets the space around its content with `Padding`, never with a margin on the first or the last child.
  Good: `<Border Padding="{DynamicResource PaddingTight}">`. Bad: `<Border><StackPanel Margin="8" /></Border>`.
- Gaps, small to large: `SpacingXS`, `SpacingSM`, `SpacingMD`, `SpacingLG` (values in `Geometry.axaml`).
  Insides: `PaddingPanel` (root of a panel), `PaddingSection` (content of a card), `PaddingContent` (content of a box
  of 24), `PaddingText` (a text part), `PaddingTight` (4 on every side), `PaddingRule` (around a line).
  All in `Geometry.axaml`.
- 4 is the standard gap, 8 is the gap between groups, and nothing is bigger. A gap starts and ends at the edge that the eye sees:
  8 inside the lighter body of an open section and 8 below it is right. Two gaps of 8 with no edge between them are a mistake.

  | I add | I use | The space |
  |---|---|---|
  | Rows, sections and lists of cards | `StackPanelSections`, with no `Spacing` | Two rows 4, a group and the part next to it 8, two sections 2. A section and a list of cards are groups |
  | A slot, or rows that belong together | `ui:StackPanelSections.IsGroup="True"` on it | 8 to the part next to it |
  | Fields that are one value, as X, Y and Z. Two settings, as Cull Mode and Transparency, are rows | `StackPanelPositioned`, `DockPanelPositioned` or `UniformGridPositioned`, with no `Spacing` | They share one line |
  | A place that shows the view of an item | `PanelSectionBody`, with no `Padding` | 8 on every side, and only one 8 below sections that end together. A section reaches the sides, with square corners |
  | A list of cards | `ListCard` | 8 between two cards, and 8 above and below the list |
  | A view | No padding and no margin on its root | The body around it gives the space. The inspector gives one margin to every item: no kind of item needs a template or a body of its own for it. The header of an expander has no indent |

- A control in a header is always at the right end, in `Toggles`. `ContentCaptioned` holds the gap of a
  label and its value. A row of icon buttons is a `DockPanelPositioned` with `HorizontalSpacing`.
- An entry of a menu, of a list to pick from or of a search list has the look of `Entry` (`Entry.axaml`): use
  `MenuItemContext`, `ButtonItem` or `ContentControlEntry`. A new entry theme is `BasedOn` `Entry`, or `EntryWithContent`
  when it shows content. `Entry` holds only the states. Each entry theme sets its own size, and it never targets a
  type that its template also holds: Avalonia gives the setters of a theme to the parts of its template.
- One gap between two items of every stack (entries of a list, a tree, a menu, a drop down): `SpacingItem` (2).
- The icon buttons at the end of an entry are a `StackPanelIcons`, `SpacingIcons` apart (boxes of `ControlHeightXS`).
  The entry ends `SpacingIcons` after the last button. The triangle and the kind icon are parts of the content panel.
  A popup of entries has the inset `PaddingPopup`. A `PopupCard` of text has `PaddingSection`, and its class `entries`
  gives it `PaddingPopup`. The content of a popup sets no padding of its own.
- A text is a `TextBlockShadowed`, never a plain `TextBlock` (`TextShadowRuleTests`). It is `SpacingContent` after an icon, as every part.
- A part that hides takes its gap with it: a margin on that part, from `GapStartSM`, `GapStartMD`, `GapEndSM` or `GapEndMD`.
- An exception is a line in `Allowed` of `SizeLiteralTests`, with its reason. There is no other way to keep a number.
  The test checks numbers only. A margin from a token passes it, and it is still a finding on any other part.
- A view never repeats a value that a style or the default of Avalonia already gives: the `Foreground` and the
  `VerticalAlignment` of a `TextBlockShadowed`, `Stretch`, a root `StackPanel` with `SpacingMD`. `StyleCopyTests` fails on a copy.
- Check: `GapRuleTests` opens every view, every page of the Preferences and every item in the inspector. It measures the gaps that the eye sees,
  also down to the border, and finds a section that is cut at its sides.
  `StitchedSettingsTests` fails on two settings that share a line. `StackGapTests` fails on a plain vertical
  `StackPanel` in a view. Correct the panel that is wrong, not the list `Allowed`: a new entry there is a question for the owner.
  `SizeLiteralTests` fails on a number in a `Margin`, a `Padding`, a `Spacing`, a size (`Width`, `Height`, `Min...`,
  `Max...`), an `Opacity` or a `StrokeThickness` in every `.axaml` file.
  `PanelInspectorInsetTests` measures the margin of every kind of item in the inspector. `ViewMarginTests` fails on
  `PaddingSection` or `PaddingPanel` in a view outside `Views/Shell`.
  A UI task is done only when these tests pass:
  `dotnet test CMiX.Studio.Avalonia.Tests --filter "FullyQualifiedName~SizeLiteralTests|FullyQualifiedName~GapRuleTests|FullyQualifiedName~StackGapTests|FullyQualifiedName~StitchedSettingsTests|FullyQualifiedName~PanelInspectorInsetTests|FullyQualifiedName~ViewMarginTests"`.
- A layout test measures the boxes of the parts. Only `IconInsetPixelTests` (the glyph table) and
  `TextInsetPixelTests` measure ink.

## Corners

- A positioned control draws its surface and its outline with one `BorderPositioned`. Its corners come from its place.
- `CornerRadiusAll` is the one radius. Change it in `Geometry.axaml` only.
- A part inside a `BorderPositioned` paints no square fill at its edge. A round clip never makes the corner of a fill.
- A fill that covers a part of a shape is a `BorderPositioned` with the place of the shape and `Corners` Start or End.
- A shape made of parts gives each part its place: the header of a card is Top, its content is Bottom.
- An open toggle with an attached dropdown keeps only its top corners: the class `dropdown`. When the dropdown
  opens up, the toggle keeps only its bottom corners: the class `dropdown-up`.
- The parts of a stitched group overlap by one line: `SpacingStitched`.
- Check: `CornerPixelTests` and `CornerRuleTests`.

## Popups

- A popup, a flyout, a menu and a context menu open with `PopupAnchoring` at one `PopupPlace`:
  - `UnderButton`: a dropdown under its button, as a ComboBox list or the + of the tree. It opens up only when
    there is no room below. With `PopupTip.Shows` it is a popover, as the modulator dot or Resolve Sync: the tip points at the
    button and the popup never covers it.
  - `UnderCursor`: a menu at the pointer or on the pressed button, as a context menu or Shift+A.
    A context menu opens on the entry used last, else on its first entry. An Add popup (`PanelAdd`,
    `PanelAddTypes`) always opens on its first item, the search field. An entry that replaces data
    (`MenuAnchor.ReplacesData`) is never under the pointer.
  - `BesideEntry`: beside the entry that opens it, as a submenu.
  - `CenterOfWindow`: a popup in the middle of the window, as the About screen or the error dialog of the Log. A press outside closes it and does nothing else.
- A new place is a question for the owner. The question also says where the popup opens again after a move.
- The options are set per use: the title (`PopupTitle.Text`), the width (`PopupWidth`), the tip (`PopupTip.Shows`)
  and the close rule (`PopupClose`). Never a `Placement` or an offset on a popup.
- A control that opens a popup on a press declares it with `PopupPressDrag.Opens`. A press opens, a release after a move
  picks, a click keeps the popup open. An entry of a popup has a theme based on `Entry` that sets `PopupPressDrag.IsEntry`, as `EntryWithContent` does. A tooltip closes
  when the pointer enters it. `PressReleaseTests` keeps it so.
- A toggle that opens a dropdown is a `ToggleButtonPopup`. Its content is `PopupContent`; the width (`PopupWidth.MatchesButton`),
  the alignment (`PopupAnchoring.Alignment`), the place (`PopupAnchoring.Place`, `UnderButton` by default), the tip (`PopupTip.Shows`), the title
  (`PopupTitle.Text`) and the close rule (`PopupClose`) are set on the toggle. No view writes a `Popup` by hand:
  `PopupWiringGuardTests` keeps it so. An add menu opens `UnderCursor`, with the caption as its title. `Scan_EveryToggleOfAnAddMenu_OpensUnderCursor` keeps it so.
- A popup UnderCursor or CenterOfWindow with a title moves by a drag of its title, as a window does (`PopupMove`). A click on the title does nothing, and an open submenu closes. A move is not kept: the next open is at the place
  of its `PopupPlace` again. `PopupMoveTests` keeps it so.
- A scroll or a filter of the content does not move a popup. A popup `CenterOfWindow` stays in the middle when its size changes. `PopupSession` owns one open popup, and `PopupSessions` keeps the open popups of a window.
- The rules and the design are in docs/popups.md.

## Input

- A float value from 0 to 1 is a `SliderModulatable`, with no limits written. Every other number is a drag value.
  `SliderRuleTests` keeps it so for the views of the filters and of the texture sources.
- A slider and a drag value are not the same kind of control: a stitched group holds only sliders, or no slider.
  The same test keeps it so.
- A control with a temporary mode (an edit, a rename, a recording, a grab, a drag) implements `IModeTemporary`
  and ends it with `PressEndsMode`: a left press outside commits, a right press cancels and opens no menu
  (`PressRuleTests`).
- A search box names the control it filters with `SearchScope.Of`. A press inside that control keeps the
  focus in the box, so the user can keep typing (`ListGroupedSearchTests`).
