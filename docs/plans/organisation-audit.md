# Organisation audit

Date: 2026-12-04. Branch: refactor/tree-structure. Read only: nothing is changed.

This audit lists what makes the code less obvious or less well organised for a programmer who opens it cold.
Each finding shows today and the fix. The owner approves on the sample. One commit per step, later, in a plan.

Severity: H (a rule break or a bug), M (unclear for a reader), L (polish).

Two warnings hold for every move in CMiX.Core:

- A namespace is part of `$type` in a project file. A moved `...Model` needs a line in `LegacyTypeNames`
  and a run of `ProjectFileCompatibilityTests`.
- The VL patches reference Core types by full name. A moved type that a patch uses turns a node red.
  Only a live test by the owner proves a move.

## 0. The five cases the owner named

| # | Case | Finding |
|---|------|---------|
| 1 | `Undo/IItemList.cs` | Not an undo type. It is the list contract that `CollectionSync`, `ItemListFactory` and `PrefabManager` use, and the undo commands call it. Home: the list folder (see 1.5). |
| 2 | `SortableObservableCollection.cs` | The only `#region` and the only XML `<summary>` in the three main projects, plus a `// Constructors` comment. `SortDescending` is used only by its test. Only `Assets/AssetDirectory` and `Assets/AssetRepository` use the class: move it to `Assets/`. |
| 3 | `Colors/Ramp.cs` is a record | Correct shape. A ramp is a value held by `GenericValue<Ramp>` in `Threshold`, as a float is. It is not a control like `Blur`. The problems are next door: `CMiX.UI/Controls/ColorRamp/Ramp.cs` is a second type named `Ramp` with another job (edit state), `RampStop` is copied byte for byte in both assemblies, and `RampViewModel` needs four aliases to tell them apart. CMiX.UI does not reference CMiX.Core, so the copy must stay. The fix is the name: `RampEdit` in CMiX.UI. |
| 4 | `ViewModels/Texturing/RampViewModel.cs` | It is in the Studio because only the Studio sees both Core and CMiX.UI. It is the only `...ViewModel` of a Core value, alone in its folder, and the view `EditorRampValue` creates and disposes it by hand. It is one of three adapters from Core to CMiX.UI (with `StrokeUndoScope` and `App.ValueDragOfEditor`): one folder for the three (see 3.6). |
| 5 | Nested sealed classes | 43 nested types in the three projects. 10 are public (the rule allows only private): `ControlFactory.StringHelper`, `ReceivableControl.SuppressionScope`, `ControlMessenger.BlockScope`, `UndoManager.CaptureScope` and `SuspendScope`, `TreeRowPressRule.Keys` and `Action`, `TreeDroppedRows.Dropping`. The rest are private and allowed by `OneTypePerFileTests`. Decision for the owner: keep the private ones (the rule today) or move every nested type to its own file (the owner's wish). |
| 6 | Theme files in `Settings` | Eight `Theme*` files sit in `Settings` while a `Themes` folder exists next to it. They are the shape of `theme.json`, so by the rule (`...Settings` and `...File` are the shape of a file) `Settings` is right, and `Themes` is wrong for `CategoryPalette`, `CategoryTone`, `TreeKindColors`, `ToneRole` (tree colour rules, not a theme). Fix: `Settings/Theme/` as a child folder, and the tree colours out of `Themes` (see 3.4). |

## 1. CMiX.Core

### 1.1 The root (17 files) H

| Today | After |
|-------|-------|
| `IControl.cs`, `IControlModel.cs`, `ReceivableControl.cs`, `ControlRegistry.cs` | stay at the root (the contracts) |
| `IControlModelJsonConverter.cs`, `ModulatableValueUpgradeJsonConverter.cs`, `AssetPathJsonConverter.cs`, `ProjectSerializer.cs`, `ProjectStateHash.cs` | `Persistence/` (one job: the project file). All five have no SPDX header. |
| `ControlExtensions.cs` (no extension method; `LoadManager` and `DisposeAll`, 25 `using static`) | `LoadManager` becomes `PrefabManager.LoadFrom(model)`; `DisposeAll` gets a name of its job or is inlined |
| `ManagerIDs.cs`, `OutputMappingSlotFieldIds.cs`, `DerivedId.cs` | `Ids/`. `ManagerIDs` holds beat and output mapping field ids too: a new name is a question (VL references `CMiX.Core.ManagerIDs`). |
| `IValueSync.cs`, `IDraggable.cs`, `IValueDrag.cs` | next to `GenericValue` (see 1.2) |
| `SortableObservableCollection.cs` | `Assets/` |

### 1.2 Folders named by kind, or that mix jobs H

| Folder | Today | After |
|--------|-------|-------|
| `Networking/` (60 files) | peer, Redis store, messages, credentials, mainloop queue, value sync | `Sync/` with `Redis/` and `Messages/`. `ValueSync`, `ValueSyncFactory` go next to `GenericValue`. The vocabulary says Sync, every class says Sync. |
| `BaseControls/` | values plus `CMiXButton` and `AssetSelector` | `Values/`. `AssetSelector` to `Assets/`. Brings in `IValueSync`, `IDraggable`, `IValueDrag`, `ValueSync`. |
| `Animations/` | beat types plus `RedisAddress`, `RedisAddressModel` (their registry is in `Modulation/`) | `Beat/`. The three RedisAddress types together in one folder. |
| `Prefabs/` | `ControlRepository`, `ControlFactory`, `ControlCloner`, `FilteredControls`, `CollectionTracker`, `OwnedControl` (all controls, not prefabs), three modifier attributes, `SoloRules`, `UniqueNameRules`, `IHasCompositionID`, `IMoveRestricted` | `Controls/` for the Control* types, attributes to `Modifiers/`, only `IPrefab` and `PrefabService` stay |
| `Prefabs/Managers/` | list plus `CollectionSync`, `ItemListFactory`, `ManagerReorderFactory` | one list folder that holds `IItemList`, `CollectionSync`, `ItemListFactory` |
| `Prefabs/Messages/` | `IMessageManager`, `MessageCollectionManagerHandler`, apart from the messages | next to `Sync/Messages/` |
| `Components/` | one type, `VisibilityComponent`, used only by `VisibilityProcessor` | into `Processors/` |
| `Layering/Modifiers/` | one enum `EntityType`, used only by `Modulation/Modifiers/Layer/*` | there; folder removed |
| `Rendering/Cameras/Modifiers/` | `ICameraModifier`, no C# implementer, only a VL reference | ask the owner, then remove or move |
| `Assets/` | file assets plus the domain controls `Mesh/` and `Materials/` | Mesh and Materials out, to `Rendering/` or an `Entities/` folder |
| `Compositing/` | Composition, Layer, settings, plus `Entity`, `TextEntity`, `FullscreenQuad`, `IModelEntity` and the `Color` prefab | `Entities/` (with `Rendering/Lights/LightEntity`); `Color` to `Colors/` |
| Text | spread over `Text/`, `Assets/Mesh/` (Text3DSettings, alignments), `Texturing/Sources/TextStyle`, `Compositing/TextEntity` | one `Text/` |
| `Texturing/Filters/Blend.cs` | not a filter (`IControl, IBlendable`) | `Texturing/` next to `IBlendable` |

### 1.3 Modifiers live in ten places H

| Place | Holds |
|-------|-------|
| `Modulation/Modifier.cs`, `Modulation/IModifierModel.cs` | the base class and the model contract |
| `Modifiers/` | `IModifier`, `IModifiable`, `ModifierMode`, `ModifierModeSelector` |
| `Modulation/Modifiers/<Camera, Color, Compositing, Layer, Text, Transform>/` | 21 modifiers, all in one namespace `CMiX.Core.Modulation.Modifiers` (folder and namespace differ) |
| `Colors/Modifiers/ColorPaletteModifier` | `IModifier` directly |
| `Text/Modifiers/SplitModifier` | only `IPrefab`, not `IModifier` |
| `Transformation/` | `BillboardModifier` (`IModifier`), `TransformSRTModifier` (`Modifier`) |
| `Transformation/Modifiers/` | two interfaces |
| `Layering/Modifiers/`, `Rendering/Cameras/Modifiers/` | one enum, one unused interface |

Bug: `SplitModifier` is not an `IModifier`. `UpdateOrderProcessor` groups by `typeof(IModifier)`, `ControlFactory:175` and
the tree categories test for it. The add menu finds it only through `[ModifierPanel]`.

After: one `Modifiers/` folder with `Modifier`, `IModifier`, `IModifierModel`, the attributes, and a child folder per owner.
Every `$type` changes: `LegacyTypeNames` lines and a VL check by the owner.

### 1.4 Names H

| Today | After |
|-------|-------|
| `ControlFactory.StringHelper` (public nested, Helper) | top level `TypeDisplayName` |
| `Animations/BeatHelper.CalculateBPM` | `MasterBeat.BpmOf(period)`; the same math is in `MasterBeat.BPM` set |
| `IControlModelJsonConverter` (reads as an interface) | `ControlModelJsonConverter`; CLAUDE.md names it, update there too |
| `IMessageManager` (a message marker named Manager) | `IListMessage` (candidate) |
| `MessageCollectionManagerHandler` | `ListMessageApplier` (candidate) |
| `CMiXButton` with `ButtonModel`, own `ClickEventHandler` delegate, `OnClick()` that sends, `Activate()` in the constructor | `Button`, `EventHandler`, `Click()` |
| `ImageAsset` beside `Video`, `Geometry`, `ImageSequence`; `IAsset.FileExist` | one pattern; `FileExists` |
| List verbs drift: `IItemList.Insert/Remove/AddFromModel/Clear` vs `CollectionManager.InsertItem/RemoveItem/AddItemFromModel/ClearAll` vs `ControlRepository.AddControl/Register` | the verbs of CLAUDE.md in every layer |
| `Id` and `ID` mixed: `ControlId` vs `ControlID`, `CompositionId` vs `CompositionID`, `ProjectId` vs `ModelID` | `ID` (pinned by VL in `ManagerData.ID`) |
| `TexcoordSemantic`, `Texcoord0..9` vs `TexCoordModifier`, `TexCoordTransform` | one casing; VL and files hold the enum, ask first |
| `Compositing/Color` (clashes with Avalonia `Color` and the `Colors/` folder) | `ColorSwatch` or `EntityColor`; a `$type` |
| `OutgoingQueue.SetOpen(bool open)` | `Open()` and `Close()` |
| `SyncRun(bool autoJoin)` | two factory methods or a `SyncRole` |
| `EngineHost.Start(options, int readBatch = 256)`, `BeatSteps(int stepCount = ...)` | a constant |
| 23 constructors subscribe, register or activate (`MasterBeat`, `PrefabManager`, `ModulatableValue`, `GenericValue`, `PrefabManagerBase.registry.Register(this)`) | decision: the rule or the code |

### 1.5 Duplicates and dead code M

| Today | After |
|-------|-------|
| `Assets/Geometry.cs`, `ImageAsset.cs`, `Video.cs` are identical apart from the name; `ImageSequence` differs by folder vs file | one `FileAsset` with an `AssetKind`, plus `FolderAsset` |
| PascalCase to words regex twice: `IPrefab.DisplayName` and `StringHelper.PascalCaseToDisplay` | one function |
| Five counter scopes: `SuppressionScope`, `BlockScope`, `ApplyScope`, `CaptureScope`, `SuspendScope` | one `DepthScope` |
| Fixed ids two ways: about 60 GUID literals in `ManagerIDs` vs `DerivedId.Of(owner, name)` | derive; changes saved ids, owner's decision |
| Two indexes by id: `ControlRepository` and `ControlRegistry` | one line in docs that says why, or one lookup |
| `ProjectModelBuilder.Build` is one cast; `ProjectStateHash` repeats it | remove the builder |
| `Text3DHorizontalAlignment` and `ParagraphAlignment` have the same members; `TextHorizontalAlignment` is a third | ask the owner (enum values are in files and VL) |
| `ModulatableInteger3` is not an `IControl` and has no model; its siblings are | same shape as the siblings |
| `ManagerIDs.Project`, `TextureManager`, `EntityManager`, `CameraManager`, `LightManager`, `BeatManager`: no C# use | check the patch, then remove |
| `PrefabManagerBase` has one subclass | merge into `PrefabManager` |
| 7 models are classes among 111 records: `FloatRangeModel`, `Integer2Model`, `Integer3Model`, `Vector2Model`, `Vector3Model`, `CameraSettingsModel`, `Transform2DModel` | records |
| about 56 controls are `partial` with no generator need; modulators, `Project`, `BeatSteps` are not | `partial` only where a generator needs it |
| `Modulation/Modulators/RedisModulatorBase.cs` holds `RedisModulatorBase` and `RedisModulatorBase<T>` | two files, or one generic type |

### 1.6 Long files and splits M

- `Networking/SyncPeer*.cs`: 9 partials, 1202 lines. `SyncPeer.Panel.cs` holds options, events and the `[ObservableProperty]` UI state. Panel names the view, not the job: a `SyncPeerState` observable for the UI.
- `Networking/RedisSyncStore.cs` (499): connect, snapshot, stream, tail, trim, heartbeat, dispose. Split `RedisConnection` from the commands.
- `PrefabManager.cs` (334), `MasterBeat.cs` (245), `SnapshotCompactor.cs` (250), `UndoManager.cs` (234), `ControlFactory.cs` (210): each mixes two or three jobs.

### 1.7 Comments L

- No SPDX header: the six root files of 1.1.
- History or rationale comments: `OutputMappingManager.cs:10-15`, `MasterBeat.cs:214-219`, `ManagerIDs.cs:50-54`, `ControlExtensions.cs:15-17`, `ITextureFilterModel.cs:10-13`, `ControlFactory.cs:31-34` and `109-111`, `IControlModelJsonConverter.cs:17-19`, `ModulatableValueUpgradeJsonConverter.cs:9-11`, `UndoManager.cs:14-16`, `ModulatableValue.cs:31-33`, `TexCoordTransform.cs:6-8`, `OutputMapping.cs:24-26`, `OwnedControl.cs:6-8`, `Displace.cs:96-98`, `ProjectModelBuilder.cs`.
- Comments over three lines: `RenderListProcessor.cs:11-19`, `VisibleItemsProcessor.cs:9-11`, `RedisSyncStore.cs:77-81`, `OutgoingQueue.cs:61-64`, `SyncOptions.cs:11-13`, `SnapshotCompactor.cs:12-14`, `ListRules.cs:16-18`, `PrefabManager.cs:250-252`, `ControlCloner.cs:11-13`, `CollectionTracker.cs:9-11`, `ISyncStore.cs:40-42`.
- No em or en dash. Two spaced hyphens used as a dash: `ControlExtensions.cs:16`, `ManagerIDs.cs:53`.

## 2. CMiX.UI

### 2.1 Folders H

| Today | After |
|-------|-------|
| Two sorts side by side: `Controls/<value type>` by kind; `Popups`, `Panels`, `Rows`, `Search`, `KeyHints`, `Areas` by job, and they hold controls too | one sort, by job. `Controls` is the kind the rule forbids. |
| Namespaces `Controls.Path`, `.String`, `.Enum`, `.Boolean`, `.Vector` hide System and Avalonia types: `AppIcon.axaml.cs:15` writes `Avalonia.Controls.Shapes.Path`, `SelectorCaptioned.cs:48` writes `System.Enum`, `ComboBoxPath.axaml.cs:24` has a comment about `System.IO.Path` | `Paths`, `Texts`, `Choices`, `Toggles`, `Vectors` |
| `Controls/Boolean` holds `ButtonIcon`, `ButtonLook`, `ButtonSurface`, `ButtonCaptioned` (command buttons, not bool editors) | `Buttons` and `Toggles` |
| The positioned family in three folders: `Panels/` (ControlPosition, CornerSide, PositionedControl, IPanelPositioned, ChildPositions, the three panels), `Controls/Parts/BorderPositioned`, `Converters/ControlPositionRules` (not a converter) | one `Positioning/` folder |
| The value editor contract in four folders: `Controls/Number` (IValueText, IValueClipboard, ValueText, IEditableValue, EditCycle), `Interaction` (IValueDrag, InteractionHost), `Drag` (DragGesture, IDragTarget), `Menus` (ValueMenu, ControlTitle) | one `Values/` folder |
| Files directly in `Controls`: `AppIcon`, `IconState`, `ButtonPopup`, `ComboBoxCMiX`, `ListBoxCMiX` | `Icons/` (with `Themes/Icons.cs`, `ValueToIconKeyConverter`), `Popups`, `Choices`, `Collection` |
| `Controls/Wheel` holds attached behaviours, not controls; `Scroll/ScrollStep` is wheel input too | one wheel folder at the top |
| `Controls/Parts`: the Captioned family plus shared visual parts plus `LogicalPanelContent` | `Captioned/`, `Parts/`, `LogicalPanelContent` to `VisualTree` |
| `Controls/Number/IpAddressOnly`, `IpAddressRules` serve `Controls/String/TextBoxIP` | next to `TextBoxIP` |
| `Interaction`: temporary modes plus the value drag seam plus `ScreenOf` (geometry) | `Modes/`; the seam to `Values`; `ScreenOf` to `VisualTree` |
| `Collection` mixes lists, a card (`PanelItem`), a row (`ListItemIcon`) and the picker family (9 types) | `Pickers/` |
| `Mathematics/` holds one file, `NumberRemap` | into `Values`, folder removed |
| Colour math in `Themes/ColorMix`, `Themes/HoverRules` and `Controls/ColorPicker/ColorSpace`, `Hsl`, `Hsv`, `Rgb` (two HSL implementations) | one `Colors/` folder, one HSL |
| `Themes/Styles/Windows/Window.axaml`: key `DropShadowWindow`, used nowhere, stale comment | remove file and folder |
| `Controls/ColorRamp` folder, `Ramp*` types, `Themes/Styles/Ramp.axaml` | one word |

### 2.2 Names H

| Today | After |
|-------|-------|
| `Vector2`, `Vector3`, `Integer2` (collide with `System.Numerics` and with the Core models of the same name), `AxisSelector3` | `EditorVector2`, `EditorVector3`, `EditorInteger2`, `SelectorAxis3` |
| `ToggleButtonCMiX`, `ComboBoxCMiX`, `ListBoxCMiX`, `SliderCMiX` and the keys `ListBoxItemCMiX`, `TabItemCMiX`, `GridSplitterCMiX` (the suffix says nothing) | the job: `ToggleButtonValue`, `ComboBoxWheel`, `ListBoxRows`, `SliderValue` (candidates, owner decides) |
| `ButtonPopup` is a UserControl with a ToggleButton and a Popup; `ToggleButtonPopup` is already a theme key | one of the two is renamed |
| Item as a kind: `ListItemIcon` (a row), `ListItemPicker`, `ListItemPickerBase`, `ListSearchableItemPicker`, `ListPanelItem`, `PanelItem` | `RowIcon`, `ListPicker`, `ListPickerBase`, `ListPickerSearch`, `ListCard`, `Card` |
| `ColorState._RGB_R`, `RGB_R`, `HSV_H`; `ObservableColor` the same; five ColorPicker types with no comment | PascalCase, one STE line each |
| `ColorToNoAlphaConverter` returns a brush; `CountToVisibilityConverter`, `NullToVisibilityConverter` return bool; `KeyGestureTextConverter`; `TextNotBlankConverter` | `ColorToOpaqueBrushConverter`, `...ToBoolConverter` (CLAUDE.md names `NullToVisibilityConverter`, ask), `KeyGestureToTextConverter` |
| `InteractionHost` (Host, and static state), `ScrollViewerBehavior`, `ColorSliderBehavior` | the job: `ValueDragSource`, `ScrollOffsetKeep` |
| `ContentCaptioned` vs `ContentControlSlots` vs `ContentIconName` | one prefix |
| Theme keys not kind first: `ExpanderDownHeader` (ToggleButton), `ComboBoxToggle` (ToggleButton), `ListBoxResizeBorder` (Border), `SliderCMiXBrightnessThumb` (Thumb), `MenuPanel` (MenuBase), `ButtonRoundedRightNoHover`, `ContextMenuDefault` | `ToggleButtonExpanderHeader`, ... |
| `Popups/PopupAnchor` clashes with Avalonia `PopupAnchor` (alias needed); `IValueDrag` identical in Core and UI (a seam on purpose, forces full names in `App.axaml.cs`) | note; rename the UI one if the alias hurts |

### 2.3 The ColorRamp folder H

| Type | Job |
|------|-----|
| `Ramp` (UI) | mutable edit state: stops, active index, `Changed`, Add, Remove, Move, Load |
| `RampStop` (UI) | byte for byte the Core record |
| `RampText` | copy and paste format |
| `RampToBrushConverter` | one use, `Ramp.axaml:50` |
| `EditorRamp` | the control; property `Stops` is of type `Ramp`, so code reads `Stops.Stops`, `Stops.Active` |

After: `RampEdit` (candidates: `RampEditing`, `RampStopsActive`), `EditorRamp.Ramp`. The default stops, `MinimumCount` and a sort are
each written twice (`Ramp`, `RampText`): one place.

### 2.4 Themes M

| Today | After |
|-------|-------|
| `Themes/Styles` mixes selector Styles (StyleInclude) and ControlTheme dictionaries (ResourceInclude); only `CMiXTheme.axaml` tells which | `Styles/` and `ControlThemes/` |
| `Styles/Menu/` holds `PopupSurface`, `PopupFrame`, `PopupCard`, `DropdownFrame` | `Styles/Popups/` |
| `Styles/Sliders/ColorPickerWheel.axaml` holds the wheel (string key, set by hand in `ColorPickerFull.axaml:18`) and `SliderCMiXBrightness` | `ColorPicker.axaml` with `{x:Type}`; `Slider.axaml` back to the root |
| File not named for what it styles: `Ramp.axaml` (EditorRamp), `Tab.axaml`, `Row.axaml`, `KeyCap.axaml`, `PanelAreas.axaml` (GridSplitterEdge, and prefix `areas:`), `PanelItem.axaml`, `PanelFocus.axaml`, `Button.axaml` holds `ToggleButtonColor`, `ToggleButton.axaml` holds `CheckMark`, `StackPanelPositioned.axaml:16` styles Popup, `TextBlock.axaml` styles MenuItem | one file per control, the name of the control |
| `Tokens/Converters.axaml` (not tokens); `Typography.axaml` has 2 keys and `DefaultFontSize` is unused; font sizes and every `Opacity*` sit in `Geometry.axaml`; `OpacityDisabled` vs `TreeDimOpacity` | fonts to Typography, opacities to one file, converters to `Themes/Converters.axaml` |
| Studio domain tokens in the library: `Tree*`, `Category*`, `Modulator`, `Badge*` | Studio `Themes`; owner's decision |
| Converters reached three ways: resource key, `x:Static Instance`, MarkupExtension; `TextNotBlankConverter` has a local key in `TextBoxEditable.axaml:10` | one way |
| Unused keys: `CurrentStep`, `DropShadowWindow`, `DefaultFontSize`, `DragScrollEdge`, `DragScrollStep` | remove |

### 2.5 Duplicates, static state, dead code H

| Today | After |
|-------|-------|
| `Converters/CurrentStepConverter.cs`: dead, hard-coded `Brushes.OrangeRed`; `Views/Tempo/BeatToLitPadConverter.cs` does the same check | remove; one converter |
| Static mutable state: `PopupMove.cs:26-33` (8 fields), `PopupPressDrag.cs:63-71` (9), `OutsideClick.cs:28,34`, `InteractionHost.cs:11` (settable `Func`) | exceptions in CLAUDE.md, or a per TopLevel object |
| Six places read tokens by hand although `ThemeResource` exists: `ListBoxEditable.axaml.cs:48-51`, `ListBoxCMiX.cs:54-60`, `ListBoxReorder.cs:341`, `ContextMenuTitled.cs:102`, `PopupTitle.cs:30`, `PopupFrame.cs:22` | `ThemeResource` |
| `ListBoxEditable.UpdateMinHeight` and `ListBoxCMiX.UpdateHeight` compute the same row height | one function |
| `HexToColorConverter` and `ColorToHexConverter` are one converter written twice; `HexToBrushConverter.ConvertBack:33` still uses `brush.Color.ToString()`, which gives "White" for `#FFFFFFFF` (the bug the other one fixed) | one hex converter on `ValueText.Format` |
| `ObservableColor.RGB_R` scales by 255 and `ColorPickerSliders.axaml:38-58` scales back with `DoubleRemapConverter`; the same with 100 for `HSV_V` | bind 0 to 1 |
| Toggle + Popup + DropdownFrame copied five times: `ButtonPopup.axaml`, `SelectorColor.axaml`, `Ramp.axaml`, Studio `ListPrefabSlot.axaml`, `PanelTempo.axaml` | one theme or `ButtonPopup` |
| `Integer2.axaml` binds `X.Value`; `Vector2.axaml` sets `DataContext="{Binding X}"` and reaches `ResetAllCommand` by ElementName | one way |
| `PopupFrame`, `PopupSurface`, `PopupCard`, `DropdownFrame` overlap; both Frame and Surface say "every popup" | one line per type that says its job, or merge Frame into Surface |
| About 60 public types used only inside CMiX.UI and its tests (list in the UI audit of 2026-12-04) | `internal`, family by family, build first |

### 2.6 Long files H

- `Areas/PanelAreas.cs` (1021): layout, host lifecycle, the split grid builder (plus nested `SplitGrid`), the split mode, the context menu. Move the grid builder to `AreaSplitGrid`, the split mode into `AreaSplitMode`, the menu into `AreaOptionsMenu`.
- `Popups/PopupAnchoring.cs` (690): attached properties, `Use` overloads, the placement callback, width/title/tip publishing. `Use(Control, PopupAnchoring? anchoring = null)` at line 61 is an optional parameter that changes the method.
- `Controls/Collection/ListGroupedSearch.axaml.cs` (479): row building, keys, highlight, group state.
- Near the limit: `PopupClose.cs` (389), `PopupPressDrag.cs` (388), `EditorRamp.cs` (384), `ListBoxReorder.cs` (349).

### 2.7 Comments and parameters L

- History blocks: `Styles/Sliders/ColorPickerWheel.axaml:19-33` (15 lines), `HexToColorConverter.cs:33-39`, `SelectorCaptioned.cs:68-74`, `130-134`, `157-160`, `LogicalPanelContent.cs:10-17`.
- Blocks over six lines: `PlacementRequest.cs:8-19`, `PointerAwayCloser.cs:16`, `ToolTipDefaults.cs:13`, `TogglePopup.cs:11`, `PopupClose.cs:21`, `DragCursorWrap.cs:12`, `PopupAnchoring.cs:22`, `OutsideClick.cs:17`, `PanelCollapse.cs:12`, `ToggleDragBehavior.cs:17`, `ValueMenu.cs:16`.
- Boolean flags: `ValueMenu.Create(owner, bool withResetAll = false)`, `EditCycle.Find(from, bool backwards)`, `OutsideClick.Counts(popup, bool ignoreOpen)`, `WindowPress.cs:31`. Optional parameters that change the method: `ContextMenuGuard.Install(owner, isEditing = null, sideContent = null)`, `ContextMenuTitled.cs:50`, `ValueMenu.Follow(..., resetAllCommand = null)`.
- Numbers in C#: `PlacementRequest` `Gap = 8`, `Margin = 8`, `TipInset = 6`; `ToolTipDefaults` 8 px; `AddPanel.cs:124` fallback 200; `ModifierManager.axaml.cs` 64.

## 3. CMiX.Studio.Avalonia

### 3.1 The view locator rule H

- CLAUDE.md says `ExcludedNamespaces` is Controls, Managers, Menus, Modulation, Windows. `Views/ViewModelToViewTemplate.cs:18` also has Dialogs. Fix: add Dialogs to CLAUDE.md.
- About 60 support controls sit in the root namespace `CMiX.Studio.Avalonia.Views`, so the locator indexes them as views although no model has their name: `PanelInspector`, `PanelSide`, `PanelMainTabs`, `PanelSync`, `BadgeSyncStatus`, `PanelTempo`, `PanelProjectTree`, `RowTree`, `TogglesRow`, `ToolbarProjectTree`, `MainWindow`, the `TabLayer*`, the `Mesh*` and `Light*` settings, `ListComposable`, `RowComposable`, and more. `Views/Managers/ToggleButtonListHide.axaml.cs` is in the root namespace while its folder is `Views.Managers`. Fix: an excluded child namespace for each, or the name of a model.
- `Views/Modulation` mixes two namespaces in one folder: the modulator views (`LFOModulator`, ...) in `Views`, the support controls (`ButtonModulatorAssign`, `SliderModulatable`, ...) in `Views.Modulation`. Fix: `Views/Modulators` for the views.

### 3.2 Folders H

| Today | After |
|-------|-------|
| `Beat/` (AnimatedDouble, BeatAnimations, MultiPeriodToBeatAnimationConverter) and `Tempo/` (MasterBeatTempo, ITempoStrip, ClockSource*, LinkClockState, MidiClockState, TempoRole*, ClockSignal): one job, the master beat in the Studio. `Views/Beat` holds `PanelBeat` (used only by the modulators) plus `Easing` and `Quantize` | one `Tempo/` folder and one `Views/Tempo`; `PanelBeat` to the modulators |
| `ViewModels/Tree` (about 100 types): most are rules, layout math and drag snapshots that no view binds (`TreeDropRules`, `TreeMovePlan`, `TreeSlots`, `TreeCountedTree`) | a root folder `Tree/`; `ViewModels` keeps `ProjectTree` and `TreeNode` |
| The drag in three folders: `Drop/DragLook` vs `Move/TreeDragLook`, `Drop/TreeDragState` vs `Move/TreeDrag`, `Rows/TreeLight` vs `Rows/TreeRowLight` | one `Drag/` folder |
| Shared types in Tree folders: `Tree/Add/AddableTypes` (used by `PanelAddTypes`, `ModifierEntry`), `Tree/Nodes/TreeCategory`, `TreeIcons` (inspector, modifiers, lists), `Tree/ListEdit` (PrefabRowMenu), `Views/Tree/Add/AddPanel` (AddMenuRow) | folders named for the job: `Add/`, `Kinds/` |
| Tree colours in three folders: `Converters/CategoryToneConverter`, `TreeKindBrushConverter`; `Themes/CategoryPalette`, `CategoryTone`, `TreeKindColors`, `ToneRole`; `Views/Tree/KindIconBrushConverter`, `TreeRowBrush`; `Views/Modifiers/ItemIconKeyConverter` | one `Kinds/` folder for kind colours and icons |
| `Themes/StudioConverters.axaml` (converters, not a theme); `Themes/Styles` holds the ControlThemes of `SectionEntityModifiers`, `SectionEntityTexture`, `FrameMeshShape`, whose classes are in `Views/Component/Entities` | template next to its class |
| File drop in four places: `Session/PathDropRules`, `ViewModels/Tree/Drop/TreeFileDropRules`, `Views/FileDrop/*`, `Views/Tree/Input/TreeFileDropInput` | one `FileDrop/` |
| `Notices` holds `EmptyViewLocator`, `MainWindowDialogManager`, `MainWindowOwner` (plumbing) and `UnsavedChangesPrompt` (a question) | plumbing next to `Views/Dialogs`; a `Prompts` folder or `Notices` renamed |
| `ViewModels` root: `EnumProviders` (an `x:Static` source), `StrokeUndoScope` (adapter) are not view models; the adapters `StrokeUndoScope`, `ManagerReorder`, `App.ValueDragOfEditor`, `RampViewModel` adapt Core to CMiX.UI | one adapter folder; `EnumProviders` to `Views` |
| `Views/Component` (singular, vague: compositing, entities, layer, material) | mirror Core: `Compositing`, `Entities`, `Rendering` |
| `Views/Panels` holds only `PanelSide`, `PanelMainTabs` and a converter; other `Panel*` are elsewhere | name for the job, `Areas` |
| `Views/Managers`: prefab lists, the row menu (4 files), `PanelAddTypes`, `PanelOutputMappings`, `PanelRedisAddresses`: three jobs | split |
| `Views/Modifiers` holds `ModulatorHoverBehavior` (modulation), `ItemIconKeyConverter` (tree), `ModifierEntry` (used by `PanelAddTypes`) | each to its job |
| `Views/Texturing/Filter`, `Source` singular; Core says Filters, Sources | plural |
| `Views/Messenger`: empty folder on disk | delete |
| Loose files at the Views root: `KeyBindingTextGuard`, `PanelFocusCycle` (keyboard), `WindowDock`, `WindowDockPlace` (Windows), `SettingsShortcut.axaml` (its sibling is in Sync), `TabComposition`, `TabEntities`, `TabLayers`, `TabSettings` (belong with `PanelMainTabs`) | `Keyboard/`, `Windows/`, one settings folder, one tabs folder |
| `ViewModels/Tree/README.md` (111 lines), `Views/Tree/README.md` (86) | docs/DEVELOPMENT.md |

### 3.3 Names M

| Today | After |
|-------|-------|
| `...ViewModel` suffix on 7 binders; others bind with no suffix (`ProjectTree`, `TreeNode`) or a role word (`PanelChoice`, `ShortcutRow`, `InterfaceState`, `MasterBeatTempo`, `ManagerReorder`, `ModifierEntry`) | the owner picks one rule |
| `ModifierManager` (Manager for a view) | `ListCardModifier` |
| `MeshBox`, `MeshCone`, ..., `LightAmbient`, `LightPoint`, ..., `ScaleOffset`, `UVTransform`, `SelectedTexture`, `TextureResolution`, `TextureSlot`, `PlayerTransport`, `ModelEntity`, `Text3D` (bound to `Text3DSettings`) | kind first: `SettingsMeshBox`, `SettingsLightPoint`, ...; `Text3DSettings` for the locator |
| `MainMenuViewModel` vs its view `MenuMain`; `DialogMessage` vs `MessageDialogOptions`, `MessageDialogButton`, `MessageDialogResult` | one order per pair |
| `TreeNodeHost`: an interface without `I`, with Host | `ITreeNodeOwner` |
| `PrefabFileDropBehavior.cs:42`: a property `Service` of type `PathDropRules` | `Rules` |
| `DependencyInjection/ServiceCollectionExtensions` (Core has `CMiXServiceCollectionExtensions`) | `StudioServiceCollectionExtensions` |
| Theme key `PanelItemComposable` (PanelItem is the old name of Card) | `CardComposable` |
| `EnumProviders` | `EnumValues` |
| Optional parameters: `TreeNode.cs:31` (`group = null`), `PrefabRowMenu.AttachTo(nameBox = null)`, `AddMenuRow(Primary = true)`, `TreeAdd(Execute = null, Category = null, Enabled = true)`, `DropSlot(IsStart = false)`, `CategoryPalette.For(depth = 0)` | named methods |

### 3.4 Logic in code behind H

- Three places read `TopLevel.DataContext` as `MainViewModel` to get a service: `PrefabFileDropBehavior.cs:44` (PathDropRules), `AssetDropBehavior.cs:27` (MessageNotice), `PrefabRowMenu.cs:112` (ShortcutMap). `MainViewModel` works as a service locator. Fix: inject.
- `MainViewModel` takes `Views.PanelFocusCycle` (a view type), has about 20 constructor parameters, settable `AssetManager` and `ToolbarWindow`, a public `Guid ID`.
- `PanelAddTypes.axaml.cs` (94 lines) builds a Grid of Buttons in C#, with themes, tokens and bindings. Fix: an ItemsControl.
- `ButtonModulatorAssign.axaml.cs` (86) watches the manager items and rebuilds menu rows.
- `SettingsSync.axaml.cs` hooks view model and peer events to close an expander. Fix: a bound property.
- `MainWindow.axaml.cs`: async OnClosing with a re-entry flag, quit wired in OnDataContextChanged, DataContext cast. Fix: a close rule class.
- `ToolbarWindowViewModel` sets `WindowState` of Avalonia windows and has no state. Fix: window commands in `Views/Windows`.
- `SelectorPrefab.axaml.cs` posts to the dispatcher to restore a refused selection. `EditorRampValue.axaml.cs` owns the life of `RampViewModel`. `TogglesTextStyle.axaml.cs` syncs two toggles by hand.
- Members that exist only for tests read the visual tree: `TextBoxSearchTree.axaml.cs:31`, `TreeTooltips.cs:45`.

### 3.5 Duplicates and misplaced types M

| Today | After |
|-------|-------|
| Five shells declare the same styled properties by hand (`AddContent`, `ItemsSource`, `RowMenu`, `Caption`, `IconBrush`): `SelectorPrefab`, `ListPrefabSlot`, `ListRepository`, `TabRepository`, `EditorPrefabSlot`, `ModifierManager`, `ListCardComposable`; the last two are near copies | one shared base control |
| `Views/Text/TextStyleRules.cs` (Core only), `Session/PathDropRules.cs` (Core only) | CMiX.Core |
| `EnumProviders.TexcoordSemantic`, `.CameraAxis`, `.FontStyle`: no reference | remove |
| `App.axaml.cs:41-127`: crash handling with two static fields, `HandleUnhandledException`, `EmergencySave`; `:129-143` the `ValueDragOfEditor` adapter; `:62-89` the start sequence that no test can run; `:47-55` four global installs one by one | `CrashSave` in `Session`; the adapter folder; a `StudioStartup` next to `AddCMiXStudio`; one install call in CMiX.UI |

### 3.6 Long files and splits M

- `ViewModels/Tree/Nodes/TreeNode.cs` (469): children sync, counts relay, looks, hidden and solo, rename. Split by job.
- `ProjectTree.*.cs`: `Cursor` holds Select, SelectByClick, SelectChain, Inspect (selection work); `Selection` holds only multi selection; `Requests` holds one command; `Commands` repeats each command as `...ByKey` (five pairs). Fix: Select into Selection, Requests into Commands.
- `PrefabRowMenu.cs` (382), `ShortcutMap.cs` (283): each four jobs.

### 3.7 Comments L

- Narrative: `App.axaml.cs:29-36`, `BeatAnimations.cs:33-36`, `49-52`, `ModifierManager.axaml.cs:47-48`, `MainWindowDialogManager.cs:10`, `ViewsAssemblyMarker.cs:6`.
- JSON examples in code: `StudioSettings.cs:13-27` (15 lines), `ThemeSettings.cs:13-22`. Fix: docs/DEVELOPMENT.md.
- Commented out XAML: `MaterialSettings.axaml:13`, `PanelMainTabs.axaml:108-119`.
- Blocks over three lines: `PathDropRules.cs:15` (9), `KindIconBrushConverter.cs:18`, `KeyBindingTextGuard.cs:14`, `AddMenuRow.cs:12`, `PrefabRowMenu.cs:26`, `ModulatorToToolTipConverter.cs:14`, `AddPanelOptions.cs:8`, `CategoryPalette.cs:18`.

## 4. Tests

| Severity | Today | After |
|----------|-------|-------|
| H | `CMiX.Studio.Avalonia.Tests/SourceTree.cs:12` scans only the three main projects, so `OneTypePerFileTests` and the other source scans never read the test projects | add the three test projects |
| H | `CMiX.Core.Tests/SyncTestHelpers.cs` holds 10 public types (`RecordingSyncTarget`, `HangingSyncStore`, `WrappingSyncStore`, `ReconnectingSyncStore`, `SingleThreadDispatcher`, `LingeringSyncStore`, `UnreliableSyncStore`, `RedisPeerHarness`, `StoreGate`, `SyncTestHelpers`); CLAUDE.md names the file | one file per type in `Support/`; the static class renamed (`SyncWaits`); CLAUDE.md updated |
| H | `TestNameTests.TestAttributeNames` misses `SkippableFact` and `SkippableTheory` (33 tests unchecked) and lists a `WindowsTheoryAttribute` that does not exist | fix the list |
| M | Several types per file: `RedisSyncStoreIntegrationTests.cs` holds `RedisFixture` (used by two other files), `SyncPeerRedisOutageTests.cs` holds `PrivateMemurai`, `ValueWalker.cs` holds `WalkedValue`, `ViewModelToViewTemplateTests.cs` holds 15 fixture types in 6 namespaces (needed by the test) | own files; the locator fixtures in `Allowed` with a reason |
| M | Doubles have no single place: Core keeps 11 at the root; UI has `Support/` but `TestApp`, `TestAppBuilder` at the root; Studio has doubles at the root plus `Support/`, `Tree/Support/`, `Integration/ProjectFixtures` | one `Support/` per project |
| M | Duplicated helpers: `TempDirectoryFixture` (Core) vs `Support/TempFolder` (Studio); pointer helpers in `PointerInput`, `Screen`, `PopupMouse`, `TreeDragMouse`; `Middle()` and `Away()` copied in `ButtonPopupTests:66` and `TogglePopupTests:69` and three more; a private `Show<T>()` in 40 UI test files; a nested `Screen` class 20 times; `RecordingUndoCommand` twice | one helper each, linked as `PointerInput` already is |
| M | The nested setup type has three names: `Fixture` (3), `Setup` (5), `Scene` (10) | one word |
| M | `TempFolder(string prefix, bool create = true)`: a boolean flag | two factory methods |
| M | Namespace not the folder: 69 files in `Studio.Tests/Tree/**` use the root namespace, 7 in `Tree/Support` use `.Support`, `ProjectTreeTestExtensions.cs` has no namespace, `UI.Tests/Support/Tokens.cs` uses the root | namespace = folder, or a written exception |
| M | Test files named for no type or in the wrong order: `SidePanelTests`, `SidePanelBindingTests` next to `PanelSideTests`; `MaskPanelColorTests`; `DuplicateButtonTests`; `ButtonsRemoveLookTests`; `ListTemplateRegressionTests` (named after a bug); Studio `ThemeColorsTests` shares its name with the UI one but tests `theme.json`; `InteractionHostTests` exists twice | kind first, type name |
| L | Folder layout: Core has only `Undo/` while about 20 Sync and Redis files sit at the root; Studio root holds 174 files | group by subject as `Tree/` does |
| L | History comments: `TempDirectoryFixture.cs:5-7`, `BeatAnimationsTests.cs:11,99,130`, `OpenProjectTests.cs:24,158`, `ListTemplateRegressionTests.cs:18`, `TabRepositoryTests.cs:15` | one STE line |
| L | SPDX header missing: Core 48 of 103, UI 82 of 180, Studio 135 of 265 | one sweep, or leave |
| OK | Test method form: 0 violations. No disabled test. Every skip has a reason. | none |

## 5. CMiX.Engine/csharp, small projects, repository root, docs

| Severity | Today | After |
|----------|-------|-------|
| H | `CMiX_ENGINEUtils/TimestampedChannelSync .cs`: a space before `.cs` | rename; check the .vl reference first |
| H | `CMiX_ENGINEUtils/InterfaceNameByPrefix.cs:8,13`: `namespace CMiX_ENGINEUtils { namespace CMiX_ENGINEUtils {` so the real namespace is doubled; the usings are duplicated | one namespace; VL visible, live test |
| M | `CMiX_ENGINEUtils/SyncMode.cs`: namespace `Main`, no SPDX, seems unused (the .vl has its own SyncMode) | check the patch, remove or move |
| M | Project name `CMiX_ENGINEUtils`: underscore, capitals, Utils; not in `CMiX.sln`, own `.slnx`, own `NuGet.config` (identical to the one of CMiX.Shaders), `Properties/AssemblyInfo.cs`; CMiX.Shaders puts its csproj in `src/` | `CMiX.Engine.Nodes` after a plan; one layout; one NuGet.config |
| M | `CMiX_ENGINEUtils` has `GenerateDocumentationFile` and XML `<summary>` blocks; `TimestampedChannelSync` calls peers Primary and secondaries; `ResolvePath.cs` has history comments | one STE line each |
| M | Tracked leftovers in `CMiX.Engine`: `CMiX_ENGINE.pc` (ignored by `*.pc` but tracked), `CMiX_ENGINE.props` holds a user path, `.vl/ShaderDebug.vl.dll` and `VL.Stride.Extensions.vl.dll` from 2023, `shaders/ShaderFX/CMiXAlphaMask_ShaderFX (Unused).sdsl`, `ComputeFX/MyCompute_ComputeFX.sdsl`, `ShaderFX/MyShaderPart_ShaderFX.sdsl` | ask, then remove |
| M | `prototypes/TreeDrag/` (12 files, own sln): only `docs/tree-port-plan.md` references it and the port is done | remove with the plan, after asking |
| L | `CMiX.Studio/` and `lib/` at the root: untracked local leftovers (an old csproj.user, a net8 pdb) | the owner deletes them |
| L | `CMiX.Console` (2 files) and `CMiX.UI.Gallery` (3 files): no SPDX header; Gallery missing from the Repo layout of DEVELOPMENT.md | header; one line |
| H | `Tiled-Rendering-Documentation.md` (645 lines) at the root; the TextureFX README names it in the wrong case | into docs/ (or DEVELOPMENT.md); fix four mentions |
| H | `README.md` is 250 lines with developer content: Distribution, Project files, Areas, Corners, Project tree, Shortcuts, Redis addresses, FFT, Hidden types, Design research | keep intro, requirements, build, license, credits; the rest to DEVELOPMENT.md |
| M | `ARCHITECTURE.md` (387 lines): a dated survey plus an unapproved Part 2; two numbered series; progress notes; stale sizes; points to `.claude/agents/Refactorer.md` in the parent repository (it is `refactorer.md` here); placeholder file names; CLAUDE.md says its section 4 wins | vocabulary and layer rules into DEVELOPMENT.md; remove the survey, or the owner says Part 2 is live |
| M | Documentation outside docs/: `CMiX.Engine/shaders/TextureFX/README.md` (1864 lines), the two Tree READMEs, `CMiX.Shaders/README.md`, `prototypes/TreeDrag/README.md` | into DEVELOPMENT.md, or allowed exceptions in CLAUDE.md |
| M | Plans of finished work that still say "nothing is coded": `docs/plans/gradient-editor-plan.md` and `gradient-editor-research.md` (EditorRamp exists), `threshold-filter-plan.md` (Threshold exists), `keyboard-tree.md` (20 keyboard commits; names 10 files that no longer exist), `docs/tree-port-plan.md` (phases 0 to 5 done), `docs/ui-kit/colour-audit-2026-11-14.md` and `colour-principles-2026-11-14.md` | ask, then remove and fix links in the same commit |
| M | Five shader documents overlap: `texturefx-uber-plan-prompt.md` (an agent prompt), `texturefx-uber-plan.md`, `texturefx-uber-shaders.md`, `shader-audit.md`, `shader-equivalence-review.md`, plus the TextureFX README; the audit names 9 VL.Addons files and the README 22 as if local | remove the prompt; fold the report into the plan; prefix package paths |
| L | `docs/theme-roles.md` duplicates the theme section of DEVELOPMENT.md; DEVELOPMENT.md lines 988-990 hold an orphan sentence before "## Tiled Rendering" | merge; remove the line |
| OK | `COPYING` plus `LICENSE`, `version.txt`, `CMiX.slnLaunch.user` (ignored), `build/`, `choco/` | none |

## 6. Suggested order of the plan

1. Dead code and leftovers (low risk, no `$type`): `CurrentStepConverter`, `Window.axaml`, unused keys, `EnumProviders` members, `Views/Messenger`, engine leftovers, finished plans and docs at the root.
2. Test hygiene: `SourceTree` scans the tests, `TestNameTests` knows Skippable, `SyncTestHelpers` split, one `Support/` per project, one pointer helper.
3. CMiX.UI folders and names (no `$type`, no VL): namespaces that hide System types, `RampEdit`, `Vector2` and friends, the `*CMiX` suffix (owner decides), `PanelAreas` split, static popup state, `ThemeResource` everywhere, the hex converter bug.
4. Studio folders: Beat into Tempo, the Tree rules out of ViewModels, the adapter folder, `Settings/Theme`, the kind colours, the service locator reads of `MainViewModel`.
5. Core, with `LegacyTypeNames` and a VL check per step: the root, `Networking` to `Sync`, `BaseControls` to `Values`, the list folder with `IItemList`, the modifier tree with the `SplitModifier` fix, the asset classes, the scope structs, the list verbs.
6. Documentation: README short, ARCHITECTURE vocabulary into DEVELOPMENT.md, the Tiled document into docs.
