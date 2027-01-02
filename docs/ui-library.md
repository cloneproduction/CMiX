# The UI library

This file is a part of the development notes. The start is [DEVELOPMENT.md](DEVELOPMENT.md).

`CMiX.UI` holds what needs no Core class: the value editors, the color picker,
the text inputs, the panels, the popups, the menus, the drag code,
the converters and the theme. It does not reference `CMiX.Core` or the Studio.
`LibraryBoundaryTests` in CMiX.UI.Tests fails when it does.

A type belongs in the library when it uses no Core type and has no domain name. A
control binds to its data by property name only, for example `Value`, `Caption`
and `ResetCommand`.

An application uses the library in two steps:

1. Add `<ui:CMiXTheme />` to `Application.Styles`, after the base theme. The theme
   holds the tokens (colors, sizes, brushes, converters) and all the styles.
2. In AXAML, declare `xmlns:ui="https://github.com/cloneproduction/CMiX.UI"`. This
   one name maps all the namespaces of the library.

The folders and namespaces follow each other. Each folder has the name of one job. The top folders are
`Controls`, `Panels`, `Popups`, `Menus`, `Modes`, `Drag`, `Wheel`, `Search`, `KeyHints`, `Entries`, `FileDrop`,
`Scroll`, `Converters`, `Values`, `ColorMath`, `Positioning`, `Areas`, `Themes` and `VisualTree`. An attached property or a behavior is in
the folder of the types it serves, for example `PopupClose` in `Popups/Input`. `Popups` has three folders.
`Popups/Placement` holds where a popup opens: the anchor, the place and the rule (`PopupAnchoring`, `PopupPlacement`).
`Popups/Frames` holds what a popup looks like: the frame, the card, the tip and the title (`PopupFrame`, `TipContent`).
`Popups/Input` holds what a press does: open, close, move and pick (`OutsideClick`, `PointerAwayCloser`, `PopupPressDrag`).
`Drag` holds `ListBoxReorder`, `DragHandle`, `ResizeDrag` (a grip that changes the height of a body) and `CursorWin32`, the one place that calls user32.
`Themes` holds `Tokens` (the colors, the sizes, the brushes and the typography), `Styles`, `ControlThemes` (with
`Menu` and `Popups`) and `Templates` (the shared data templates and items panels).

`Controls` has one folder for each type of data that an editor changes. The names
come from the value editors of vvvv:

| Folder | The data | In it |
|---|---|---|
| `Number` | one number | `DragValue`, `SliderCMiX`, `NumericInput`, `DragValueInteger`, `RangeValue` |
| `Vectors` | several numbers | `EditorVector2`, `EditorVector3`, `EditorInteger2`, `SelectorAxis3` |
| `Toggles` | on or off; `ToggleButtonPopup` is a `ToggleButton` that owns its dropdown | `ToggleButtonCaptioned`, `ToggleButtonCMiX`, `ToggleButtonPopup`, `CheckMark` |
| `Buttons` | a press | `ButtonCaptioned`, `ButtonIcon`, `ButtonMomentary`, `ButtonSurface`, `ButtonSort` (the name of a column that sorts; its `Direction` is `None`, `Down` or `Up`) |
| `Choices` | one item of a fixed list | `ComboBoxCaptioned`, `ComboBoxCMiX`, `ComboBoxSearch`, `ListBoxCaptioned`, `ListBoxIcons` |
| `Texts` | text or an address | `TextBoxEditable`, `TextBoxIP`, `TextBoxResizable`, `IpAddressOnly`, `SelectOnFocus`, `TextBlockShadowed`, `TextBlockTrimmed` |
| `Paths` | a file or a folder | `ComboBoxPath` |
| `ColorPicker` | a color | `SelectorColor`, `ColorPickerFull`, `ColorPickerWheel`, `ColorPickerSliders` |
| `ColorRamp` | the stops of a gradient | `EditorRamp`, `RampEdit`, `RampStop` |
| `Curves` | the points of a curve | `EditorCurve`, `CurveEdit`, `CurvePoint`, `CurveText` |
| `Steps` | the bars of a step pattern | `EditorSteps`, `StepsEdit`, `StepsText` |
| `Graphs` | nothing: what the graphs share. `EditorGraphBase` watches the data of a graph editor and holds its `ResetCommand`. `GraphHistory` is a read-only graph of the last values, and it draws with `GraphFrame` | `EditorGraphBase`, `GraphFrame`, `GraphBands`, `TimeGrid`, `GraphHistory` |
| `Collection` | a list of items | `Card`, `ListCard`, `ContentControlNearView`, `EntryIcon`, `ListBoxCMiX`, `ListBoxRepository`, `ListBoxEditable` |
| `Pickers` | one item of a long list, with a search | `ListPicker`, `ListPickerSearch`, `ListGroupedSearch` |
| `Parts` | nothing: what every editor is made of | `AppIcon`, `Chevron`, `ContentCaptioned`, `ContentControlSlots`, `ContentIconName`, `ICaptioned`, `SelectorCaptioned`, `UserControlCaptioned` |

`NumberKind` holds the rules that differ between a decimal number and a whole number: `NumberKind.Decimal` and
`NumberKind.Integer`. The `Kind` of a `DragValue` is read only. A view that needs a whole number uses `ui:DragValueInteger`.
`DragValue`, `SliderCMiX`, `ToggleButtonCMiX` and `ButtonMomentary` have a `ShownValue`, which the control shows in place
of the stored value. It never changes the stored value: `Value`, or `IsChecked` of the toggle. When it is null, the control
shows the stored value. The `DisplayValue` of a `SliderCMiX` is the number for the fill and the text. Outside the limits, the
fill stops at the end and the text shows the real number.

