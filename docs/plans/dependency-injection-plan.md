# Dependency injection plan

## Purpose

The operator at Dataland runs the Studio and the engine for a whole show day, and opens several projects. Today each
removed layer and each closed project stays in memory until the process stops. Phase 1 fixes this. The other phases make
the code shorter and safer for the owner who adds filters and modifiers between shows.

## The five findings

| # | Finding | Effect today | Phase |
|---|---|---|---|
| 1 | The container keeps every item it builds: the item or one of its lists is `IDisposable` and comes from the root provider. | A memory leak in the Studio and in the engine. Pouet.cmix (1739 items): 6.5 MB for each reload. | 1, then 5 |
| 2 | An item takes each of its values as a constructor parameter. 167 classes, up to 23 parameters. | One new value of a filter is typed in four or five places. | 4 |
| 3 | 20 modifiers take `ControlRepository` and nothing reads it. | Dead code. | 2 |
| 4 | `Main` clears the list of controls that wait for activation. | The name, hidden and solo of the project never go to the other peer. No visible effect today. | 2 |
| 5 | Some types are registered two times, some have the wrong lifetime, and no test checks the registrations. | No visible effect today. A mistake shows only at run time. | 3 |

## Decisions

| # | Decision | Pattern and reference |
|---|---|---|
| D1 | Each item gets its own container scope. The item ends its scope when the last list lets it go. | Scope per unit of work. Microsoft DI guidelines: a transient `IDisposable` never comes from the root provider. https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection/guidelines |
| D2 | An item makes its own parts with one `PartFactory`. Services stay constructor parameters. | Abstract Factory. A value of an item is data, not a service: https://blogs.cuttingedge.it/steven/posts/2015/code-smell-injecting-runtime-data-into-components/ |
| D3 | `PartFactory` gives only an `IControl` or the modulators of the item. So it can never hand out a service. | This keeps it from the Service Locator anti-pattern: https://blog.ploeh.dk/2010/02/03/ServiceLocatorisanAnti-Pattern/ |
| D4 | The container library stays (Microsoft plus Scrutor). | It does all that this plan needs. |

**Question for the owner:** the name `PartFactory` is new. The other candidates are `ValueFactory` and `ControlParts`.
`PartFactory` is recommended: the code already calls the values of a control its parts (`ControlPart`, `IHasParts`).

## Rules

- A step of complexity 1 goes to a Sonnet subagent, 2 to 4 to an Opus subagent, 5 to the main agent. The main agent checks each commit.
- Each step can be reverted alone. From 4.2 on, revert the last step first.
- Work in the scratch copy, on a new branch `refactor/dependency-injection` from `refactor/tree-structure`. Merge and push only when the owner says so.
- One commit per step. The build and the tests of the step pass at each commit.
- Never edit a `.vl` file. Never commit in the parent repository.
- The JSON keys, the wire names, the labels and the order of every list that the patch reads do not change.
- An edit over many files is one script that keeps CRLF. The main agent reads the diff.
- Known failures before this plan: `TogglesComposableTests` (3) and `PanelTreeEntriesTests` (2). A step is not allowed to add one.

## What a trial proved

A trial of these changes ran in the scratch copy and was removed.

| Part | Trial | Result |
|---|---|---|
| All of phases 1, 2, 3 and 5.1, plus `Blur`, `GridModifier` and `BeatLFOModulator` of phase 4 | Core suite | 3949 passed. One new failure: the test double of 1.1, as expected. |
| The same | Studio suite | 2619 passed. Only the five known failures (and the trial test itself). |
| 1.1 | Real Studio window: add and remove compositions, clear the undo | All leave the memory but the last one, so the number does not grow. See 1.2. |
| 1.1 | Pouet.cmix, 5 reloads | 0.008 MB for each reload, in place of 6.5 MB. |
| 2.1 | `EnginePatchNamesTests` with the patches of the parent repository | Passed. |
| 3.2 | Both graphs with the validation on | Passed. |

Not tried: the other classes of phase 4, the new tests, and vvvv. Only the owner can prove vvvv.

