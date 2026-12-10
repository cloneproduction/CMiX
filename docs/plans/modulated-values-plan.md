# Modulated values plan

## Purpose

The owner patches the engine. Today each filter and each modifier of the patch finds its modulated values in its own
way. After this plan, one VL class finds them for all, and the patch passes them in through the interface. A new
modifier then needs no patch for its modulators. The operator at Dataland sees no change.

## What happens today

| Place | How it gets its values |
|---|---|
| `TextureFilterInputs` | One ForEach over `Bindables` (floats) and a copy of it over `BindableIntegers` |
| A modifier (Scale, Orbit...) | One `ModulatableValueSpread` node per value, inside `Modify` |
| `IFXModifier.Modify` | Takes `EntityObject` only. `ITextureFilter.Filter` takes `FilterInputs` |

Facts that the plan uses:

- `ModulatableValue` is `ModulatableValueSpread` with `Count` = 1 and the first slice. One class can serve both.
- `TextureFilterBase`, `Modifier` and `TextureSourceBase` each have a `ModulatorHost`. The host holds every value that
  a modulator can move. `ControlFactory.Create` always loads a model, and the load fills the host, so the engine
  never sees a host that is not full.
- The values of CMiX have three types: float, integer and boolean. A color has no modulator.
- The host keeps the order in which it got the values. For one type, this is the order of `Bindables` or
  `BindableIntegers`, so the pins of the shaders keep their order.

## Decisions

- **D1.** `ModulatorHost` gives the three lists: `Floats`, `Integers`, `Booleans`. Each is filled in `Add`, so the engine
  makes no new list in a frame.
- **D2.** `IModulatable` gets `Modulators`. The VL class takes an `IModulatable`, which a filter, a modifier and a
  texture source all are.
- **D3.** The VL class `ModulatedValues` holds the modulated values only. `TextureFilterInputs` uses it and keeps its
  common part and its colors.
- **D4.** A modifier gets `ModulatedValues` from outside, as a filter gets `FilterInputs`.
- **D5.** `Bindables` and `BindableIntegers` stay in C#. They set the order, and the tests use them.
- **D6.** No project file, no wire message and no view changes.

## Phase 1: C# (Claude)

### Step 1.1: the host gives its values by type. Complexity 2.

Files: `ModulatorHost.cs`, `IModulatable.cs`, `ModulatorHostTests.cs`, `TextureFilterBaseTests.cs`, `ModifierTests.cs`,
`TextureSourceTests.cs`, `docs/DEVELOPMENT.md`. The three classes of D2 have `Modulators` already and do not change.

```csharp
// IModulatable, before
PrefabManager ModulatorManager { get; }

// after
PrefabManager ModulatorManager { get; }
ModulatorHost Modulators { get; }
```

```csharp
// ModulatorHost, new
// The values that a modulator can move, by type. The engine patch reads them in this order.
public IReadOnlyList<ModulatableValue<float>> Floats => _floats;
public IReadOnlyList<ModulatableValue<int>> Integers => _integers;
public IReadOnlyList<ModulatableValue<bool>> Booleans => _booleans;

// ModulatorHost.Add, after _bindables.Add(bindable)
switch (bindable)
{
    case ModulatableValue<float> value: _floats.Add(value); break;
    case ModulatableValue<int> value: _integers.Add(value); break;
    case ModulatableValue<bool> value: _booleans.Add(value); break;
}
```

A value of a fourth type would be in no list, with no error. A test guards this: for every filter, modifier and texture
source, the three counts add up to `Modulators.Bindables.Count`.

Proof:

- `Add_OfAFloatAnIntegerAndABoolean_PutsEachInItsList`
- `Add_OfTheSameBindableTwice_HoldsItOnce` also checks `Floats`.
- For every filter type: `Floats` is `Bindables` and `Integers` is `BindableIntegers`, same objects, same order.
- For every modifier type: `Floats` is `Bindables`. Grid gives `Integers` X, Y, Z. A modifier with a mode gives its
  `Count`. The two visibility modifiers give one boolean.
- For every filter, modifier and texture source: the three counts add up to `Modulators.Bindables.Count`.
- `SequencePlayer` gives the booleans `Playing`, `Looping`, `DoSeek` and the integer `SeekTarget`.
- A second `FromModel` adds nothing (a reset and a load call it again).
- A test pins the names that the patch uses: `IModulatable.Modulators`, `ModulatorHost.Floats`, `Integers`, `Booleans`.

Tests to run: the four test classes, `EnginePatchNamesTests` and `ControlRoundTripTests`.

Docs: one line in step 2 of "To add a value": a value that is not a float goes to the host too.

Check in vvvv: the patch opens with no red node and looks as before. The new nodes are in the node browser.

## Phase 2: the patch of the filters (owner)

Save and commit the patch after each step of phase 2 and 3, so each step can be undone alone.

### Step 2.1: make the class `ModulatedValues`

1. Create a process class `ModulatedValues` next to `TextureFilterInputs`. As there, its node has an `Output` pin that
   gives the instance, so the patch can pass it on.
2. Give it the inputs `ViewModel` (type `IModulatable`) and `EngineControlLookup`.
3. Give it three operations. Each has the input `Count` and the outputs `Output` and `Labels`:

```
Floats(Count):    ViewModel -> Modulators -> Floats   -> ForEach { ModulatableValueSpread(Count) } -> Output
Integers(Count):  ViewModel -> Modulators -> Integers -> ForEach { ModulatableValueSpread(Count) } -> Output
Booleans(Count):  ViewModel -> Modulators -> Booleans -> ForEach { ModulatableValueSpread(Count) } -> Output
```

   `Output` is one spread per value. `Labels` comes from the `Label` node of the value: `ModulatableValueSpread` has
   no `Label` output.