## Attached properties and behaviors

- An attached property carries a value or a switch. It is a static class with a `Changed` handler.
- An attached property holds no object of its own. When it needs one, it installs a behavior.
- A `Behavior<T>` is an object with a lifetime (`OnAttached`, `OnDetached`). It has state for each instance and its own events.
- A view declares a behavior in `Interaction.Behaviors`. A style or a control theme sets it with a `BehaviorCollectionTemplate`.
- An attached property, a behavior and a converter go into the folder of their job, next to the
  types they serve. In CMiX.UI and in CMiX.Studio.Avalonia there is no `AttachedProperties` or `Behaviors` folder. A converter
  that serves the views of many folders stays in `Converters`.
- Popup logic with no XAML face is in `CMiX.UI/Popups`: `Popups/Placement`, `Popups/Frames` and `Popups/Input`.
- An attached property that serves one control family stays with that family, as `IpAddressOnly` in `Controls/Texts`.
- A state that a control is in reaches a style through a pseudo class. The owner that knows the state sets it.
- When the owner is outside the control, it sets the pseudo class through `IPseudoClasses`.
- A variant that XAML chooses is a class.
- A class with no user is removed. A state property with no reader is not registered.
- Static state follows the rule in `.claude/CLAUDE.md`, section Code patterns. `OutsideClick` has static state because an Avalonia class handler is static.

The project tree view, `PanelProjectTree`, is made of behaviors in `CMiX.Studio.Avalonia/Views/Tree/Input`. The view declares them in
`Interaction.Behaviors`, in the order that they watch the tree, and builds one `TreeContext`: its named controls, its lifetime, its
state and its Add panel. Each behavior derives from `TreeBehavior`. It watches the `ProjectTree` of the DataContext while the view is
in the visual tree (`OnWatch`, `OnUnwatch`), and finds a peer with `Part<T>()` when an event comes.

## Heights of lists and drop downs

A list or a drop down is as high as a whole number of entries, and the wheel stops on the top of an entry. No entry is
cut at the bottom when the entries have the same height. In a list with groups, the bottom entry can be cut. The height of an entry is the token `ControlHeightMD`. No file holds a height as a number. The
sizes come from the tokens in `Themes/Tokens/Geometry.axaml`:

- `ListBoxCMiX`: `MinItemCount` entries (the token `ListVisibleItems`), the spaces of `SpacingItem` between them, plus the top and the bottom of
  `ListScrollMargin`. The user can drag the strip under the list to make it taller. The height then goes by
  whole entries, and it never goes below `MinItemCount` entries. There is no largest height. `ShownItemCount` is the
  number of entries that the user chose with the strip. It binds two ways. The default theme draws a box around the
  list. The theme `ListBoxCMiXPlain` draws no box and keeps room for the scroll bar at the right.
- `ListBoxEditable`: `ListEditableVisibleItems` entries, the spaces of `SpacingItem` between them, and
  `ListEditablePadding` around them. The list has no scroll viewer, so it grows with its items.
- `ComboBox`: `ComboBoxVisibleItems` entries.

The attached property `ScrollStep` does the work for a `ScrollViewer`: `ItemHeight` is the height of an entry, `ItemSpacing` is the space between two entries and
`VisibleItemCount` is the number of entries. The wheel goes on to the panel around the list when the list is at
its start or end. To change how many entries a list shows, change its token. A new list takes its numbers from
the tokens too.

`ListBoxCMiX` builds only the visible entries, with the panel `ItemsPanelEntriesInView` (a `VirtualizingStackPanel`). The entries must
have one height. That panel sets no gap, so the theme of `ListBoxCMiX` gives each entry the whole gap below it. The layout rounds
these margins to the pixels of the display, so take the step from one entry to the next from `ScrollStep.PitchOfEqualItems`,
never from the tokens. An entry that the list builds during a scroll costs time. An entry is used again for another item, so an entry
keeps no state of its item. A list that needs every entry takes the panel `ItemsPanelEntries` and the theme of `ListBoxItem`.

## The scale of sizes

All the sizes of the UI come from one scale in `Themes/Tokens/Geometry.axaml`. No AXAML file holds a size as
a number: the test `SizeLiteralTests` fails for a new `Height`, `MinHeight`, `MaxHeight`, `Width`, `MinWidth`, `MaxWidth`,
`Opacity` or `StrokeThickness` that is a number. In every AXAML file, it also fails for a `Margin`, a `Padding`,
a `Spacing` or a `BorderThickness` that is a number.
It has a list of exceptions (`Allowed`), each with its reason, and the size of a `Window` is not checked.

XAML cannot add two tokens, so the tokens that follow `ControlHeightMD` are numbers, and `ScaleTokensTests` keeps
them in step with it:

| Token | Value |
|---|---|
| `IconSize` | `ControlHeightMD` minus 8. `ControlHeightXS` is an alias of it |
| `TextAreaHeight2` | 2 times (`ControlHeightMD` minus 4) |
| `FontSizeMD` | about half of `ControlHeightMD` |

To make the UI bigger or smaller, change `ControlHeightMD` and move the other tokens of the table by the same
amount. The test tells you which one is not in step. Even numbers keep the text and the icons on whole pixels.
The text size comes from `FontSizeMD`, which the style in `Styles/TopLevel.axaml` gives to every window and popup.
The font sizes are in `Themes/Tokens/Typography.axaml`. The opacities are in `Themes/Tokens/Opacity.axaml`.
The small parts that are not controls (`IndicatorSize`, `SplitterSize`, `ScrollBarSize` and the like) are separate
tokens and do not move with the scale.

## The content panel of a box

