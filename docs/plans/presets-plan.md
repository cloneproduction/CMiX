# Presets plan: the Mosaic filter in the Studio and a preset system

Written 2026-12-05, reviewed the same day. A report. No code before the owner says go for a phase.

## Summary

One uber shader replaces many old nodes. CMiXMosaic alone replaces 18 old nodes (Tiles, Dots, Halftone 0 to 4,
Crochet, the Hatch nodes...). A user does not find Halftone in a list of 19 pins. A preset gives the look of one old
node with one click, as a preset of a VST gives one sound. This plan adds the Mosaic filter to Core and the Studio,
then a preset system for every filter, with Mosaic as the first user.

The plan has four phases. Phase 1 puts Mosaic in the Studio. Phase 2 adds the presets to Core: the name in the model,
the factory presets, the apply. Phase 3 adds the user files and the selector in the Studio. Phase 4 is the patch
side: the owner maps the Mosaic model to the CMiXMosaic node.

## 1. What the owner sees

1. The Add menu of a layer lists Mosaic under Filter. The inspector shows the Mosaic card: the pins in four groups
   (Grid, Shape, Size, Picture), then the Blend expander and the modulators, as every filter card.
2. The first row of the card, under the title row, is the preset selector: the name of the current preset, a dot when
   a pin moved since the preset was applied, and a dropdown. The dropdown lists the factory presets (Tiles, Dots,
   Halftone, Hexagonize...) and the user presets. A pick applies the preset as one undo step. Ctrl+Z gives the pins back.
3. Under the lists the dropdown holds Save preset and Remove preset. Save preset asks a name in the dropdown and
   writes a file in the user folder. The file holds the model JSON: a preset is a `.cmix` of one filter. Remove preset
   removes the current user preset after a prompt.

Blender puts the preset menu at the top of a panel (Render presets, Cloth presets): a dropdown, a + to save and a -
to remove. Bitwig carries the modulators of a device in its preset. The plan follows both; the Blend card goes in too (D2).

## 2. Facts from the code

- `ControlFactory.Create(Type)` finds the model by name (`Mosaic` gives `MosaicModel`), loads the default model and
  takes it as the Reset value (docs/DEVELOPMENT.md, Values, defaults and reset). `Create(IControlModel)` builds a
  control from a model. Nothing to register.
- `AddableTypes.ForInterface(typeof(ITextureFilter))` finds every non abstract filter class of CMiX.Core: a new filter
  class is in the Add menu with no list to edit. `ViewModelToViewTemplate` finds the view `Views.Mosaic` by name.
- A filter class is `TextureFilterBase` with `Bindables`, `ToModel()` and `FromModel()`. Its model is a record with
  `ModulatableValueModel<float>.Of(label, default)` per pin, `GenericValueModel<Read>` for an enum pin and
  `GenericValueModel<string>` for a color ("#AARRGGBB", as `TriColorModel`, edited by `ui:SelectorColor` as in
  TriColor.axaml). A list of an enum uses `{Views:EnumValues {x:Type Shaders:Read}}`. There are 22 filter models today.
- The view of Threshold is the template: `Panels:PanelFilter` root, `ui:StackPanelSections`, `ui:StackPanelPositioned`
  groups of `Modulation:DragValueModulatable`, `ui:ComboBoxCaptioned` for the enum, `ui:ExpanderIndented` with an
  `[ObservableProperty] bool ...IsExpanded` on the class.
- The template of `PanelFilter` shows the Content (the pins) first and the Header (Blend, modulators) second
  (PanelFilter.axaml:72-80). A control in the Header is under the pins.
- `FromModel` on a live control is not an apply: `GenericValue.FromModel` sets `ID = m.ID` (GenericValue.cs:95-99),
  so every pin takes the ID of the preset and the engine gets value messages for IDs it does not know. `LoadBaseModel`
  calls `ModulatorHost.Load`, which only appends (PrefabManager.LoadFrom, 306-312): the modulators double.
  `RecordAsOneStep` pushes a `ValueChangedUndoCommand`, and `MergeIntoTop` merges two of them inside the merge window.
