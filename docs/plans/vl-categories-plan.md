# Plan: the categories of the engine patch match CMiX.Core

Written 2026-12-11. Nothing of it is done. Remove this file when the plan is finished.

## Purpose

The people who patch the engine for Dataland search a thing in vvvv under the same word as in the C# code.
It also repairs two modifiers of a show, Split and Billboard, that the engine does not find by their name today.

## The rule

A definition in `CMiX.Engine.X` is the engine side of the class in `CMiX.Core.X`.

- A definition with a C# class of the same name goes to the category of that class.
- A helper goes next to the definition that uses it.
- A definition with no C# class moves only when its place is wrong.

```
Before  CMiX.Engine.Animations.LFOModulator              CMiX.Core.Modulation.Modulators.LFOModulator
After   CMiX.Engine.Modulation.Modulators.LFOModulator   CMiX.Core.Modulation.Modulators.LFOModulator
```

## What was checked

A script did every move of phases 1 to 3 in a scratch copy, plus a move of `RenderContext`. `vvvvc` compiled the copy
after each move. No real patch was changed.

- The script does not update the nodes that use a moved definition. So "Red" below is the worst case.
  vvvv can show fewer red nodes when you move by hand with the patches open.
- A red count includes nodes that fail because another node failed. Fix the listed slots first.
- With the pinned slots corrected, the trial compiled with no new error up to the managers (step 2.4), with the moves of steps 3.1
  and 3.2 included. After that, one node (`Factory` in `CMiX_ENGINE.vl`) failed, because of the correction of the script.
  Without that correction, the move of `Factory` gave no error.
- Not found by the trial: three definitions in inner groups (`ModulationResolver`, `BindChannel (PubSub)`,
  `BindChannel (PubSub TimeStamped)`). Their moves have no red count before step 1.5 and 2.1 are done.
- Not checked: `CMiX.Extensions.vl` and `dl_pm.vl`. Their private packages do not load in the scratch copy.
- Not checked: the running engine. A compile does not prove that it runs.

## Two rules of safety

1. **Do not rename a class that has a C# class of the same name.** The engine finds it by that name (`Factory`,
   `GetTypeName`). A move is safe: the category is not part of the search. The same holds for the start
   `ICMiXService` of an interface name.
2. **Nobody edits a `.vl` file on another branch while this plan runs.** Two edits of a patch do not merge well.

## Who does what

The agent does phases 0 to 4 and step 6.1 on the branch, then we discuss. You do phase 5. The agent does not push and does not merge.

A script moves each definition in the file, with the comment above it, and corrects the nodes that name its old category.
It changes no other line. After each step:

1. `vvvvc` compiles the patch. Only the 6 known errors of the parent repository are allowed.
2. The C# that `vvvvc` generates is compared with the C# before the step. Only the names can change.
   So a node that silently takes another definition of the same name shows up.
3. `EnginePatchCategoriesTests` pass with a shorter list. Then one commit.

The "Check in the Studio" of each step is for you, one time, at the end. The running engine is not in the checks of the agent.

## The categories at the end

```
CMiX.Engine               the start and the main loop, RenderContext, the Delegates
  Assets                  the asset resolver
    Meshes
  BaseControls
  Colors                  Color, Ramp
  Compositing             Project, Composition, Layer
  Entities                new
  Factories               new
  IO                      the services only
  Materials
  Modulation              new
    Modifiers             new
    Modulators            new
  Networking              new
  Prefabs
    Managers              new
  Processors              new
  Rendering
    Cameras               new
    Lights                new
    Tiling                new, the only one that C# does not have
  Tempo                   was Animations
  Texturing
    Filters
    Sources
  Transformation
```

Removed: `Animations`, `Layering`, `Modifiers`, `Rendering.Modifiers`, `Materials.Modifiers`.

# Phase 0: Prepare