Every box of `ControlHeightMD` lays out its parts in one `DockPanelContent` (`Panels/DockPanelContent.cs`, its style in
`Styles/DockPanelContent.axaml`): a tree entry, a menu entry, a picker, a tab, a section header, a text field, a
DragValue and a slider.

- The box pads the panel with `PaddingContent` (4 at the start and at the end). The panel puts `SpacingContent` (4)
  between two parts. A part has no margin and no padding of its own.
- A part is an icon (`AppIcon` at `IconSize`, 16), the chevron (`Chevron`, also an icon of `IconSize`) or a text.
  A text part has `PaddingText` (1,0,1,2): 1 free at the sides, and the bottom 2 lifts the text 1 up.
- The style of the panel gives `PaddingText` to a `TextBlock` in the panel and to the `TextBlock` that a presenter in
  the panel makes. The style does not reach a presenter whose logical parent is the control. That presenter takes the
  shared templates of `Templates/DataTemplateText.axaml`.
- A framed box (an outline of 1) pads `PaddingContent` from its outer edge. The outline is inside the padding.
- A text at the start or at the end of a box, with no icon between it and the edge, starts its first glyph 8 from the
  outer edge: `PaddingContent` plus `SpacingContent`. The panel adds this inset, so no view and no token sets it.
  A text after an icon starts 25 from the edge.
- A part that hides with `IsVisible` takes its gap with it. A part that must not move the others turns transparent
  (`Opacity` 0).
- An icon button inside a field (the - and the + of a DragValue) has the theme
  `ButtonIconInField`: a box of `ControlHeightMD` with the margin `MarginHitArea` (minus `SpacingContent`). It takes
  `IconSize` of layout and keeps a hit area of 24.
- At a display scale of 175%, the `Padding` of a `TextBlock` rounds to other pixels than the `Padding` of a `Border`.
  A text that must stay on the pixel of another text (the shown text and the edit text of a name, a DragValue or a
  slider) is a `TextBlock` in a `Border` with `PaddingText`.
- `DockPanelContentTests` pins the layout. `TextInsetPixelTests` and `IconInsetPixelTests` measure the ink.

## Panels of a list

The panels in `Collection` get their data only through their own properties. They never
read the DataContext, so they know no Core class. The application sets the properties in its
own XAML, for example `Title="{Binding Name.Value}"`. The test
`CollectionPanelContractTests` fails when a binding in these files reads the DataContext.

- `Card` is an item of a list: a `Title`, a body, a toggle (`IsChecked`) and a close
  button. The header has no drag handle. A press on it follows `EntryPressRules`
  (`CMiX.UI/Entries`), the same table as an entry of the tree (`EntryTree`, through `TreeEntryPressRule`):
  a press has an `EntryPart` and the table says what it does. One difference: on a `Card`, a click on the
  triangle, the kind icon or the empty area opens or closes it, as a panel header in Blender, and also
  selects it. A click on the name only selects.

  | Part | Click | Double click | Drag past the threshold |
  |---|---|---|---|
  | `Disclosure` | opens and closes | nothing more | nothing |
  | `KindIcon` | nothing | opens and closes | nothing |
  | `Name` | selects | renames | moves the item |
  | `Empty` (after the name or the badges) | selects | opens and closes | moves the item |
  | `Toggle` (eye, mask, close) | its action | | nothing |

  `ListCard` is a list of them with an add button. It has a `SelectedItem`, as a `ListBox`.
  The application binds it to the manager (`SelectedItem="{Binding SelectedItem, Mode=TwoWay}"`).
  A click on a header raises `Card.HeaderClickedEvent`, the list sets `SelectedItem`, and the
  list sets `Card.IsSelected` of each card (the pseudo class `:selected`). The root of the `ItemTemplate`
  is a `Card` or the place of a card (`ContentControlNearView`). `CardPrepared` comes one time for each card that is made, not when a card goes to another item.
  `ListCard` is an `IFocusTarget`: the keys go to the control that had the focus last, else to the header of
  the selected card, which is made first when needed, else of the first card in the window, else to its add control.
- `ContentControlNearView` is the place of one card in `ListCardModifier`. It makes the card only when the place is near the view: 0.1 of the window height or less.
  A new list shows its places in the first frame, then each card near the view comes in a job of its own, so the keys and the mouse work between two cards.
  While the user drags the scroll bar faster than 3 view heights per second, a place makes no new card, and a card that is made already shows at once. The cards come when the drag is slower, still for 50 ms or released.
  Only a drag of the bar of the `ScrollViewer` around the cards counts (`ScrollBarDrag`): the wheel, the keys, a slider in a card and a scroll by code do not wait.
  A place with no card in the window draws the band of the header and the name of its item (`CardTitle`). The name is at the same pixels as on the card, in `TextMutedBrush` and with no shadow.
  A card far from the view is not made, also not in idle moments. Its place has the last height of an open or a closed card of that type
  (`CardHeights`, on the `ScrollViewer` around the cards), else the middle of the known heights, else 300 for an open card and 24 for a closed one.
  While the cards come, the highest part in view stays in its place: the scroll follows it (`CardScrollPlace`). The scroll bar can change its size when a new height is known.
  The card of an item that the user adds or moves comes in the same frame when its place is near the view or its item is selected. `ShowNow` makes a card for a key that goes to it.
  A card that is farther from the view than 0.35 of the window height leaves the window (`CardStay`), and so does a card inside a card that closes. It stays a logical child of its list (`ItemsControlCards`), so its bindings go on, and its place keeps its height.
  At most 24 cards stay out of the window for one `ScrollViewer`, with the cards inside them (`CardsOut`). When there are more, the one that is out for the longest time goes. Its place keeps the height.
  In a list with more than 24 items, a place near the view that has no card takes the card that is out for the longest time and has an item of the same type. So a scroll through a long list makes few cards.
  The card gets its next item before it loses the old one. `ViewModelToViewTemplateKept` keeps its view, but not a view with a height that the user gives (`TextBoxResizable`, `ListBoxCMiX`): that view is made again.
  A view that holds a state of its own clears it when its `DataContext` changes. The selected points of a curve, the active step and the active stop stay with their value (`EditorSelections` in the Studio): the card shows the selection of its item. A field with `TextEdit` forgets the texts for Ctrl+Z (`ReusedCardTests`).
  Near the view the same card comes back, in the layout pass of the scroll. A card that is gone is made again. A card stays in the window while it has the focus, a pressed button or an open popup.
  Until the cards near the view are in, `ListCard` keeps the height of the list before it, and `PanelInspector` keeps the height of the item before it. So the
  scroll place stays. A test that reads a card runs the jobs of the dispatcher first (`TestServiceProviderFactory.Pump`), and the card must be near the view.
  A test that reads every card makes its window high enough and calls `CardPlaces.AssertEveryOneIsInTheWindow`, or makes the cards with `CardPlaces.MakeEveryOne`, for an inspector with no more than 24 cards.
