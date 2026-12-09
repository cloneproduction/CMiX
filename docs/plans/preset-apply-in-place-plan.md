# Apply a preset in place

## Purpose

The operator at Dataland changes the preset of a filter during a show, while the output is on the walls.
Today the output blinks: for one frame the chain shows the input without the filter. After this plan a
preset or a reset changes the values of the live filter, and the engine never loses the filter.

## Findings

- `PresetSelection.ApplyPreset` calls `PrefabManager.ReplaceItem`. `ReplaceItem` builds a new filter with
  new IDs and runs `ReplaceItemUndoCommand`. On the wire this is `MessageRemoveItem`, then `MessageAddItem`.
  The engine disposes its filter and makes a new one. `ResetItem` uses the same swap, so a reset blinks too.
- `GenericValue.FromModel` with the same ID sends `MessageValueChanged` through `ValueSync` and records a
  `ValueChangedUndoCommand` of that value. The values of a filter can change in place today.
- The lists of a filter can not change in place today. `TextureFilterBase.LoadBaseModel` calls
  `Modulators.Load`, and 12 filters call `TextureSelector.LoadFrom`. `PrefabManager.LoadFrom` is a load
  for a new instance: it appends, it never removes, and it sends nothing. On a live filter it adds a
  modulator twice, and the engine never gets the new modulator.
- `PrefabManager.Run` executes a command and pushes it. `RemoveItem` is an undo step.
  `AddItemFromModel` is not an undo step. `UndoManager.Push` records nothing while an undo runs.
- `UndoManager.Capture()` puts every step inside it into one `CompositeUndoCommand`. A captured step never
  merges with an older step, so an apply right after a slider drag stays its own undo step.
- `PresetName` is a plain string on `TextureFilterBase`: no message, no undo step. `PresetSelection` reads
  it once in its constructor, because today an apply gives a new card.
- A selector item is a texture source of the project that the filter reads, shared with other lists
  (`CollectionManager.CreateOrReuse` by ID). `ApplyPresetRules.ModelFor` gives the preset new GUIDs, so a
  user preset that holds a texture makes a hidden copy of that texture today.
- `ApplyPresetRules.ModelFor` keeps the name, the visibility and the solo of the filter (rule D2 of the
  presets plan) by a new `PrefabServiceModel`.
- `FactoryPresets` gives every filter model at least one preset, and the first one holds the defaults of
  the model. `ControlFactory.Create(Type)` names a new filter after it.
- 66 filter classes, all in `CMiX.Core/Texturing/Filters`. 12 have texture selectors: Ascii,
  BackgroundSubtraction, ColorEncoderLUTZ, Displace, Emboss, Frost, HatchFromTexture, Kaleidoscope,
  MapColor2D, Motion, SetAlpha, SiftHSV (two selectors). Presets exist only for filters.
- `ControlFactory.Create(model)` calls `FromModel` twice on a new instance: the defaults, then the model.
- `docs/DEVELOPMENT.md` has no section on presets.

## Decisions

| ID | Decision | Reason |
|---|---|---|
| D1 | Approved by the owner. A preset never changes the textures that the filter reads. The selectors stay as they are. | A preset is a set of settings. It must not copy a texture of the project. |
| D2 | Approved by the owner. `PresetName` stays a string. An apply records a small undo step for it. Its sync to a second Studio stays out of this plan. | The engine does not read it. A synced name changes a JSON key of every filter. |
| D3 | Approved by the owner. The reset of a filter applies its first factory preset in place. | The reset blinks for the same reason. One path for both. |
| D4 | Approved by the owner. The apply is one `UndoManager.Capture()` around the existing undo steps. No new undo class for the apply. | The existing commands already undo each part. One step for the user. |
| D5 | Approved by the owner. An apply removes the modulators of the filter and adds the modulators of the preset. A modulator is never matched by position or by ID. | A preset modulator can be another type than the live one at the same place. An LFO that the preset holds starts again from its phase 0. |

## The shape of the code after the plan