| Step | Work | Complexity | Done when |
|---|---|---|---|
| 0.1 | The agent makes the branch `refactor/vl-categories` in its own folder `D:\GitHub\CMiX_UI-vl` (a git worktree). Other sessions use `D:\GitHub\CMiX_UI`, so its branch must not change. | 1 | You open `D:\GitHub\CMiX_UI-vl\CMiX.Engine\CMiX_ENGINE.vl` and it shows no new red node |
| 0.2 | The agent adds `EnginePatchCategoriesTests` in CMiX.Core.Tests, with two rules. One: every engine class that `Factory` can create has a C# class with the same name. Two: it is in the same category. The wrong ones of today are in a list, and each step makes the list shorter. | 3 | The test passes, and it fails when one name leaves the list |

Commits: `Adds the plan of the engine categories`, `Tests the categories of the engine patch`.

# Phase 1: The moves with no red node in the trial

### 1.1 Repair Split and Billboard (script)

| Now | New name |
|---|---|
| `Transformation.Split` | `SplitModifier` |
| `Transformation.Billboard` | `BillboardModifier` |

- They move in step 2.2.
- Check in the Studio: add Split to a text entity, and Billboard to an entity. Both change the picture.
- Commit: `Renames the Split and Billboard modifiers of the engine patch`

### 1.2 The C# helper nodes (agent)

```csharp
namespace Main;                      // before, SyncMode.cs
namespace CMiX.Engine.Modulation;    // after
```

| Type | Namespace now | New namespace |
|---|---|---|
| `SyncMode` | `Main` | `CMiX.Engine.Modulation` |
| `ClockLFO` | `CMiX_ENGINEUtils` | `CMiX.Engine.Tempo` |
| `ResolvePath` | `CMiX_ENGINEUtils` | `CMiX.Engine.Assets` |
| `TimestampedChannelSync` | `CMiX_ENGINEUtils` | `CMiX.Engine.Networking` |
| `ObjectsByInterface`, `RegisterServiceAs` | `CMiX_ENGINEUtils` | `CMiX.Engine.IO` |
| `InterfaceNameByPrefix` | `CMiX_ENGINEUtils.CMiX_ENGINEUtils` | `CMiX.Engine.IO` |

- The project keeps its name. `SyncMode.cs` gets the SPDX header.
- Check: `SyncMode` is under `CMiX.Engine.Modulation` in the node browser. A modulator still runs.
- Commit: `Gives the nodes of the engine the namespaces of the engine`

### 1.3 The modulators (script)

| From | To `Modulation.Modulators` |
|---|---|
| `Animations` | `LFOModulator`, `RandomModulator`, `FFTModulator`, `IntegratorModulator`, `TrackingModulator` |
| `Animations` | `BeatLFOModulator`, `BeatRandomModulator`, `BeatStepModulator` |
| `Animations` | `RedisFloatModulator`, `RedisBoolModulator`, `RedisIntModulator` |
| `Animations` | `IEngineModulator`, `IModulatorOutput`, `IModulatorOutputValue`, `ModulatorOutputValue`, `Waves` |
| root | `Cons (IModulatorOutput)` |

- Check in the Studio: add an LFO and a Beat LFO, and assign each one to the opacity of a layer. The value moves.
- Commit: `Moves the modulators of the engine patch to Modulation`

### 1.4 The texture sources (script)

| From | To `Texturing.Sources` |
|---|---|
| `Assets` | `Image`, `VideoPlayer`, `VideoIn`, `SequencePlayer`, `TypeWriter`, `Player` |

- Check in the Studio: an image, a video and an image sequence show in a layer.
- Commit: `Moves the texture sources of the engine patch to Texturing`

### 1.5 The root (script)

| From the root to | Definitions |
|---|---|
| `Factories` | `Factory`, `TypeRegistry`, `InstanceCreation`, `GetTypeName` |
| `Processors` | `EngineControlLookup`, `UpdateOrderLookup`, `ComposableProcessor` |
| `Networking` | `Sync`, `BuildChannelPath`, `Keyspace (Internal)`, `DefaultSyncOptions`, `DefaultRedisClient` |
| `Networking` | `BindChannel (PubSub)`, `BindChannel (PubSub TimeStamped)`, `BindChannel (PubSub TimestampedChannelSync)` |

