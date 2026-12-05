# Plan: organisation of the code

Source: `docs/plans/organisation-audit.md` (2026-12-04). This plan turns its findings into phases and steps.
No edit before the owner says go for a phase.

Cx is the complexity: 1 goes to a Sonnet subagent, 2 to 4 go to an Opus subagent, 5 stays with the main agent.
One atomic commit per step. The build and the tests pass at every commit. The step tests run per step
(tier 1), the three suites run once at the end of the plan (tier 2).

Every subagent prompt carries the rules of `.claude/CLAUDE.md`. The main agent checks every commit: message form,
no trailer, only the files of the step, no em or en dash, comments in STE. While the Studio of the owner runs, build
and test in `D:\scratch\CMiX\<session id>`.

## Facts that shape the plan

- `CMiX.Engine/CMiX_ENGINE.Definitions.vl` references Core types 1363 times by full name. Among them: `GenericValue`
  (160 times, namespace `BaseControls`), `Integer2`, `IControl`, `Modifiers.IModifier`, `Modifiers.IModifiable`, the
  `Compositing` types, `SyncPeer`, `EngineHost`, `RenderListProcessor`, `PrefabManager`, `ManagerData`, `ManagerIDs`,
  `Animations.Easing`, `Assets.Materials.MaterialSettings`, `Assets.Mesh.Text3DSettings`, `Texturing.MaskTexture`,
  `TransformSRTModifier`, `ModulatableInteger3`, `RedisModulatorBase`, `BeatTimedModulatorBase`. The parent patches
  reference `VisitorDataModulator`, `TrackingModulatorBase` and `SyncOptions`.
  A Core namespace change is a patch edit by the owner. Phase 8 holds every such change. Every other phase changes
  no Core namespace and no `$type`.
- The same patch holds 69 references to `CMiX.Core.Presentation.ViewModels.*`, a namespace that no longer exists.
  Question for the owner: are these nodes dead?
- A moved or renamed `...Model` needs a line in `LegacyTypeNames` (`IControlModelJsonConverter.cs`) and a run of
  `ProjectFileCompatibilityTests` with `CMIX_SAMPLE_PROJECTS` set.
- Another session changes `PanelAreas.cs`, `AreaSplitMode.cs` and `AreaOptionsMenu.cs` now (uncommitted on
  2026-12-04). Step 4.6 waits for that commit.
- `docs/plans/followups-plan.md` is in progress and overlaps nowhere with this plan.
- Checked against the patch on 2026-12-04: the patch calls `ControlRepository.AddControl` and `RemoveControl`,
  `RenderListProcessor.CompositionIds` and `SelectedCompositionId`, `ProjectId`, `EngineHost.Start`, `TexcoordSemantic`,
  the `Blend` filter, `ModulatableInteger3`, `Main.SyncMode` of the engine nodes, and the project `CMiX_ENGINEUtils`.
  None of these names, signatures or namespaces changes in this plan.

## Decisions for the owner before the phases start

| # | Question | Default of this plan |
|---|----------|----------------------|
| D1 | Private nested types: keep them (the rule today) or one file per type, nested or not | Decided 2026-12-04: a private nested type is allowed, a public or internal one is not. The 10 public ones move out (phase 7). CLAUDE.md gets the rule in step 9.9. |
| D2 | The `*CMiX` suffix (`ToggleButtonCMiX`, `ComboBoxCMiX`, `ListBoxCMiX`, `SliderCMiX`) and its theme keys | Decided 2026-12-04: the names stay. Step 3.7 is dropped. |
| D3 | The suffix of a class that a view binds: `...ViewModel` for every binder, or no suffix | Decided 2026-12-04: no suffix. The seven `...ViewModel` types lose it in step 6.7. The `ViewModels` folder of the Studio gets a new name in that step (candidate: `Binders`, a question for the owner). |
| D4 | 23 Core constructors subscribe, register or activate. Change the rule or the code | Decided 2026-12-04: the code stays. The rule reads: a constructor assigns fields; it may subscribe to events of its parameters and register itself; it never starts a task or opens a connection. Step 9.9. |
| D5 | Plans and audits of finished work: remove | Decided 2026-12-04: remove, with `prototypes/TreeDrag`. Step 9.4, one commit, links fixed in it. |
| D6 | ARCHITECTURE.md Part 2 (the ten worst classes, the order of the cleanup): still live | Decided 2026-12-04: the file stays as it is. ARCHITECTURE.md and DEVELOPMENT.md get their own review with the owner later. Step 9.6 is dropped; 9.5 and 9.7 stay. |
| D7 | The Studio tokens in CMiX.UI (`Tree*`, `Category*`, `Modulator`, `Badge*`) | Decided 2026-12-04: not in this plan. The owner has not decided yet what to do with the colours. The theme management gets its own session. Step 5.9 is dropped. Steps 4.11 to 4.14 (theme files and names, no colour change) stay in this plan. |
| D8 | Core namespaces: change them with the patch (phase 8), or keep them | Decided 2026-12-04: keep them. No Core namespace changes. Phase 8 is dropped; 8.9 is now 7.22. |
| D9 | Fixed ids: derive the field ids with `DerivedId` (changes saved files) | Not in this plan. |
| D10 | The 69 dead `Presentation.ViewModels` references in the patch | The owner checks the patch. Not in this plan. |
| D11 | A Core type that the patch and the saved files do not reference (`IItemList`, `VisibilityComponent`, `EntityType`, `SortableObservableCollection`, `IMessageManager`, `MessageCollectionManagerHandler`): may it move to another folder? Its namespace follows the folder, and the engine cannot see it | Decided 2026-12-04: yes. The rule: a Core type moves only when `git grep` finds its name in no `.vl` file and in no `$type` of a saved project. Steps 7.14 and 7.21 run. |

## Phase 1: dead code and leftovers

No `$type`, no VL, no namespace change.

| Step | Cx | Change | Tests |
|------|----|--------|-------|
| 1.1 | 1 | Remove `CMiX.UI/Converters/CurrentStepConverter.cs` and its line in `Themes/Tokens/Converters.axaml` | `ThemeTests`, `ThemeKeyTests` |
| 1.2 | 1 | Remove `CMiX.UI/Themes/Styles/Windows/Window.axaml`, its folder and its include in `CMiXTheme.axaml` | `ThemeTests` |
| 1.3 | 1 | Remove the unused keys `DefaultFontSize` (`Typography.axaml`), `DragScrollEdge` and `DragScrollStep` (`Geometry.axaml:213-215`) | `ThemeKeyTests`, `SizeLiteralTests` |
| 1.4 | 1 | Remove `EnumProviders.TexcoordSemantic`, `.CameraAxis`, `.FontStyle` | Build |
| 1.5 | 1 | Remove the empty folder `CMiX.Studio.Avalonia/Views/Messenger` and the commented XAML in `MaterialSettings.axaml:13` and `PanelMainTabs.axaml:108-119` | `StyleCopyTests` |
| 1.6 | 1 | Remove `SortableObservableCollection.SortDescending` and its test; remove the `#region`, the XML docs and the `// Constructors` line; one STE line per method | `SortableObservableCollectionTests` |
| 1.7 | 1 | Remove `Project/ProjectModelBuilder.cs`; `ProjectStateHash` and its callers cast directly | `ProjectStateHashTests`, `ProjectSnapshotTests` |
| 1.8 | 2 | Engine leftovers, after the owner says which: `CMiX_ENGINE.pc` untracked, `.vl/*.vl.dll` of 2023, the three template shaders, the user path in `CMiX_ENGINE.props` | Build of CMiX.Shaders |
| 1.9 | 1 | Add the SPDX header to the six Core root files, the 2 Console files and the 3 Gallery files | Build |

