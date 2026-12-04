# CMiX development notes

CMiX is a realtime graphic composition tool. It pairs a desktop Studio application, used
to build and control compositions live, with a vvvv gamma engine that renders
the output. The Studio and the engines exchange their state through a Redis
server, so composing and rendering can run on separate machines.

## Repo layout

- CMiX.Core: shared domain model and services (compositions, layers, prefabs,
  networking, undo) used by both the Studio and the engine.
- CMiX.UI: the controls, styles and helpers of the UI that do not need the
  model. It does not reference CMiX.Core. See "The UI library" below.
- CMiX.Studio.Avalonia: the Studio UI, built on Avalonia. It holds the views of
  the model and uses CMiX.UI for the generic controls. This is where active UI
  work happens.
- CMiX.Engine: the vvvv gamma patch that renders the composition output. The
  patch references CMiX.Core with a project dependency, so vvvv builds the
  project and gets its packages from it.
- CMiX.Console: a headless engine. It joins the sync and applies the updates,
  without a window.
- CMiX.Core.Tests, CMiX.UI.Tests and CMiX.Studio.Avalonia.Tests: automated
  tests for the shared model, the UI library and the Studio views respectively.

## Build

    dotnet build CMiX.Studio.Avalonia\CMiX.Studio.Avalonia.csproj

## Test

    dotnet test CMiX.Core.Tests\CMiX.Core.Tests.csproj
    dotnet test CMiX.UI.Tests\CMiX.UI.Tests.csproj
    dotnet test CMiX.Studio.Avalonia.Tests\CMiX.Studio.Avalonia.Tests.csproj

## Values, defaults and reset

The default of a value lives in its model, never in the control. A model holds
each value as a named property with its default. For example, BlurModel has
`Strength = ModulatableValueModel<float>.Of("Strength", 0.5f)`.

`ControlFactory.Create` builds a new control, loads a default model into it, and
calls `SetDefaults()` on every new value. This takes the loaded value as the
value that Reset restores. Then it loads the real model.

To add a value to a filter or a modifier:

1. Add a named property with its label and default to the model.
2. Add the value to `Bindables` in the constructor. Add a line for it in
   `ToModel` and in `FromModel`.
3. In a test, build the control with `ControlFactory.Create(typeof(X))`. Do not
   use `GetRequiredService<X>()`: a control that DI builds has no default.

`ControlRoundTripTests` fails when a value is missing in `ToModel` or
`FromModel`. `ResetMenuTests` (Studio tests) fails when an editor in a view has no
working Reset menu. `ValueResetMenuTests` (CMiX.UI.Tests) checks the editors alone.

A value editor shows a Reset menu only when it has a `ResetCommand`. The menu
does not open in edit mode. It does not open for a right-click in a popup below
the editor.

The editors with a Reset menu are `SliderCMiX`, `DragValue`,
`ToggleButtonCaptioned`, `ComboBoxCaptioned` and `ToggleButtonCMiX`. Use
`ToggleButtonCMiX`, not `ToggleButton`, for a toggle that edits a model value.
Bind the `ResetCommand` of an editor to the `ResetCommand` of the value.
`DragValueInteger` is a `DragValue` for whole numbers: it starts with `IsInteger` on and
steps of 1. It takes the same bindings as `DragValue`:
`Value="{Binding Name.Value}"` and `ResetCommand="{Binding Name.ResetCommand}"`.
An editor that is one part of a group (a vector) also takes a `ResetAllCommand`, and
its Reset menu then has a Reset All row. `ValueBindingTests` fails when a
`DragValue` or a `DragValueInteger` in an AXAML file has no `Value` binding.

## Views and folders

`ViewModelToViewTemplate` finds the view of a model by name. The view has the type
name of the model, for example `Blur` for the model `Blur`. It looks at the
controls in the namespace `CMiX.Studio.Avalonia.Views` and in its child
namespaces. The child namespaces `Areas`, `Controls`, `Dialogs`, `Lists`, `Menus`, `Modulation`, `Panels`,
`Settings` and `Windows` hold support controls, so the locator skips them. Two views with the same name
make the locator throw, and the message names both types.

The domain views keep the one namespace `CMiX.Studio.Avalonia.Views`, whatever the
folder. A view can move to another folder without a change to its namespace or its
`x:Class`. The folders are:

- `Views/Modulators`: the modulator views (`LFOModulator`, ...).
- `Views/Modulation`: the modulatable value editors (`DragValueModulatable`, `SliderModulatable`, ...)
  with the modulator assign button. They are support controls. Their namespace is
  `CMiX.Studio.Avalonia.Views.Modulation`, which the locator skips.
- `Views/Modifiers`: the modifier views. The subfolders `Camera`, `Color`, `Layer`,
  `Material`, `Text` and `Transform` follow `CMiX.Core/Modulation/Modifiers`.
- `Views/Areas`: the side panel `PanelSide`, the main tabs `PanelMainTabs` and their tabs.
- `Views/Panels`: the panels that are not the view of a model, for example `PanelInspector`
  and the project tree view `PanelProjectTree`.
- `Views/Tree`: the parts of the project tree view: the panel of the rows and the shared parts. The subfolder `Input` holds the behaviors. The Add panel of a row is in `Views/Menus`. The model hub `ProjectTree` and `TreeNode` are in `ViewModels/Tree`. The rules, the layout math and the drag snapshots are in the root folder `Tree`, one subfolder and one namespace per job: `Nodes`, `Kinds`, `Drag`, `Drop`, `Add`, `Layout`, `Move`, `Rows`. `Kinds` holds the kind colours and icons and their converters.
- `Views/Lists`: the lists of prefabs and of the repository, for example `ListPrefabSlot` and `SelectorPrefab`.
- `Views/Menus`: the main menu and the row menu `PrefabRowMenu`.
- `Views/Settings`: the settings panels, for example `SettingsSync` and `PanelOutputMappings`.
- `Views/Controls`: the Studio controls that are not views, for example the row of the tree
  `RowTree` and the parts of a view (`SettingsMeshBox`, `TabLayerCamera`).
  The generic controls are in CMiX.UI.

The names of the views and the controls follow the order rule in `.claude/CLAUDE.md`, section Names: the kind first, then the thing.

The `DataContext` of a value editor is the value it edits. On pointer down the editor hands it to `ValueDragSource.BeginDrag`, and the handler maps it to `IDraggable.BeginDrag`.
The test `EditorDataContextTests` pins this rule. The one exception is the `BPM` editor of `PanelTempo`.

The folders of CMiX.Studio.Avalonia have the name of a job. The rules for a new type
are in `.claude/CLAUDE.md`, section Folders and names of the Studio.

- `Notices`: what the Studio tells the user: the status message and the move blocked notice.
- `Prompts`: what the Studio asks the user: the save prompt `UnsavedChangesPrompt`.
- `Settings`: the files of the user: `studio-settings.json` and the shortcut file. `Settings/Theme` reads `theme.json`.
- `Session`: the running project: load, save, unsaved changes.
- `FileDrop`: the files that the user drops from disk: the rules of the tree (`TreeFileDropRules`) and the drop behaviors. The rules of a path (`PathDropRules`) are in `CMiX.Core/Assets`.
- `ViewModels`: the classes that a view binds.
- `Adapters`: the types that give a Core object to CMiX.UI: `ManagerReorder`, `RampEditSync`, `StrokeUndoScope`, `ValueDragOfEditor`.
- `Views`: the controls and the code that reads the visual tree. The sync views are in `Views/Sync`.
  `EnumValues` holds the lists of enum values for the combo boxes (`x:Static`).
  A behavior is next to the views it serves: the parts of `PanelProjectTree` are in `Views/Tree/Input`,
  `ModulatorHoverBehavior` is in `Views/Modulation`. The file drop behaviors are in `FileDrop`.
  The dialog window, its owner and its view locator are in `Views/Dialogs`. The keys and the focus between the panels are in `Views/Keyboard`. The window dock is in `Views/Windows`.
- `Tempo`: the master beat of the Studio: the clock sources, the tempo strip and the beat animation
  (`BeatAnimations`, `AnimatedDouble` and the beat converter).
- `Tree`: the rules, the layout math and the drag snapshots of the project tree, with the kind colours and icons in `Tree/Kinds`.
- `Themes`: `Generic.axaml`, the shared styles in `Styles`, the icons in `StudioIcons` and the converters in `Converters.axaml`.
  The control theme of a Studio control is next to its class, for example `Views/Controls/FrameMeshShape.axaml`.
- `DependencyInjection`: `AddCMiXStudio`, the one registration of the Studio graph that the app and the tests call.

## The UI library

`CMiX.UI` holds what does not need the model: the value editors, the color picker,
the text inputs, the panels, the popups, the menus, the drag code,
the converters and the theme. It does not reference `CMiX.Core` or the Studio.
`LibraryBoundaryTests` in CMiX.UI.Tests fails when it does.

A type belongs in the library when it uses no Core type and has no domain name. A
control binds to its model by property name only, for example `Value`, `Caption`
and `ResetCommand`.

An application uses the library in two steps:

1. Add `<ui:CMiXTheme />` to `Application.Styles`, after the base theme. The theme
   holds the tokens (colors, sizes, brushes, converters) and all the styles.
2. In AXAML, declare `xmlns:ui="https://github.com/cloneproduction/CMiX.UI"`. This
   one name maps all the namespaces of the library.

The folders and namespaces follow each other. Each folder has the name of one job. The top folders are
`Controls`, `Panels`, `Popups`, `Menus`, `Modes`, `Drag`, `Wheel`, `Search`, `KeyHints`, `Rows`, `FileDrop`,
`Scroll`, `Converters`, `Values`, `ColorMath`, `Positioning`, `Areas`, `Themes` and `VisualTree`. An attached property or a behavior is in
the folder of the types it serves, for example `PopupClose` in `Popups`. `Popups` holds the popup
logic and the popup frames: `OutsideClick`, `PointerAwayCloser`, `PopupAnchoring`, `PopupPlacement` and
`TipContent`. `Drag` holds `ListBoxReorder`, `DragHandle` and `CursorWin32`, the one place that calls user32.

`Controls` has one folder for each type of data that an editor changes. The names
come from the value editors of vvvv:

| Folder | The data | In it |
|---|---|---|
| `Number` | one number | `DragValue`, `SliderCMiX`, `NumericInput`, `DragValueInteger`, `RangeValue` |
| `Vectors` | several numbers | `EditorVector2`, `EditorVector3`, `EditorInteger2`, `SelectorAxis3` |
| `Toggles` | on or off | `ToggleButtonCaptioned`, `ToggleButtonCMiX`, `ToggleButtonPopup`, `CheckMark` |
| `Buttons` | a press | `ButtonCaptioned`, `ButtonIcon`, `ButtonMomentary`, `ButtonSurface` |
| `Choices` | one item of a fixed list | `ComboBoxCaptioned`, `ComboBoxCMiX`, `ComboBoxSearch`, `ListBoxCaptioned` |
| `Texts` | text or an address | `TextBoxEditable`, `TextBoxIP`, `IpAddressOnly`, `SelectOnFocus`, `TextBlockTrimmed` |
| `Paths` | a file or a folder | `ComboBoxPath` |
| `ColorPicker` | a color | `SelectorColor`, `ColorPickerFull`, `ColorPickerWheel`, `ColorPickerSliders` |
| `ColorRamp` | the stops of a gradient | `EditorRamp`, `RampEdit`, `RampStop` |
| `Collection` | a list of items | `Card`, `ListCard`, `RowIcon`, `ListBoxCMiX`, `ListBoxRepository`, `ListBoxEditable` |
| `Pickers` | one item of a long list, with a search | `ListPicker`, `ListPickerSearch`, `ListGroupedSearch` |
| `Parts` | nothing: what every editor is made of | `AppIcon`, `Chevron`, `ContentCaptioned`, `ContentControlSlots`, `ContentIconName`, `ICaptioned`, `SelectorCaptioned`, `UserControlCaptioned` |