From `IO` to `Networking`: `Network`, `ICMiXServiceNetwork`, `RedisAddress`, `ICMiXServiceRedisAddress`.

- Look at the node `Factory` in `CMiX_ENGINE.vl` and in `dl_pm.vl`: its category is pinned.
- Check in the Studio: add a layer and an entity. Both show in the engine. Move a Redis Float modulator from Redis.
- Commit: `Sorts the root of the engine patch into folders`

### 1.6 Tempo (script)

- Rename the category `Animations` to `Tempo`. It still holds the definitions of step 2.1.
- Move `Clock` from the root to `Tempo`.
- Check in the Studio: change the BPM. The beat modulators follow.
- Commit: `Renames Animations to Tempo in the engine patch`

# Phase 2: The moves with a few red nodes

### 2.1 The modulated values (script). Red: 2

| From | To `Modulation` |
|---|---|
| `Tempo` | `ModulationResolver`, `GetModulatorByName`, `ModulatedValues`, `MapFloatRange` |
| `BaseControls` | `ModulatableValue`, `ModulatableVector2`, `ModulatableVector2 (Spread)`, `ModulatableVector3` |
| `BaseControls` | `ModulatableValueSpread`, `ModulatableValueToSpread` |
| `Modifiers` | `ModulatableInt3` |

- Red: "The reference is ambiguous", two times. C# also has `Modulation.ModulatableValue`. Look at the two
  `ModulatableValue` nodes with a pinned category, in `AlphaModifier` and in `ComposableVisibilityModifier`.
  Choose the one of `CMiX.Engine`.
- Check in the Studio: modulate a value, a position and the count of a Grid modifier.
- Commit: `Moves the modulated values of the engine patch to Modulation`

### 2.2 The modifiers (script). Red: 2

| From | To `Modulation.Modifiers` |
|---|---|
| `Transformation` | `ScaleModifier`, `RotationModifier`, `TranslateModifier`, `TransformSRTModifier`, `LinearModifier`, `CircularSpreadModifier`, `GridModifier`, `TexCoordModifier`, `FlipModifier`, `BillboardModifier`, `SplitModifier`, `LinearXYZ` |
| `Transformation` | `VisibilityModifier`, `AlphaModifier`, `ComposableVisibilityModifier` |
| `Rendering.Modifiers` | `OrbitModifier`, `TargetModifier`, `ZoomModifier` |
| `Colors` | `ColorModifier` |
| `Compositing` | `ColorPaletteModifier` |
| `Layering` | `RenderRandomEntityModifier` |
| `Modifiers` | `IFXModifier`, `ModifierMode` |

- Red, in `RenderComposable` > `ComputeMask` > `ComposableMask`: the type `AlphaModifier` in `ComposableAlpha`, and the type
  `ComposableVisibilityModifier` in `ComposableVisibility`.
- Check in the Studio: a Grid, a Rotation, a Color, an Orbit on a camera, and an Alpha on a layer.
- Commit: `Moves the modifiers of the engine patch to Modulation`

### 2.3 The colors (script). Red: 3

| From | To `Colors` |
|---|---|
| `Texturing.Filters` | `Ramp` |
| `Compositing` | `Color` |

- `Texturing.Color` is another definition. It stays.
- Red: the node `Ramp` in `Edge`, in `Threshold` and in `GradientMap`.
- Check in the Studio: the ramp of Threshold and of Gradient Map. A color of an entity.
- Commit: `Moves the colors of the engine patch to Colors`

### 2.4 The manager data (script). Red: 2

- Move `ManagerData` from `Modifiers` to `Prefabs.Managers`.
- Red: the node `ManagerData` in `BeatStepModulator` and in `ColorPaletteModifier`. C# has the same name: choose the one of `CMiX.Engine`.
- Check in the Studio: the steps of a Beat Step modulator, and the colors of a Color Palette modifier.
- Commit: `Moves the manager data of the engine patch to Prefabs`

### 2.5 The tiling (script). Red: 2

