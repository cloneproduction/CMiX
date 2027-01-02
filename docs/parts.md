# Find a part

Read this before you build something new. Each row says what you need, in the words of the use.
`PartsListTests` and `ArchitectureNamesTests` keep the names true.

## A value in a view

| I need | The part |
|---|---|
| A number that takes modulators: from 0 to 1, else any other | `SliderModulatable`, `DragValueModulatable`, `DragValueIntegerModulatable` |
| A vector that takes modulators | `VectorModulatable` |
| An on or off, or a press, that takes modulators | `ToggleButtonModulatable`, `ButtonMomentaryModulatable` |
| A number with no modulator | `SliderCMiX`, `DragValue`, `DragValueInteger` |
| Two numbers on one line, as a start and an end | `RangeValue` |
| Several numbers with no modulator | `EditorVector2`, `EditorVector3`, `EditorInteger2` |
| An on or off for each of X, Y and Z | `SelectorAxis3` |
| A toggle, alone or with a caption | `ToggleButtonCMiX`, `ToggleButtonCaptioned` |
| One item of a short list | `ComboBoxCaptioned`, `ListBoxCaptioned`, and `ComboBoxCMiX` or `ListBoxIcons` (a row of icons) with no caption |
| One item of a long list, with a search | `ListPickerSearch`, `ListGroupedSearch` for groups, `ListPicker` with no search |
| A color | `SelectorColor`, and `ColorPickerFull` for the open picker |
| A gradient, a curve, a step pattern | `EditorRamp`, `EditorCurve`, `EditorSteps` |
| A file or a folder | `ComboBoxAssetPath` for an asset, else `ComboBoxPath` |
| A texture as an input | `SelectorTexture` |
| A name that the user can edit | `TextBoxEditable` |
| A text of several lines, an IP address, a key gesture | `TextBoxResizable`, `TextBoxIP`, `TextBoxKeyGesture` |
| A search field | `TextBoxSearch` |

## A button, a text, an icon

| I need | The part |
|---|---|
| A button with a text, with an icon, or held down | `ButtonCaptioned`, `ButtonIcon`, `ButtonMomentary` |
| The one main action of a page | a `Button` with the class `main` |
| The name of a column that sorts | `ButtonSort` |
| A button that opens a dropdown | `ToggleButtonPopup` |
| An icon, the triangle that opens a thing | `AppIcon`, `Chevron` |
| An icon and a name, an icon and a centered content | `ContentIconName`, `ContentIconLead` |
| A text | `TextBlockShadowed`. A plain `TextBlock` is slow: its shadow is an effect |
| A name that can be too long | `TextBlockTrimmed` |
| A text that shows the letters of a search | `TextBlockHighlighted` |
| A text with an outline, over a picture | `TextOutlined` |
| A picture from the bytes of a PNG | `ImagePng` in the Studio |

## The layout

| I need | The part |
|---|---|
| A line with a caption and a value | `ContentCaptioned` |
| A value with a slot at each end | `ContentControlSlots` |
| Rows, sections and lists of cards with the right gaps | `StackPanelSections` |
| Fields that are one value and share one line | `StackPanelPositioned`, `DockPanelPositioned`, `UniformGridPositioned` |
| A surface with the corners of its place | `BorderPositioned` |
| A body with a background behind rows: in a section, in a card, or alone | `PanelSectionBody`, alone with the class `block` |
| A section that opens and closes | `ExpanderIndented`, and `PanelCollapse` for the animation only |
| The parts of a box of 24 | `DockPanelContent` |
| The content of an entry or of a header | `EntryContent` |
| The icon buttons at the end of an entry | `StackPanelIcons` |
| The frame of a graph | `GraphFrame`, on `EditorGraphBase` |
| A graph of the last values, read only | `GraphHistory` |
| A card of text in a popup | `PopupCard` |
| A dialog in the middle of the window: an icon, lines of text, a row of buttons | `DialogFrame` |
| Columns of equal width that fill the line, as cards with pictures | `PanelProjectCards` in the Studio |
| Areas that the user splits | `PanelAreas` |
| The title bar, the footer, the key hints of a window | `PanelTitleBar`, `PanelFooter`, `KeyHintStrip` |