### Attached properties and behaviors

- An attached property carries a value or a switch. It is a static class with a `Changed` handler.
- An attached property holds no object of its own. When it needs one, it installs a behavior.
- A `Behavior<T>` is an object with a lifetime (`OnAttached`, `OnDetached`). It has state for each instance and its own events.
- A view declares a behavior in `Interaction.Behaviors`. A style or a control theme sets it with a `BehaviorCollectionTemplate`.
- An attached property, a behavior and a converter go into the folder of their job, next to the
  types they serve. In CMiX.UI and in CMiX.Studio.Avalonia there is no `AttachedProperties` or `Behaviors` folder. A converter
  that serves the views of many folders stays in `Converters`.
- Popup logic with no XAML face is in `CMiX.UI/Popups`.
- An attached property that serves one control family stays with that family, as `IpAddressOnly` in `Controls/Number`.
- A state that a control is in reaches a style through a pseudo class. The owner that knows the state sets it.
- When the owner is outside the control, it sets the pseudo class through `IPseudoClasses`.
- A variant that XAML chooses is a class.
- A class with no user is removed. A state property with no reader is not registered.
- `OutsideClick` is the one static class with state, because an Avalonia class handler is static.

The project tree view, `PanelProjectTree`, is made of behaviors in `CMiX.Studio.Avalonia/Views/Tree/Input`. The view declares them in
`Interaction.Behaviors`, in the order that they watch the tree, and builds one `TreeContext`: its named controls, its lifetime, its
state and its Add panel. Each behavior derives from `TreeBehavior`. It watches the `ProjectTree` of the DataContext while the view is
in the visual tree (`OnWatch`, `OnUnwatch`), and finds a peer with `Part<T>()` when an event comes.

### Heights of lists and drop downs

A list or a drop down shows a whole number of rows, so no row is cut at the bottom, and the wheel moves it
by one row. The height of a row is the token `ControlHeightMD`. No file holds a height as a number. The
sizes come from the tokens in `Themes/Tokens/Geometry.axaml`:

- `ListBoxCMiX`: `MinItemCount` rows (the token `ListVisibleItems`), the spaces of `ListSpacing` between them, plus the top and the bottom of
  `ListScrollMargin`. The user can drag the strip under the list to make it taller. The height then goes by
  whole rows, and it never goes below `MinItemCount` rows. There is no largest height.
- `ListBoxEditable`: `MinItemCount` rows, or `ListEditableVisibleItems` rows when it is 0, the spaces of `ListSpacing` between them, and
  `ListEditablePadding` around them. The list has no scroll viewer, so it grows with its items.
- `ComboBox`: `ComboBoxVisibleItems` rows.

The attached property `ScrollStep` does the work for a `ScrollViewer`: `ItemHeight` is the height of a row, `ItemSpacing` is the space between two rows and
`VisibleItemCount` is the number of rows. The wheel goes on to the panel around the list when the list is at
its start or end. To change how many rows a list shows, change its token. A new list takes its numbers from
the tokens too.

### The scale of sizes

All the sizes of the UI come from one scale in `Themes/Tokens/Geometry.axaml`. No AXAML file holds a size as
a number: the test `SizeLiteralTests` fails for a new `Height`, `MinHeight`, `MaxHeight`, `Width`, `MinWidth` or `MaxWidth` that is a number.
In the files of the tree and of the scroll bar, it also fails for a `Margin` or a `Padding` that is a number.
It has a short list of exceptions, each with its reason, and the size of a `Window` is not checked.

XAML cannot add two tokens, so the tokens that follow `ControlHeightMD` are numbers, and `ScaleTokensTests` keeps
them in step with it:

| Token | Value |
|---|---|
| `ControlHeightXS`, `SM`, `XL`, `XXL` | `ControlHeightMD` minus 8, minus 4, plus 6, plus 10 |
| `IconSize` | `ControlHeightMD` minus 10 |
| `TextAreaHeight2` and `TextAreaHeight4` | 2 and 4 times (`ControlHeightMD` minus 2) |
| `FontSizeMD` | about half of `ControlHeightMD` |

To make the UI bigger or smaller, change `ControlHeightMD` and move the other tokens of the table by the same
amount. The test tells you which one is not in step. Even numbers keep the text and the icons on whole pixels.
The text size comes from `FontSizeMD`, which the style in `Styles/TopLevel.axaml` gives to every window and popup.
The font sizes are in `Themes/Tokens/Typography.axaml`. The opacities are in `Themes/Tokens/Opacity.axaml`.
The small parts that are not controls (`IndicatorSize`, `SplitterSize`, `ScrollBarSize` and the like) are separate
tokens and do not move with the scale.

### Panels of a list

The panels in `Collection` get their data only through their own properties. They never
read the DataContext, so they know no model. The application sets the properties in its
own XAML, for example `Title="{Binding PrefabService.Name.Value}"`. The test
`CollectionPanelContractTests` fails when a binding in these files reads the DataContext.

- `Card` is an item of a list: a `Title`, a body, a toggle (`IsChecked`) and a close
  button. The header has no drag handle. A press on it follows `RowPressRules`
  (`CMiX.UI/Rows`), the same table as a row of the tree (`RowTree`, through `TreeRowPressRule`):
  a press has a `RowPart` and the table says what it does. One difference: a click anywhere on the header
  of a `Card` opens and closes it, as a panel header in Blender.

  | Part | Click | Double click | Drag past the threshold |
  |---|---|---|---|
  | `Disclosure` | opens and closes | nothing more | nothing |
  | `KindIcon` | nothing | opens and closes | nothing |
  | `Name` | selects | renames | moves the item |
  | `Empty` (after the name or the badges) | selects | opens and closes | moves the item |
  | `Toggle` (eye, mask, close) | its action | | nothing |

  `ListCard` is a list of them with an add button. It has a `SelectedItem`, as a `ListBox`.
  The application binds it to the manager (`SelectedItem="{Binding SelectedItem, Mode=TwoWay}"`).
  A click on a header raises `Card.HeaderClicked`, the list sets `SelectedItem`, and the
  list sets `Card.IsSelected` of each card (the pseudo class `:selected`). This works when the
  `Card` is the root of the `ItemTemplate`.
- `ExpanderIndented` is a group with a header. The header is a row of `ControlHeightMD`, with a `Chevron`,
  an optional icon (`IconKey`, `IconBrush`), a `Count` at the bottom right of the icon, and a `Summary` that
  shows at the right when the group is closed. A header with none of them is the name alone. The control
  knows no kind: the Studio sets the properties from the kind of the node.
- `Chevron` is the disclosure triangle of a card, a group or a menu. It draws the icon `Disclosure`, a path
  icon of `Icons.Geometries`, with `AppIcon` at `IconSize`, and it turns when `IsOpen` changes.
  `RowIcon` is a row with an icon, a name and a toggle. `ListBoxRepository` is a list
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
  is set. `AddCommandParameter` is the parameter of the add command, and the other commands get the
  selected item. When `ReorderTarget` is set, each row has a drag handle. The `BeatStepModulator`
  uses it for its list of steps.
- A control that shows content of the application, such as `AddContent`, is a composed
  `UserControl` and not a templated control. A templated control takes over the template
  parent of the content that it shows in its template. Then a `TemplateBinding` inside that
  content, such as the owner type of the add panel of an entity, reads from the wrong
  control and finds nothing. `SectionEntityModifiersTests` keeps this case.
- A Studio control tells the library control which properties of the model to use.
  `ListCardModifier` is a `ListCard` of `Card` rows. `ListRepository` is a
  `ListBoxRepository` with the icon templates of the prefabs. `ModulatorHoverBehavior` tells
  a modulator that the pointer is over its panel, because the library panel knows no
  modulator.

Use `TextBlockTrimmed` instead of `TextBlock` for a name that can be long, such as the name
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

### Names of the controls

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
- The kind stays at the end for converters (`...Converter`), for a real
  `Behavior<T>` (`...Behavior`) and for static helpers (`...Helper`). An attached
  feature has a plain name: `IpAddressOnly`, `SelectOnFocus`, `DragHandle`, `ScrollStep`.
  Its on/off switch is `IsEnabled`.
- The word `Captioned` is at the end of a name only when the control is the standard
  control with a caption added. `ButtonCaptioned` is a `Button` and
  `ToggleButtonCaptioned` is a `ToggleButtonCMiX`, so both keep the whole API of the
  standard control. `ComboBoxCaptioned` is a `UserControl` with a `ComboBox` inside, on
  purpose. It keeps its own `SelectedItem` and sends only real picks to the model.
  A plain `ComboBox` loses a selection that comes before its items, and it sends an
  empty selection to the model while its items are replaced.
  `ComboBoxCaptionedSelectionTests` keeps this protection.
- `UserControlCaptioned` is the base of the other controls that have a `Caption`.
- The word `Value` ends the names of the editors of one value: `DragValue`,
  `RangeValue`. No standard control is called
  `Value`, so there is nothing to put first. These names stay as they are.
  `DragValueInteger` derives from `DragValue`, so its name starts with that kind.
- In the Studio, the ending `Modulatable` marks a control that takes modulators. An
  editor has a modulator button: `DragValueModulatable`, `SliderModulatable`,
  `Vector2Modulatable`. Their base is `UserControlModulatable`. The button is
  `ButtonModulatorAssign`. A panel has a list of modulators: `PanelModulatable` is the
  base of the modifier views.
- `CMiXTheme` is the one name that keeps the brand in front, like `FluentTheme` in
  Avalonia.

`ComboBoxPath` chooses a file or a folder: a list of known items, a Browse button and a
drop of files from the file explorer. It only finds the path and raises `PathChosen`
and `PathsDropped`. It does not know what the path becomes. The Studio has
`ComboBoxAssetPath`, which turns the path into an asset of its repository. The drop
is done by `FileDropBehavior`, which any control can use. `TextureDropBehavior` of the
Studio is built on it.

### Names of the styles

A style (a `ControlTheme` with an `x:Key`) is named like a control: the control it
styles first, then what makes it different. `ButtonRounded`, `ToggleButtonInlineLeft`,
`ToggleButtonExpanderIndented`.

- No `Style` ending. The key is already a style.
- `...Default` is the default theme of a popup or menu type: `ContextMenuDefault`,
  `MenuFlyoutPresenterDefault`.
- `...CMiX` is the default CMiX theme of a standard control whose bare name would be
  the Avalonia type name: `ListBoxItemCMiX`, `TabItemCMiX`, `GridSplitterCMiX`.
- A part of a control starts with the type of the part, then the control: `ToggleButtonExpanderItem`, `ThumbSliderBrightness`.
- A style keeps no Studio word. The Studio concepts (layer, modifier, prefab) stay in
  the Studio styles.
- `ResourceReferenceTests` fails when an AXAML file names a resource key that nothing
  defines.

### The colors of the states