From `IO` to `Rendering.Tiling`: `TilingInfo`, `ICMiXServiceTilingInfo`, `TFXTilingInfo`, `CameraTilingInfo`, `RenderingTilingInfo`,
`PreviewTilingInfo`, `DummyTilingInfo`, `CalculateTiling`, `ProjectionMatrix`, `TexCoordTiling`.

- Red: the node `TilingInfo` in `DummyTilingInfo`, and the node `ProjectionMatrix` in `ComposableProcessor` > `RenderLayer`.
- The parent repository has four more pinned nodes: see phase 5.
- Check in the Studio: the picture of the composition has the same place and size as before.
- Commit: `Moves the tiling of the engine patch to Rendering`

# Phase 3: The moves with many red nodes

Do this phase on a quiet day. Phases 1 and 2 are complete without it.

### 3.1 The cameras and the lights (script). Red: 9

| From | To |
|---|---|
| `Rendering`: `Camera` | `Rendering.Cameras` |
| `Compositing`: `CameraData`, `SetCameraMode`, `TransformCamera` | `Rendering.Cameras` |
| `Rendering`: `LightEntity`, `CustomLight`, `LightSelector`, `LightHelperSelector` | `Rendering.Lights` |
| `Compositing`: `LightData` | `Rendering.Lights` |

- Red slots, all in two places:
  - `RenderRandomEntityModifier`: the pads `Camera` and `Light`.
  - `ComposableProcessor` > `RenderLayer`: the nodes `NearClip` and `FarClip` in `RenderCamera`, the pad `LightEntity` in
    `RenderAllEntities`, and the pin `Light` of `RenderLights`.
- Check in the Studio: move a camera, change its near clip, change the color of a light.
- Commit: `Moves the cameras and the lights of the engine patch to their folders`

### 3.2 The entities (script). Red: 14

From `Compositing` to `Entities`:

- `Entity`, `TextEntity`, `FullscreenQuad`, `IEngineEntity`
- `EntityData`, `TextData`, `IEntityData`, `ITransformable`, `ITransformableUV`, `IColorable`
- `TransformEntities`, `TransformEntitiesUV`, `ColorEntity`, `VisibilityEntity`, `BillboardEntities`

Two definitions have the name `TextEntity`: a class and a process. Move both.

- Red slots:
  - `RenderRandomEntityModifier`: the pad `Entity`.
  - `ComposableProcessor` > `RenderLayer` > `RenderAllEntities`: the pads `Entity`, `TextEntity` and `FullscreenQuad`, the pin
    of `RenderTextEntity`, the pin of `RenderFullscreenQuad`, and the node `EntityData` in `RenderEntities` > `Visibility`.
  - Two more `EntityData` nodes have `Compositing` pinned.
- Check in the Studio: a mesh entity, a text entity and a full screen quad, each with a modifier.
- Commit: `Moves the entities of the engine patch to Entities`

### 3.3 The two services with a double name (script). Red: 1

| Now | New name | The other one, which stays |
|---|---|---|
| `IO.MasterBeat` | `IO.BeatSource` | `Tempo.MasterBeat` |
| `IO.VideoIn` | `IO.VideoInSource` | `Texturing.Sources.VideoIn` |

- The trap: after the rename, vvvv took the other `MasterBeat` for the node in `CMiX_ENGINE.vl`.
- Choose the two nodes again in `CMiX_ENGINE.vl` and in `dl_pm.vl`.
- Check in the Studio: the beat runs, and a video input shows.
- Commit: `Renames the beat and video services of the engine patch`

# Phase 4: Clean up

| Step | Work | Complexity | Done when |
|---|---|---|---|
| 4.1 | Remove the empty categories `Layering`, `Modifiers`, `Rendering.Modifiers`, `Materials.Modifiers`. | owner | The node browser does not show them |
| 4.2 | Remove the definitions that no read patch uses: `TransformCamera`, `RenderOutputManager`, `ModulationResolver`, `ServiceTemplate`, `BindChannel (PubSub)`, `Delegate2`, `Delegate4`, `Delegate6`, `Delegate7`. Held: you decide for each one after phase 4. | owner | `check-patch.ps1` prints `OK`, `dl_pm.vl` shows no new red node |
| 4.3 | Remove the reference to `C:/DL_work/ga_art_v1/.../VL.CoreLib.dll` in `CMiX_ENGINE.Definitions.vl`. It points to a folder that another machine does not have. | owner | The patch opens with no new red node |
| 4.4 | Empty the list of `EnginePatchCategoriesTests`, and take the dropped names out of `EnginePatchNamesTests`. Write the rule of the categories in `docs/DEVELOPMENT.md`. | 2 | Both tests pass |