1.6

```csharp
// before
#region Sorting
/// <summary>
/// Sorts the items of the collection in ascending order according to a key.
/// </summary>
public void Sort<TKey>(Func<T, TKey> keySelector)
// after
// Sorts the items by the key, in ascending order.
public void Sort<TKey>(Func<T, TKey> keySelector)
```

1.7

```csharp
// before
var model = ProjectModelBuilder.Build(project);
// after
var model = (ProjectModel)project.ToModel();
```

## Phase 2: the tests

| Step | Cx | Change | Tests |
|------|----|--------|-------|
| 2.1 | 2 | `SourceTree.CSharpProjects` adds the three test projects. Fix what the scans then find, or list it in `Allowed` with a reason (the locator fixtures of `ViewModelToViewTemplateTests`) | `OneTypePerFileTests`, `SizeLiteralTests` |
| 2.2 | 1 | `TestNameTests.TestAttributeNames`: add `SkippableFactAttribute`, `SkippableTheoryAttribute`; remove `WindowsTheoryAttribute`. Fix the names it then finds | `TestNameTests` in the three projects |
| 2.3 | 2 | Split `CMiX.Core.Tests/SyncTestHelpers.cs` into one file per type in `Support/`; the static class becomes `SyncWaits`; CLAUDE.md names the new folder | `SyncPeerJoinTests`, `SyncPeerFollowerTests`, `CollectionSyncTests` |
| 2.4 | 1 | Own files for `RedisFixture`, `PrivateMemurai`, `WalkedValue`; `RecordingUndoCommand` once | `RedisSyncStoreIntegrationTests`, `UndoManagerTests`, `CompositeUndoCommandTests` |
| 2.5 | 2 | One `Support/` per test project: every `Fake*`, `Recording*`, `InMemory*`, `Throwing*`, builder and factory moves there; the Studio `Tree/Support` merges into `Support` | Build of the three test projects |
| 2.6 | 2 | One `TempFolder` (two factory methods, no `create` flag), linked into Core.Tests and Studio.Tests as `PointerInput` is | `TempFolder` users |
| 2.7 | 3 | One pointer helper: `PointerInput` gains what `Screen`, `PopupMouse` and `TreeDragMouse` add; the 20 nested `Screen` classes and the copies of `Middle()` and `Away()` call it; `TestWindow.Show<T>()` replaces the 40 private `Show<T>()` | the UI and Studio suites that changed, by file |
| 2.8 | 1 | One word for the nested setup type: `Scene` (10 of 18 use it) | the renamed files |
| 2.9 | 1 | Namespace = folder in `Studio.Tests/Tree/**` (69 files), `Tree/Support`, `ProjectTreeTestExtensions.cs`, `UI.Tests/Support/Tokens.cs` | Build |
| 2.10 | 1 | Rename the test files: `SidePanelTests` and `SidePanelBindingTests` into `PanelSide*Tests`, `MaskPanelColorTests` to `PanelMaskColorTests`, `DuplicateButtonTests` to `ButtonDuplicateTests`, Studio `ThemeColorsTests` to `ThemeSettingsColorsTests` | `TestNameTests` |
| 2.11 | 1 | Core.Tests gets `Sync/` and `Redis/`; the Studio root files group by subject (`Menus`, `Panels`, `Sync`, `Settings`) | Build |
| 2.12 | 1 | The five history comments of the tests become one STE line each | none |

2.1

```csharp
// before
private static readonly string[] CSharpProjects = { "CMiX.Studio.Avalonia", "CMiX.UI", "CMiX.Core" };
// after
private static readonly string[] CSharpProjects =
    { "CMiX.Studio.Avalonia", "CMiX.UI", "CMiX.Core", "CMiX.Studio.Avalonia.Tests", "CMiX.UI.Tests", "CMiX.Core.Tests" };
```

2.6

```csharp
// before
using var folder = new TempFolder("cmix-", create: true);
// after
using var folder = TempFolder.Create("cmix-");
using var folder = TempFolder.PathOnly("cmix-");
```

## Phase 3: CMiX.UI names and folders

No Core change. Every rename follows "How to rename": grep in `.cs`, `.axaml`, `.md`, whole words, one commit.