- `ExpanderIndented` is a group with a header. The header is an entry of `ControlHeightMD` that draws
  `EntryContent`, as an entry of the tree and the header of `Card` do: the `Chevron` in the disclosure cell,
  the name (`Header`, a string), the `Suffix` after the name and the `Toggles` at the right end. `Suffix` and
  `Toggles` are logical children of the section, so they take its DataContext. The control
  knows no kind. In the Studio, `SectionBadges.Items` and `SectionBadges.Category` put the badges of the tree
  (`BadgesKindCount`) into the `Suffix`: a closed section shows the icon of the kind with the number of items.
  Each section keeps its own `BadgesState` and lets go of the items when it leaves the visual tree.
  A `Card` shows the Modulator badge with the number of modulators that its item holds, in its own `Suffix`. The
  style `Shell/Themes/Styles/SectionBadges.axaml` of the Studio gives the list to `SectionBadges.Items` of every `Card`
  (`ModulatableToModulatorsConverter`). The row of the item in the tree shows the same number: both count with
  `KindCount.OfItems`. A section inside a card shows no Modulator badge. A host with no item shows no badge, and its
  name and its toggles stay in place.
- The body of a card or a section is a `PanelSectionBody`. Its padding is `PaddingSection` when nobody sets it (`Styles/PanelSectionBody.axaml`). A section in a body reaches the edges of the body.
  An open section at the bottom of a body gives the space below its last part, and the body gives none: there is one `PaddingSection`
  down to the border, also when three sections end together. A closed section gives none, so there the body gives it.
  Its rows are inset once, by its own body. A card of a list in a body stays inset as a row.
  A section in a body has square corners at every depth, open or closed: `ExpanderIndented` gets the pseudo class
  `:bleeds` when a `PanelSectionBody` is above it, with or without padding, and its header and its content take
  `ControlPosition.None`. A section at the bottom of a body with round corners has the same round corners (`:ends-round`). The sections in `PanelInspector` are square too.
  A section with no body above (the root of a panel, Preferences, the Gallery) keeps `CornerRadiusAll`.
  A body with no side padding gives no inset: the sections inside it take the inset of the body above.
  A view never pads its own root: the body around it gives the inset. The detail of `ListBoxRepository` is a
  `PanelSectionBody`, and `PanelInspector` has one around every item: no kind of item needs a template or a body of its own
  for its margin. The header of a section has no indent. `PanelInspectorInsetTests` measures every kind of item, and
  `ViewMarginTests` fails on `PaddingSection` or `PaddingPanel` in a view outside `Views/Shell`.
- A `PanelSectionBody` with the class `block` is a surface with the inset of a section and no header, as in Tempo and
  Network. Its content goes in the element `PanelSectionBody.Content`.
- `StackPanelSections` sets the gap between its children: two sections next to each other are `SpacingItem` apart,
  as two entries of the tree. A section, a `ListCard` or a control with `StackPanelSections.IsGroup` is a group: a group and the part next to it are `SpacingMD` apart.
  The gap starts at the lower edge of the section, open or closed: the body of an open section is a surface of its own.
  A hidden child and an empty view take no gap.
  A view or a nested `StackPanelSections` that shows a section at its edge counts as that section: the last section
  of a filter and the Blend of `PanelFilter` are `SpacingItem` apart.
  A stack that holds sections and rows is a `StackPanelSections`: `StackGapTests` keeps it so.
  `GapRuleTests` opens every view, every page of the Preferences and every item in the real inspector. It measures the gaps that the eye sees, over all the panels and
  down to the border of a section, and it finds a section that is cut at its sides (`DrawnGaps`). `StitchedSettingsTests` keeps two settings out of one `StackPanelPositioned`.
- The background of a section comes from `PanelSectionBody.Depth`, the number of bodies above it
  (`ExpanderIndentedDepth.axaml`). Depth 0 is `SurfacePanelBrush`, depth 1 is `SurfaceCardBrush`, depth 2 and more is
  `SurfaceRaisedBrush`. A body with `StartsSurface` starts the depth again at 1: the body of a `Card`. The body of
  `PanelInspector` does not count: `PanelInspector` sets the depth 0 for an item, and 1 for a filter and a texture. A view sets a `Background` on a section only when the section has another color on purpose.
- `Chevron` is the disclosure triangle of a card, a group or a menu. It draws the icon `Disclosure`, a path
  icon of `Icons.Geometries`, with `AppIcon` at `IconSize`, and it turns when `IsOpen` changes. It is a part of the
  content panel of its box, as every icon.
  `EntryIcon` is an entry with an icon, a name and a toggle. `ListBoxRepository` is a list
  with a delete button, an add area and the detail of the selected item.