- `PrefabManager.ResetItem(control)` swaps a fresh instance in at the same index as one `ReplaceItemUndoCommand`,
  a remove and an add on the wire (PrefabManager.cs:213-226). It builds the instance with `ControlFactory.Create(Type)`.
  This is the pattern for the apply: the same swap with a model.
- `ControlCloner.CloneWithNewGuids(model)` copies a model with new IDs and remaps the `ModulatorID` references
  (ControlCloner.cs:20-27). It is the clone of `DuplicateItem`.
- `ProjectSerializer.Options` writes a model with `$type` and reads it back through `ControlModelJsonConverter`, so a
  preset file reads like a project file and `LegacyTypeNames` covers a rename. `ProjectSerializer.Save` writes a
  `.tmp` and moves it (ProjectSerializer.cs:29-31).
- The Studio writes the shortcut file under `%AppData%\CMiX` (`ShortcutMap.DefaultPath`); the settings and the theme
  are next to the exe. `AddCMiXStudio(services, settingsPath, shortcutsPath)` takes the paths. `AddCMiXCore` is also
  called by the engine and the Console.
- `WindowContext` holds the Studio objects a control reaches with `WindowContext.Of(this)` (WindowContext.cs:19-44);
  `ContextMenuPrefab` uses it. The card of a filter is `ListCardModifier` with the `PrefabManager` as DataContext.
- `ListGroupedSearch` takes `PickerGroup` and `PickerItem(Text, Value, IsEnabled)` and raises `Picked`.
  `TextBoxEditable` implements `IModeTemporary`. `PressRuleTests` scans the code; a press test uses `PointerInput`.
- `ControlRoundTripTests` finds every `IControl` type by reflection: the Mosaic class is tested with no new line.
  `SizeLiteralTests`, `ColorLiteralTests`, `ValueBindingTests`, `ResetMenuTests` and `BindingIntegrityTests` read
  every `.axaml` file. `ExpanderLookTests` has two switch expressions and the list `FiltersWithSections`: Mosaic goes
  in all three. `ControlFactoryTests` does not exist.
- The README table of Mosaic has 18 rows (README.md:471-488).

## 3. Decisions

Decided 2026-12-05 unless the item says open.

- D1 The word: Preset. The candidates were Preset, Look and Recipe.
- D2 A preset carries the pins, the modulators and the Blend card. Not the ID, the Name, the Visibility and the Solo
  of the filter: the applied model takes them from the current filter.
- D3 The factory presets are C#, one static class `MosaicPresets` with pure functions: the compiler checks every pin
  name. User presets are JSON files.
- D4 The project saves the preset name: a key `PresetName` on `ITextureFilterModel` and every filter model, kept by
  `TextureFilterBase`. A missing key reads as no preset, so older projects open.
- D5 The selector is the first row of the card, under the title row and above the pins: the first child of the
  template of `PanelFilter`, not of its Header.
- D6 The user folder: `%AppData%\CMiX\Presets\<ModelName>\<PresetName>.json`, for example
  `Presets\MosaicModel\Hexagonize.json`. The file name is the preset name.
- D7 Decided: the selector shows only on a filter type that has a preset, factory or user. A type with no preset gets
  its first user preset from Save preset in the context menu of the card; the selector then appears.
- D8 Decided: the factory values are for a 1920 by 1080 composition, as the pins are in composition texels. The Studio
  does not know the composition size: the engine holds it. So a preset cannot scale in the Studio, and on another size
  the user drags Cell Width.

## 4. Plan

Each step is one commit. The test filter of the step runs in the scratch copy before the commit. Complexity 1 goes to
a Sonnet subagent, 2 to 4 to an Opus subagent, 5 to the main agent. Every step of the Studio also runs
`~OneTypePerFileTests`, `~StyleCopyTests` and `~ViewModelToViewTemplateTests`.

### Phase 1: Mosaic in the Studio