| Step | Cx | Change | Tests |
|------|----|--------|-------|
| 3.1 | 2 | Folders and namespaces that hide System types: `Controls/Path` to `Paths`, `String` to `Texts`, `Enum` to `Choices`, `Boolean` to `Toggles`, `Vector` to `Vectors`. Remove the three workarounds (`AppIcon.axaml.cs:15,95`, `SelectorCaptioned.cs:48`, `ComboBoxPath.axaml.cs:24`) | `ThemeTests`, `ComboBoxPathTests`, `CaptionContractTests`, `ComboBoxCaptionedSelectionTests` |
| 3.2 | 2 | `Buttons/` for `ButtonIcon`, `ButtonLook`, `ButtonSurface`, `ButtonCaptioned`, `ButtonMomentary`; `ButtonPopup` and `ToggleButtonCMiX` stay in `Toggles` | Build, `ButtonTests` |
| 3.3 | 2 | `Positioning/` holds `ControlPosition`, `CornerSide`, `PositionedControl`, `IPanelPositioned`, `ChildPositions`, `BorderPositioned`, `ControlPositionRules`, `StackPanelPositioned`, `DockPanelPositioned`, `GridPositioned` | `CornerRuleTests`, `CornerPixelTests`, `ControlPositionRulesTests` |
| 3.4 | 2 | `Values/` holds `IValueText`, `IValueClipboard`, `ValueText`, `IEditableValue`, `EditCycle`, `IValueDrag`, `InteractionHost`, `DragGesture`, `IDragTarget`, `ValueMenu`, `ControlTitle`, `NumberRemap` (folder `Mathematics` removed) | `ValueTextTests`, `EditCycleTests`, `DragGestureTests`, `ValueMenuCopyPasteTests` |
| 3.5 | 1 | `Icons/` holds `AppIcon`, `IconState`, `Themes/Icons.cs`, `ValueToIconKeyConverter`; `ComboBoxCMiX` to `Choices`, `ListBoxCMiX` to `Collection`; `Wheel` to the top level with `ScrollStep`; `IpAddressOnly`, `IpAddressRules` next to `TextBoxIP`; `LogicalPanelContent` and `ScreenOf` to `VisualTree`; `Interaction` becomes `Modes` | `AppIconTests`, `IconsTests`, `WheelStepRulesTests`, `ScrollStepTests` |
| 3.6 | 1 | `Pickers/` for `ListItemPicker`, `ListItemPickerBase`, `ListSearchableItemPicker`, `ListGroupedSearch`, `PickerGroup`, `PickerItem`, `PickerKeys`, `PickerPickedEventArgs`, `IPickerRows`; `Colors/` for `ColorMix`, `HoverRules`, `ColorSpace`, `Hsl`, `Hsv`, `Rgb` | `ListGroupedSearchTests`, `HoverRulesTests`, `ColorSpaceTests` |
| 3.7 | - | Dropped by D2. Rename by the job: `ToggleButtonCMiX` to `ToggleButtonValue`, `ComboBoxCMiX` to `ComboBoxWheel`, `ListBoxCMiX` to `ListBoxRows`, `SliderCMiX` to `SliderValue`; the keys `ListBoxItemCMiX`, `ComboBoxItemCMiX`, `TabItemCMiX`, `GridSplitterCMiX`, `SliderCMiXBrightness` follow. One commit per control | `ThemeKeyTests`, the tests of each control |
| 3.8 | 2 | `Vector2`, `Vector3`, `Integer2`, `AxisSelector3` become `EditorVector2`, `EditorVector3`, `EditorInteger2`, `SelectorAxis3` | `RepositoryBindingTests`, `EditorVectorTests` (new) |
| 3.9 | 2 | Item is not a kind: `ListItemIcon` to `RowIcon`, `ListItemPicker` to `ListPicker`, `ListItemPickerBase` to `ListPickerBase`, `ListSearchableItemPicker` to `ListPickerSearch`, `ListPanelItem` to `ListCard`, `PanelItem` to `Card` (the theme key `PanelItemComposable` becomes `CardComposable`) | `RowThemeTests`, `ListPickerTests`, `CardTests` |
| 3.10 | 2 | `ButtonPopup` becomes `ToggleButtonPopup`; the theme key of that name in `ToggleButton.axaml:152` becomes `ToggleButtonPopupSurface` (or the owner picks) | `ButtonPopupTests`, `ThemeKeyTests` |
| 3.11 | 2 | The UI `Ramp` becomes `RampEdit`; `EditorRamp.Stops` becomes `EditorRamp.Ramp`; `RampText` uses `RampEdit.MinimumCount` and drops its sort; `RampViewModel` loses two aliases | `RampTests`, `EditorRampTests`, `RampViewModelTests` |
| 3.12 | 2 | Converter names: `ColorToNoAlphaConverter` to `ColorToOpaqueBrushConverter`, `CountToVisibilityConverter` to `CountToBoolConverter`, `NullToVisibilityConverter` to `NullToBoolConverter` (CLAUDE.md example updated), `KeyGestureTextConverter` to `KeyGestureToTextConverter`, `TextNotBlankConverter` to `TextToNotBlankConverter` | `KeyGestureTextConverterTests` renamed, `ThemeKeyTests`, `RepositoryBindingTests` |
| 3.13 | 1 | `InteractionHost` to `ValueDragSource`, `ScrollViewerBehavior` to `ScrollOffsetKeep`, `ComboBoxList` to `ComboBoxListWidth`; `PopupFrame.PanelMinWidth` and `PopupSurface.SurfaceMinWidth` get one name | `ScrollViewerBehaviorTests` renamed, `ScrollStabilityTests` |
| 3.14 | 2 | `ColorState` and `ObservableColor`: PascalCase members (`Red`, `HsvSaturation`); one STE line on `ColorPickerBase`, `ColorSliderBehavior`, `IColorStateStorage`, `ObservableColor`, `ColorRoutedEventArgs` | `ColorPickerSlidersTests`, `ColorPickerWheelTests`, `ColorStateTests` |
| 3.15 | 1 | Theme keys kind first: `ExpanderDownHeader` to `ToggleButtonExpanderDown`, `ExpanderIndentedHeader`, `ExpanderItemHeader`, `ComboBoxToggle` to `ToggleButtonComboBox`, `ListBoxResizeBorder` to `BorderListBoxResize`, `SliderCMiXBrightnessThumb` to `ThumbSliderBrightness`, `MenuPanel` to `MenuBasePanel`; drop the `Default` suffix of `ContextMenuDefault`, `MenuDefault`, `MenuFlyoutPresenterDefault` | `ThemeKeyTests` |

3.1

```csharp
// before, AppIcon.axaml.cs
var path = new Avalonia.Controls.Shapes.Path();
// after
var path = new Path();
```

3.11

```csharp
// before, RampViewModel.cs
using CoreRamp = CMiX.Core.Colors.Ramp;
using UiRamp = CMiX.UI.Controls.ColorRamp.Ramp;
Editor = UiRamp.Default();
// after
using CMiX.Core.Colors;
using CMiX.UI.Controls.ColorRamp;
Editor = RampEdit.Default();
```

## Phase 4: CMiX.UI duplicates, state, long files, themes