A control has a color for each state, and the colors come from the role brushes in `Themes/Tokens/Brushes.axaml`.
`ThemeBrushes.Derive` writes the hover and pressed brush of every role from `HoverRules` when the theme loads.
No theme writes a grey for a state. To change a grey for the whole application, change the role.

| Kind | Controls | Idle | Under the pointer | Pressed | On |
|---|---|---|---|---|---|
| Surface | button, toggle, combo box, drag value, slider, scroll bar, radio button | `SurfaceRaisedBrush` | `SurfaceRaisedHoverBrush` | `SurfaceRaisedPressedBrush` | `AccentMutedBrush`, under the pointer too |
| Row | list item, combo item, menu item, composable item | transparent | `RowHoverBrush` | none | selected: `AccentMutedBrush`, under the pointer too |
| Icon only | eye, power, update, mask, tabs of icons | opacity 0.6 | opacity 1 | none | opacity 1 |
| Row of the tree | row of `PanelProjectTree` | `RowRestBandBrush`, a band from the indent | `RowHoverBrush`, a 3 px left mark in the kind color at 45 % | none | selected: `RowSelectedBrush`, a 3 px left mark in the full kind color, a white name |

Every row of CMiX shares one look, from the `Row...` tokens: `RowRestBand`, `RowHover`, `RowSelected` and `RowSelectedHover` are white bands with alpha. `ControlHeightMD` is the one row height and `IconSize` is the one icon size. The icon sits in a cell with the margin `RowIconMargin`, and two icons of a row are `SpacingIcons` apart (`StackPanelIcons`). The tree rows, the list rows (`ListBoxItemCMiX`, based on `RowItem`), the menu rows, the headers of `ExpanderIndented` and the headers of `Card` use them.

The row of the tree has three more states. Selected: the selected surface and a 3 px left border in the kind color (`RowLeftBorderWidth`). Cursor: a white frame of 1 px. Inspected: the kind color at 18 % as the surface, 25 % under the pointer (`CategoryPalette.ListTreeRowInspectedStrength`). Its text is `TextQuietBrush` at rest, `ForegroundBrush` under the pointer, `ActiveForegroundBrush` when selected and `TextMutedBrush` when hidden or dimmed. The colors of a drag and of the cursor come from the `ListTree...` tokens, and the color of its left mark comes from the kind of the row (`CategoryPalette`). A card shows the hover and the selected surface on its whole area. A selected row shows no cursor frame. During a drag, a row that can not take the drop has a fixed grey for its text and its icon, never an opacity.

A new control takes its colors from these tokens, in the same three steps. The project `CMiX.UI.Gallery` shows every
control in every state, and its four lists of greys change the tokens while it runs.

### The theme file

The Studio reads `theme.json` from the directory of its executable, next to `studio-settings.json`. The shape is
`ThemeSettings` and the reader is `ThemeSettingsFile`, both in `CMiX.Studio.Avalonia/Settings/Theme`. Each value is a color as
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

### Toggle buttons

A toggle shows that it is on in the way that fits its look. There are two families.

- A toggle with a surface (a box or a pill) turns its background to the accent color when it is on.
  These are `ToggleButtonRounded`, `ToggleButtonInlineLeft`, `ToggleButtonBox`, `ToggleButtonPopupSurface` and
  the others. They build on the base `ToggleButton` theme.
- A toggle that is only an icon has no surface. `ToggleButtonIcon` is the base of this family: the icon is dim
  while off (`OpacityIconIdle`), rests at `OpacityIconAction` while on and is lit under the pointer (1.0).
  `ToggleButtonVisibility` turns it around: checked is hidden, so checked is dim.
- A theme for one more icon toggle builds on `ToggleButtonIcon` and only sets the icon with `IconKey` in a style.
  A second icon for the on state is the same style under `:checked`. `ToggleButtonVisibility` (eye) and the
  mask toggle of the Studio do this.
- The opacity is always a style, never a value on the template. A value there beats every style, so the
  on and hover states would not show. `ToggleButtonIconTests` checks this.

### Scrolling

A click must not make a view scroll or jump. `CMiXTheme` turns off the two ways that Avalonia
scrolls on its own: `ScrollViewer.BringIntoViewOnFocusChange` (a click gives focus, and the view
scrolls to the control) and `ListBox.AutoScrollToSelectedItem` (a pick scrolls the list and the
views around it). A text box keeps its own setting. One ScrollViewer can turn the first one on
again with `BringIntoViewOnFocusChange="True"`. A change of the total height, for example a
panel above the click that grows or collapses, still moves the content. `ScrollOffsetKeep`
restores the offset when the height grows. The theme `ScrollViewerOverlayKeepOffset` applies it. `ScrollStabilityTests` shows both behaviors.

The application connects three things to the library:

- `ValueDragSource.BeginDragHandler`, set in `App.Initialize`. It needs no container. See above.
- `Icons.Register`. The library has the generic icon keys. The Studio adds its
  own in `StudioIcons.Register`, also in `App.Initialize`, before the XAML loads.
  `IconKeyTests` fails when an `IconKey` in the AXAML is not registered.
- `IReorderTarget`, the type of the attached property
  `ListBoxReorder.Target`. `ManagerReorder` implements it.

The Studio has its own styles in `Themes/Generic.axaml` and its own converters in
`Themes/Converters.axaml`. They build on the library theme.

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

## Menus and popups

Every menu and popup has one look. The control `PopupFrame` holds it: the dark card of `SurfacePopupBrush` with the outline `OutlinePopupBrush`, no shadow, and the padding. No other file defines this look. A row of a menu can show a shortcut, an arrow and a warning color (see `ContextMenu.axaml`).

| Popup | Theme | Use |
|---|---|---|
| Context menu | `ContextMenuDefault` | `<ContextMenu Theme="{StaticResource ContextMenuDefault}">`. It opens `UnderCursor`. |
| Menu popup | `MenuFlyoutPresenterDefault` | A `MenuFlyout` with this `FlyoutPresenterTheme`. |

The themes and `PopupFrame` are in CMiX.UI.

`ContextMenuDefault` and `MenuFlyoutPresenterDefault` derive from the theme `MenuBasePanel`. A row is a `MenuItem` with the theme `MenuItemContext`. A row with the header `-` is a separator. A row with `IsChecked` has the accent background.

A `MenuFlyout` whose rows come from a list needs one `ObservableCollection` that the code updates in place. A new `ItemsSource` does not refresh a menu that was shown before. `ButtonModulatorAssign` is an example.

`PopupThemeGuardTests` fails when a `ContextMenu`, a `Flyout` or a `MenuFlyout` in an AXAML file of the Studio or of CMiX.UI does not use one of these themes.

### Open a popup with a toggle button

A `Popup` that a `ToggleButton` opens uses the attached property `TogglePopup.Toggle`:

```xml
<ToggleButton x:Name="MyToggle" />
<Popup ui:TogglePopup.Toggle="{Binding ElementName=MyToggle}">
```

The popup is open while the toggle is checked. The property sets the placement target, switches the light dismiss off and sets the place `UnderButton`, so `PopupClose` closes the popup. Do not set these by hand. `ToggleButtonPopup` is a ready-made toggle with a popup. `PopupWiringGuardTests` fails when a `Popup` outside the Themes folder does not use the property.

### A click outside only closes

`OutsideClick` holds one rule for the whole application: a press outside the open popups (a popup, a dropdown, a menu, a flyout) only ends them. The control under the pointer gets neither the press nor its release, so a click outside does not select a row, and a right click outside opens no menu. A press outside a popup with a value in edit mode only ends the edit, and the next press outside closes the popup. A press in a popup closes the popups that opened after it, such as the Add panel beside a menu. A tooltip does not count. The Studio, the Gallery and the UI tests install it at start (`OutsideClick.Install`). A control whose press only ends what it does takes the press with `OutsideClick.Take`: a right click while a name is renamed cancels the rename and does nothing else.

`PopupPressDrag` holds the rule of the press, the drag and the release, as in Blender. A press opens a ComboBox, a toggle popup, a flyout of a button, a menu of the menu bar or a context menu (on the right press). Drag to a row and release to pick it: a ComboBoxItem or a ListBoxItem is selected, a MenuItem or a Button is clicked, and the popup closes. A release before the pointer moved `PickDistance` (4) keeps the popup open, so a click opens it and a second click picks. The rows under the dragged pointer get the class `highlighted` (a MenuItem is selected). A right press that opened a menu opens no second menu on its release. Install it after `OutsideClick` (`PopupPressDrag.Install`).

### Press and release

A control that opens a popup on a press declares it with `PopupPressDrag.Opens`. The property sets `ClickMode.Press`. The hook of `Button.Flyout`, `TogglePopup` and the style of the ComboBox use it. A press opens the popup. A release after a move of `PickDistance` (4) picks the row under the pointer. A release before that keeps the popup open.

A row of a popup has `PopupPressDrag.IsRow` (the theme `RowItem` sets it). A release on a row raises `PopupPressDrag.PickEvent` on it, and the owner of the row handles the pick.

`PressReleaseTests` keeps the contract. It opens every opener of the Studio, presses it, drags to a row and releases, and clicks it twice. A new opener goes into `OpenerNames` of the test. `PopupWiringGuardTests` finds each `PopupAnchor.Button(name)` in C# and fails when the control of that `x:Name` does not set `PopupPressDrag.Opens`.

A tooltip never blocks the pointer. `ToolTipDefaults` closes a tooltip on `PointerEntered` of the tooltip and on a press on it.

### Close when the pointer goes away

A popup, a flyout or a context menu that `PopupAnchoring` places at a `PopupPlace` closes when the pointer moves away from it. `PopupClose` holds this rule. Set `PopupClose.ClosesOnPointerAway` to false to switch the rule off. A `TogglePopup` sets it with `TogglePopup.ClosesOnPointerAway`. A click on a button in the popup also closes it. `OutsideClick` owns the press outside the popup.

`PopupClose` uses the class `PointerAwayCloser`. A popup that `PopupClose` watches is a child of the popup that holds its target, so the pointer on the child is near the parent, and a pick in the child closes both.

The pointer is away when it is farther than `PointerAwayDistance` (the same name on `TogglePopup` and on `PopupClose`) from the content and from the control that opened it. The default is 64. The pointer on the control that opened the popup is never away, also when the control is much wider than the popup. After the user types in a text box of the popup, the popup stays open, because a close would lose the text. The rule only checks the distance when the pointer moves.

A press on the row of a submenu, or on the row that a flyout opens beside (the Add row and its Add panel), counts as a press in that popup, so the popup stays open. `OutsideClick` turns off the light dismiss of that popup while it is open and gives it back when it closes, so `OutsideClick` is the one rule that closes it. A top row of the menu bar is the exception: a press on it still closes its menu, and its popup keeps its light dismiss.

### Move a menu by its title

A popup that opens `UnderCursor` and has a title moves by a drag of its title, as a window does. `PopupMove` holds this rule. The application installs it once. Its handlers sit on `PopupSurface`, the control that holds the title. A move past `DragStartRules.Distance` starts the drag. Then the title holds the pointer and the open submenus close. `PopupMove` calls `PopupAnchoring.MoveBy` in device independent pixels. The card stays inside the working area of the screen, as it does on open. A click on the title does nothing. `Close` clears the move, so the next open is at the cursor. `PopupMoveTests` keeps the contract.

### Test a press on a popup