- A variant of a panel is a theme, not a switch. The default theme of `Card` has a
  body that collapses, an eye and a close button. An application writes
  its own theme from the library parts (`ToggleButtonIcon`, `ToggleButtonVisibility`,
  `ButtonIcon`) and sets it with `Theme=`. A theme that does not
  use a property just leaves it out.
- The list is reordered only when the application sets `ListBoxReorder.Target` on it.
- `ListBoxEditable` is a list of items of one type, with a column of buttons on its right: add and
  remove, then move up and move down. The application sets the
  `ItemTemplate`, so an item can be a `DragValue`, a `SelectorColor` or any other editor. A button
  shows only when its command (`AddCommand`, `RemoveCommand`, `MoveUpCommand`, `MoveDownCommand`)
  is set. The remove and move commands get the
  selected item. When `ReorderTarget` is set, each entry has a drag handle. The `PanelRedisAddresses`
  view uses it for its list of addresses.
- A control that shows content of the application, such as `AddContent`, is a composed
  `UserControl` and not a templated control. A templated control takes over the template
  parent of the content that it shows in its template. Then a `TemplateBinding` inside that
  content, such as the owner type of the add panel of an entity, reads from the wrong
  control and finds nothing. `SectionEntityModifiersTests` keeps this case.
- A Studio control tells the library control which properties of the Core class to use.
  `ListCardModifier` is a `ListCard` of `Card` entries. `ListRepository` is a
  `ListBoxRepository` with the icon templates of the prefabs. `ModulatorHoverBehavior` tells
  a modulator that the pointer is over its panel, because the library panel knows no
  modulator.

Use `TextBlockShadowed` for a text, never a plain `TextBlock`. It draws its shadow itself, as a second copy of the letters one
screen pixel lower (`TextShadow`). `AppIcon` and `TextOutlined` do the same. The other texts, an `AccessText` and the text of a
`TextBox`, have the shadow as an effect. Each effect costs a layer of the graphics card, and a control that has an effect loses
the clip of its panel for its children. `TextShadowRuleTests` keeps this rule.

Use `TextBlockTrimmed` instead of `TextBlockShadowed` for a name that can be long, such as the name
of a file, a folder or a prefab. The text stays on one line and ends with "..." when it does
not fit. The full text shows on hover, but only while the text is cut. `ToolTipText` replaces
the hover text, for example with the whole path of a file.

To place a new control, ask "what data does it change?". A curve editor changes a
curve, so it gets a new folder `Curve`, even when the first use is a color adjustment.
The folder follows the data, not the screen. The screen is a view in the Studio.

A folder name is also a namespace, so it must not hide a .NET or Avalonia type that
the code in `CMiX.UI.Controls` uses by its simple name. That is why the folder for
colors is `ColorPicker`, not `Color`: the code uses the Avalonia type `Color`. For the
same reason the folders of the value kinds have plural names: `Paths`, `Texts`, `Choices`,
`Toggles` and `Vectors` hide no System type such as `String`, `Boolean`, `Enum` or `Path`.
There is no folder `TextBox`: it would hide the Avalonia `TextBox`.

## Names of the controls

The name of a control starts with the standard control or the thing it is, and ends
with what makes it different: `StackPanelPositioned`, `ExpanderIndented`,
`ComboBoxCaptioned`. All the variants of a control then sit together in a list and
in the autocomplete. The Color, Popup and Drag families work the same way.

- The ending `CMiX` marks the default CMiX version of a standard control:
  `SliderCMiX`, `ListBoxCMiX`, `ToggleButtonCMiX`. It derives from the
  standard control and keeps its API. A variant with a special purpose gets its own
  word instead, as `ExpanderIndented` does. A later variant never needs a rename.
- A control with no standard equivalent has its own name: `DragValue`, `RangeValue`,
  `EditorVector2`, `SelectorColor`.
- The dimension is a digit: `EditorVector3`, `EditorInteger2`, `SelectorAxis3`. Never 2D, 3D, XY
  or XYZ.
- The kind stays at the end for converters (`...Converter`) and for a real
  `Behavior<T>` (`...Behavior`). An attached
  feature has a plain name: `IpAddressOnly`, `SelectOnFocus`, `DragHandle`, `ScrollStep`.
  Its on/off switch is `IsEnabled`.
- The word `Captioned` is at the end of a name only when the control is the standard
  control with a caption added. `ButtonCaptioned` is a `Button` and
  `ToggleButtonCaptioned` is a `ToggleButtonCMiX`, so both keep the whole API of the
  standard control. `ComboBoxCaptioned` is a `UserControl` with a `ComboBox` inside, on
  purpose. It keeps its own `SelectedItem` and sends only real picks to the bound value.
  A plain `ComboBox` loses a selection that comes before its items, and it sends an
  empty selection to the bound value while its items are replaced.
  `ComboBoxCaptionedSelectionTests` keeps this protection.
  Two options mark entries of its list. `DisabledItems` greys out entries that the user cannot pick. `GroupStarts` holds the first entry
  of each group: the list shows a line above it. No line shows above the first entry of the list, or while the search field holds a text.
  The line is a `Separator`, as in a menu and under the title of a popup. It is not an entry: the keys and the pointer do not stop on it.
- `UserControlCaptioned` is the base of the other controls that have a `Caption`.
- The word `Value` ends the names of the editors of one value: `DragValue`,
  `RangeValue`. No standard control is called
  `Value`, so there is nothing to put first. These names stay as they are.
  `DragValueInteger` derives from `DragValue`, so its name starts with that kind.