| Step | What | Files | Tests | Commit | C |
|---|---|---|---|---|---|
| 1.1 | The model and the class: 19 pins, 17 bindables, `SizeBy` as `GenericValue<Read>`, `Background` as `GenericValue<string>` | `CMiX.Core/Texturing/Filters/MosaicModel.cs`, `Mosaic.cs` | `~ControlRoundTripTests` | `Adds the Mosaic filter model and class` | 2 |
| 1.2 | The view: Grid and Size as `StackPanelPositioned`, Shape and Picture in an `ExpanderIndented`; Mosaic in the three places of `ExpanderLookTests` | `CMiX.Studio.Avalonia/Views/Texturing/Filters/Mosaic.axaml`, `.axaml.cs`; `ExpanderLookTests.cs` | `~SizeLiteralTests`, `~ColorLiteralTests`, `~ValueBindingTests`, `~ResetMenuTests`, `~BindingIntegrityTests`, `~ExpanderLookTests` | `Adds the Mosaic filter view` | 3 |

The defaults of the model are the defaults of the shader file. The labels are the pin names with a space: Cell Width,
Shape Stretch, Size By, Edge Glow.

Step 1.1, the model (new file, the shape of ThresholdModel):

```csharp
public record MosaicModel : IPrefabModel, ITextureFilterModel
{
    public Guid ID { get; set; } = Guid.NewGuid();
    public PrefabServiceModel PrefabService { get; set; } = new();
    public BlendModel Blend { get; set; } = new();
    public ModulatableValueModel<float> CellWidth { get; set; } = ModulatableValueModel<float>.Of("Cell Width", 32.0f);
    public ModulatableValueModel<float> CellHeight { get; set; } = ModulatableValueModel<float>.Of("Cell Height", 32.0f);
    // ... Stagger, GridAngle, Sides 4, Roundness, Star, ShapeStretch, ShapeAngle, ShapeSize 1, Edge 1, EdgeGlow
    public GenericValueModel<Read> SizeBy { get; set; } = new(Shaders.Read.Luma);
    public ModulatableValueModel<float> SizeResponse { get; set; } = ModulatableValueModel<float>.Of("Size Response", 0.0f);
    public GenericValueModel<string> Background { get; set; } = new("#00000000");
    // ... Flatten 1, Jitter, Repeat, Mirror
    public PrefabManagerModel ModulatorManager { get; set; } = new();
}
```

Step 1.2, one group of the view (the shape of Threshold.axaml):

```xml
<ui:ExpanderIndented Background="{DynamicResource SurfaceCardBrush}" Header="Shape" IsExpanded="{Binding ShapeIsExpanded}">
  <ui:StackPanelPositioned>
    <Modulation:DragValueModulatable Caption="Sides" DataContext="{Binding Sides}" Minimum="0"
        ModulatorManager="{Binding DataContext.ModulatorManager, ElementName=mosaic}" />
    <Modulation:DragValueModulatable Caption="Roundness" DataContext="{Binding Roundness}" Maximum="1" Minimum="0"
        ModulatorManager="{Binding DataContext.ModulatorManager, ElementName=mosaic}" />
  </ui:StackPanelPositioned>
</ui:ExpanderIndented>
```

What to look at in the Studio after phase 1: the Add menu of a layer lists Mosaic under Filter; the card shows the four
groups, Blend and the modulators; a drag on Cell Width records one undo step; Reset on Sides gives 4; a save and an
open of the project keep the values. The output does not change until phase 4.

### Phase 2: the presets in Core