A test of a press or a drag uses the headless mouse on the top level (`MouseDown`, `MouseMove`, `MouseUp`), so the hit test runs. `RaiseEvent` on a part skips the hit test. The headless platform draws a popup inside the window, so a handler on the window never sees a press inside a popup. To test `OutsideClick`, route the press to the top level, as `PopupCloseTests` and `OutsideClickTests` do. `PopupMoveInputTests` holds the real input tests of the move.

### The four places of a popup

Every popup, flyout, menu and context menu opens with `PopupAnchoring` at one `PopupPlace`. The place is the strategy;
`PopupAnchoring.Use(host, place, anchor)` is the one entry point, and a style or a view can set `PopupAnchoring.Place`.

| Place | Anchor | Where the card goes | Users |
|---|---|---|---|
| `UnderButton` | `PopupAnchor.Button` | Joined under the button, its left edge on the left edge of the button (`PopupAnchoring.Alignment` End: the right edges). Up only when there is no room below. With `PopupTip.Shows`, the card is not joined: it keeps its corners and its tip points at the middle of the button. | ComboBox lists, toggle popups, the main menu bar, the + of the tree, the modulator dot (with a tip) |
| `UnderCursor` | `PopupAnchor.Point` | The anchor row on the point: the row used last (`MenuAnchor`), else the default row. | Context menus, Shift+A, W, Resolve Sync |
| `BesideRow` | `PopupAnchor.Row` | Beside the card that holds the row, the first row (or the search field) at the height of the row. Left when there is no room on the right. | Submenus, the Add panel of a row, Ctrl+Right |
| `CenterOfWindow` | `PopupAnchor.Button` | The middle of the card on the middle of the window of the anchor. For a control in a popup, the window is the window that opened the popup. A press outside closes it and does nothing else (`OutsideClick`). | The About screen |

The options are set per use: `PopupTitle.Text` (a title row), `PopupWidth` (`MatchesButton`, `LeastWidth`, at most
`PopupMaxWidth`), `PopupTip.Shows` (a tip that points at the anchor; the gap grows by `PopupTip.Depth`) and the close
rule of `PopupClose`. An `UnderButton` popup has the width of its content, from `LeastWidth` (`PopupMinWidth` when not set) to
`PopupMaxWidth`. `PopupWidth.MatchesButton` is for lists: the popup is then as wide as its button. A new place is a question for the owner. `PopupWiringGuardTests` fails on a popup with no place,
on a `new Popup`, `new Flyout` or `new ContextMenu` outside `CMiX.UI/Popups`, `CMiX.UI/Menus` and `PanelAdd`, and on a
`Placement` or an offset on a popup.

The rules that the shared parts keep:

1. The anchor row is placed after the layout: a second placement runs after the arrange.
2. The side is chosen on open and held while the popup is open. A new `Use` on the same host replaces the old place.
3. A card that does not fit gets a max height and scrolls. The bounds are the working area of the screen.
4. The point under the cursor is never stale: `CursorPoint.Of` (a context request), `OfPointer` (a key while the
   pointer is over the control), `OfFocus` (a key with no pointer).
5. A popup opened from a popup is its child: the pointer on the child is near the parent, and a pick closes the chain.
6. A close gives the focus back to the control that opened the popup.
7. A pick closes the popup (`PopupClose.RaisePicked`).
8. The close rules are set per use (`PopupClose.ClosesOnPointerAway`, `PointerAwayDistance`).
9. A button opens its menu on the press (`PopupPressDrag`).
10. A row that replaces data (`MenuAnchor.ReplacesData`) is never the anchor row.
11. The anchor is frozen while the popup is open.
12. The main menu bar is one target: a move along the bar keeps the menu open.

### The card, the tip and the place of a popup

A tooltip and the Add panel use one card. A menu uses the same colors. These parts are in CMiX.UI:

- `PopupCard` is the content of a tooltip or a panel: a dark card with an outline of `OutlineThickness`, the room of `PopupFrame.ShadowMargin` around it for the tip, and a tip that is hidden until the placement shows it. Its colors are the tokens `SurfacePopupBrush` and `OutlinePopupBrush` (`OutlineTooltipBrush` for a tooltip). Its padding is the token `PopupCardPadding`. `PopupFrame` has the same fill and outline, so a menu and a card look alike.
- `PopupTip` is the small triangle on one edge of the card. `PopupCard.Place` puts it on the edge that faces the anchor, at the offset that the placement gives. With `PopupTip.Shows`, `PopupAnchoring` gives the tip through `PopupDecorations`: it calls `PopupCard.Place` on the card of a flyout and `PopupFrame.Place` on the frame of a menu. Without it, the card or the frame hides its tip.
- `PopupPlacement.Place` is the one rule that puts a card next to an anchor. It has no UI, so a test can check numbers. It takes the anchor, the size of the card, the room that the card may use, the wanted side (top, bottom, left or right), the gap (8) and the margin (8). The card goes on the wanted side. With no room there, it goes on the opposite side. With room on neither side, it goes on the side with more room. Along the side, the card follows a point (`Along`), stops at the margin, and the tip keeps pointing at the point.
- `PopupAnchoring` applies the rule to a tooltip, a popup, a flyout or a context menu. Avalonia asks for the place with a callback and gives the size of the popup and the control. `PopupAnchoring` turns them into a request, runs the rule, and gives the corner of the card back. The coordinates are those of the window of the control, in device independent pixels. For a control inside a menu, the window is the popup of the menu. The room is the working area of the screen of the control. A popup is larger than its card by the room around the card (`PopupFrame.ShadowMargin`, where the tip lies), and `PopupAnchoring` takes that room out.

Avalonia asks for the place again when an offset of a tooltip or a popup changes. A change of `PopupAnchoring.Along` alone moves nothing. A tooltip sets `Along` from the pointer until it opens, then it stays where it opened.

### Tooltips

A view sets `ToolTip.Tip` and nothing else. `ToolTipDefaults` gives the control the placement when it gets a tip:

- The tooltip opens 8 pixels from the control and never covers it. It opens at the pointer along the control and its tip points at the pointer. It stays where it opened. Near the edge of the screen it stops 8 pixels from the edge. With no room below, it opens above.
- `ToolTipDefaults.Side` sets the side of one control: `Bottom` by default, `Right` or `Left` for a control in a strip at the side of the window. A tooltip at the side opens at the pointer in y.
- A control that has its own `ToolTip.Placement` keeps it. `ToolTipSourceTests` fails when an AXAML file sets the placement or an offset of a tooltip.
- A plain string shows as a title. A `TipContent` shows a title, a shortcut, a description, the reason why a control is disabled, and a footer. A line that is null is not shown. The reason has its own color.
- `ButtonIcon` builds the `TipContent` from `Tip`, `TipShortcut`, `TipDescription` and `DisabledReason`. The reason shows while the button is disabled, also when a command disables it, and the tooltip then shows on a disabled button. The toolbar of the tree binds `TipShortcut` to the shortcut map, so a changed shortcut shows in the tip.

### The Add panel

The Add panel adds something under a node of the tree. One `PanelAdd` serves each place that opens it. It is in the Studio, and it uses the list `ListGroupedSearch` of CMiX.UI.

- `ProjectTree.GetAddGroups` gives the same groups for every node: Layer, Content, Texture, Filter, Modifier and Project. An entry that the node cannot take is there with `Enabled` false. `PanelAdd` leaves out the entries that are not enabled and the groups that stay empty, so the panel shows only what the node can take. What a node can take comes from what it holds (`TreeGroup.GroupsOf`, see `AvailableAdds`). The composition is always enabled. The rows of the panel have a square in the color of their kind (`PickerItem.Kind`), no icon.
- The key `List.Add` is bound in the main window to `ProjectTree.AddAtTargetCommand`. It runs on the condition of every tree key (`CanRunTreeKey`, see The keys of the tree), and it calls the hook `AddAtTarget` of the active view (`TreeViewHooks`). The view opens the Add panel of the target row (`TargetNode`) `UnderCursor`, with the title Add. The add picked last is on the point, else the search field. The point is the pointer while the pointer is over the tree (`TreeLastPointer.IsOverTree`), else the middle of the target row, else the middle of the focused control.
- The key `Tree.Menu` (W) is bound in the main window to `ProjectTree.OpenMenuAtTargetCommand`. It runs on the same condition. The view opens the menu of the target row, or the menu of the project when there is no target, `UnderCursor` on the same point as `List.Add`. The row used last is on the point. The Menu key raises `ContextRequested` with no pointer place, and the menu of the focused row opens on the middle of the row. A right click opens the menu with the row used last on the pointer and puts the cursor on the clicked row. The key `Tree.Expand` (E) runs `ProjectTree.ToggleExpandTargetCommand` on the same condition.
- `ListGroupedSearch` shows a search field and the groups with their number of rows. A group with more than 8 rows starts closed. The search opens every group that has a match. It knows no type of the app: the owner gives `PickerGroup` and `PickerItem` and gets the picked row back. The keys of the search field and the cursor over the rows are in `PickerKeys`, the part that `ListGroupedSearch` and `ListPickerSearch` share.
- `PanelAdd.Open(PopupPlace, PopupAnchor, groups, PanelAddOptions)` opens the panel at a place of `PopupAnchoring`. `BesideRow` puts the search field on the row, on the right of the card of the anchor, or on the left when there is no room. `PanelAddOptions.ShowsTip` gives the card a tip that points at the anchor (`PopupTip.Shows`). A pick closes the panel, then runs the add.
- `PanelAddOptions.ShowsSearch` (default true) shows the search field. The + of the tree opens the panel with false, as the Add menu in the header of the Blender 3D view. Shift+A, the Add row and Ctrl+Right show the search field at the top.
- Three places open it: the Add row of the menu of a row (to the right of the menu), the Add button of the toolbar over the tree (`UnderButton`, joined under the button, with the title Add), and the shortcut `List.Add` (Shift+A), which opens the panel at once. Nothing adds a composition at once: with nothing selected, the button and the menu of the project open a panel with the Composition entry. Every group of the panel is open.
- The Add row of a menu is made by `PrefabRowMenu` from an `AddMenuRow`. The pointer on the row for a short time, a click, Enter and the Right key open the panel. The pointer on another row closes it. The menu and the panel close together, except for Escape in the panel, which closes only the panel. The panel is a child of the menu in `PopupClose`, so the pointer on the panel is not away from the menu, and a pick in the panel closes the menu too.

A test that opens a menu at the pointer must put the pointer at the left of the window first. A menu opens at the pointer, and the panel opens to its right, so a pointer that moves right with each click takes the panel out of the window. A click on a row of a popup in a headless test needs a pointer move onto the row first.

## The project tree

The tree shows the project: compositions, layers, entities, cameras, lights, textures, filters and modifiers as rows. The modulators are not rows: the inspector of their owner shows and adds them. The user selects, searches, adds, removes, moves and drags rows. The design of the view is in `docs/tree-port-plan.md`.

### The two hubs

The tree has two halves. Each half is a hub that owns small parts. A part has one job and its own state.

```
 MainWindow key bindings, toolbar, search box, inspector
            |  bind to
            v
 +------------------------------+     requests (8 events)     +-------------------------------+
 |  ProjectTree  (model hub)    | --------------------------> |  PanelProjectTree (screen hub) |
 |  ViewModels/Tree             | <-------------------------- |  Views/Panels                  |
 |  one ObservableObject,       |     hooks (TreeViewHooks,   |  one UserControl,              |
 |  six partial files           |      one set per view)      |  behaviors in Views/Tree/Input |
 +------------------------------+                             +-------------------------------+
            |  owns                                                       |  owns
            v                                                             v
   TreeSearch, TreeEdit, TreeOpenState, ...                 TreeKeyInput, TreeRowClick, TreeMenus, ...
            |  read and write                                             |  read
            v                                                             v
   Project, PrefabManager lists, UndoManager (CMiX.Core)      PanelTreeRows, RowTree rows
```