| Step | Cx | Change | Tests |
|------|----|--------|-------|
| 4.1 | 2 | One hex converter: `HexToColorConverter` stays, `ColorToHexConverter` is removed, `HexToBrushConverter.ConvertBack` uses `ValueText.Format` | `HexToColorConverterTests` (new, with the "White" case) |
| 4.2 | 2 | Six token reads by hand call `ThemeResource`: `ListBoxEditable.axaml.cs:48-51`, `ListBoxCMiX.cs:54-60`, `ListBoxReorder.cs:341`, `ContextMenuTitled.cs:102`, `PopupTitle.cs:30`, `PopupFrame.cs:22` | `ListBoxEditableTests`, `ContextMenuTitledTests`, `PopupMoveTests` |
| 4.3 | 2 | One row height function: `ListBoxEditable` uses `ListBoxCMiX.MinItemCount` | `ListBoxEditableTests`, `ListBoxCMiXTests` |
| 4.4 | 3 | Static popup state into one object per `TopLevel`: `PopupMove` (8 fields), `PopupPressDrag` (9), `OutsideClick` (2), `InteractionHost` (1). One attached `PopupInput` on the TopLevel; the static classes keep only `Install()` | `PopupMoveTests`, `PressReleaseTests`, `OutsideClickTests`, `PopupWiringGuardTests` |
| 4.5 | 3 | `PopupAnchoring.cs` (690): attached properties to `PopupAnchoringOptions`, publishing to `PopupDecorations`; `Use(control, anchoring = null)` becomes `Use(control)` and `UseWith(control, anchoring)` | `PopupAnchoringTests`, `PopupWiringGuardTests` |
| 4.6 | 4 | `PanelAreas.cs` (1021): the split grid builder to `AreaSplitGrid`, the split mode into `AreaSplitMode`, the menu into `AreaOptionsMenu`. Waits for the commit of the session that changes these files now | `PanelAreasTests`, `AreaSplitModeTests`, `AreaOptionsMenuTests` |
| 4.7 | 3 | `ListGroupedSearch.axaml.cs` (479): the row building to `ListGroupedSearchRows`, the keys into `PickerKeys` | `ListGroupedSearchTests` |
| 4.8 | 2 | `ObservableColor` binds 0 to 1; the `DoubleRemapConverter` remaps of 255 and 100 in `ColorPickerSliders.axaml` and `ColorPickerFull.axaml` go | `ColorPickerTests` |
| 4.9 | 2 | Done in docs/plans/toggle-button-popup-plan.md. One Toggle + Popup + DropdownFrame: `SelectorColor.axaml`, `Ramp.axaml`, Studio `ListPrefabSlot.axaml` and `PanelTempo.axaml` use `ToggleButtonPopup` | `SelectorColorPopupTests`, `ListPrefabSlotSwapToggleTests`, `PanelTempoSettingsPopupTests`, `StyleCopyTests` |
| 4.10 | 2 | `Integer2.axaml` and `Vector2.axaml` bind one way (`X.Value`), `Vector3` the same | `RepositoryBindingTests`, `EditorVectorTests` (new) |
| 4.11 | 2 | `Themes/Styles` and `Themes/ControlThemes` (selector styles apart from control themes); `Styles/Menu/Popup*.axaml` and `DropdownFrame.axaml` into `ControlThemes/Popups/`; `Sliders/ColorPickerWheel.axaml` becomes `ColorPicker.axaml` with an `{x:Type}` key and `ColorPickerFull.axaml:18` loses its `Theme` set by hand; `Slider.axaml` back to the root | `ThemeTests`, `ThemeKeyTests`, `ColorPickerTests` |
| 4.12 | 2 | One file per control, named for it: `Ramp.axaml` to `EditorRamp.axaml`, `Tab.axaml` to `TabControl.axaml`, `Row.axaml` to `RowItem.axaml`, `KeyCap.axaml` to `ContentControlKeyCap.axaml`, `PanelItem.axaml` to `Card.axaml`, `PanelAreas.axaml` to `GridSplitterEdge.axaml` (prefix `ui:`), `ToggleButtonColor` out of `Button.axaml`, `CheckMark` out of `ToggleButton.axaml`, the Popup style out of `StackPanelPositioned.axaml`, the MenuItem and ToggleButton selectors out of `TextBlock.axaml` | `ThemeTests`, `StyleCopyTests` |
| 4.13 | 1 | Tokens: font sizes to `Typography.axaml`, every `Opacity*` to `Opacity.axaml` with one order (`OpacityTreeDim`), `Tokens/Converters.axaml` to `Themes/Converters.axaml`; converters reached one way (resource key); the local key of `TextNotBlankConverter` in `TextBoxEditable.axaml:10` goes | `ThemeKeyTests`, `SizeLiteralTests` |
| 4.14 | 2 | `PopupFrame`, `PopupSurface`, `PopupCard`, `DropdownFrame`: one STE line each that says the one job; `PopupFrame` merges into `PopupSurface` if the lines say the same | `PopupThemeGuardTests`, `CornerPixelTests` |
| 4.15 | 2 | `internal` for the types used only inside CMiX.UI, family by family (Popups, Areas, Pickers, Colors, Ramp, Values, Parts, Wheel, Drag, Modes, Scroll, Themes, Converters). Build after each family | Build, the three suites of the family |
| 4.16 | 1 | Boolean flags and optional parameters: `ValueMenu.Create(owner)` and `CreateWithResetAll(owner)`, `EditCycle.FindNext` and `FindPrevious`, `OutsideClick.Counts` split, `WindowPress.cs:31`, `ContextMenuGuard.Install` split, `ValueMenu.Follow` split | `ValueMenuCopyPasteTests`, `EditCycleTests`, `ContextMenuTitledTests` |
| 4.17 | 1 | Tokens for `PlacementRequest` (`Gap`, `Margin`, `TipInset`), `ToolTipDefaults` 8 px, `AddPanel.cs:124` 200, `ModifierManager.axaml.cs` 64 | `SizeLiteralTests`, `PopupPlacementTests` |
| 4.18 | 1 | The comments of the UI audit, section 2.7: one STE line each; check that the comment of `Popups/TogglePopup.cs` names the type | none |

4.1

```csharp
// before, HexToBrushConverter.ConvertBack
return brush.Color.ToString();
// after
return ValueText.Format(brush.Color);
```

4.4

```csharp
// before, PopupMove
private static IPointer? pointer;
private static Control? title;
// after
private sealed class Move { public IPointer? Pointer; public Control? Title; ... }
private static Move Of(TopLevel top) => top.GetValue(MoveProperty) ?? Start(top);
```

4.16

```csharp
// before
public static ContextMenu Create(Control owner, bool withResetAll = false)
// after
public static ContextMenu Create(Control owner)
public static ContextMenu CreateWithResetAll(Control owner)
```

## Phase 5: the Studio folders

Views keep the namespace `CMiX.Studio.Avalonia.Views` or an excluded child. Every other folder has the namespace of
its path.