What the patch asks from the container, read in the `.vl` file: `Project`, `SyncPeer`, `ControlRepository`, `RedisAddressRegistry`
(through the project) and the processors. All are singletons, and none of them changes. The patch makes no item itself.

---

## Phase 1: the memory leak

### 1.1 An item ends its own scope (complexity 4)

Files: `Factories/ControlFactory.cs`, `Prefabs/Item.cs`, `Prefabs/Managers/OwnedControl.cs`, `CollectionSyncTests.cs`,
new `ItemScopeTests.cs`.

```csharp
// Before: ControlFactory. The root provider keeps the control until the process stops.
var control = (IControl)_serviceProvider.GetRequiredService(viewModelType);
if (control is Item item)
    item.TakeValues(_serviceProvider.GetRequiredService<GenericValue<string>>(), ...);
return control;

// After
var scope = _serviceProvider.CreateScope();
try
{
    var services = scope.ServiceProvider;
    var control = (IControl)services.GetRequiredService(viewModelType);
    if (control is Item item)
    {
        item.TakeScope(scope);
        item.TakeValues(services.GetRequiredService<GenericValue<string>>(), ...);
    }
    return control;
}
catch
{
    scope.Dispose();
    throw;
}
```

```csharp
// After: Item. It knows an IDisposable, not the container.
internal void TakeScope(IDisposable scope) => _scope = scope;

// Ends the item and its parts.
internal void Release() => _scope?.Dispose();
```

```csharp
// Before: OwnedControl
if (control is not IDisposable disposable) return;
...
disposable.Dispose();

// After
if (control is not Item item) return;
...
item.Release();
```

Details:

- The scope calls `Dispose` of the item and of each part. Some parts get two calls until step 5.1. A second call does nothing.
- The time to open Pouet.cmix is measured before and after. More than 10 percent slower is a stop and a question.
- A control that is not an `Item` (for example `OutputMapping`) holds no disposable part. Its scope needs no end. A test keeps it so.
- The double `DisposableControl` in `CollectionSyncTests` becomes an `Item` that takes a fake scope.

Tests, in `ItemScopeTests`:

- `Release_OfAnItem_EndsItsParts`
- `Release_Twice_DoesNothingMore`
- `Release_OfABeatModulator_DetachesFromTheMasterBeat`
- `RemoveItem_OfASharedItem_KeepsItsPartsAlive`
- `RemoveItem_ThenClearUndo_LetsTheLayerLeaveTheMemory`
- `ApplySnapshot_TenTimes_KeepsNoOldItem`
- `Create_OfAControlThatIsNoItem_HoldsNoDisposablePart`
- `Create_ThatFails_EndsTheScope`

Existing: `CollectionSyncTests`, `ModifierTests`, `TextureFilterBaseTests`, `UndoManagerTests`, `ProjectSyncTargetTests`,
`SharedItemTests`, `DuplicateItemTests`, `ResetItemTests`, `ControlFactoryTests`, and all `...UndoCommandTests`.

Commit: `Ends the parts of an item when the last list lets it go`

### 1.2 The Studio lets a removed layer go (complexity 3)

Add `RemovedItemMemoryTests` to the Studio tests: real window, add and remove four compositions, clear the undo, collect.
The test allows one that stays, with a comment that says who holds it.

Something holds the last removed composition. It is not the selection of the list: a new selected composition does not free it. Look at the
bindings of the Inspector and at the entries of the tree. When the fix is small and in the Studio, it goes into this step and the test
allows none. Else it stays: one composition does not grow.

Commit: `Tests that a removed composition leaves the memory`

**Owner check, phase 1:**

1. Delete a layer, undo, redo, undo. The layer comes back with its modulators and filters.
2. Delete a layer with a beat modulator, then open another project. The tempo strip still runs.
3. Drag a texture to a second list, delete it in the first. It stays in the second.
4. Open Pouet.cmix three times. Nothing is missing.
5. In vvvv: delete and undo a layer while the engine renders.

---

## Phase 2: dead code and activation

### 2.1 The modifiers lose `ControlRepository` (complexity 2)

Files: `Modulation/Modifier.cs`, the 19 classes in `Modulation/Modifiers`, `Transformation/TransformSRTModifier.cs`.