- In the Studio, the ending `Modulatable` marks a control that takes modulators. An
  editor has a modulator button: `DragValueModulatable`, `SliderModulatable`,
  `VectorModulatable`. Their base is `UserControlModulatable`. The button is
  `ButtonModulatorAssign`. A panel has a list of modulators: `PanelModulatable` is the
  base of the modifier views.
- `VectorModulatable` is the one editor for every vector. It has a `Minimum` and a `Maximum`. A whole number vector
  sets `Minimum="1"` when it must not go below 1. `DragValueIntegerModulatable` has the minimum 1 by default.
- `FrameModulatable` is the shared frame of `ToggleButtonModulatable` and `ButtonMomentaryModulatable`.
- A Modulatable editor, a `SelectorColor` or a vector editor with no caption shows the label of its value (`Shell/Themes/Styles/CaptionStyles.axaml`).
  A view writes a caption only when it differs. `CaptionBindingTests` refuses `Caption="{Binding Label}"` on a Modulatable editor.
- `CMiXTheme` is the one name that keeps the brand in front, like `FluentTheme` in
  Avalonia.

`ComboBoxPath` chooses a file or a folder: a list of known items, a Browse button and a
drop of files from the file explorer. It only finds the path and raises `PathChosen`
and `PathsDropped`. It does not know what the path becomes. Its menu copies `SelectedPath`, and
Paste takes a path as Browse does. The Studio has
`ComboBoxAssetPath`, which turns the path into an asset of its repository. The drop
is done by `FileDropBehavior`, which any control can use. `TextureDropBehavior` of the
Studio is built on it.

## Names of the styles

A style (a `ControlTheme` with an `x:Key`) is named like a control: the control it
styles first, then what makes it different. `ButtonFlat`, `ToggleButtonIconBoxed`,
`ToggleButtonExpanderIndented`.

- No `Style` ending. The key is already a style.
- The default CMiX theme of a standard control has the type as its key: `x:Key="{x:Type ListBoxItem}"`.
  A control of that type names no theme and takes it. A theme based on it is `BasedOn="{StaticResource {x:Type ListBoxItem}}"`.
- A part of a control starts with the type of the part, then the control: `ToggleButtonExpanderItem`, `ThumbSliderBrightness`.
- A style keeps no Studio word. The Studio concepts (layer, modifier, prefab) stay in
  the Studio styles.
- `ResourceReferenceTests` fails when an AXAML file names a resource key that nothing
  defines.

## The colors of the states

A control has a color for each state, and the colors come from the role brushes in `Themes/Tokens/Brushes.axaml`.
`ThemeBrushes.Derive` writes the hover and pressed brush of every role from `HoverRules` when the theme loads.
No theme writes a grey for a state. To change a grey for the whole application, change the role.

| Kind | Controls | Idle | Under the pointer | Pressed | On |
|---|---|---|---|---|---|
| Surface | button, toggle, combo box, radio button | `SurfaceRaisedBrush` | `SurfaceRaisedHoverBrush` | `SurfaceRaisedPressedBrush`, none for a radio button | toggle, radio button: `SurfaceOnBrush`, under the pointer too |
| Check box | the box of `CheckMark` | `SurfaceRaisedBrush` | `SurfaceRaisedHoverBrush` | none | `AccentMutedBrush` |
| Value | drag value, slider, text field | `SurfaceInputBrush` | `SurfaceInputHoverBrush` | `SurfaceInputPressedBrush` | none |
| Scroll bar | the thumb | `OutlineWidgetBrush` | `OutlineWidgetHoverBrush` | `OutlineWidgetHoverBrush` | none |
| Entry | list item | `EntryRestBandBrush` | `EntryHoverBrush` | none | selected: `EntrySelectedBrush`, under the pointer `EntrySelectedHoverBrush` |
| Entry | combo item | transparent | `EntryHoverBrush` | none | selected: `EntrySelectedBrush`, under the pointer `EntrySelectedHoverBrush` |
| Entry | menu item | transparent | `EntryHoverBrush` | none | checked: `SurfaceSelectedBrush` |
| Entry | entry of `ListBoxEditable`, composable item | transparent | `EntryHoverBrush` | none | selected: `SurfaceSelectedBrush` |
| Icon only | eye, power, update, mask, tabs of icons | opacity 0.6 | opacity 1 | none | on or selected: opacity 0.9, under the pointer 1 |
| Entry of the tree | entry of `PanelProjectTree` | `EntryRestBandBrush` | `EntryHoverBrush` | none | selected: `EntrySelectedBrush`. See [tree.md](tree.md), The entries |

Every entry of CMiX shares one look, from the `Entry...` tokens: `EntryRestBand`, `EntryHover`, `EntrySelected` and `EntrySelectedHover` are white bands with alpha. `ControlHeightMD` is the one entry height and `IconSize` is the one icon size. The chevron, the icon and the name are parts of the content panel of the entry (`DockPanelContent`), `SpacingContent` apart. The icon buttons at the end of an entry are `SpacingIcons` apart (`StackPanelIcons`). The tree entries, the list entries (the theme of the type `ListBoxItem`, based on `Entry`), the menu entries, the headers of `ExpanderIndented` and the headers of `Card` use them.

The entry of the tree has more states: cursor, inspected, search parent and drag. [tree.md](tree.md), section The entries, holds the one description of its look.

A new control takes its colors from these tokens, in the same three steps. The project `CMiX.UI.Gallery` shows a
part of the controls in their states: the buttons, the pickers, the entries, the text fields, the expanders, the tabs, the ramp
and the curve. It does not show a `Card`, a list of cards, a vector editor or a step editor. Its four lists of greys change the
tokens while it runs.