```csharp
// PrefabManager
public void LoadFrom(PrefabManagerModel model)    // a new instance: silent, as today
public void ApplyFrom(PrefabManagerModel model)   // a live instance: undo steps that go on the wire
public void ApplyPreset(TextureFilterBase filter, Preset preset)

// TextureFilterBase
public void FromModel(IControlModel model)        // a new instance: every part
public void ApplyFrom(IControlModel model)        // a live instance: the settings only
protected abstract void LoadValues(ITextureFilterModel model)

// ITextureFilterModel
IEnumerable<PrefabManagerModel> TextureSelectors()
```

## Phase 1: the list of a manager changes in place

### Step 1.1: `PrefabManager.ApplyFrom` (complexity 2)

```csharp
// PrefabManager: new
// Removes every item and adds the items of the model, as undo steps that go on the wire.
public void ApplyFrom(PrefabManagerModel model)
{
    foreach (var item in ManagerData.Items.ToList())
        RemoveItem(item);
    foreach (var itemModel in model.ManagerData.Items)
        Run(new AddItemUndoCommand(_list, _controlFactory.Create(itemModel), ManagerData.Items.Count));
}
```

Proof: `PrefabManagerTests`: a list with A and B and a model with C ends with C only. `MessageRemoveItem`
of A and B and `MessageAddItem` of C go out. Inside one `Capture`, one undo gives A and B back and removes C.
An empty list and an empty model send nothing.
No change in the Studio.

## Phase 2: a filter loads and applies its model

### Step 2.1: Template Method in `TextureFilterBase` (complexity 4)

The base class owns the parts that every filter shares. A filter loads only its own values.

```csharp
// SetAlpha: before
public override void FromModel(IControlModel model)
{
    var m = (SetAlphaModel)model;
    LoadBaseModel(m);
    Read.FromModel(m.Read);
    ...
    TextureSelector.LoadFrom(m.TextureSelector);
}

// SetAlpha: after
protected override void LoadValues(ITextureFilterModel model)
{
    var m = (SetAlphaModel)model;
    Read.FromModel(m.Read);
    ...
}
```

```csharp
// SetAlphaModel: new. A method, so JSON and MessagePack do not write it. The same order as SetAlpha.TextureSelectors.
public IEnumerable<PrefabManagerModel> TextureSelectors() => new[] { TextureSelector };
```

```csharp
// TextureFilterBase
public void FromModel(IControlModel model)
{
    var m = (ITextureFilterModel)model;
    ID = m.ID;
    PrefabService.FromModel(m.PrefabService);
    LoadSettings(m);
    Modulators.Add(Bindables);
    Modulators.Add(BindableIntegers);
    Modulators.Load(m.ModulatorManager);
    foreach (var (selector, selectorModel) in TextureSelectors.Zip(m.TextureSelectors()))
        selector.LoadFrom(selectorModel);
}

// The ID, the name, the visibility, the solo and the textures stay (D1).
public void ApplyFrom(IControlModel model)
{
    var m = (ITextureFilterModel)model;
    ModulatorManager.ApplyFrom(m.ModulatorManager);   // first: the values then point to modulators that exist
    LoadSettings(m);
}

private void LoadSettings(ITextureFilterModel m)
{
    Blend.FromModel(m.Blend);
    Transform2D.FromModel(m.Transform2D);
    SampleMode.FromModel(m.SampleMode);
    SamplerState.FromModel(m.SamplerState);
    PresetName = m.PresetName;
    LoadValues(m);
}
```

- `ITextureFilterModel` gets `TextureSelectors()`, empty in `TextureFilterModel`. The 12 models with a
  selector override it.
- `LoadBaseModel` goes. The 66 filters change `FromModel` to `LoadValues`. A filter with more code in
  `FromModel` keeps that code in `LoadValues`. One commit, because the base class and the filters build
  together. A script makes the change of the 66 files. Each file is read after it.
- New test: `TextureSelectors_OfEveryFilterAndItsModel_HaveTheSameCount`, for every filter type.

Proof: the tests of every filter, `ControlFactoryTests`, `ProjectFileCompatibilityTests` and the sync
tests stay green. The JSON of a saved filter does not change. New tests:
- `ApplyFrom` on a SetAlpha with a texture changes Read and keeps the texture, the ID and the name.
- `ApplyFrom` on a filter with an LFO and a model with no modulator removes the LFO and unbinds its value.
Studio check: open a project, add a filter, duplicate it, paste it. Each one shows its values, its textures
and its modulators.