- `ProjectTree` is the model hub. It is the one object that XAML binds. Its surface is in partial files, one for each concern. It holds the bound state and the commands. The parts hold the logic. The view uses its commands, the gate `CanRunTreeKey`, the `Tree.*` shortcuts and the requests. The view has no model of its own.
- `PanelProjectTree` is the screen hub. It builds one `TreeContext` and attaches its `TreeViewHooks` to the tree while it is in the visual tree. Its XAML declares the behaviors that do the work. It holds no logic.
- The model never touches the screen. When the model needs the screen (reveal a row, open a menu, start a rename, start a grab), it calls a hook action of the active view (`TreeViewSet.ActiveView`). `TreeScreenRequests` answers. `SearchFocusRequested` stays an event, because `TextBoxSearchTree` also answers when no tree view is attached.
- `TreeViewState` holds what the view knows: the pointer is over the tree, the tree has the focus, a text box has the focus, the focus is in another panel, the panel has the focus. The view pushes these values. Each view gives its own set of hooks. `TreeViewSet` holds them, picks the active view and reads the values. Two views can show one tree.
- Every key command goes through one gate, `CanRunTreeKey`, in `ProjectTree.Commands.cs`.

### Where the data comes from

A `TreeNode` is one row. It wraps one `IControl` item of a `PrefabManager` list (a layer, an entity, a filter) or one `TreeGroup` (a list such as "Entities"). The rows follow their lists: an add, a remove or a move in the list changes the children of the row. The tree never writes a model and never saves. It changes the project through the list methods (`AddItem`, `RemoveItem`, `MoveItemTo`, `DuplicateItem`). The undo goes through `UndoManager`, so a move in the tree is one undo step, as a move in a list.

A row has small types: `RowCounts` (the kind counts, the hidden count and the missing count, each one bubbles up to the parent) and `DragLook` (the look of a row during a drag). The row computes its own search look. The row reports to the hub through the methods of `ITreeNodeOwner`, so the row never holds the whole tree.

### The folders

- `ViewModels/Tree`: the hub `ProjectTree`, `TreeNode` and the parts of the hub.
- `Tree`: the rules, the layout math and the drag snapshots, one subfolder and one namespace for each job. `Nodes` holds the groups and the counts. `Kinds` holds the kinds, their colours and icons, and their converters. `Add` holds the add catalogue. `Drag` holds the drag look and the drag state. `Drop` holds the drop rules. `Layout`, `Move` and `Rows` are the pure core of the view.
- `FileDrop`: the files from disk (`TreeFileDropRules`, `TreeFileDropInput`).
- `Views/Panels`: the view `PanelProjectTree`. `Views/Controls`: the row `RowTree`, the toolbar and the search field. `Views/Tree`: the panel of the rows and the shared parts. `Views/Tree/Input`: the behaviors. `Views/Menus`: the Add panel.

The hub, `ProjectTree`, in six partial files:

| File | Holds |
|---|---|
| `ProjectTree.cs` | The constructor, the root row, the parts, `Roots`, `Shortcuts`, `Interface`, the hook queries, `Dispose`. |
| `ProjectTree.Commands.cs` | Every command as a `[RelayCommand]` method with its `Can...` method, `CanRunTreeKey`, `RefreshCommands`, `FocusTree`, `SearchFocusRequested`. |
| `ProjectTree.Cursor.cs` | `CursorNode`, `TargetNode`, `InspectedNode`, the cursor moves, and the order rule: the selection raises first, then the cursor moves. |
| `ProjectTree.Selection.cs` | `SelectedNode`, `Origin`, `Select`, `SelectByClick`, `SelectChain`, and the rows that Ctrl and Shift clicks add (`SelectedNodes`). |
| `ProjectTree.Search.cs` | `SearchText`, `IsSearchActive`, `SearchMatches`, the calls into `TreeSearch`. |
| `ProjectTree.Drag.cs` | `IsDragging`, `BeginDrag`, `EndDrag`, `CanDrag`, `CanDrop`, `DropAsync`. |

The parts of the hub, by what the user does:

| Group | Part | One job |
|---|---|---|
| Navigate | `TreeWalk` | Walks the rows: all rows, visible rows, parents, depth, find. |
| Navigate | `TreeOpenState` | Expands a branch, opens or closes a level, collapses all, collapses others, opens the parents of a row. |
| Navigate | `TreeSearch` | The matches in tree order, the search marks of the rows, the move to the next or previous match. |
| Navigate | `TreeViewSet` | The attached views, the active view, the answers of all the hooks. |
| Edit | `TreeEdit` | Hide, show all. `ListEdit` duplicates, removes and moves one item. |
| Edit | `ListEdit` | Move up, move down, move to the top, move to the bottom. The row menu uses the same moves. |
| Edit | `TreeAddCatalogue` | What a row can take: `GroupsFor` for the Add panel, `ChoicesFor` for the toolbar. |
| Edit | `TreeAddIds`, `AddableTypes`, `TreeIcons`, `TreeCategory`, `TreeGroup` | The fixed tables: add ids, labels, icons, kinds, the groups of a row. |
| Drag | `TreeDragState` | Marks every row with a `DragLook` while a drag runs. |
| Drag | `TreeDropRules` | The rules: where a row can drop, and the drop itself. |
| Drag | `TreeDropText` | The words of a blocked move. |
| Drag | `TreeDrop` | The move as one undo step, the holders opened, the notice on a block. |
| Drag | `TreeDropSlots` | The places that a grab steps through with the keys. |
| Drag | `TreeRowOrder` | The last visible row, the row above, the composition of a row. |
| Drag | `TreeFileDropRules` | Files from disk: which row takes them and what they add. |

### The pure core, folders `Tree/Layout`, `Tree/Move` and `Tree/Rows`

The core has no Avalonia type. Most of it is records and static classes of pure functions.

- Snapshot. `TreeSnapshot.Of(roots)` copies the live `TreeNode` rows into `TreeRow` records: key, node, depth, card, group, open, children. A `TreeRowKey` identifies a row: the model that the row shows (the item, or the list of a group row) and the key of its parent row. The `TreeNode` is not the identity, because a move to another list builds new nodes, and one item can show under several layers.
- Layout. `TreeLayout.Of(snapshot, sizes)` gives a `TreePlace` for each visible row: the top, the row height, the height of its card area, the depth and the indent. A row is full width, so a place has no x. `TreeSizes.Default` is a row of 24, a gap of 2 (a pitch of 26) and an indent of 16 for each level. Each row takes half of the gap above and below its box, so a press in the gap goes to the nearest row.
- A group row with no item is not in the snapshot. A drop Inside a card can still go to its empty list: the slot then targets the hidden group, and `TreeSlot.ShownTarget` is the key of the visible card that gets the outline.

### The drag

- `TreeSlots` lists every place in the visible tree where the dragged row can land, from the rules of `TreeDropRules`, one slot for each list and index.
- `TreeCandidates` keeps the slots that the real drop takes for every row of the block. It gives each one a `TreeCandidate`: the slot, the place of the moved row, and the moved tree.
- `TreeLiveRows` finds the rows of the live snapshot by key and by node, and the node of a model. A drag makes it once for each set of candidates.
- `TreePick` picks the nearest candidate. The pointer x gives the depth: 24 px of pointer movement is one level, with a weight of 1.5 on x (`TreeDragNumbers`). The current candidate stays until another one is 6 px closer. A drag starts after 4 px.
- `TreeMove` gives the snapshot as if the block drops on the slot. A row that the move does not change is the same object as in the live snapshot. `TreeCandidate` builds this snapshot and its layout only for the candidate that the drag shows, then keeps them.
- `TreeDrag` holds one drag: the candidates and the one that the pointer picks. `TreeDragLook` is the tree during the drag: the rows, the layout of the candidate, the light of each row (`TreeRowLight`) and the drop target.
- The rows slide to their places in the moved layout. The dragged row snaps into its landing place. The rows where the drop can land, and their direct children, stay bright (`TreeBrightRows`, `TreeLight`). The other rows dim to a fixed grey, never to an opacity. The line under the rows says where the row goes (`TreeDragNote`).
- A rest of 500 ms next to a closed card, or the key `Tree.Expand`, opens the card (`TreeNearCard`, `TreeDragRest`). The key closes again a card that this drag opened (`TreeDragSession.ToggleNearCard`). The card stays open after the drop and after a cancel. The mouse wheel scrolls the tree during a drag, and the tree scrolls at its edges.
- A block: a drag of several selected rows moves them as one block (`TreeBlock`, `TreeDragNodes`). A slot is a candidate only when the drop takes every row of the block. `TreeDrop.MoveBlock` reads every row against the target before a row moves, so a refused row refuses the whole block. `ProjectTree.DropBlockAsync` is one undo step.
- The drop selects the moved rows. A dropped card gets back the open state that it had before the drag, and the cards under it too (`TreeCardOpenState`). Escape cancels, and every row slides back.
- The keyboard grab (`Tree.Grab`) steps through the same candidates with the keys (`TreeGrabSteps`). A pointer move past a distance gives the mark to the pointer (`TreeGrab.MouseTakeOver`).
- The tree has no Alt copy. A copy is Shift+D, then a drag.

### The rows, folder `Views/Tree`

- `PanelTreeRows` is the panel of the rows. It builds a `RowTree` control only for the rows in its row window (`TreeRowWindow`): the view of the scroller, and half a view above and below it. A scroll that stays inside a quarter of a view keeps the controls. `RowOf` builds the control of a row outside the window on demand, so a reveal, a focus or a rename finds it.
- `TreeRowControls` holds the row controls by key. A row slides with a render offset (`TreeRowSlide`): the row gets its new top in the layout at once, and only its render moves for 160 ms, so a frame of the slide needs no layout.
- `TreeSurfaces` holds the card areas (`FrameTreeCard`) in the row window, in tree order. The ZIndex of an area is `TreeLayers.CardArea` plus its depth, so an inner area draws over its outer area. It keeps the area of a card across the looks of a drag. An area whose card leaves the window waits hidden in `TreeSpareControls` for the next card. A card area shows only the drop target state: the hover and the selection mark the row only. `FrameTreeOutline` is the one outline of the drop target, full width, in the kind colour.
- `TreeLayers` gives the ZIndex of each layer, from the bottom: card areas, rows, the cursor row, the drop outline, the dragged row. The rows take it from the styles of `RowTree`.
- The row uses the shared parts `TogglesRow`, `BadgesKindCount` (in `Views/Controls`: the icon of each kind with its count at its bottom right, white with an outline, and the orange Warning icon for a missing asset) and `TreeRowBrush` (in `Tree/Kinds`).
- The other shared parts: `AnchoredRow` and `FrameHold` keep a row still while rows close, over a few frames. `TreeKeyHints` gives the keys of each mode of the hint strip. `TreeTooltips` gives the tooltips of the rows. `TreeViewLifetime` runs a posted action only while the view is attached. `ToolbarProjectTree` is the toolbar over the rows. `TextBoxSearchTree` is the search field of the side panel.