## The theme file

The Studio reads `theme.json` from the directory of its executable. The shape is
`ThemeSettings` and the reader is `ThemeSettingsFile`, both in `CMiX.Studio.Avalonia/Shell/Settings/Theme`. Each value is a color as
Avalonia parses it, `#RRGGBB` or `#AARRGGBB`. Each key is one role of `Themes/Tokens/Colors.axaml`:

```json
{
  "Surface": { "Window": "#161616", "Side": "#1E1E1E", "Panel": "#1E1E1E", "Card": "#282828", "Toolbar": "#282828", "Raised": "#303030", "Input": "#1D1D1D", "Popup": "#181818", "SubBand": "#18000000", "On": "#555555", "Open": "#555555", "Selected": "#1FFFFFFF" },
  "Outline": { "Widget": "#3D3D3D", "Input": "#353535", "Popup": "#3A3A3A", "Tooltip": "#242424", "Panel": "#11FFFFFF", "Separator": "#414141" },
  "Text": { "Normal": "#E6E6E6", "Quiet": "#CCCCCC", "Muted": "#989898", "On": "#FFFFFF" },
  "Accent": { "On": "#5680C2", "Muted": "#4D6490" },
  "Slider": { "Fill": "#555555" }
}
```

`Text.Normal` is the role `Text`, `Accent.On` is `Accent`. Every other key is the object name and the key name, for example
`Surface.Card` is `SurfaceCard`. At startup `App` calls `ThemeColors.Apply` with the roles of the file. It writes the Color and
the Brush of each role into `Application.Resources`, which shadows the theme. A key that the file does not name keeps the
value of the theme. The hover and pressed keys of a changed role follow by `HoverRules`. A value that is not a color is
skipped. A missing file changes nothing.

## The roles of the theme

A role is a token that has the name of what a value is for, not of the value. A style and a view read a role. They never
read a primitive, such as `#FF414144`. Two roles can have the same value: `SurfaceOn` and `SurfaceOpen` are both
`#555555`. A theme can make them different. CMiX uses roles, as Material 3 does, with the values of Blender Dark Pro.

A role is **Family + Place + State**, in this order. Each word comes from a closed list below.

- The family says what the value paints: a fill, a line, a text, an icon.
- The place says where: a card, an entry, a popup. A role that is the same in every place has no place: `Text`.
- The state says when: on, hover, selected. A role at rest has no state: `SurfaceCard`.
- A brush has the name of its color and the suffix `Brush`: `SurfaceCard` and `SurfaceCardBrush`.
- A new word goes into a list first, with one line that says what it means. A word means one thing in every family.

```
Surface  Card            the fill of a card at rest
Surface  Entry   Hover   the fill of an entry under the pointer
Outline  Popup           the line around a popup
Icon     Category Muted  the icon of a category in a muted entry
```

| Family | What it paints |
|---|---|
| `Surface` | A fill: the background of an area, a control or an entry. |
| `Outline` | A line: the border of a control, an area, or the line between two areas. |
| `Text` | The foreground of a text. |
| `Icon` | The foreground of an icon. |
| `Accent` | The one hue of the UI: the drop line, a checked check box. |
| `Status` | The color of a status: good, needs attention, bad. |
| `Category` | The hue of a kind of item of the project, one for each `TreeCategory`. |

`Category` is a palette, not a role with places: `CategoryTexture`, `CategoryFilter`, `CategoryLayer`.

| Place | What it is |
|---|---|
| `Window` | The back of the main window, behind the panels. |
| `Side` | A side panel and the project tree. |
| `Panel` | An area of the window that holds other controls. |
| `Card` | One item of a list on its own surface: a layer, a modulator, a filter. |
| `Entry` | One horizontal line of a list, a tree or a menu. |
| `Control` | A button, a toggle, a drop down, a slider. Blender says widget. |
| `Input` | A text box and a number field. |
| `Section` | The body of an expander and the fill of a list inside a panel. Blender says panel_sub_back. |
| `Fill` | The filled part of a control: the fill of a slider, the accent as the fill of a checked box. |
| `Hint` | A text that helps and is not content: a shortcut, a key hint, a menu title, the empty line of a list. |
| `Toolbar` | A strip of controls or hints at the edge of a panel, as the key hint strip. Blender says header. |
| `Popup` | A menu, a flyout, a drop down list, the Add panel. |
| `Tooltip` | The card of a tooltip. |
| `Separator` | The line between two areas. |
| `Category` | The icon of a category (icon roles). |
| `Label` | An icon next to a text: a tab, a menu entry, a section. |
| `Button` | The icon of an icon button. |

The states have the names of the pseudo classes of Avalonia, in the words of CMiX.

| State | Pseudo class | What it is |
|---|---|---|
| (none) | | At rest. |
| `Hover` | `:pointerover` | Under the pointer. |
| `Pressed` | `:pressed` | Held down. |
| `On` | `:checked` | A toggle, a checked button or a selected joined choice. |
| `Open` | `:open` | An open drop down or an open menu title. |
| `Selected` | `:selected` | A selected entry. |
| `SelectedHover` | `:selected:pointerover` | A selected entry under the pointer. |
| `Dragged` | | An entry that the user drags. |
| `Muted` | `:muted` | An item that the user hid or turned off. Its icon and its text go grey. |
| `Disabled` | `:disabled` | A control that does not take input. |

- A role has no word for a strength, such as Quiet, Raised, Secondary or Faint. `Muted` is only a state. A weaker or a
  stronger step is a place or a state: `TextEntry` in place of `TextQuiet`, `SurfaceControl` in place of `SurfaceRaised`,
  `TextHint` in place of `TextMuted`.