## Phase 3: the preset applies in place

### Step 3.1: the preset model carries the IDs of the live filter (complexity 3)

`FromModel` of a value takes the ID of the model. So the model of an apply must carry the IDs of the live values.

```csharp
// ApplyPresetRules.ModelFor: before
var clone = ControlCloner.CloneWithNewGuids(preset.Model);
// ... a new PrefabServiceModel with the name, the visibility and the solo of the filter

// after
return ControlCloner.CloneWithIdsOf(preset.Model, control.ToModel());
```

`CloneWithIdsOf(model, live)` clones the model with new GUIDs, then gives each `ID` of the clone the `ID`
at the same JSON path in the live model. The items of a list (`ManagerData.Items`) keep their new GUIDs
(D5), and a `ModulatorID` follows them, as `CloneWithNewGuids` does today. The code for the name, the
visibility and the solo goes: `ApplyFrom` does not touch them.

`PresetFingerprint` leaves out the items of the texture selectors (D1), through `TextureSelectors()` of the
model. A filter with a texture then shows its preset with no asterisk.

Proof: `ControlClonerTests` and `ApplyPresetTests`: every value of the clone has the ID of the live value,
a preset modulator has a new ID and its value points to it. `PresetFingerprintTests`: two models that
differ only by a texture give the same fingerprint.
No change in the Studio.

### Step 3.2: `PrefabManager.ApplyPreset`, the card and the reset (complexity 4)

```csharp
// PrefabManager: new
public void ApplyPreset(TextureFilterBase filter, Preset preset)
{
    var model = (ITextureFilterModel)ApplyPresetRules.ModelFor(filter, preset);
    using (UndoManager.Capture())
    {
        Run(new SetPresetNameUndoCommand(filter, model.PresetName));
        filter.ApplyFrom(model);
    }
}
```

```csharp
// PresetSelection.ApplyPreset: before
manager.ReplaceItem(control, ApplyPresetRules.ModelFor(control, preset));

// after
manager.ApplyPreset(filter, preset);
```

- `ResetItem` of a filter calls `ApplyPreset` with the first factory preset of its model (D3). `ResetItem`
  of another control keeps the swap and `ReplaceItemUndoCommand`.
- `PresetSelection` reads `filter.PresetName` again on `UndoManager.Changed`, because the card stays.
  The comment of the class on the new card changes.
- `ReplaceItem(IControl, IControlModel)` goes: nothing else uses it.
- `PresetFiles.cs` does not change: it holds an edit of the owner that is not committed.

Proof: a test with a fake sender: an apply sends no `MessageRemoveItem` and no `MessageAddItem` for the
filter. The filter keeps its instance and its ID. The values are the values of the preset. One undo gives
back the values, the modulators and the preset name, and the step before stays its own step. The same for
a reset. `ApplyPresetTests` changes from a new instance to the same instance.
Studio check:
1. Apply a preset on a Threshold card. The card stays open, and the preset name changes.
2. Ctrl+Z once. The values and the preset name come back.
3. Apply a preset on a SetAlpha with a texture. The texture stays, with no asterisk.
4. Save a preset from a filter with an LFO, apply another preset, apply the first one again. The LFO comes back and moves its value.
5. Reset a filter from its menu. The card stays open and shows its first preset.

## Phase 4: documentation and the end

### Step 4.1: documentation (complexity 1)

`docs/DEVELOPMENT.md` gets a short section on presets: an apply and a reset change the live filter in
place, `FromModel` loads a new instance and `ApplyFrom` changes a live one, and D1 and D5.

### End of the plan

- The three suites once.
- The live check of the owner in vvvv: apply presets and resets on a running chain. No blink.
- Retrospective in the answer. This file is removed when the owner says the work is done.

## Risks

- One apply sends many `MessageValueChanged`. If the engine applies them over two frames, one frame can mix
  old and new values. The live check shows it. A fix, if needed, is a batch of the messages of one step,
  in a later plan.
- A filter with code in `FromModel` that depends on the order of the base load. Step 2.1 reads each file.