| Step | What | Files | Tests | Commit | C |
|---|---|---|---|---|---|
| 2.1 | D4: `string PresetName` on `ITextureFilterModel`, the 23 filter models and `TextureFilterBase` (`PopulateBaseModel`, `LoadBaseModel`) | `ITextureFilterModel.cs`, the models, `TextureFilterBase.cs` | `~ControlRoundTripTests`, `ProjectFileCompatibilityTests` with `CMIX_SAMPLE_PROJECTS` set | `Saves the preset name of a filter in the project` | 2 |
| 2.2 | `Preset` (Name, Model) and `FactoryPresets` (`For(Type modelType)`, a singleton in `AddCMiXCore`, filled from `MosaicPresets.All()`): the 18 rows of the README at 1920 by 1080, after the owner checked the values in vvvv | `CMiX.Core/Presets/Preset.cs`, `FactoryPresets.cs`, `CMiX.Core/Texturing/Filters/MosaicPresets.cs`, `AddCMiXCore` | new `FactoryPresetsTests`: 18 presets for `MosaicModel`, every one round trips through JSON, every `PresetName` equals its `Name` | `Adds the factory presets of Mosaic` | 2 |
| 2.3 | The apply. `ApplyPresetRules.ModelFor(control, preset)`: a `CloneWithNewGuids` of the preset model with the Name, Visibility and Solo of the current filter. `PrefabManager.ReplaceItem(control, model)`: the swap of `ResetItem` with a given model; `ResetItem` calls it with the default model. `PresetFingerprint.Of(model)`: the JSON with every GUID and the `PrefabService` removed, for the dot | `CMiX.Core/Presets/ApplyPresetRules.cs`, `PresetFingerprint.cs`, `Prefabs/Managers/PrefabManager.cs` | new `ApplyPresetTests`: the new item is at the same index with the pins, the Blend and the modulators of the preset, the Name of the old one and new IDs; two applies are two undo steps; Undo gives the old instance back; the fingerprint of a model equals the fingerprint of its clone and differs after a pin change | `Applies a preset as a swap of the filter` | 4 |

Step 2.3, the swap (the shape of `ResetItem`):

```csharp
// Swaps in an instance built from the model at the same position, as one undoable remove and add.
public void ReplaceItem(IControl control, IControlModel model)
{
    var index = Collection.ManagerData.Items.IndexOf(control);
    if (index < 0) return;
    var replacement = _controlFactory.Create(model);
    Run(new ReplaceItemUndoCommand(_list, control, replacement, index));
}
```

The swap gives the filter new IDs. The inspector shows the new instance because the list changed, as after Reset. The
engine gets a remove and an add, which the protocol has. The dot compares `PresetFingerprint.Of(control.ToModel())`
with the fingerprint of the preset model: every GUID is removed, so the new IDs and the remapped `ModulatorID` do not count.

### Phase 3: the user files and the selector in the Studio

| Step | What | Files | Tests | Commit | C |
|---|---|---|---|---|---|
| 3.1 | `PresetFiles` in the job folder `CMiX.Studio.Avalonia/Presets`: `For(Type modelType)` reads the user folder once per type and caches, `Save(IControl, name)` creates the folder, writes a `.tmp` and moves it, refuses a name with a path character or the name of a factory preset, `Remove(Preset)` deletes the file. Registered in `AddCMiXStudio` with its root path; a test gives a `TempFolder`. A broken file is skipped | `CMiX.Studio.Avalonia/Presets/PresetFiles.cs`, `AddCMiXStudio`, `WindowContext.cs` (`FactoryPresets` and `PresetFiles`) | new `PresetFilesTests` | `Adds the user preset files` | 3 |
| 3.2 | `PresetSelection` (ViewModels: the current `PresetName`, `IsModified`, the groups Factory and User as `PickerGroup`, `ApplyPresetCommand`) and `SelectorPreset` (a `ToggleButtonPopup` with the name and the dot, `PopupContent` with a `ListGroupedSearch`, `PopupAnchoring.Place="UnderButton"`, `PopupWidth.MatchesButton`, class `dropdown`), the first child of the template of `PanelFilter`. The selector binds the filter, finds the `PrefabManager` in the `ListCardModifier` above it and the presets in `WindowContext.Of(this)`. `IsModified` is computed on `UndoManager.Changed` while the selector is attached | `CMiX.Studio.Avalonia/ViewModels/PresetSelection.cs`, `Views/Controls/Presets/SelectorPreset.axaml`, `.axaml.cs`, `Views/Panels/PanelFilter.axaml` | `~CommandBindingTests` (a test for `ApplyPresetCommand`), `~SizeLiteralTests`, `~ColorLiteralTests`, `~PopupWiringGuardTests`, `~CornerRuleTests`, new `SelectorPresetTests` with `PointerInput`: a pick applies and the card shows the new instance, a changed pin shows the dot, a second pick is one more undo step, a type with no preset shows no selector | `Adds the preset selector to the filter card` | 4 |
| 3.3 | Save preset: a `TextBoxEditable` under the lists in the popup (Enter and a press outside save, Escape and a right press cancel; `TextBoxEditable` already implements `IModeTemporary`). Remove preset: an entry enabled on a user preset, with a `PresetRemovePrompt` (the Dialogs pattern). A saved preset becomes the current one. Save preset also in the context menu of the filter card (`ContextMenuPrefab`), for a type with no preset (D7) | `SelectorPreset.axaml`, `PresetSelection.cs`, `Views/Dialogs/PresetRemovePrompt`, `ContextMenuPrefab` | `~SelectorPresetTests`, `~PressRuleTests`, `~PressReleaseTests`, `~CommandBindingTests` | `Saves and removes user presets from the selector` | 4 |

