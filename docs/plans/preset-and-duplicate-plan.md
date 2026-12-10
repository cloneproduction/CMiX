# Keep the modulators in a preset, share the textures in a duplicate

## Purpose

The operator at Dataland prepares and changes filters during a show. A preset must not remove the
modulators of a filter. A duplicate must not fill the project with copies of the same texture.

## Findings

Modulators:

- `TextureFilterBase.ApplyFrom` calls `ModulatorManager.ApplyFrom`. It removes every modulator of the filter.
- An assignment is two values: `ModulatorID` and `BoundOutputName` of `ModulatableValue`.
- `ResetItem` of a filter uses the same apply, so a reset follows the same rule.

Textures:

- `PrefabManager.DuplicateItem` is the only duplicate of CMiX. It calls `ControlCloner.CloneWithNewGuids`.
- `CloneWithNewGuids` gives a new ID to everything in the model, also to the texture in a texture slot.
- `CollectionManager.CreateOrReuse` finds no control with the new ID, so it makes a second texture. When the
  ID stays, it gives back the texture that exists. The lists share one texture already when the user picks it.
- The same happens to every texture slot: the 12 filters with a selector, the diffuse and mask textures, and
  the two textures of a mesh. A duplicate of an entity or a layer copies all of them.
- `DuplicateItem_OfAnEntityWithATextureAndAModifier_GivesTheCopyItsOwnOnes` demands the copy today.
- A texture has one `CompositionID`: the last list that takes it wins. `RenderListProcessor.GetTextureSourceIds`
  renders a texture in that composition only, and the engine patch calls it. With shared textures this breaks:
  - Duplicate a layer, then drag the copy into another composition: the texture moves with it, and the original
    loses it. `Layer.GetItemsBlockingMove` checks entities, cameras and lights, not textures.
  - A duplicate from a tab of the repository goes into a list with no composition. `OnItemsChanged` then gives the
    shared texture an empty ID, and the original loses it.
  - Today a user already gets the first case when they pick one texture in two compositions.
- A duplicate makes no loop: the copy reads the textures that the original reads, and the original has no loop.
- `CollectionSync` sends the model of the live copy, so another peer gets the true IDs of the texture.
- A saved project can hold one texture in two lists already. The file format and the wire do not change.
- `DuplicateItem` is in no `.vl` file. The `.vl` files read `GetTextureSourceIds`, and its name stays.

The engine:

- In the patch, `ModulatableValueSpread` gives the output of the modulator when there is one, else the value.
  So a modulator replaces the value. With P1 a preset changes nothing on the output for a value with a modulator,
  until the user removes the assignment. The other values change.

## Decisions

| ID | Decision | State |
|---|---|---|
| P1 | A preset keeps the modulators of the filter and their assignments. It replaces D5 of `preset-apply-in-place-plan.md`. | Chosen by the owner |
| P2 | A reset follows P1. | Proposed |
| T1 | A duplicate of a filter shares its textures with the original. | Asked by the owner |
| T2 | A duplicate of an entity or a layer shares its textures too. One rule. | Proposed |
| T3 | A duplicate of a composition gets its own textures, as today: the copy is a new scene. | Proposed |
| T4 | A duplicate of a texture itself makes a new texture, as today. | Proposed |

## Phase 1: a duplicate shares the textures

### Step 1.1: a texture renders in each composition that uses it (complexity 3)

This step comes first, so no commit has the broken state.

```csharp
// RenderListProcessor.GetTextureSourceIds: before
source.CompositionID == compositionId && !visibility.IsHidden(id) && !IsInHiddenList(source)

// after
!visibility.IsHidden(id) && IsShownIn(source, compositionId)

// True when a visible list of the composition holds the texture.
private bool IsShownIn(IControl texture, Guid compositionId) =>
    repository.GetCollectionManagers(texture).Any(list => list.CompositionID == compositionId && list.Hidden?.Value != true);
```

```csharp
// CollectionManager: new. PrefabManager.CompositionID reads and writes it, and its own field goes.
public Guid CompositionID { get; set; }
```

```csharp
// PrefabManager.OnItemsChanged: new. A list with no composition takes no composition from an item.
if (e.NewItems == null || CompositionID == Guid.Empty) return;
```

Proof:
- `RenderListProcessorTests`: `GetTextureSourceIds_ATextureInTwoCompositions_IsListedInBoth` and
  `GetTextureSourceIds_ATextureInAHiddenListAndAVisibleList_IsListed`. The helper `AddSource` writes the ID on the
  texture today. It changes to a list of that composition.
- `CompositionIDTests`: `OnItemsChanged_OfAListWithNoComposition_KeepsTheCompositionIDOfTheItem`.
- The tests of hidden lists, filter selectors and mesh slots stay green.
Studio check: pick one texture in a layer of two compositions. Each composition shows it.

### Step 1.2: the cloner keeps the textures (complexity 3)

```csharp
// ControlCloner.CollectOwnGuids: new first lines of the object case
// A kept control is not part of the copy: its id and the ids inside it stay.
if (IsKept(obj, kept)) return;
```