```csharp
// Before
public ScaleModifier(ModulatorHost modulators, ControlRepository controlRepository, ModifierModeSelector ...)
    : base(modulators, controlRepository, modifierModeSelector.Bindables)

// After
public ScaleModifier(ModulatorHost modulators, ModifierModeSelector ...)
    : base(modulators, modifierModeSelector.Bindables)
```

Tests: `ModifierTests`, `ModulatorHostTests`, `EnginePatchNamesTests` with `CMIX_PARENT_PATCHES`.
Commit: `Removes the unused repository from the modifiers`

### 2.2 `Main` no longer clears the registry (complexity 2)

Files: `ViewModels/Main.cs`, `Core/ControlRegistry.cs`, `Session/ProjectSession.cs` (a comment), `StudioStartupTests.cs`.

```csharp
// Before: the last line of the constructor of Main. The project never activates.
registry.Clear();

// After: no line. The parameter and ControlRegistry.Clear() go too.
```

- `StudioStartup` calls `ActivateAll` after `Main`, so the project and the lists of the session activate there.
- Activating a control two times is safe: `Activate` sets `IsActive`.
- The comment in `ProjectSession` says that `ActivateAll` never runs for the lists. It becomes: `The IDs are on the wire.`
- `Project.Reset` now sends its three values to the peers and makes undo steps, as the output mappings do today. `ClearAll` clears the undo after it. A test proves it.
- Opening a file sends nothing: `ProjectSyncTarget.ApplySnapshot` blocks the messages and the undo.

Tests: `Start_TheStudio_ActivatesTheProject`, `ClearAll_OfASession_LeavesNoUndoStep`, `StudioStartupTests`, `ProjectSessionTests`, `TwoPeerTests`.
Commit: `Activates the project in the Studio`

### 2.3 The engine and the console activate at start (complexity 2)

Files: `Engine/EngineHost.cs`, `CMiX.Console/Program.cs`, `EngineHostTests.cs`.

```csharp
// Before: the project waits until the first item arrives.
provider.GetRequiredService<SyncPeer>().StartAsEngineOnQueue(options, queue, readBatch);

// After
var peer = provider.GetRequiredService<SyncPeer>();
provider.GetRequiredService<ControlRegistry>().ActivateAll();
peer.StartAsEngineOnQueue(options, queue, readBatch);
```

The order matters: the peer builds the project, then the project activates, then messages arrive.

Tests: `Start_OfTheHost_ActivatesTheProject`, `EngineHostTests`.
Commit: `Activates the project in the engine and the console`

**Owner check, phase 2:**

1. Add, play and delete each kind of modifier on an entity.
2. New project, then undo: nothing changes.
3. Studio and engine start with an empty project, then the first layer arrives in vvvv.

---

## Phase 3: the registrations

### 3.1 One registration for each type (complexity 2)

File: `DependencyInjection/CMiXServiceCollectionExtensions.cs`, `CMiXServiceCollectionExtensionsTests.cs`.

```csharp
// Before: Project and MasterBeat get two registrations, and the last one wins.
services.Scan(... .AsSelf().WithTransientLifetime());
services.AddSingleton<Project>();

// After: the singletons come first, and the scan skips them.
services.AddSingleton<Project>();
services.AddSingleton<MasterBeat>();
services.AddSingleton<OutputMappingManager>();
services.AddSingleton<AssetManager>();
...
services.Scan(... .UsingRegistrationStrategy(RegistrationStrategy.Skip).AsSelf().WithTransientLifetime());
```

`Program.cs` of the console, the Studio and the patch ask for these types as before.
`ARCHITECTURE.md` already says that `AssetManager` and `OutputMappingManager` are singletons. Today each request gives a new one.

Tests: `AddCMiXCore_OfEveryType_RegistersItOnce`, `GetRequiredService_OfASingletonControl_GivesOneInstance` (four types), `OutputMappingManagerTests`, `AssetTests`.
Commit: `Registers each control once`

### 3.2 A test builds both graphs (complexity 1)

```csharp
new ServiceCollection().AddCMiXCore()
    .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
```

One test in Core, one in the Studio with `AddCMiXStudio`. Both pass today. A missing registration then fails a test, not a show.
The check does not see a registration made with a lambda or an open generic.