Step 3.2, the template of PanelFilter, before:

```xml
<ui:StackPanelSections>
    <ContentPresenter Content="{TemplateBinding Content}" ... />
    <ContentPresenter Content="{TemplateBinding Header}" ... />
```

After:

```xml
<ui:StackPanelSections>
    <Presets:SelectorPreset />
    <ContentPresenter Content="{TemplateBinding Content}" ... />
    <ContentPresenter Content="{TemplateBinding Header}" ... />
```

The selector inherits the filter as DataContext from the template. No filter class changes: Core does not know the
Studio, and the 23 constructors stay as they are.

What to look at in the Studio after phase 3: no selector on a Blur, the selector with no name on a new Mosaic, then Tiles after a pick; a pick of Halftone
changes the pins and one Ctrl+Z gives them back; a drag on a pin shows the dot; Save preset asks a name and the new
name is current; the file is in `%AppData%\CMiX\Presets\MosaicModel`; a right press on the name box cancels and opens
no menu; Remove preset asks before it deletes.

### Phase 4: the patch side, the owner patches

The engine reads the `MosaicModel` of a layer from the `ControlRepository` and feeds the 19 pins to a CMiXMosaic
node. The agent gives the pin table: the label of the model property is the pin name of the shader, `SizeBy` is the
`Read` integer, `Background` is a color from the hex string. This step follows P1 to P7 of the uber plan. The Mosaic
labels go into `EnginePatchNamesTests`.

### Later, not in this plan

- The other uber filters repeat phase 1 and step 2.2, one commit each: Glyph, Transform, Displace, Lens, Wave, Blur,
  Motion, Spread, Edge, Convolution, Sharpen, NormalMap, Kuwahara, and the sources and mixers. The preset tables of
  the README give the factory presets.
- Phase 9 of the uber plan removes Pixelate, Halftone and LEDPanel from Core and the Studio when Mosaic replaces them,
  with `LegacyTypeNames` lines so the saved projects open as Mosaic. Until then the Add menu lists them next to Mosaic.
- A preset of a whole layer or of a composition. `ReplaceItem` and `ApplyPresetRules` take any `IControl` in a list.

## 5. Risks

- A pin renamed in the shader and not in the model: the engine mapping breaks in silence. `EnginePatchNamesTests`
  guards the Core names the patches use; the Mosaic pin labels go into it in phase 4.
- A user preset file from an older build with a renamed key loses that pin to its default. `LegacyTypeNames` covers
  the type, not a key: a renamed property needs `[JsonPropertyName]`, as the rule of the saved projects says. A renamed
  model type also orphans its user folder `Presets\<ModelName>`: the rename plan moves the folder.
- The swap changes the instance of the filter. A view that holds the old instance (an open popup of the card) must
  close or rebind, as after Reset today. `SelectorPresetTests` checks the card after a pick.
- Remove preset deletes a file for good. The prompt names the file. There is no undo of a file.
- Step 2.1 changes every filter model: `ProjectFileCompatibilityTests` runs with the sample projects before the commit.

## 6. Tests at the end

The three suites once. The step and phase tests are the filters named in the tables.