4. When `ViewModel` is null, the outputs are empty spreads: put an If with `IsAssigned` around each ForEach. A null
   gives an error each frame without it. Three modifiers are not an `IModulatable`: `Split`,
   `Billboard` and `ColorPalette`.

### Step 2.2: use it in `TextureFilterInputs`

1. Put one `ModulatedValues` in it. Pass it the `ViewModel` and the `EngineControlLookup`.
2. `ModulatableFloats` calls `Floats` with `Count` 1, then takes the first slice of each spread (`FirstOrDefault`).
3. `ModulatableIntegers` does the same with `Integers`.
4. Keep the names and the pins of the two operations. **No filter patch changes.**
5. Delete the two old ForEach regions.

Check in vvvv:
- Threshold with no LFO, then with an LFO on one value: the output is as before.
- Kuwahara: `Sectors` and `Samples` move when you drag them (the integers).
- Ascii: the colors still work, and the labels are still the names of the pins.

## Phase 3: the patch of the modifiers (owner)

### Step 3.1: pass the values in

1. In the process `Modify`, inside its ForEach, do as `TextureFXManager` does: `ViewModel` -> `CastAs` `IModulatable` ->
   `ModulatedValues`. The `EngineControlLookup` is there already.
2. Add the pin `ModulatedValues` to `IFXModifier.Modify` and link it.
3. Add the same pin to `Modify` of all 20 modifiers, or they turn red. Leave it without a link.

Check in vvvv: nothing is red and the output is as before. Save here.

### Step 3.2: convert Orbit only

Replace the two `ModulatableValueSpread` nodes of Orbit:

```
ModulatedValues -> Floats(Count 1) -> Decons -> item 1 = Yaw, item 2 = Pitch
```

Check in vvvv: drag Yaw, then Pitch. Put an LFO on Yaw only. Pitch does not move.

**Stop here and decide.** If Orbit is not easier to read than before, keep phase 2 and undo phase 3.

### Step 3.3: convert the others, one by one

Replace only the nodes that read the values. The nodes after them stay: the `FirstOrDefault` of CircularSpread, the
`GetSlice` of Linear, the joins of X, Y and Z.

`Count` comes from `ModifierMode`, which needs the `EntityObject`. So call `Floats` inside `Modify`, after `ModifierMode`.

| Modifier | Count | Order of the values |
|---|---|---|
| Target | 1 | X, Y, Z |
| Zoom | 1 | Distance, FOV |
| Grid | 1 | Floats: Width X, Y, Z, Phase X, Y, Z. Integers: Count X, Y, Z |
| Visibility | 1 | Booleans: Visible. Its `ModulatableValue` node goes, and a `FirstOrDefault` with the default True comes after `Booleans` |
| Scale | ModifierMode | X, Y, Z, Uniform |
| Rotation | ModifierMode | X, Y, Z |
| Translate | ModifierMode | X, Y, Z |
| Linear | ModifierMode | Width, Phase |
| CircularSpread | ModifierMode | X, Y, Phase, Factor |
| Color | ModifierMode | Hue, Saturation, Value, Alpha |
| TexCoord | ModifierMode | Location X, Y, Scale X, Y, Rotation, Uniform |
| TransformSRT | ModifierMode | Translate X, Y, Z, Scale X, Y, Z, Scale Uniform, Rotation X, Y, Z |

The tests of step 1.1 and `Bindables_OfAModifier_AreTheNamedValuesInOrder` keep this order.

Do not convert these:

| Modifier | Why |
|---|---|
| Alpha, ComposableVisibility | The engine reads their value outside `Modify` |
| Flip, Split, Billboard, ColorPalette | They have no modulated value |
| RenderRandomEntity | Its patch does not use a modulated value today |

Check in vvvv, for each one: drag each value, then put an LFO on one value. Only that value moves. For a modifier with a
mode, check both modes with several entities.

## Phase 4: close (Claude)

### Step 4.1: complexity 1

After the owner says that the patch works: run `EnginePatchNamesTests` on the saved patch, run the three suites once,
write the rule in `docs/DEVELOPMENT.md`, and remove this plan. Ask the owner to add the names of D1 and D2 to "Names that
do not change without a plan" in `CLAUDE.md`.

## Risks

- **The order replaces the name.** A modifier reads item 1 and not `Yaw`. A wrong order gives a wrong movement with no
  error. The table and the tests are the guard.
- **The `Count` of a mode is in `Integers`.** A modulator can move it. `ModifierMode` reads it already, so a modifier
  does not read it again.
- **The state in the ForEach belongs to the index.** When the owner moves a modifier in the list, its state goes to another
  one. `TextureFXManager` has the same behavior today.
- **A pin on the interface touches 20 patches at once.** Step 3.1 changes nothing else, so it is easy to undo.

- **The show runs its own copy.** `dl_performance_mode` holds CMiX as a submodule. It gets the C# and the patch together,
  with the next update of the submodule. An older patch still works with the new C#, because no name goes away.

## Not in this plan

- The six filters that read their own values (Blur, ShiftRGB, Kaleidoscope, Feedback, Shadow, LEDPanel).
- The texture sources in VL. They can use `ModulatedValues` later, with no C# change.
- `ModifierMode` has its own copy of the modulator nodes, for its `Count`. `ModulatableValueSpread` can replace them later.
- Three modifiers have C# but no engine patch: Random, RenderSequenceEntity and CharWriter.
- The names `Bindables[0]` in the filters, which the owner saw before this plan.