| Step | Cx | Change | Tests |
|------|----|--------|-------|
| 5.1 | 1 | CLAUDE.md names `Dialogs` in `ExcludedNamespaces` | none |
| 5.2 | 3 | The support controls in the root `Views` namespace move to an excluded child namespace: `Panels` (PanelInspector, PanelSide, PanelMainTabs, PanelSync, PanelTempo, PanelProjectTree, PanelBeat, PanelBeatPhase, PanelClockSourceSettings, PanelAddEntity, PanelFilter), `Controls` (BadgeSyncStatus, RowTree, TogglesRow, TogglesTextStyle, ToolbarProjectTree, BadgesKindCount, TextBoxSearchTree, FrameTreeCard, FrameTreeOutline, FrameMeshShape, SectionEntityModifiers, SectionEntityTexture, TextureSlot, SelectedTexture, TextureResolution, PlayerTransport, ScaleOffset, UVTransform, ComboBoxAssetPath, ToggleButtonListHide), `Windows` (MainWindow); the `Mesh*`, `Light*`, `TabLayer*`, `*Composable`, `SettingsComposition`, `ModelEntity`, `Text3D` get the name of their model or move to `Controls`. One commit per folder | `ViewModelToViewTemplateTests`, `RepositoryBindingTests`, `CommandBindingTests` |
| 5.3 | 1 | `Views/Modulators` for the modulator views; `Views/Modulation` keeps the support controls | `ViewModelToViewTemplateTests` |
| 5.4 | 2 | `Beat/` merges into `Tempo/` and `Views/Beat` into `Views/Tempo`; `PanelBeat` goes to `Views/Modulation`; `Easing` and `Quantize` go with the other views of `Core.Animations` | `BeatAnimationsTests`, `MasterBeatTempoTests`, `PanelTempoTests` |
| 5.5 | 3 | A root folder `Tree/` for the rules, layout math and drag snapshots of `ViewModels/Tree/**` (`Drop`, `Move`, `Layout`, `Rows`, `Add`, `Nodes` apart from `TreeNode`); `ViewModels` keeps `ProjectTree` and `TreeNode`. Namespace `CMiX.Studio.Avalonia.Tree.*` | the Tree test folder |
| 5.6 | 2 | One `Tree/Drag/` folder: `DragLook`, `TreeDragLook`, `TreeDragState`, `TreeDrag`, `TreeLight`, `TreeRowLight`; the pairs with two names become one (`TreeDragLook` holds what `DragLook` held) | `TreeDragTests`, `TreeRowDragTests`, `PanelTreeRowsDragTests` |
| 5.7 | 2 | `Add/` for `AddableTypes`, `AddEntry`, `TreeAdd`, `TreeAddCatalogue`, `TreeAddGroup`, `TreeAddIds`, `AddPanel`, `AddMenuRow`, `ModifierEntry`, `PanelAddTypes`; `Kinds/` for `TreeCategory`, `TreeCategories`, `TreeIcons`, `TreeKind`, `TreeKinds`, `CategoryPalette`, `CategoryTone`, `ToneRole`, `TreeKindColors`, `CategoryToneConverter`, `TreeKindBrushConverter`, `KindIconBrushConverter`, `TreeRowBrush`, `ItemIconKeyConverter` | `ProjectTreeAddsTests`, `ProjectTreeAddGroupsTests`, `CategoryPaletteTests`, `CategoryToneConverterTests`, `ThemeRoleTests` |
| 5.8 | 2 | `Settings/Theme/` holds the eight `Theme*` files; `Themes/` keeps `Generic.axaml`, `Styles`, `StudioIcons`; `StudioConverters.axaml` becomes `Converters.axaml` at the project root of the theme; the three ControlThemes of `SectionEntityModifiers`, `SectionEntityTexture`, `FrameMeshShape` move next to their class | `ThemeSettingsTests`, `ThemeTests` |
| 5.9 | - | Dropped by D7. The Studio tokens leave CMiX.UI: `Tree*`, `Category*`, `Modulator`, `Badge*` from `Colors.axaml`, `Brushes.axaml`, `Geometry.axaml` into `Studio/Themes/Tokens.axaml` | `ThemeKeyTests`, `ThemeColorsTests`, `SizeLiteralTests` |
| 5.10 | 2 | One `FileDrop/` folder: `PathDropRules`, `TreeFileDropRules`, the behaviours of `Views/FileDrop`, `TreeFileDropInput` | `PathDropRulesTests`, `TreeFileDropTests` |
| 5.11 | 1 | `Dialogs/` holds `EmptyViewLocator`, `MainWindowDialogManager`, `MainWindowOwner`, `DialogMessage` and its options; `Prompts/` holds `IUnsavedChangesPrompt`, `UnsavedChangesPrompt`, `UnsavedChangesChoice`; `Notices` keeps the notices | `UnsavedChangesPromptTests`, `MainWindowOwnerTests` |
| 5.12 | 2 | `Adapters/` holds the Core to CMiX.UI adapters: `StrokeUndoScope`, `ManagerReorder`, `RampViewModel` (renamed `RampEditSync`, D3), `ValueDragOfEditor` (out of `App.axaml.cs`); `EnumProviders` becomes `Views/EnumValues` | `RampViewModelTests` renamed, `ManagerReorderTests` |
| 5.13 | 2 | `Views/Component` becomes `Views/Compositing` (Composable, Composition, Layer), `Views/Entities` (Entities, Material); `Views/Panels` becomes `Views/Areas` and takes `TabComposition`, `TabEntities`, `TabLayers`, `TabSettings`; `Views/Texturing/Filter` and `Source` become `Filters` and `Sources` | `ViewModelToViewTemplateTests` |
| 5.14 | 1 | `Views/Managers` splits: `Views/Lists` (ListPrefabSlot, ListRepository, TabRepository, EditorPrefabSlot, PrefabListItemTemplates, ToggleButtonListHide, SelectorPrefab from `Views/Controls`), `Views/Menus` takes `PrefabRowMenu`, `RowMenuAdd`, `RowMenuKind`, `AddMenuRow`; `PanelOutputMappings` and `PanelRedisAddresses` go to `Views/Settings` with `SettingsShortcut` and `SettingsSync`. `ExcludedNamespaces` adds `Lists`, `Settings`, `Panels`, `Areas` and drops `Managers` | `ViewModelToViewTemplateTests`, `PrefabRowMenuTests` |
| 5.15 | 1 | `Views/Keyboard` for `KeyBindingTextGuard`, `PanelFocusCycle`; `WindowDock`, `WindowDockPlace` into `Views/Windows`; `ModulatorHoverBehavior` into `Views/Modulation` | Build |
| 5.16 | 1 | The two Tree READMEs move into `docs/DEVELOPMENT.md`, section "The project tree" | none |

5.2

```csharp
// before, PanelSide.axaml.cs
namespace CMiX.Studio.Avalonia.Views
// after
namespace CMiX.Studio.Avalonia.Views.Panels
```

## Phase 6: the Studio code behind and names