- The word is `Control`, the word of CMiX, not `Widget`.
- The size tokens follow the same grammar, with no state: `PaddingContent`, `PaddingSection`, `SpacingItem`, `SpacingIcons`.
- The four icon roles (Label, Button, Category, Status) are the places of the family `Icon`. Only Category has a color
  token of its own. Label and Button take the Foreground of their parent.

A rename of a role follows these rules:

- A role name is a key of `theme.json` (`ThemeSettings`): the family is the section, the place and the state are the key.
  A rename keeps the old key as a fallback, so that a saved theme keeps loading.
- A rename changes the UI kit: run `docs/ui-kit/tools/Update-Tokens.ps1` again.
- One family is one step and one commit. The tests that name a token get the new name.

## Corners

A control draws its surface and its outline with one `BorderPositioned` (`CMiX.UI/Controls/Parts`). The part reads the place of the control (`PositionedControl.Position`, `Stitched` and `ColumnPosition`) and keeps round only the outer corners of a joined block. `CornerRadiusAll` in `Geometry.axaml` is the one radius, and `CornerRadiusNone` is the square corner. `theme.json` does not hold the radius. A fill that covers a part of a shape is a `BorderPositioned` with the place of the shape and `Corners="Start"` or `End`. `CornerPixelTests` measures the corners of every positioned control in a render. `CornerRuleTests` fails on another corner key, a corner number or a removed corner part in the AXAML. An exception is a line in its `Allowed` list, with its reason.

A slot draws nothing, so its content takes its position and its `Stitched` flag (`CMiX.UI/Positioning/ChildPositions.cs`).
A plain `Panel` or `ContentControl` in a positioned row is a slot. The wrapper of a list item is a slot too: the
`ContentPresenter` of an `ItemsControl` with a `StackPanelPositioned` or a `DockPanelPositioned` as its items panel. So
the rows of a list get their joined corners. The list sets `ui:PositionedControl.Stitched="True"`.

## Toggle buttons

A toggle shows that it is on in the way that fits its look. There are three families.

- A toggle with a surface has the fill `SurfaceOnBrush` when it is on, as the theme of the type `ToggleButton`,
  `ToggleButtonIconBoxed` and `ToggleButtonPopupSurface`.
- A toggle that is a check box shows a `CheckMark`. These are `ToggleButtonBox` and the theme of the type
  `ToggleButtonCaptioned`.
- A toggle that is only an icon has no surface. `ToggleButtonIcon` is the base of this family: the icon is dim
  while off (`OpacityIconIdle`), rests at `OpacityIconAction` while on and is lit under the pointer (1.0).
  `ToggleButtonVisibility` turns it around: checked is hidden, so checked is dim.
- A theme for one more icon toggle builds on `ToggleButtonIcon` and only sets the icon with `IconKey` in a style.
  A second icon for the on state is the same style under `:checked`. `ToggleButtonVisibility` (eye) and the
  mask toggle of the Studio do this.
- The opacity is always a style, never a value on the template. A value there beats every style, so the
  on and hover states would not show. `ToggleButtonIconTests` checks this.

## Progress bars

The theme of `ProgressBar` shows a number that the user cannot change, with the look of a slider. The class `warning`
gives the text the warning color. `ProgressTextFormat` gives the format of the text. Use it, not a read-only
`SliderCMiX`, for many numbers in a list: it has fewer parts.

## Scrolling

A click must not make a view scroll or jump. `CMiXTheme` turns off the two ways that Avalonia
scrolls on its own: `ScrollViewer.BringIntoViewOnFocusChange` (a click gives focus, and the view
scrolls to the control) and `ListBox.AutoScrollToSelectedItem` (a pick scrolls the list and the
views around it). A text box keeps its own setting. One ScrollViewer can turn the first one on
again with `BringIntoViewOnFocusChange="True"`.

The panels use the theme `ScrollViewerPanel`. When the content grows, Avalonia keeps the scroll offset. A part above
the view that grows or collapses still moves the content that the user sees.

The application connects three things to the library:

- `ValueDragSource.BeginDragHandler`, set in `App.Initialize`. It needs no container. See Views and folders in [DEVELOPMENT.md](DEVELOPMENT.md).
- `Icons.Register`. The library has the generic icon keys. The Studio adds its
  own in `StudioIcons.Register`, also in `App.Initialize`, before the XAML loads.
  `IconKeyTests` fails when an `IconKey` in the AXAML is not registered.
- `IReorderTarget`, the type of the attached property
  `ListBoxReorder.Target`. `ManagerReorder` implements it. `PrefabManagerToReorderTargetConverter`
  makes one for each view of a list.

The Studio has its own styles in `Shell/Themes/Generic.axaml` and its own converters in
`Shell/Themes/Converters.axaml`. They build on the library theme.

To add a control to the library:

1. Put the class in the folder of the data it changes. The namespace is the folder.
2. If it is a new namespace, add an `XmlnsDefinition` in `CMiX.UI/XmlnsDefinitions.cs`.
3. Put its control theme in `Themes/ControlThemes` and include the file in `Themes/CMiXTheme.axaml`.
   A selector style (`<Style Selector=...>`) goes into `Themes/Styles`.
4. Add a test in CMiX.UI.Tests. `ThemeTests` already loads every control with only
   `CMiXTheme`, so a missing resource fails there.

CMiX.UI.Tests has its own test application with only the base theme, the icon
styles and `CMiXTheme`. `PointerInput` is in `CMiX.UI.Tests/Support` and is linked
into the Studio tests.

The headless renderer cannot hit-test through a geometry clip. A test that presses an
editor with the mouse clears the clips first. See `ValueDragSourceTests`.