## A list

| I need | The part |
|---|---|
| A list of cards that the user adds, removes and moves | `ListCard` with `Card`, and `ListCardModifier` in the Studio |
| A list with the detail of the selected item | `ListBoxRepository` with `EntryIcon`, and `ListRepository` in the Studio |
| A list of values of one type, with buttons on its right | `ListBoxEditable` |
| A plain list | `ListBoxCMiX` |
| A drag that moves an item in a list | `ListBoxReorder` |

## In the code

| I need | The part |
|---|---|
| A list with add, duplicate, remove and move as undo steps | `PrefabManager`, with its edits in `ListEdits` |
| A button of a view that adds, removes, moves or duplicates an item of a list | `ListCommandExtension` in the XAML, for a command of `ListCommands` |
| A value that a modulator can move | `ModulatableValue` |
| Reset All of a group of values, as one undo step | `ValueReset.ResetAll` |
| The time of a thing that plays: beats or seconds | `Timing`, `Timebase` |
| The master beat | `MasterBeat` |
| The data of a graph editor and its Core value, kept the same | `EditSync` |
| The running value of one drag | `DragRun` |
| A temporary mode that a press outside ends | `IModeTemporary`, `PressEndsMode` |
| The presets of the user | `PresetFiles` |
| A file of settings, saved one second after a change | `SettingsFile`, in the list of `SettingsSave`. Change a setting only through `Change`. A change on `Current` is saved only at the close |
| Work that can hang on a drive that does not answer | `OwnThread` |
| A message to the user | `Log` |
| A question before a change reaches a running show | `RunningShowQuestion` |
| One object for each window or scroller, made on the first use | `AttachedObject.GetOrMake` |
| The errors of a file that cannot be read or written | `FileErrors.IsFileError` |

## Candidates

The same code in two places. The third use makes the part shared (skill `cmix-rename`).

| Since | The code | The places | Uses |
|---|---|---|---|
| 2026-12-31 | The name of a class from its file: the text before the first dot | `OneTypePerFileTests`, `ClassSizeTests` | 2 |
| 2026-12-31 | The JSON object of a text, empty when the text is not one | `TreeViewSettings`, `PreviewGuides` | 2 |
| 2027-01-01 | The watch of the output of each item | `RenderStepWatcher`, `PreviewSources` | 2 |
| 2027-01-01 | The list of folder choices: an empty one, then the chosen folder | `AutoSaveState`, `StartPageState` | 2 |
| 2027-01-01 | The names and the load of the presets of a menu | `EditorCurve`, `EditorSteps` | 2 |
| 2027-01-01 | Multiply and Divide: a rate that moves one step in a range | `MasterBeat`, `TimedModulatorBase` | 2 |
| 2027-01-02 | The box of the start page: an icon, a text, a muted text and one main button | `NotificationNewerCopy`, `NotificationRunningShow` | 2 |
| 2027-01-02 | The text of a project card, with its five bindings | `CardProject`, `PanelStartPicture` | 2 |
| 2027-01-02 | Put an item first in a list that keeps the last 20 | `RecentAddsState`, `RecentProjects` | 2 |
| 2027-01-02 | The window that opened a popup, through each popup of the chain | `PopupSessions`, `PanelAdd` | 2 |
| 2027-01-02 | A hardware D3D11 device with its context, else null | `SpoutPicture`, `SpoutTextureCopy` | 2 |
| 2027-01-02 | Write a .tmp file, then put it in the place of the file | `ProjectSerializer`, `ProjectArchive` | 2 |

## Refused

| Date | The candidate | The reason of the owner |
|---|---|---|