The look of a row is in `Views/Controls/RowTree.axaml`. The converters `CategoryTone` and `KindIconBrush` are resources of `Themes/Converters.axaml`. The states of a row come from the tokens `Row...` and `Tree...` in `CMiX.UI/Themes/Tokens`. The lists and the menus share the `Row...` tokens. A row is ControlHeightMD (24) high. Each icon is in a square cell of the row height. A row with a state has its surface at full width. The classes `cursor`, `inspected` and `searchparent` come from bindings to the node, because the rows are reused.

- Rest: a faint band from the indent. Only the icon has the kind colour.
- Hover: the hover surface and a 3 px left mark in the kind colour at 45 %. A card header gets the same marks as an item. The children of a card stay at rest.
- Cursor (`TreeNode.IsCursor`): the rest band at full width and a neutral frame of 1 px inside the row (`TreeRowCursorFrameBrush`), also on a selected row. The frame and the drop outline frame the box of the row, not the gap. The frame hides while the view has the class `dragging`.
- Selected: the selected surface, a 3 px left mark in the full kind colour, and a white name.
- Inspected (`TreeNode.IsInspected`): the kind colour at 18 % as the surface, 25 % on hover, and white text and toggles. A selected inspected row keeps its left mark. The header of `PanelInspector` has the same tint.
- Search parent (`TreeNode.IsSearchParent`): a parent that the search shows only for a match below it has the dimmed look of a drag. A selected or inspected parent keeps its own look.
- Match letters: a match keeps its look, and the matched letters of its name have `AccentHoverBrush`. `TextBlockHighlighted` (`CMiX.UI`) draws them from `TreeNode.SearchHighlight`, in the name box and in the name of a group.
- Drag: a row that cannot take the drop is dimmed, and the dragged row has the dragged surface. The hover and the selection marks hide.

### The behaviors, folder `Views/Tree/Input`

Each part of the view is a `TreeBehavior : Behavior<PanelProjectTree>`. `PanelProjectTree.axaml` declares them in `Interaction.Behaviors`, in the order that they watch the tree. A behavior watches the `ProjectTree` of the DataContext while the view is in the visual tree (`OnWatch`, `OnUnwatch`). It finds a peer with `TreeContext.Part<T>()`.

| Group | Behaviors |
|---|---|
| Input and focus | `TreeViewStateInput`, `TreeScreenRequests`, `TreeFocusKeeper`, `TreePressFocus`, `TreeRowClick`, `TreeKeyInput`, `TreeLastPointer` |
| Menus | `TreeMenus`, `TreeAddBeside`, `TreeHints`, `TreeRowTooltips` |
| File drop | `TreeFileDropInput` (in `FileDrop`) |
| Drag and grab | `TreeDragSession`, `TreeDragRest`, `TreeDroppedRows`, `TreeRowDrag`, `TreeGrab`, `TreeGrabInput`, `TreeAutoScroll` |
| Scroll | `TreeRowReveal`, `TreeScrollAnchor`, `TreeEndRoom` |

### The clicks

The shared rule of a row header is `RowPressRules` in CMiX.UI. The keys of the tree are in `TreeRowPressRule`.

- A click on the name selects the row.
- A click on the empty area after the name or the badges selects the row. A double click there opens or closes a card once.
- Ctrl and a click adds the row to the selection or takes it out. Shift and a click selects the shown rows from the anchor of the selection to the row. A Ctrl or Shift click does not open or close a card.
- A click on the chevron of a card opens or closes the card. A double click on the icon of a card opens or closes it. Neither changes the selection. The icons of an item are a part of the empty area.
- A double click on the name, or F2, renames in place.
- A middle click selects and inspects.

### Where to go

| To change | Open |
|---|---|
| What a key does | `ProjectTree.Commands.cs`, then the part that the one-line method calls. Keys with the focus in the rows: `TreeKeyInput`. |
| The search | `TreeSearch`. Nothing else holds search state. |
| Which row can drop where | `TreeDropRules`. The words of a refusal: `TreeDropText`. |
| How a row looks during a drag | `DragLook` and `TreeDragLook`, then `RowTree.axaml`. |
| What the Add menu shows | `TreeAddCatalogue` and `TreeAddIds`. |
| Where a menu or the Add panel opens | `TreeMenus` and `TreeAddBeside`. |
| The focus after a click or a layout | `TreeFocusKeeper` and `TreePressFocus`. |
| The size or the pitch of the rows | `TreeSizes` and the `Tree...` tokens in `Geometry.axaml`. |

### The rules of the tree code

- No boolean flag parameter. Two named methods, or a small record such as `DragLook`.
- No tuple across a method boundary. A small record, such as `TargetPlace` or `RowSizes`.
- A part gets what it needs in its constructor. The constructor only assigns fields.
- The tests are the contract. A moved member keeps its name, or the tests take the new name in the same commit.

### The tree view

One view shows the `ProjectTree`: `PanelProjectTree`, a flat list of rows with a declarative drag. The entry Tree of the combo box of a side panel shows it (`PanelChoice.Tree`). Two side panels can show the tree side by side.

- The commands, the gate `CanRunTreeKey` and the search state are in `ProjectTree`. The view uses them and has no model of its own.
- During a drag the rows show the tree as if the row were dropped on the nearest place (`TreeMove`). A rest next to a closed card opens it (`TreeDragRest`), and the line under the rows says where the row goes (`TreeDragNote`).

### The keys of the tree

The keys of the tree are key bindings of `MainWindow`, not of the tree, so a click on another control does not stop them.

- `List.Rename`, `List.Remove`, `List.Duplicate`, `List.MoveUp` and `List.MoveDown` run `RenameSelectedByKeyCommand`, `RemoveItemByKeyCommand`, `DuplicateItemByKeyCommand`, `MoveItemUpByKeyCommand` and `MoveItemDownByKeyCommand` of `ProjectTree`. The `...ByKey` commands add `CanRunTreeKey` to the condition of the plain command. The toolbar buttons use the plain commands, without the conditions below.
- `CanRunTreeKey` is the one condition of every tree key of the window: `List.Add`, `Tree.Menu`, `Tree.Expand`, `Tree.CollapseOthers`, `Tree.Search` and the keys of the target row. It is true when no drag runs (`IsDragging`), no text box has the focus (`IsTextBoxFocused`), and either the tree has the focus (`IsTreeFocused`), or the pointer is over the tree (`IsPointerOverTree`) and no other panel has the focus (`IsFocusInOtherPanel`). The view gives the four answers through `TreeViewHooks`. `IsFocusInOtherPanel` of a view is true when the focused control is outside the `PanelSide` of the view. The focus on the window itself, or on no control, is in no panel. With two views, the tree asks every view, and the focus is in another panel only when every view says so. During a drag, only `Tree.Expand` runs, with the focus anywhere but in a text box. A key binding checks the command at each key press, so no change event is needed.
- `Tree.Open` stays in the view, with Enter and the arrow keys (`TreeKeyInput`). They need the focus in the tree.
- `Tree.CollapseOthers` (Alt+E) runs `CollapseOthersCommand` with the same conditions and a target. The target is `ProjectTree.TargetNode`: the cursor row, else the selected row. The edit commands, `List.Add`, `Tree.Menu`, `Tree.Expand` and the toolbar use the same target (`TargetPlace`, `TargetAdds`). The command calls the hook `CollapseOthers` of the active view. The view runs `CloseOtherRows` itself (`TreeOpenState.CollapseOthers`). It opens the parents of the target (`TreeWalk.ParentsOf`), closes every other open row that has children, and returns the closed rows. The target keeps its state. `TreeScreenRequests` calls `TreeScrollAnchor.CaptureRow` for the target. When the row is fully in view, `KeepStill` keeps it at its place while the rows close. Else `RevealRow` runs after the close.
- `TreeFocusKeeper` gives the focus back to the rows. `focusIsInTree` is true while the focus is in the tree, and also when it goes from the tree to no control. After a lost focus, and after a layout that took away the focused row, `GiveTheFocusBack` runs: when no control has the focus, the row of the node, else the selected row, takes it. A control that has the focus is left alone. `TreePressFocus` gives the focus back after a press on a toggle, and a press beside the rows focuses the cursor row.
- `Tree.Expand` (E) during a drag runs `ProjectTree.ToggleExpandTargetCommand`, as outside a drag. While `ProjectTree.IsDragging` is true, the command calls `ProjectTree.ToggleDragRow`, which the view sets to `TreeDragSession.ToggleNearCard`. It opens the closed card next to the landing place at once, or it closes the card of the landing place when this drag opened it. A card open before the drag stays open. A card that the drag opened stays open after the drop and after a cancel.

### The search of the tree

The model holds the search. The view shows it.