| Step | Cx | Change | Tests |
|------|----|--------|-------|
| 6.1 | 3 | No service through `MainViewModel`: `PrefabFileDropBehavior` gets `PathDropRules`, `AssetDropBehavior` gets `MessageNotice`, `PrefabRowMenu` gets `ShortcutMap` by one attached property `StudioServices.Of(control)` set once on the window, or by constructor | `AssetDropBehaviorTests`, `PrefabRowMenuTests`, `TreeFileDropTests` |
| 6.2 | 3 | `MainViewModel` loses `PanelFocusCycle` (a view type), the public `Guid ID`, the setters of `AssetManager` and `ToolbarWindow`; the window owns the focus cycle | `MainViewModelTests`, `PanelFocusCycleTests` |
| 6.3 | 3 | `CrashSave` in `Session` replaces the two static fields, `HandleUnhandledException` and `EmergencySave` of `App.axaml.cs`; `StudioStartup` next to `AddCMiXStudio` holds the start sequence (settings, credentials, `StartAsStudio`, theme roles, `BeatAnimations`, window, `ActivateAll`, `MarkSaved`); `CMiX.UI` gets one `GlobalInput.Install()` for the four handlers | `StudioStartupTests` (new), `CrashSaveTests` (new) |
| 6.4 | 2 | `PanelAddTypes.axaml.cs`: an `ItemsControl` over `ModifierEntry` in XAML replaces the 94 lines of C# | `PanelAddTypesTests`, `SizeLiteralTests` |
| 6.5 | 2 | `ButtonModulatorAssign`: a `ModulatorAssignRows` class owns the rows; the view binds | `ButtonModulatorAssignTests` |
| 6.6 | 2 | `SettingsSync.axaml.cs` binds `IsConnectionOpen`; `MainWindow.axaml.cs` calls `WindowCloseRules`; `ToolbarWindowViewModel` becomes `WindowCommands` in `Views/Windows`; `TogglesTextStyle` binds through `TextStyleRules` | `SettingsSyncTests`, `UnsavedChangesPromptTests`, `TogglesTextStyleTests`, `MainWindowCloseTests` (new) |
| 6.7 | 2 | D3: the seven lose the suffix. Candidates, the owner confirms each: `MainViewModel` to `Studio` or `Main`; `MainMenuViewModel` to `MainMenu`; `ProjectFileViewModel` to `ProjectFile`; `SettingsShortcutViewModel` to `ShortcutTable` and `SettingsSyncViewModel` to `SyncSetup` (not `...Settings`: that word is the shape of a file); `ToolbarWindowViewModel` is `WindowCommands` (6.6); `RampViewModel` is `RampEditSync` (5.12). The folder `ViewModels` keeps its name: it names the job, the classes a view binds | `CommandBindingTests`, the tests of each |
| 6.8 | 2 | Names kind first: `ModifierManager` to `ListCardModifier`; `MeshBox` to `SettingsMeshBox` and the six others; `LightAmbient` to `SettingsLightAmbient` and the three others; `Text3D` to `Text3DSettings` (the locator then finds it); `TreeNodeHost` to `ITreeNodeOwner`; `PrefabFileDropBehavior.Service` to `Rules`; `ServiceCollectionExtensions` to `StudioServiceCollectionExtensions` | `ViewModelToViewTemplateTests`, `RepositoryBindingTests` |
| 6.9 | 2 | `DialogMessage` and `MessageDialogOptions`, `MessageDialogButton`, `MessageDialogResult`: one order, `DialogMessage*` | `DialogMessageTests` |
| 6.10 | 2 | `TreeNode.cs` (469) splits by job: `TreeNodeChildren` (sync with the manager items), `TreeNodeLook` (drag, search, cursor, fade), `TreeNodeVisibility` (hidden, solo); rename stays | `TreeNodeTests` |
| 6.11 | 1 | `ProjectTree` partials: `Select`, `SelectByClick`, `SelectChain`, `SelectionOrigin` into `.Selection`; `.Requests` into `.Commands`; `.Cursor` keeps the cursor | `ProjectTreeSelectionTests`, `TreeKeyCommandsTests` |
| 6.12 | 2 | Five shells with the same styled properties (`SelectorPrefab`, `ListPrefabSlot`, `ListRepository`, `TabRepository`, `EditorPrefabSlot`, `ListCardModifier`, `ListCardComposable`): one base `ListShell` with `AddContent`, `ItemsSource`, `RowMenu`, `Caption`, `IconBrush` | the tests of the seven |
| 6.13 | 1 | Optional parameters: `TreeNode(group = null)`, `PrefabRowMenu.AttachTo(nameBox = null)`, `AddMenuRow(Primary = true)`, `TreeAdd(...)`, `DropSlot(IsStart = false)`, `CategoryPalette.For(depth = 0)`: named methods or required values | the tests of each |
| 6.14 | 1 | `TextStyleRules` and `PathDropRules` move to CMiX.Core (`Texturing/Sources`, `Assets`) | `TextStyleRulesTests`, `PathDropRulesTests` |
| 6.15 | 1 | The comments of the Studio audit, section 3.7; the JSON examples of `StudioSettings.cs` and `ThemeSettings.cs` into `docs/DEVELOPMENT.md` | none |
| 6.16 | 1 | D1: the public nested types of the Studio move out: `TreeRowPressRule.Keys` and `Action` become `TreeRowPressKeys` and `TreeRowPressAction`, `TreeDroppedRows.Dropping` becomes `TreeDropping` | `TreePickTests`, `TreeRowDragDropTests`, `OneTypePerFileTests` |
| 6.17 | 1 | The two members that exist only for tests and read the visual tree, `TextBoxSearchTree.Clear` (walks the descendants) and `TreeTooltips.cs:45`, move into the tests | `TextBoxSearchTreeTests`, `TreeTooltipsTests` |

6.1

```csharp
// before, PrefabRowMenu.cs:112
var map = (TopLevel.GetTopLevel(control)?.DataContext as MainViewModel)?.ShortcutMap;
// after
var map = StudioServices.Of(control).ShortcutMap;
```

## Phase 7: CMiX.Core without a namespace change

Every step keeps every namespace and every `$type`. A file may move to a folder that matches the namespace it
already has.

| Step | Cx | Change | Tests |
|------|----|--------|-------|
| 7.1 | 1 | `Persistence/` holds `ProjectSerializer.cs` (namespace unchanged, already `Persistence`), `ProjectStateHash.cs`; `Serialization/` holds the three Json converters (namespace unchanged, already `Serialization`) | `ProjectFileTests`, `ProjectStateHashTests`, `ModulatableValueUpgradeJsonConverterTests` |
| 7.2 | 2 | `ControlExtensions` goes: `LoadManager` becomes `PrefabManager.LoadFrom(model)`; `DisposeAll` is inlined (25 `using static` lines removed) | `CollectionManagerTests`, `ProjectFileTests` |
| 7.3 | 3 | `SplitModifier : Modifier` (or `IModifier` when it has no modulators), with `[ModifierPanel]` kept; `UpdateOrderProcessor`, `ControlFactory:175` and the tree categories then see it | `ModifierTests` (add the Split case), `UpdateOrderProcessorTests`, `TreeCategoryTests`, `ProjectFileCompatibilityTests` |
| 7.4 | 2 | One `DepthScope` struct replaces `SuppressionScope`, `BlockScope`, `ApplyScope`, `CaptureScope`, `SuspendScope` | `UndoManagerTests`, `ControlMessengerTests`, `GenericValueSyncTests` |
| 7.5 | 2 | `ControlFactory.StringHelper` becomes the top level `TypeDisplayName`; `IPrefab.DisplayName` calls it (one regex) | `PrefabServiceTests`, `AddableTypesTests` |
| 7.6 | 2 | `BeatHelper` goes: `MasterBeat.BpmOf(period)` and `PeriodOf(bpm)`; the `BPM` setter calls them | `MasterBeatTests` |
| 7.7 | 2 | One `FileAsset` with an `AssetKind` replaces `Geometry`, `ImageAsset`, `Video`; `FolderAsset` replaces `ImageSequence`. `AssetKind` stays. `IAsset.FileExist` becomes `FileExists` | `AssetTests`, `AssetListProcessorTests` |
| 7.8 | 2 | The list verbs: `IItemList.InsertItem`, `RemoveItem`, `AddItemFromModel`, `ClearItems`, `ReleaseItem`; `CollectionManager.ClearAll` becomes `ClearItems`. `ControlRepository.AddControl` and `RemoveControl` stay: the patch calls them | `CollectionSyncTests`, `CollectionManagerTests`, `ItemListUndoCommandTests`, `ControlRepositoryTests`, `ControlRepositoryVlMembersTests` |
| 7.9 | 1 | `Id` becomes `ID` in `VisibilityComponent.ControlId`, `PeerId`, `SnapshotId`. `CompositionIds`, `SelectedCompositionId` and `ProjectId` stay: the patch calls them | `RenderListProcessorTests`, `SyncPeerSendTests` |
| 7.10 | 1 | `OutgoingQueue.Open()` and `Close()` replace `SetOpen(bool)`; `SyncRun.AsWriter()` and `AsReader()` replace the `autoJoin` flag; `BeatSteps` with `DefaultStepCount` as a constant. `EngineHost.Start(options, readBatch = 256)` stays: the patch calls it | `SyncPeerSendTests`, `SyncRunTests`, `EngineHostTests` |
| 7.11 | 1 | Seven model classes become records: `FloatRangeModel`, `Integer2Model`, `Integer3Model`, `Vector2Model`, `Vector3Model`, `CameraSettingsModel`, `Transform2DModel` | `ControlRoundTripTests`, `ProjectFileCompatibilityTests` |
| 7.12 | 1 | `partial` only where a generator needs it (about 56 controls) | Build |
| 7.13 | 1 | `RedisModulatorBase<T>` into `RedisModulatorBaseOfT.cs`; `PrefabManagerBase` merges into `PrefabManager` (`SelectorPrefab` uses `PrefabManager`) | `OneTypePerFileTests`, `CollectionManagerTests`, `SelectorPrefabLookTests`, `SelectorPrefabSelectionTests` |
| 7.14 | 1 | D11: `VisibilityComponent` into `Processors/`; `EntityType` into `Modulation/Modifiers/Layer/`; `SortableObservableCollection` into `Assets/`; `IItemList` into `Prefabs/Managers/`. The namespace follows the folder. `Blend.cs` stays: the patch references it | Build, `ItemListUndoCommandTests`, `CollectionSyncTests` |
| 7.15 | 3 | `SyncPeer.Panel.cs`: the `[ObservableProperty]` UI state into `SyncPeerState`; the options into `SyncPeer.Options.cs` | `SyncPeerStartCheckTests`, `SyncPeerJoinTests`, `SettingsSyncTests` |
| 7.16 | 3 | `RedisSyncStore.cs` (499): `RedisConnection` (connect, reconnect, dispose) apart from the store commands | `RedisSyncStoreIntegrationTests`, `SyncStoreContractTests`, `SyncPeerRecoveryTests` |
| 7.17 | - | Dropped: the patch has three `ModulatableInteger3` nodes, and a new base class changes their pins. `ModulatableInteger3` gets the shape of `ModulatableVector3` (an `IControl` with a model) | `ModifierTests`, `ControlRoundTripTests`, `ProjectFileCompatibilityTests` |
| 7.18 | 1 | Dead ids: `ManagerIDs.Project`, `TextureManager`, `EntityManager`, `CameraManager`, `LightManager`, `BeatManager`, after the owner checks the patch | `ProjectFileTests`, `ProjectFileCompatibilityTests` |
| 7.19 | 1 | The comments of the Core audit, sections 1.7; the two spaced hyphens | none |
| 7.20 | 2 | `Compositing/Color` becomes `ColorSwatch`; `ColorModel` keeps its name, so no `$type` changes. First check the patch for a `Color` node of Core | `ControlRoundTripTests`, `ProjectFileCompatibilityTests` |
| 7.21 | 1 | D11: `IMessageManager` becomes `IListMessage`, `MessageCollectionManagerHandler` becomes `ListMessageApplier`; both move to `Networking/Messages/` | `CollectionSyncTests`, `SyncPeerFollowerTests` |
| 7.22 | 1 | `IControlModelJsonConverter` becomes `ControlModelJsonConverter`; CLAUDE.md names the new name | `ModulatableValueUpgradeJsonConverterTests`, `ProjectFileTests` |