Commit: `Tests that every registered type can be built`

### 3.3 Removes what nothing uses (complexity 1)

| File | Before | After |
|---|---|---|
| `App.axaml.cs`, the test factory of the Studio | `serviceCollection.AddLogging();` | no line |
| `StudioServiceCollectionExtensions.cs` | `new DialogService(..., viewModelFactory: type => provider.GetService(type))` | `new DialogService(...)` |

`MenuMainBindingTests` (2) and `MainWindowClosingTests` (1) pass the same `viewModelFactory`. It goes there too.

Tests: `StudioStartupTests`, `MenuMainBindingTests`, `MainWindowClosingTests`.
Commit: `Removes the unused logging and dialog factory`

### 3.4 The tests start the window as the app does (complexity 2)

Files: `DependencyInjection/StudioStartup.cs`, `Support/TestServiceProviderFactory.cs`.

```csharp
// Before: the last five lines of StudioStartup.Start, copied by hand into the tests.

// After
public MainWindow Start(IResourceDictionary resources)
{
    ...                              // sync, theme, beat animations
    return CreateMainWindow();
}

// Gives the main window its view model and activates every control. The tests start here, with no sync.
internal MainWindow CreateMainWindow() { ... }
```

Tests: `StudioStartupTests`, `MainWindowLayoutTests`.
Commit: `Shares the creation of the main window with the tests`

**Owner check, phase 3:** start the Studio, open the Output mapping panel and the Assets panel, close with unsaved changes.

---

## Phase 4: short constructors

This phase changes no behavior. It is the biggest one, and the plan can stop before it.

What gets shorter: every item, so there is one way to write an item, and a part with six parameters or more. A small part (`Vector2`, `SamplerState`, `Transform2D`)
keeps its constructor: it is already short, and tests build it by hand. `Project` keeps its constructor: it is one per process.

### 4.0 The reference file (complexity 2, no commit)

A throwaway test in the scratch copy writes one text file. For each item type it lists, in order: each property with its
type and label (the parts inside a part too), and the content of `Bindables`, `BindableIntegers`, `Integers`, `Colors`, `Switches`, `Floats` and `Booleans`.
Each item comes from `ControlFactory.Create`, because a modifier fills its host when it loads. Run it before 4.1 and after each step. The two files must be equal. This protects the shader pins, because the patch reads these lists in order.

### 4.1 `PartFactory`, with two filters as the sample (complexity 5)

Files: new `Factories/PartFactory.cs` (with the SPDX header), `CMiXServiceCollectionExtensions.cs` (`AddTransient<PartFactory>()`), `TextureFilterBase.cs`, `Blur.cs`, `Mosaic.cs`, new `PartFactoryTests.cs`.

```csharp
// New. The container makes one for each item, from the scope of the item.
public sealed class PartFactory
{
    public GenericValue<T> Value<T>() => Make<GenericValue<T>>();
    public ModulatableValue<T> Modulatable<T>() => Make<ModulatableValue<T>>();
    public T Make<T>() where T : IControl => _services.GetRequiredService<T>();
    public ModulatorHost MakeModulators() => _services.GetRequiredService<ModulatorHost>();
}
```

```csharp
// Before: Blur. Each value is a parameter, a list entry, a property and a label.
public Blur(ModulatableValue<float> amount, ModulatableValue<float> radius, ModulatableValue<int> samples,
            ... 10 more ...)
    : base(blend, transform2D, sampleMode, samplerState, modulators)
{
    Samples = samples;
    Bindables = new() { amount, radius, mip, reduce, softness };
    Amount.Labeled(nameof(Amount));
    ...
}
public ModulatableValue<float> Amount => Bindables[0];

// After
public Blur(PartFactory parts) : base(parts)
{
    Amount = parts.Modulatable<float>().Labeled(nameof(Amount));
    Radius = parts.Modulatable<float>().Labeled(nameof(Radius));
    Samples = parts.Modulatable<int>().Labeled(nameof(Samples));
    ...
    // The order of the shader pins.
    Bindables = new() { Amount, Radius, Mip, Reduce, Softness };
    BindableIntegers = new() { Samples };
}
public ModulatableValue<float> Amount { get; }
```