- `ProjectTree.SearchText` holds the text. `RefreshSearch` walks the tree and sets `TreeNode.IsSearchMatch` and `TreeNode.HasSearchMatchBelow` (`ShowSearchLook`, `TreeSearch.ShowLooks` and `ClearSearchLook` raise only the properties that change). It runs when the text changes, from `ListChanged` (an add, a remove, a move or a replace of a list), and after a rename (`TreeNode.OnHeaderChanged`). With an empty text and no match before, it returns at once.
- A row matches when `SearchRules.MatchesAny(text, Header, kind label)` is true (`TreeNode.ShowSearchLook`). `SearchRules` (`CMiX.UI/Search`) is the one rule of every search field: the tree, `ListGroupedSearch`, `ListPickerSearch` and `ComboBoxSearch`. It is `OrdinalIgnoreCase`. An empty query matches every text. The kind is `AddableTypes.LabelOf` of the type of the item, the label of the Add panel, kept in `kindLabel`. A group row matches on its header only, and only when a row under it matches: an empty group row does not show (`TreeSearch`). `SearchMatches` holds the matches in tree order, and `SearchMatchCount` their number.
- The rows are reused. A row control whose row leaves the row window goes to `TreeSpareControls<RowTree>`, hidden (`IsVisible` is false, `DataContext` is null). A row that comes into the window takes a spare control first, and a new control only when no spare is left. A focused control is not kept as a spare. The card frames use the same pool (`TreeSpareControls<FrameTreeCard>`) and paint by depth: `ZIndex` is `TreeLayers.CardArea` plus the depth, so an inner card is over an outer card. The spares go with the panel. The pattern is the recycle pool of the Avalonia `VirtualizingStackPanel`. Every reader of the panel children skips a hidden spare.
- While a search runs, every parent of a match has `HasSearchMatchBelow`, up to the root rows. A match has it only when a row under it matches too. Every row takes part, also a row under a closed row. `TreeSearchFilter.Matches` reads them: the view shows only the matches and their parents, and shows the parents open.
- The look of the search. A match keeps its normal look. `TreeNode.SearchHighlight` is the trimmed text for a match, else null. `TextBlockHighlighted.HighlightText` (`CMiX.UI/Controls/Texts`) takes it, finds the letters with `SearchRules.IndexOfMatch` in its text and draws them in `AccentHoverBrush`, in the name box of an item (`TextBoxEditable.HighlightText`) and in the name of a group. A match on the kind label only has no matched letters. The edit of a name shows no highlight. `TreeNode.IsSearchParent` is true for a parent that holds a match and does not match itself. The row binds it to the class `searchparent` and takes the dimmed look of a drag, unless it is selected or inspected. The kind count badges (`BadgesKindCount`) follow `IsExpanded` of the node, not the open state of the filter: a closed parent that the search shows open keeps its badges.
- `TreeSearch` holds the matches. The search never changes `IsExpanded`. When the matches change during a search, the cursor goes to the first match (`MoveCursorTo`, which calls the hook `RevealRow` of the active view). With no match, the cursor stays. The selection never changes. `MoveCursorToNextMatch` and `MoveCursorToPreviousMatch` move the cursor through the matches. When the search ends, `KeepTargetsInView` opens the parents of the selected row and of the cursor row (`TreeOpenState.OpenParents`), and the view reveals the cursor row. The other rows show their own open state again. A focused row that the filter hides loses its control, and `TreeFocusKeeper` gives the focus to the cursor row during a search.
- The view: `TextBoxSearchTree` is the field, in the bar of `PanelSide` at the right. The bar shows it only for the `TreePanelChoice` (a data template of the choice), with the `ProjectTree` as its data context. Its width is the token `TreeSearchWidth`. The field is the shared `TextBoxSearch` with `ShowsClear`: a clear button with the theme `ButtonIconClose` (no background) is inside the field at its right while it holds text, and the text always stops before its place. A click empties the text and keeps the focus in the field. There is no number of matches in the view. `ProjectTree.FocusSearch` (`FocusSearchCommand` on `Tree.Search`, Ctrl+F) raises `SearchFocusRequested`, and the field takes the focus and selects its text. The window binding runs on the condition of every tree key (`CanRunTreeKey`). Enter runs `MoveCursorToNextMatch`, and Shift+Enter `MoveCursorToPreviousMatch`. The cursor goes to the match, and the hook `RevealRow` brings its row into view. The selection does not change, and the field keeps the focus. Down runs `ProjectTree.FocusTreeCommand`. Escape runs `ProjectTree.LeaveSearch`: it clears the text, and in an empty field it runs `FocusTree`. `FocusTree` gives the focus to the target row (the hook `FocusTree` of the active view).
- The way out of the search: `ProjectTree.IsSearchActive` is true while the text holds more than spaces (`searchActive` of `RefreshSearch`). `ClearSearchText` empties the text. Escape in the rows runs it (`TreeKeyInput`, after the drag check and the name box check; a grab and a menu take Escape before the tree sees it). `ClearSearchCommand` on `Tree.ClearSearch` (Alt+F) runs `ClearSearchText` and `FocusTree`. It does not have the condition of the tree keys: it runs while `IsSearchActive` and not `IsDragging`, also from a text box. A grab handles every key at the window, so Alt+F does nothing during a grab. The XAML of `TextBoxSearchTree` binds the class `filtering` of the field while `IsSearchActive` and the focus is not in the field: the border of the field has `AccentBrush`. `TreeHints.Mode` is `Filter` while `IsSearchActive` and the focus is in the view: the hint strip starts with Esc "clear search" and `Tree.Search` "edit search". The main menu has no access key on F (`ProjectTreeSearchExitTests`).
- During a search, no row drag and no grab starts. A file drop still works on the shown rows. A search with no match shows the line "No match" (`ProjectTree.HasNoSearchMatch`).
- No search during a drag: the setter of `ProjectTree.IsDragging` raises `IsDragging` and the `CanExecuteChanged` of `FocusSearchCommand`. During a drag, the command cannot run, `FocusSearch`, `MoveCursorToNextMatch` and `MoveCursorToPreviousMatch` do nothing, the field is read-only (`TextBoxSearch.IsReadOnly`), and so its clear button is disabled. Escape in the field ends the drag through `LeaveSearch` and `TreeViewSet.CancelDrag`, which the view sets to the cancel of `TreeRowDrag` and `TreeGrab`.

### The tests of the tree

The tests of the tree have `Tree` in their name. Run them with:

    dotnet test CMiX.Studio.Avalonia.Tests\CMiX.Studio.Avalonia.Tests.csproj --filter "FullyQualifiedName~Tree"
    dotnet test CMiX.UI.Tests\CMiX.UI.Tests.csproj --filter "FullyQualifiedName~TreeTokensTests"

The second line runs the tests of the tokens of the tree.

## Sync over Redis

### The three parts

A sync has three parts: the Studio, one or more engines, and one Redis server.
A **peer** is one running process that connects to Redis: the Studio, one vvvv
engine, or one CMiX.Console.

Redis is the source of truth. All peers connect to Redis. No peer connects to
another peer.

There is one writer. Only the Studio appends to the stream and writes the
snapshot. Engines read and apply. An engine never appends and never pushes.

### The keys

All keys live under one prefix. The default prefix is `cmix:default`. Give each
show its own prefix if several shows share one server.

| Key | Type | Content |
|---|---|---|
| `{prefix}:updates` | stream | one entry per message, field `env` with the MessagePack bytes of a `MessageEnvelope` |
| `{prefix}:snapshot` | hash | `model` (the MessagePack bytes of the `ProjectModel`), `streamId` (the stream position the model is valid for), `writtenBy` (the peer ID), `writtenAt` (the UTC time), `protocol` (`SyncProtocol.Version` of the writer, 1 when missing). A write replaces the whole hash |
| `{prefix}:tail` | string | the ID of the newest entry, set by the writer after each append |
| `{prefix}:peers:{peerId}` | hash with a 6 s TTL | `name`, `role`, `host`, `lastAppliedId`, `protocol` |
| `{prefix}:wake` | pub/sub channel | an empty message after each append, to wake the readers |

### The rules

**Send.** The messenger gives the message to the peer. A peer that is not a
writer drops it. A writer wraps the message in an envelope with its peer ID and
a new message ID, serializes the envelope, and puts the bytes in one queue. One
task appends the entries in queue order, so a slider drag keeps its order. A
failed append waits 500 ms and tries the same entry again. The queue appends
only while the peer is joined.

**Receive.** One follower task reads the entries after the last applied
position. It waits for the wake signal, or for 250 ms, whichever comes first.
The peer skips an entry that it sent itself, but it still moves its position
forward. The peer also skips an entry with a message ID that it applied before.
It remembers the last 1000 message IDs for this. The follower applies one read
batch, up to 256 entries, in one action on the dispatcher. On the Studio that
is the UI thread. On the vvvv engine it is the mainloop.

**Join.** The peer reads the snapshot and applies the model. It then replays
the stream from the snapshot position to the tail, in batches of 256 entries.
Then it starts the follower. An engine joins by itself and tries again until it
succeeds.

**Push.** Only the Studio pushes. It drops the queue, captures the loaded
project, appends it as one snapshot entry, writes the snapshot key with the ID
of that entry, and trims the stream to that ID. The running peers get the
entry. A late peer gets the snapshot.

**Pull.** Only the Studio pulls, and only while it is not joined. A pull is a
join: the Redis state replaces the loaded project.

**Compaction.** Only the Studio compacts. After a structural edit it writes a
new snapshot at once. After a value change it writes a new snapshot 5 s later.
More value changes in that window do not restart the timer. The compactor then
trims the stream. It keeps every entry that is younger than 60 s, so a peer
that lags a little does not lose entries. The compactor waits with the capture
while own entries are not applied yet, so the snapshot position is never below
the entries of the edits that the snapshot holds.

**Gap.** A peer has a gap when the snapshot position is ahead of its own
position, and the oldest entry in the stream is newer than its own position.
The entries in between are trimmed, and only the snapshot has the state. An
empty stream has no gap. Every peer checks this on each heartbeat, and re-joins
from the snapshot on a gap.

**Stale pause.** A follower that made no read for 30 s checks the gap before it
applies anything. This catches a process that was suspended.

**Reconnect.** The Redis client reconnects by itself. The follower waits with a
backoff from 1 s to 10 s and checks the gap before it reads again. A reconnect
wakes the follower, so it does not sleep out the backoff. A compaction that
failed during the outage runs again when the store is back. The Studio also
writes the snapshot again when the heartbeat finds no snapshot, for example
after a Redis restart without the data.

**Presence.** Every peer writes its own peer key every 2 s with a 6 s TTL. The
Studio reads the peer list and shows the lag of each peer, the difference
between the tail and the position of that peer. Engines do not read the list.

**Start check.** The Studio runs a check after it connects. On an empty store it
pushes without a click, because there is no show to lose. When the stored state
equals the loaded project, the Studio is in sync. In every other case the state
shows "Not in sync", sending is blocked, and the user clicks Push or Pull.

**In sync.** A peer is in sync when it is connected, joined, and its position
equals the tail.

**The UI and the engine mainloop.** No Redis call runs on the UI thread. The
one accepted UI pause is the apply of a large snapshot, because the controls
are bound to the UI. The engine patch uses one `EngineHost` object. `Create`
makes it. `Start (Options, Read Batch)` builds the services and starts the
engine peer with a `MainloopQueue`. The getters `ServiceProvider` and
`MainloopQueue` give the rest of the patch what it needs. `Start` runs once,
and a second call throws. The patch drains the queue once per frame with
`Drain`. Every apply, every event and every property change of the peer then
run on the mainloop. The read batch is the number of entries that one such
action applies. The default is 256. A larger value gives a faster catch-up and
a longer frame. A patch that stops draining stalls the peer. `Dispose` calls
`SyncPeer.Stop` and then `Close` on the queue, so the peer stops at once. `Stop`
ends the `SyncRun` of the last `Start`. The `Dispose` of the patch must call it. `CMiX.Console` has no mainloop, has no
`EngineHost`, and applies inline.

### The Studio settings file

The Studio reads `studio-settings.json` from the directory of its executable.
The file holds a `Redis` object with nine fields:

```json
{
  "Redis": {
    "Ip": "127.0.0.1",
    "Port": 6379,
    "Database": 0,
    "UseCredentialManager": false,
    "CredentialName": "",
    "User": "default",
    "Password": "",
    "KeyPrefix": "cmix:default",
    "PeerName": "Studio"
  }
}
```

A missing file, an empty file or a broken file gives the fallbacks. An empty
field gives the same fallback:

| Field | Fallback |
|---|---|
| `Ip` | `127.0.0.1` |
| `Port` | `6379` |
| `Database` | `0` |
| `UseCredentialManager` | `false` |
| `CredentialName` | empty |
| `User` | `default` |
| `Password` | no password |
| `KeyPrefix` | `cmix:default` |
| `PeerName` | `Studio` |

When `UseCredentialManager` is true and `CredentialName` is not empty, the Studio
reads the generic credential with that name from the Windows Credential Manager.
The user name and the password of the credential replace `User` and `Password`.
When the credential does not exist, the file values apply. The sync panel shows
the user name and its source in the Redis line: `from file`,
`from credential <name>`, or `from file, credential <name> not found`. The
connection flyout disables User and Password while the toggle is on and the name
is not empty.

The password of a generic credential is stored as UTF-16, the form that the
Control Panel and `cmdkey` write. A credential that another tool stored as UTF-8
reads wrong. Example:

    cmdkey /generic:cmix_redis /user:alice /pass:secret

The same file holds an `Interface` object (`InterfaceSettings`, read and written by `InterfaceState`):

```json
{ "Interface": { "ShowKeyHints": true, "Areas": { "Choice": "Tree" } } }
```

`Areas` is the tree of the areas of the main window (see The areas). A save of one key keeps the other keys of the
file, also the `Redis` object.

### The areas

The main window shows a tree of areas, like Blender. The words:

| Word | Meaning |
|---|---|
| Area | One leaf of the tree. One `PanelSide` with its picker at the top. |
| Choice | What the area shows: a `PanelChoice`. The tree holds only its `Name`. |
| Split | One branch of the tree: a direction, a ratio and two children. |
| Edge | The line between the two children of a split. Drag it to resize. Right click it for the Area Options. |
| Area menu | The Area rows in the context menu of an area. |
| Maximize | The area under the pointer fills the window. |