```csharp
// ControlCloner: new
// Makes a copy with new ids. The kept ids stay, so the copy shares these controls with the original.
public static IControlModel CloneSharing(IControlModel model, IEnumerable<Guid> kept)
```

```csharp
// PrefabManager.DuplicateItem: before
var copy = factory.Create(ControlCloner.CloneWithNewGuids(source.ToModel()));

// after
var copy = factory.Create(CopyOf(source));

// A composition is a new scene, so it gets its own textures.
private IControlModel CopyOf(IControl source)
{
    if (source is Composition)
        return ControlCloner.CloneWithNewGuids(source.ToModel());

    var textures = ControlRepository.Textures.Where(texture => texture != source).Select(texture => texture.ID);
    return ControlCloner.CloneSharing(source.ToModel(), textures);
}
```

`CreateOrReuse` then finds the live texture by its ID, here and on the other peer. `CloneWithNewGuids` and
`CloneWithIdsOf` keep nothing. To get an independent texture, the user duplicates it in its list, as today.

Proof, in `DuplicateItemTests`:
- A duplicate of a Displace: the selector of the copy holds the same texture instance, the repository has the
  same number of textures, and a change of the texture shows in both.
- The same for a SiftHSV with two textures, an entity with a texture, and a layer with that entity.
- A duplicate of a composition has its own textures. `GetTextureSourceIds` of the original is unchanged.
- A duplicate of a texture has a new ID. A texture in a filter of it is shared.
- A modulator and a modifier of the source are still copied.
- Undo of the duplicate, then a clear of the undo steps, keeps the texture of the original alive.
- Remove of the original keeps the texture of the copy alive.
- A second peer that receives the `MessageAddItem` holds the same texture instance in both selectors.
- Duplicate a layer, then `MoveItemToManager` of the copy into another composition: both compositions list the texture.
- Duplicate an entity from the list of a repository tab: the composition of the original still lists the texture.
- Save and open a project with a shared texture: one texture, in both lists.
- The entity test that demands its own texture changes to the new rule.

Studio check:
1. Add a Displace, add a control texture, duplicate the Displace. The Textures tab shows one texture.
2. Change that texture. Both Displace cards change on the output.
3. Remove the first Displace. The second one keeps its texture.
4. Duplicate a layer with that Displace and drag the copy into another composition. Both compositions show the texture.
5. Duplicate a composition. The original still shows its textures.

## Phase 2: a preset keeps the modulators

### Step 2.1: the apply leaves the modulators (complexity 3)

```csharp
// TextureFilterBase.ApplyFrom: before
ModulatorManager.ApplyFrom(m.ModulatorManager);
LoadSettings(m);

// after
LoadSettings(m);
```

```csharp
// ControlCloner.TakeIds: before
if (pair.Key == nameof(IControlModel.ID))

// after: KeptFromLive = { "ID", "ModulatorID", "BoundOutputName" }, so each value keeps its assignment
if (KeptFromLive.Contains(pair.Key))
```

```csharp
// PresetFingerprint: after, next to the two lines of today
root.Remove("ModulatorManager");
// and in the walk that removes SelectedIndex
obj.Remove("ModulatorID");
obj.Remove("BoundOutputName");
```

- `CloneWithIdsOf` gets the name `CloneForLive`: it now takes more than the IDs.
- `PrefabManager.ApplyFrom` and `PrefabManagerTests` go: nothing else uses them.
- The preset files do not change. The apply ignores the modulators that an old file holds.
- The comments of `ApplyFrom`, `PresetFingerprint` and `PresetSelection` follow.
- These tests demand D5 and change: `ApplyFrom_AFilterWithABoundLFOAndAModelWithNoModulator_...`,
  `ApplyFrom_AFilter_SendsNoRemoveAndNoAddOfTheFilter`, `Undo_OfAnApplyPreset_...` and
  `CloneWithIdsOf_APresetWithABoundModulator_...`.

Proof, in `ApplyPresetTests` and `TextureFilterApplyTests`:
- A preset on a filter with an LFO on a value keeps the same LFO, its assignment and its output, changes the value,
  and sends no list message.
- The same for a reset.
- A saved preset that holds a modulator adds nothing to the filter.
- One undo gives back the values and the preset name, and the assignment is still there.
- An assignment or a new modulator shows no asterisk. A changed value shows one.
- A filter with no modulator takes no assignment from the preset.

Studio check:
1. A Threshold with an LFO on a value: pick a preset. The LFO stays in the list and keeps its assignment. The output of
   that value still follows the LFO. The other values take the preset.
2. Ctrl+Z once. The values come back.
3. Reset the filter. The LFO stays.
4. Assign an LFO. The preset name shows no asterisk.

## Phase 3: the end

### Step 3.1: documentation (complexity 1)

The Presets section of `docs/DEVELOPMENT.md` follows P1. A short section says which duplicate shares its textures.

The three suites run once. The owner does the live check. Then this file and `preset-apply-in-place-plan.md` go.

## Risks

- The engine can now draw one texture for two compositions. The patch was made for one. Check 4 of phase 1 proves it.
- A texture inside a filter of a texture still follows one composition, the last one. This is rare, and it is so today.
- Projects saved with copied textures keep them. The user removes them by hand.