Commits: `Removes the empty categories of the engine patch`, `Removes the unused definitions of the engine patch`,
`Removes a machine path from the engine patch`, `Describes the categories of the engine patch`.

# Phase 5: The Dataland patches

These patches use a copy of CMiX in `dl_performance_mode\dependencies\submodules\CMiX`. That copy is from 2026-11-19.
So they will also show changes that this plan did not make.

| Step | Work | Complexity | Done when |
|---|---|---|---|
| 5.1 | **Before phase 1**: point the submodule at today's `refactor/tree-structure`, open `dl_pm.vl`, and write down the red nodes. This is the start state. | owner | We have a list |
| 5.2 | After phase 4: point the submodule at `refactor/vl-categories`. Needs a push of the branch: ask first. | owner | `dl_pm.vl` opens |
| 5.3 | In `CMiX.Extensions.vl`: move `VisitorDataModulator` and `LISAModulator` from `Animations` to `Modulation.Modulators`. | owner | Both modulators run |
| 5.4 | Choose the pinned nodes again: `TilingInfo` in `DatalandTilingInfo` and in `DatalandTilingInfo (Debug)`, `ProjectionMatrix` two times in `TilingDebugView` > `Preview`, `ResolvePath` one time in `CMiX.Extensions.vl` (pinned to `CMiX_ENGINEUtils`). | owner | No red node that is not in the list of 5.1 |
| 5.5 | The live check: a real project on the Primary and on one Replica. | owner | The picture, the tiling, the beat and the Redis values are right |

The launcher of the parent uses vvvv 8.0-0296, and the engine patch was saved with 8.0-0497. Use one version before 5.1.

You do the commits in the parent repository. The agent makes none there.

# Phase 6: Merge

| Step | Work | Complexity | Done when |
|---|---|---|---|
| 6.1 | The three test suites, one time. `check-patch.ps1`, one time. | 1 | All pass |
| 6.2 | Merge `refactor/vl-categories` into `refactor/tree-structure`, remove the worktree, remove this plan. | 2 | You say go after 5.5 |

# What does not move, and why

| Definition | Reason |
|---|---|
| `RenderContext`, `CreateRenderContext`, `RenderOutput`, `CMiXOutputs` | No C# class. The trial of these four gave 73 errors. |
| `IEnginePrefab`, `IEngineModifiable`, `IEngineComposable`, `Modify`, `BuildSpread` | No C# class of that name. They serve several categories. |
| `Prefabs.Repository` | Its C# class is `ControlRepository`. The same name on both sides makes the nodes ambiguous. |
| `Assets.Meshes` | C# says `Assets.Mesh`. C# has a class `Mesh` too, so the plural is clear. |
| `EngineService`, `CoreService`, `Manager`, `Update`, `IEngineControl`, `Delegate`, `Delegate3`, `Delegate5` | They are the start of the engine or serve all of it. |
| The old names `CMiX.Core.Presentation...` | Stored text. A node that is not red is right. |

# References

- [Categories](https://thegraybook.vvvv.org/reference/language/categories.html) and [groups](https://thegraybook.vvvv.org/reference/language/groups.html): a category is part of the name of a node, a group is not.
- [Nodes in C#](https://thegraybook.vvvv.org/reference/extending/writing-nodes.html): the namespace becomes the category.
- [Design guidelines](https://thegraybook.vvvv.org/reference/extending/design-guidelines.html): use the categories that exist.
- [vvvv 6.5](https://thegraybook.vvvv.org/changelog/6.x.html): a node stores the definition that it found, so a new structure breaks less. No page says that a closed patch is updated.