A workspace (a saved tree with a name) is not part of the code yet.

Each area shows one `PanelChoice`: `Tree`, `Tabs`, `Assets`, `Inspector` or `Settings` (`PanelChoice.All`). Each
choice is its own type, and `PanelSide` picks the view with a data template. To add a choice, add a type, add it to
`All` and add a data template. `ShowSettingsCommand` and `ShowShortcutsCommand` (the Edit menu) keep an area that
shows the settings. Else the last area in reading order shows them. `ShowShortcutsCommand` also opens the Shortcuts
section of `TabSettings`.

#### The model

`CMiX.UI/Areas` holds the model. `AreaTree` has the `Root` and `Maximized`. A node is an `AreaLeaf` or an
`AreaSplit`. A leaf holds only a `Key`, the `Name` of a choice. The tree never knows what an area shows. A split has a
`SplitDirection`, a `Ratio` (the share of the first child) and two children. `SplitDirection.Horizontal` puts the
children side by side. `SplitDirection.Vertical` puts one above the other. The menu words follow Blender: a Vertical
Split makes a vertical edge, so it uses `SplitDirection.Horizontal`.

| Operation | Result |
|---|---|
| `SplitArea(area, direction)` | A new area with the same key goes after the area. The ratio is 0.5. |
| `SplitAreaAt(area, direction, ratio)` | As `SplitArea`, with the ratio given. A ratio that is not a share throws. |
| `JoinArea(split, keep)` | One child of the split takes the place of the split. |
| `SwapAreas(split)` | The two children change places and the ratio turns around. |
| `MaximizeArea(area)` | `Maximized` is the area. The root does not change. |
| `RestoreAreas()` | `Maximized` is empty. |

`AreaSplitShare` holds the pure functions of the ratio: the ratio from two sizes and the grid lengths from a ratio.

#### The view

`PanelAreas` (a `Panel`) shows `Tree` in two layers, like the areas of Blender: a flat list of hosts, and a grid layer
that only lays them out. Each leaf has a host that shows `LeafTemplate`. The host is a child of `PanelAreas` from the
time its leaf comes into the tree to the time its leaf leaves it. Nothing of an area is ever detached: a split, a join,
a swap and a maximize do not move a host. The grid layer lies over the hosts. In the grid layer a split is a `Grid`
with the two children and the edge, and a leaf is an empty placeholder. The placeholder has no background, so a
pointer goes through it to the host below. `ArrangeOverride` arranges the grid layer first, then gives each host the
bounds of the placeholder of its leaf. The edge is a `GridSplitterEdge` with the class `edge`, and the class `horizontal` or `vertical` of the direction
of the split. The styles in `Themes/Styles/GridSplitterEdge.axaml` give it the theme `GridSplitterCMiX` and its size.
`PanelAreas` sets its overlap as its margin, from the tokens `SplitterColumnOverlap` and `SplitterRowOverlap`. It takes
no room: the overlap tokens cover it. The end of a drag writes the ratio into the split. The leaf is the data context of
its host. In `MainWindow.axaml` the template makes a `PanelSide` whose `Choice` binds to `Key` through
`NameToPanelChoiceConverter`. The `PanelSide` binds its `Context` to `$parent[Window].DataContext`, the `Main`.
The host never leaves the window, so this binding, the focus and the attach hooks of the content stay. An area is never
lower than the bar of its content, as in Blender, so the picker of the panel stays visible. The content sets
`AreaLeastHeight.Value`: `PanelSide` sets it in `MeasureOverride` to the measured height of its bar plus the outline of its
surface. The measured size does not depend on the room of the area; the bounds do, and a value read from the bounds would
follow the area down at every layout pass. `PanelAreas` sets the `MinHeight` of each cell of a
stacked split to the least height of the area in that cell: the sum of the stacked areas and their edges, or the larger
of two areas side by side. The width is free: a drag of an edge can close an area to nothing. A change of the tree rebuilds only the part
of the grid layer that changed. A leaf that stays keeps its host and its control.

#### The Area Options of an edge

A right click on an edge opens the Area Options (`AreaOptionsMenu.BuildForEdge`), a menu with the title Area:

```
Vertical Split          splits the area under the pointer, side by side
Horizontal Split        splits the area under the pointer, top to bottom
----
Join Right / Join Down  keeps the first child, which grows right or down
Join Left / Join Up     keeps the second child, which grows left or up
Swap Areas
```

The words of the join rows follow the direction of the split. A `GridSplitter` is a `Thumb`, and a `Thumb` handles every press. So the edge is a
`GridSplitterEdge`: it gives only a left press to the `Thumb`, and a left press drags the edge. A right press stays
not handled, so `PopupPressDrag` raises `ContextRequested` on the edge. `PanelAreas` handles it as on a host: it builds
the menu and opens it.

A split row does not split at once. It calls `PanelAreas.StartSplit`, and the split mode starts, as in Blender: a line
follows the pointer. The mode starts on the area of the row. The pointer can then move into any area: the area under the
pointer becomes the target, it gets lighter, and the line goes into it. Over an edge or a gap, the mode keeps its last
area and line. `AreaSplitMode` (an `IModeTemporary`) holds the target area, the bounds of its host and the position of
the line, inside the bounds of the area. A line on an edge of the area gives no split. For a split top to bottom, the line
keeps the least height of the area from the top edge and from the bottom edge. In an area lower than two least heights,
the line is in the middle. The line
starts at the last pointer position that the panel saw, or in the middle of the area. `PressEndsMode.StartTakingClick`
ends the mode: a left press anywhere calls `AreaTree.SplitAreaAt` on the target area with the ratio of the line, and the
content under the pointer does not get the click. A right press or Escape cancels, and no menu opens. The highlight and
the line are two `Border` children of `PanelAreas` over the grid layer, the line last. The line takes no pointer.
While the mode runs, the highlight takes the pointer and shows the resize cursor of the edge that the click creates
(`AreaSplitMode.CursorType`). The highlight covers the host of the target area. Its brush is `RowHoverBrush`, the hover band of a row, and its corners
are `CornerRadiusAll`. The size of the line is `SplitterIndicatorSize` and its brush is `OutlineWidgetHoverBrush`, the
brush of an edge under the pointer.

#### The Area entry of every area

With one area there is no edge. So the rows of the Area menu are in the context menu of every area:

- Vertical Split and Horizontal Split.
- A line.
- Toggle Maximize Area, with the gesture of `PanelAreas.MaximizeGesture`.
- Close Area. The other child of the parent split takes the place. The row is disabled on the root.

`PanelAreas` puts the rows in two places. The content needs no attribute.

1. A menu of `ContextMenuTitled` raises the bubbling event `ContextMenuTitled.RowsRequestedEvent` on its owner each
   time it opens. The menu watches its own `IsOpen`, because `Open` raises no `Opening`. Each host handles the event:
   it adds a line and the row Area, with the rows as its submenu. The next opening removes these rows first, so the
   menu has one Area row. A menu that is not built with `ContextMenuTitled` gets no Area row. The Area menu of the
   host gets no Area row either.
2. A right click that no content handles bubbles to the host as `ContextRequested`. The host then opens a menu with
   the title Area and the rows.

A text box keeps its right click, because that click cancels its edit. A popup keeps its right click too.

#### Maximize

Ctrl+Space is `Window.MaximizeArea` in `ShortcutMap`. `MainWindow.axaml` binds it to `ToggleMaximizeCommand` of
`PanelAreas`. The command maximizes the area under the pointer (`AreaUnderPointer`, the host that the pointer entered
last). When an area is maximized, the command restores the tree. The host of the maximized area fills the
`PanelAreas`, so the menu and the tempo strip stay. The other hosts and the grid layer hide, and no edge shows. They stay
in the window, and the grids stay alive, so a restore keeps the ratios. `Maximized`
is not saved.

#### The JSON of the areas

`InterfaceSettings.Areas` is an `AreaSettings`. A leaf has `Choice`. A split has `Direction` (`Horizontal` or
`Vertical`), `Ratio`, `First` and `Second`. `InterfaceState` writes the file at each change of a node of the tree.

```json
{ "Interface": { "Areas": { "Direction": "Horizontal", "Ratio": 0.3,
    "First": { "Choice": "Tree" }, "Second": { "Choice": "Inspector" } } } }
```

A node that is not valid gives a leaf with the Tree. A name that no choice has gives the Tree.

`LeftPanel`, `RightPanel` and `LeftColumnShare` are the three old keys. `InterfaceSettings` keeps them, so an old
file opens, and `InterfaceState.Load` reads them only when the file has no `Areas`. Then the tree is a horizontal
split of the leaf `LeftPanel` and the leaf `RightPanel` with the ratio `LeftColumnShare`. The three keys are no
longer the truth: the Studio does not write them.

### Load

Up to 42 peers give about 275 commands per second while the show is idle, and
about 3,000 commands per second while the user drags a slider.

The Studio finds the peers with a SCAN over the whole database. Give CMiX its
own database number in the settings file if other tools fill the same database
with many keys.

### The headless engine

`CMiX.Console` is an engine without a window. It takes these arguments:

    --ip <address>      Redis server address. Default 127.0.0.1.
    --port <number>     Redis server port. Default 6379.
    --db <number>       Redis database index. Default 0.
    --user <name>       Redis user name. Default default.
    --password <text>   Redis password. Default empty.
    --prefix <text>     Key prefix for the store. Default cmix:default.
    --name <text>       Peer name. Default is the machine name.
    --credential <text> Name of a generic credential in the Windows Credential Manager.
                        Its user name and password replace --user and --password. Default empty.
    --help              Show this usage text.

The Console prints the user name and its source after it reads the arguments.

It prints the status, the applied count and the positions when they change.

To run two engines for a test, start it twice with two names:

    CMiX.Console --name Engine-1
    CMiX.Console --name Engine-2

Both join, and the peer list of the Studio shows both with lag 0.

### The tests

`CMiX.Core.Tests/README-redis.md` tells you how to run the sync tests. The fast
set skips the tests that need a server:

    dotnet test CMiX.Core.Tests\CMiX.Core.Tests.csproj --filter "Category!=Redis"

The Redis set needs a Redis or a Memurai on `127.0.0.1:6379`:

    dotnet test CMiX.Core.Tests\CMiX.Core.Tests.csproj --filter "Category=Redis"

The tests skip when no server answers.

### How to get engine input back

Today an engine does not write. To let an engine send values, do this:

1. Register the engine peer with the messenger again in
   `SyncPeerStartup.StartAsEngineInline` and `StartAsEngineOnQueue`, and set `IsWriter`.
2. Handle the own entries of the engine after a snapshot apply. Keep a set of
   the message IDs that the engine sent since the last snapshot apply. An own
   entry that the snapshot overwrote is applied again. An own entry that came
   after the snapshot is skipped.
3. Make `MessageMoveItem` safe to apply twice, or make the compactor wait for
   the own entries on the engine too.

Until then, engine values reach the Studio through another path. One way is
Redis keys that the patch writes with the vvvv Redis package, and that the
Studio reads.

## Tiled Rendering

See `Tiled-Rendering-Documentation.md`

## Shader library

The shader library is described in `CMiX.Engine/shaders/TextureFX/README.md`.
The enum package of the shader pins is described in `CMiX.Engine/csharp/CMiX.Shaders/README.md`.