7.2

```csharp
// before
using static CMiX.Core.ControlExtensions;
LoadManager(Textures, model.Textures);
// after
Textures.LoadFrom(model.Textures);
```

7.3

```csharp
// before
public partial class SplitModifier : ObservableObject, IPrefab
// after
public partial class SplitModifier : ObservableObject, IModifier, IPrefab
```

7.4

```csharp
// before, UndoManager
public readonly struct CaptureScope : IDisposable { ... }
// after
public DepthScope Capture() => new(ref captureDepth);
```

7.10

```csharp
// before
queue.SetOpen(true);
// after
queue.Open();
```

## Phase 8: CMiX.Core namespaces and the patch (dropped by D8, kept for the record)

The owner decided on 2026-12-04: no Core namespace change, the engine must not break. 8.9 moved to 7.22. 8.10 merged into 9.9. Every other step is dropped. The table stays for a later decision.

Every step here changes a namespace that the patch, a `$type` or both reference. The owner edits
`CMiX_ENGINE.Definitions.vl` after each batch and tests live. Each `...Model` gets a `LegacyTypeNames` line.
`ProjectFileCompatibilityTests` runs after each step.

Options for D8:

| Option | Pro | Con |
|--------|-----|-----|
| A. One batch: every move below in one session, one patch edit, one live test | one red-node pass in vvvv | one big commit series; a mistake is hard to find |
| B. One step per folder, a patch edit per step | small commits, easy to find a fault | six live tests by the owner |
| C. Keep the namespaces, move no Core folder | no patch edit, no `LegacyTypeNames` | folder and namespace differ for ever; `BaseControls` and `Networking` stay |

Default: B, in the order below. The largest first, while the owner is in vvvv anyway.

| Step | Cx | Change | Patch refs | Tests |
|------|----|--------|-----------|-------|
| 8.1 | - | `Networking/` becomes `Sync/` with `Redis/` and `Messages/`; `ValueSync` and `ValueSyncFactory` go to `Values/` (8.2). `Prefabs/Messages/*` join `Sync/Messages/`. `IMessageManager` becomes `IListMessage`, `MessageCollectionManagerHandler` becomes `ListMessageApplier` | `SyncPeer` 6, `SyncOptions` 1 (parent) | the Sync and Redis tests |
| 8.2 | - | `BaseControls/` becomes `Values/`; `IValueSync`, `IDraggable`, `IValueDrag`, `ValueSync` join it; `AssetSelector` to `Assets/`; `CMiXButton` becomes `Button` with `ButtonModel` (no `$type` change: `ButtonModel` keeps its name) | `GenericValue` 160, `Integer2` 4, `DirectionXYZ` | `GenericValueTests`, `ControlRoundTripTests`, `ProjectFileCompatibilityTests` |
| 8.3 | - | `Animations/` becomes `Beat/`; `RedisAddress`, `RedisAddressModel`, `RedisAddressRegistry` go to `Sync/Redis/` | `Easing` 4, `MasterBeat` | `MasterBeatTests`, `RedisAddressTests` |
| 8.4 | - | `Prefabs/` keeps `IPrefab`, `IPrefabModel`, `PrefabService`, `PrefabServiceModel`; `Controls/` holds `ControlRepository`, `ControlFactory`, `ControlCloner`, `FilteredControls`, `CollectionTracker`, `OwnedControl`, `ControlRegistry`, `ReceivableControl`; `Lists/` holds `PrefabManager`, `CollectionManager`, `ManagerData`, `ListRules`, `MoveResult`, `IItemList`, `CollectionSync`, `ItemListFactory`, `IManagerReorder`, `ManagerReorderFactory`, `SoloRules`, `UniqueNameRules` | `Prefabs` 6, `PrefabManager` 3, `ManagerData` 3, `ControlRepository` | `CollectionManagerTests`, `ManagerDataTests`, `CollectionSyncTests`, `ControlRepositoryVlMembersTests` |
| 8.5 | - | One `Modifiers/` tree: `Modifier`, `IModifier`, `IModifierModel`, `IModifiable`, `ModifierMode`, `ModifierModeSelector`, the three attributes, and `Camera/`, `Color/` (with `ColorPaletteModifier`), `Compositing/`, `Entity/` (`BillboardModifier`, `TransformSRTModifier`, `ISpreadableModifier`, `ISpreadableModifier3`), `Layer/` (with `EntityType`), `Text/` (with `SplitModifier`, `SplitType`), `Transform/`. 21 `$type` changes. `ICameraModifier` removed when the owner confirms | `Modifiers` 11, `IModifiable` 5, `TransformSRTModifier` 9, `ColorModifier` 5, `TexCoordModifier` 4, `ScaleModifier` 4, `CircularSpreadModifier` 4, `RotationModifier` 3, `TranslateModifier` 3, `TargetModifier` 3 | every modifier test, `ProjectFileCompatibilityTests` |
| 8.6 | - | `Entities/` holds `Entity`, `TextEntity`, `FullscreenQuad`, `IModelEntity`, `LightEntity`, `Mesh`, `MeshModel`, `MeshType`, `Material`, `MaterialSettings` and their models and enums; `Compositing/` keeps `Composition`, `Layer`, `CompositingSettings`, `MaskSettings`, `IComposable`, `ResamplingMethod`; `Color` becomes `Colors/ColorSwatch`; `Project`, `ProjectModel` get the namespace `CMiX.Core.Project` | `Compositing` 10, `TextEntity` 10, `Entity` 5, `Mesh` 24, `MaterialSettings` 8, `Text3DSettings` 6, `LightEntity` 3, `Project` 3 | `ProjectFileTests`, `ProjectSnapshotTests`, `ControlRoundTripTests`, `ProjectFileCompatibilityTests` |
| 8.7 | - | One `Text/` folder: `TextAnchor`, `TextHorizontalAlignment`, `Text3DSettings`, `Text3DHorizontalAlignment`, `ParagraphAlignment`, `TextStyle`; the two alignment enums with the same members merge when the owner says so | `Text3DSettings` 6, `TextStyle` | `ControlRoundTripTests`, `EnumFileValuesTests` |
| 8.8 | - | `Texturing/Mask/` and `Texturing/Sampling/` get the namespace of their folder; `Ids/` holds `ManagerIDs`, `OutputMappingSlotFieldIds`, `DerivedId` (`ManagerIDs` keeps its name; the owner picks a new one later) | `MaskTexture` 7, `ManagerIDs` | `MaskTextureViewTests`, `ControlRoundTripTests` |
| 8.9 | - | `IControlModelJsonConverter` becomes `ControlModelJsonConverter` (CLAUDE.md updated); `Compositing/Color` done in 8.6; `TexcoordSemantic` casing when the owner says so | none | `ModulatableValueUpgradeJsonConverterTests`, `ProjectFileTests` |
| 8.10 | - | `ARCHITECTURE.md` section 4 and `docs/DEVELOPMENT.md` name the new folders | none | none |