```csharp
// After: TextureFilterBase. The old constructor stays until 4.2.
protected TextureFilterBase(PartFactory parts)
{
    Blend = parts.Make<Blend>();
    Transform2D = parts.Make<Transform2D>();
    SampleMode = parts.Value<SampleMode>();
    SamplerState = parts.Make<SamplerState>();
    Modulators = parts.MakeModulators();
}
```

- The list of the shader pins stays written out. The audit showed a sample without it, and that sample was wrong.
- The index properties (`Bindables[0]`) go. An index that is wrong by one is a bug that the compiler does not see.
- `PartFactory` has no label parameter: `Labeled` exists already. A value with no label today gets none.
- The ID, the undo, the sync and the Reset default of a value do not change: the same container makes the same value.

Tests: `PartFactoryTests` (a value sends its change, a list is released with its item), `TextureFilterBaseTests`, `ResetTests`,
`ControlRoundTripTests`, `CaptionBindingTests`, the reference file, and `ProjectFileCompatibilityTests` with a copy of Pouet.cmix.
Commit: `Adds the part factory and uses it in two filters`

**The owner reads the diff of `Blur` and `Mosaic`, and opens vvvv, before 4.2 starts.**

### 4.2 to 4.6 One step for each family

Each step has the tests of 4.1 plus its own. The main agent compares the reference file after each one.

| Step | Family | Complexity | How | Own tests | Commit |
|---|---|---|---|---|---|
| 4.2 | The other 65 filters. Then the old constructor of `TextureFilterBase` goes. | 4 | Script, then by hand for the filters with texture selectors (12) and for `Dither` | `TextureFilterBaseTests`, `TextureFilterApplyTests`, `FactoryPresetsTests`, `FilterValueResetTests`, `ShaderSwitchTests` | `Shortens the constructors of the filters` |
| 4.3 | The 11 sources and `TextureSourceBase` | 3 | By hand | `TextureSourceTests` | `Shortens the constructors of the sources` |
| 4.4 | The 20 modifiers and `Modifier`, `SplitModifier`, `ColorPaletteModifier` | 3 | By hand | `ModifierTests`, `ListPrefabSlotItemIconBrushTests` | `Shortens the constructors of the modifiers` |
| 4.5 | The modulators and their bases | 4 | By hand | `ModulatorTests`, `ModulatableValueTests`, `RedisModulatorTests`, `ModulatorRangeViewsTests`, `RedisModulatorViewTests` | `Shortens the constructors of the modulators` |
| 4.6 | `Composition`, `Layer`, `Entity`, `TextEntity`, `FullscreenQuad`, `Camera`, `LightEntity`, and the big parts: `Mesh`, `Text3DSettings`, `MaterialSettings`, `CameraSettings`, `LightSettings`, `AmbientOcclusion`, `MaskTexture` | 4 | By hand | `ControlRoundTripTests`, `SoloRulesTests`, `VisibilityProcessorTests`, `RenderListProcessorTests` | `Shortens the constructors of the scene items` |

In 4.4, `ColorPaletteModifier` keeps its empty constructor: a test uses it. In 4.5, a Redis modulator keeps `RedisAddressRegistry` as a parameter.

Samples for the two special cases:

```csharp
// 4.4 After: a modifier gives its integers to the host in its own constructor, so the patch sees the same order.
public GridModifier(PartFactory parts) : base(parts)
{
    Count = new ModulatableInteger3(parts.Modulatable<int>(), parts.Modulatable<int>(), parts.Modulatable<int>()).Labeled(nameof(Count));
    ...
    Modulators.Add(CountX, CountY, CountZ);
}

// 4.5 After: a service stays a parameter.
public BeatLFOModulator(PartFactory parts, MasterBeat masterBeat, UndoManager undoManager)
    : base(parts, masterBeat, undoManager)
```

**Owner check, phase 4:**

1. Add one filter of each category. Its card shows the same labels and values as before.
2. Right click a value, then Reset. It takes the default.
3. Bind a modulator to a float, an integer and a toggle. The right value moves in the engine.
4. Open Pouet.cmix. Save it and open it again.
5. In vvvv: no red node, and Mosaic, Blur and Dither react to each slider.

---

## Phase 5: cleanup and end

### 5.1 The hand written `Dispose` methods go (complexity 3)

After phase 1 the scope ends each part, so an item does not pass `Dispose` on.

```csharp
// Before: Layer. A new list that is not typed here is never ended.
public void Dispose()
{
    ModelEntityManager.Dispose();
    CameraManager.Dispose();
    LightManager.Dispose();
    TextureModifierManager.Dispose();
    ModifierManager.Dispose();
}

// After: no method, and no IDisposable on the class.
```

- Goes from 13 classes: `Mesh`, `ColorPaletteModifier`, `Composition`, `Entity`, `FullscreenQuad`, `Layer`, `TextEntity`, `Modifier`, `Camera`, `LightEntity`, `TextureFilterBase`, `TextureSourceBase`, `BeatStepModulator`.
- Stays in 4 classes that detach an event: `BeatTimedModulatorBase`, `ModulatorHost`, `ModulatorOutputWatcher`, `PrefabManager`.
- `Dispose_OfAModifier_KeepsTheModulatorListUsable` and `Dispose_OfAFilterWithSelectors_EmptiesEverySelector` call `Release` and get that name.

Tests: `ItemScopeTests`, `ModifierTests`, `TextureFilterBaseTests`, `EnginePatchNamesTests`.
Commit: `Removes the dispose methods that the scope replaces`

### 5.2 The documents (complexity 1)

| File | Change |
|---|---|
| `ARCHITECTURE.md`, the `AddCMiXCore` paragraph | An item has a scope, and ends it when the last list lets it go. |
| `ARCHITECTURE.md`, the `ControlFactory` line | It and `PartFactory` take `IServiceProvider` in the constructor, and no other class of the Core. |
| `ARCHITECTURE.md`, the table of the layers | "except one factory" becomes "except the two factories". |
| `docs/DEVELOPMENT.md`, "To add a value to a filter" | Step 2 shows `parts.Modulatable<float>().Labeled(...)`. A modifier adds its integers and booleans with `Modulators.Add`. |
| `docs/DEVELOPMENT.md`, the folders | `Factories` holds `PartFactory`. |

Commit: `Documents the scope of an item and the part factory`

### 5.3 The end (complexity 2)

Run the three suites once, `EnginePatchNamesTests` with the patches, and Pouet.cmix. Report the counts. Give the retrospective.
Then ask the owner to merge, and to delete this file.

---

## Risks

| Risk | Step | Guard |
|---|---|---|
| An item is ended while a list or the undo still shows it. | 1.1 | The check of the repository stays as it is. The undo tests and owner checks 1 and 3 of phase 1. |
| A vvvv node uses a constructor or a member that changes. | 2.1, 4, 5.1 | No patch creates these classes today. `EnginePatchNamesTests`, then the owner opens vvvv after 1, 4.1, 4 and 5. |
| The scope makes a big project slower to open. | 1.1 | The measure of Pouet.cmix. |
| A shader pin gets the value of another pin. | 4 | The reference file. |
| A label changes or is lost. | 4 | The reference file and `CaptionBindingTests`. |
| The project sends messages that it did not send before. | 2.2, 2.3 | `TwoPeerTests`, and a new project in owner check 2 of phase 2. |
| Another session edits the same files on `refactor/tree-structure`. | 4 | Phase 4 runs in one go, with no other session on `CMiX.Core/Texturing`. |

## What this plan does not do

- `EngineHost.Dispose` does not dispose its container: the patch can still hold an object of it.
- `ControlFactory` keeps its three jobs (make, name, activate). A split is a separate subject.
- `Main` keeps its 15 parameters after 2.2: it is the root view model, and each one is bound by a view.
- The model classes keep the defaults.
- `.vl` files and `ICameraModifier` stay as they are.

## Order

1, 2, 3, then 4, then 5. Phases 1 to 3 are nine small commits, and the whole plan is seventeen. Each phase can be the last one. Step 5.1 needs only phase 1,
so it can run even when phase 4 does not. When phase 4 does not run, the lines on `PartFactory` in 5.2 do not either.