8.5

```json
// before, in a .cmix file
"$type": "CMiX.Core.Modulation.Modifiers.ScaleModifierModel"
// after
"$type": "CMiX.Core.Modifiers.Transform.ScaleModifierModel"
// and in IControlModelJsonConverter
["CMiX.Core.Modulation.Modifiers.ScaleModifierModel"] = "CMiX.Core.Modifiers.Transform.ScaleModifierModel",
```

## Phase 9: the engine C# and the documents

| Step | Cx | Change | Tests |
|------|----|--------|-------|
| 9.1 | 1 | `TimestampedChannelSync .cs` loses its space (the type name stays, the patch sees no change). `InterfaceNameByPrefix.cs` loses its doubled usings; its doubled namespace stays until the owner tests it live. `SyncMode.cs` stays: the patch uses `Main.SyncMode` | Build of CMiX_ENGINEUtils |
| 9.2 | 2 | CMiX_ENGINEUtils: no `GenerateDocumentationFile`, one STE line per type, peers called peers; one `NuGet.config` in `CMiX.Engine/csharp`; the csproj of CMiX.Shaders at its folder root; both projects in `CMiX.sln` | Build |
| 9.3 | - | Dropped: the patch names `CMiX_ENGINEUtils` 43 times. `CMiX_ENGINEUtils` becomes `CMiX.Engine.Nodes` in a later plan, with a live test |
| 9.4 | 2 | D5: remove `gradient-editor-plan.md`, `gradient-editor-research.md`, `threshold-filter-plan.md`, `keyboard-tree.md`, `docs/tree-port-plan.md`, `prototypes/TreeDrag/`, the two colour audits of `docs/ui-kit`, `texturefx-uber-plan-prompt.md`; fold `texturefx-uber-shaders.md` into `texturefx-uber-plan.md`; fix every link in the same commit | none |
| 9.5 | 2 | `README.md` keeps the intro, requirements, build, license and credits; Distribution, Project files, Areas, Corners, Project tree, Shortcuts, Redis addresses, FFT, Hidden types, Design research move to `docs/DEVELOPMENT.md` | none |
| 9.6 | - | Dropped by D6. The vocabulary and the layer rules of `ARCHITECTURE.md` move to `docs/DEVELOPMENT.md`; Part 2 and the survey are removed; CLAUDE.md points to the new section | none |
| 9.7 | 1 | `Tiled-Rendering-Documentation.md` into `docs/tiled-rendering.md`; the four mentions fixed; the orphan sentence of `DEVELOPMENT.md:988-990` removed; `docs/theme-roles.md` merged into the theme section | none |
| 9.8 | 1 | `CMiX.Shaders/README.md` and the TextureFX README: the package paths get their package name as prefix; `DEVELOPMENT.md` "Repo layout" lists Gallery, Shaders, the engine nodes, `build`, `choco` | none |
| 9.9 | 1 | CLAUDE.md: the nested type rule (D1), the constructor rule (D4), the test support folders, `Dialogs`, the renamed converter example, the renamed `SyncTestHelpers`, the allowed documentation files (the TextureFX README, the Redis test README); `docs/DEVELOPMENT.md` names the new folders of CMiX.UI and the Studio | none |

## Phase 10: the end of the plan

| Step | Cx | Change |
|------|----|--------|
| 10.1 | 5 | The three suites once. `ProjectFileCompatibilityTests` with `CMIX_SAMPLE_PROJECTS` set. `SizeLiteralTests`, `ColorLiteralTests`, `OneTypePerFileTests`, `StyleCopyTests`, `ThemeKeyTests`. |
| 10.2 | 5 | The owner opens the Studio, the engine and the patch. Things to look at: the add menu shows Split under the text modifiers; a saved project opens; the inspector cards, the tree and the popups look as before; the sync panel connects. |
| 10.3 | 1 | Remove `organisation-audit.md` and this plan (memory rule: finished plans are removed). |

## Open questions that are not in this plan

- D9, the derived field ids: a change of saved files.
- ARCHITECTURE.md and DEVELOPMENT.md: a review with the owner, in its own session (D6).
- The colours of the Studio in CMiX.UI and the theme management: its own session (D7).
- `CMiX_ENGINEUtils`: the project name, the doubled namespace of `InterfaceNameByPrefix` and `Main.SyncMode` need a live test by the owner (9.1, 9.3).
- D10, the 69 dead `Presentation.ViewModels` references in the patch.
- The two indexes by id, `ControlRepository` and `ControlRegistry`: one line in `docs/DEVELOPMENT.md` that says why there are two, or a later merge.
- The two HSL implementations in CMiX.UI (`HoverRules` on Avalonia, `ColorSpace` on its own): one, in a later step, when the colour picker is next touched.
