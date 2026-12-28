# Composable tree plan: one nestable stack for groups, scenes and textures

Written 2026-12-22. Changed on 2026-12-22 after the review and the owner's decisions Q9 to Q12. A report. No code
before the owner says go for a phase.
Design source: the talk of 2026-12-22 and the mockup `docs/ui-kit/mockups/composable-tree.html`.

## Purpose

The operator at Dataland builds and changes a show in the Studio, before a show and between two cues. Today a project
has fixed Compositions that hold fixed Layers, so each new idea needs a new container and many clicks. This plan gives
one concept that nests, the stack, so the operator builds a picture as a pile of paper and paint: few concepts, few
actions, maximum creative speed.

## Questions for the owner

Each question can change the shared design. No step that depends on a question starts before its answer.

| # | Question | Recommendation | Blocks |
|---|---|---|---|
| Q1 | The words in the code. The design says Group and Scene. The code says `Composition` and `Layer`. The Studio already uses the word group for a list entry of the tree (`TreeGroup`, `TreeGroup.GroupsOf`). The word Stack is new in CMiX. Rename `Composition` to `Group`, `Layer` to `Scene`, and name the list of a stack `StackManager`? | Decided by the owner on 2026-12-22: yes, in phase 10 only, together with the removal of the old engine path: one repatch. Until then the code keeps `Composition`, `Layer`, `LayerManager` and `CompositionManager`, and only the texts of the Studio say Group and Scene. The `TreeGroup` types go away in phase 9, so the clash ends before the rename. See Q16 for the engine class names. | 10.2, texts of 9.7 |
| Q2 | A texture is shared between places. Where are its blend, opacity and mask? On the texture, a texture that is in two stacks has the same blend in both. Per place, the stack needs a new table of settings per item. | Decided by the owner on 2026-12-22: on the texture (`Compositing` and `Mask` as parts of the texture), the same in every stack. A user who wants another blend duplicates the texture. | 1.3 |
| Q3 | An entity wears a group or a scene. On the wall each peer renders only its tile of a stack (`docs/tiled-rendering.md`, rule 1). An entity needs the whole picture. So the engine must render a worn composable one more time, not tiled, at a resolution of its own. Is the cost accepted, and which resolution? | Decided by the owner on 2026-12-22: accepted. A worn composable renders whole, as an entity texture does today. It renders two times only when it is on the wall and worn at the same time. Its resolution is the `TextureResolution` part that the shader sources have today, shown in the inspector of the composable under "Worn by" (step 9.8). | Phase 8, 9.8 |
| Q4 | The output weights. The talk says: one weight per output on each root item. Each output has its own resolution and its own tile (`CreateRenderContext` reads `SelectedOutputMapping`, then `GetResolution (FromOutMapping)` and `GetTexCoordTiling`). So an item that shows on two outputs at one time must render two times. | Decided by the owner on 2026-12-22: the output stays a toggle. Phase 7 does the hard switch only: the venue shader reads every UV channel one time, and each root output picture gives the number of its channel as a value. No rebuild, one render. The weights come with the animated output (Later): then an item has one output picture per output that it can reach, and it renders two times only during a fade. See Q13 for the limit under a root filter. | Phase 7, Later |
| Q5 | Modifiers in the new tree. The mockup shows no modifier row. Today a modifier is an entry in a Modifiers group. | Decided by the owner on 2026-12-22, the Blender way: modifiers are rows under their owner, shown when the Modifiers toggle of the filter popover of 9.11a is on (off by default, owner 2026-12-26). A drag of a modifier onto another owner copies it. The values are edited in the inspector. Steps 9.3b, 9.8 and 9.11a follow this, not the first recommendation (inspector only). | 9.3b, 9.8, 9.11a |
| Q6 | The front today. In a composition with two layers, is the first layer of the list (the top entry of the tree) in front on the wall, or behind? And in a filter list, does the top filter run first? | Layers decided by the owner on 2026-12-22: the top layer is in front today, as in the design, so no layer list turns over at load. Filters: the design runs the bottom filter first (Affinity), confirmed by the owner. Filters today, checked by the owner on 2026-12-22 (step 0.1): the top filter runs first. `CheckerBoard` with `Blur` above `Mosaic` gives blocks with hard edges; `Mosaic` above `Blur` gives soft edges. So step 1.5 walks the filter lists of today's model from the top, and step 9.4 turns the filter lists of an old file over at load. (`Threshold` and `Gradient` gave no answer: both colour through a ramp, and the output was flat grey.) | 1.5, 9.4 |
| Q7 | A root filter with state (`Echo`, `Feedback`) runs one time per run of root items. One engine filter then holds the state of two pictures. | Decided by the owner on 2026-12-22: every `Filter` step gets one engine filter of its own, not only the filters with state. A filter keeps its own output texture too, so two runs of one filter in a frame can overwrite each other. The rule holds for a root filter and for the filters of a worn group that is also on the wall (8.5). In the tree the user sees and sets one filter. | 6.2, 8.5 |
| Q8 | The Preview panel shows the selected composition today (`RenderListProcessor.SelectedCompositionId`). What does it show when the selection is a nested item, a texture or a filter? | Decided by the owner on 2026-12-22, the TiXL way: the Preview shows the selected item (a selected filter shows the result up to that filter in its parent). A pin keeps one item in view while the user selects others. The engine renders a nested preview item whole, as a worn composable (Q3). Steps 9.9 and 9.10. | 9.9, 9.10 |
| Q9 | Where is the switch between the old and the new engine path? | Decided by the owner on 2026-12-22: inside the engine patch. The owner flips it by hand on each machine. No Studio toggle, no sync of the switch. During a test with several machines the owner flips each one. The patch is saved with the switch on the old path until the end of phase 8. | 2.1 |
| Q10 | A Solo on an item of a mixed stack. Does it mute the filter rows of that stack? | Decided by the owner on 2026-12-22, the Affinity way: a Solo mutes every other row of the same stack, filter rows included. The children of the soloed row (its own filters, its source row) stay on. This is the rule of today (`VisibilityProcessor.UpdateMutedBySolo`). A hidden item that is soloed stays hidden (`IsHidden` does not change). No test case uses a Solo to show a hidden item. | 1.6, the cases |
| Q11 | One texture at the root and in a group at the same time. It has one `SelectedOutput`. Which output does each place show on? | Decided by the owner on 2026-12-22: the Output setting acts only on a use at the root. A use inside a group follows the output of the group. The inspector shows Output greyed out on such a use, with the output of the group. | 1.4, 9.8 |
| Q12 | Does the Studio write the render list to the Log? | Decided by the owner on 2026-12-22: yes, each time the list changes, when a Preferences toggle is on. Off by default. A setting of the user (`DialogPreferences`), not of the project. | 1.12 |
| Q13 | Decided by the owner on 2026-12-22: accept the rebuild for now. Under a root filter, an output switch can change the count of root output pictures. Example by the rule of 1.7: root `F, A (1), B (1)` is one run and one output picture. Switch B to output 2: two runs, two output pictures. The venue chain changes length, so the venue shader rebuilds one time. Q4 says no rebuild. | Accept the rebuild under a root filter, and pin the limit with the test `OutputPictures_AnOutputChangeUnderARootFilter_ChangesTheCount` (7.1). A fixed count needs one output picture per output for every run, which is the work of the animated output (Later). | 7.1 |
| Q14 | Decided by the owner on 2026-12-22: the word target everywhere in the render list (`TargetCount`, `Debug Target`, `GetWornTarget`, the target viewer). Slot stays the word of the output mappings (`OutputMappingManager.SlotCount`). Was: `RenderStepProcessor.SlotCount` clashed with `OutputMappingManager.SlotCount`. | `TargetCount` (a step writes its `Target`). Other candidates: `TextureSlotCount`, `RenderSlotCount`. | 1.5 |
| Q15 | Decided by the owner on 2026-12-22: `RenderOutputPicture`, and `OutputPictures` for the list. Was: `RenderEntry` used Entry, the CMiX word for a row of a tree or a menu. Which name? | `RenderRoot` (one root picture on the venue mesh). Other candidates: `RenderLayerOut`, `VenuePicture`. | 1.5 |
| Q16 | Decided by the owner on 2026-12-22: Core keeps `Group` and `Scene`, the engine classes are `ComposableGroup` and `ComposableScene`, and `TypeRegistry` learns the two names. Was open: the engine classes `Group` and `Scene` of 10.2 share their names with nodes of VL.Stride, and `TypeRegistry` matches an engine class by name. Defs already uses `Group (Spectral)`, `RootScene` and `SceneTexture`. Keep the names, or give the engine classes other names? | Keep `Group` and `Scene` in Core. Give the engine classes the names `ComposableGroup` and `ComposableScene`, and teach `TypeRegistry` the two names. Other candidate: keep `Group` and `Scene` in the engine and check each node of the patch by its category. | 10.2 |
| Q17 | Decided by the owner on 2026-12-22: `AddItemInNewScene` and `GroupItems`. Was open: The verbs `AddContent` and `GroupItems` of `StackRules`. CMiX has the verb `AddItem` and no verb Group. | `AddItemWithScene` and `AddGroupOf`. Other candidates: `AddContentItem` and `GroupItems`. | 9.2 |

Facts that differ from the brief:

- `ListTreeProject` does not exist in the code. The tree is `ProjectTree` (model hub, `CMiX.Studio.Avalonia/Tree`)
  and `PanelProjectTree` (view, `Views/Tree`). This plan uses these names.
- `UVLayerComposite_ShaderFX.sdsl` is only the blend of two colours with a blend mode. The venue shader is the
  ShaderFX chain that `RenderComposable` builds with it. The pin of `RenderOutput` has the name `UVLayer Composite`.
- The engine has no `Invert` filter (no node and no TextureFX file). The cases use `Mosaic` and `Blur` on `CheckerBoard` (step 0.1: `Threshold` and `Gradient` colour through a ramp and gave flat grey).
- The venue has nine UV channels, `Texcoord0` to `Texcoord8` (`OutputMappingManager.cs`: `Texcoord9` gives a SharpDX
  exception).

## How to test the engine patch

The owner reads this section one time. Every VL step below names the file to load, the case to show, what the owner
sees on the wall or in the Preview, and a failure table. The words step, target and output picture are from The render list.

### The switch

- One new wrapper process in `CMiX_ENGINE.Definitions.vl` (proposed `ComposableSwitch`) holds an If with one Boolean
  `New Path`. Off: the old `ComposableProcessor` runs. On: the new process runs. The two do not run at the same time.
- The two places that call `ComposableProcessor` today call the wrapper: `CMiX.Engine/CMiX_ENGINE.vl` line 757 and
  `dl_pm.vl` line 1050. The owner changes each one time, in step 2.1.
- The owner flips the switch by hand in the patch, on each machine. During a test with several machines, the owner
  flips each one. The Studio does not show the switch and does not sync it.
- The patch is saved with the switch off (old path) until the end of phase 8.

### One desktop

- The owner has one desktop PC and no machines of the venue during the whole plan (owner, 2026-12-22). Every check
  runs on that PC with one engine.
- A check that says "on every peer" or "on each machine" runs one time per tile: the one engine takes the place of
  one machine of the venue and renders only the tile of that machine. The target viewer and `StepsText` show it.
- The real tile of a machine comes from the UV pass of the venue mesh from its projector (docs/tiled-rendering.md
  section 2). The desktop has no venue mesh, so it renders the whole picture. Step 2.3 adds a fake tile, `Debug Tile`,
  so the desktop renders one half of the composition as one machine would. The seam in the blend zone of two real
  projectors waits for the site (2.9 point 1, C5).
- The full show gate before 9.4 is a replay of a full show on the desktop, on the new path.
- Phase 10 waits for the site (see The way back).

### The render list as text

- Core writes the steps of each output as lines (`RenderStepText`, step 1.11), in the form of the examples of The
  render list, with the names of the items.
- `StackCasesFileTests` writes `<case file>.steps.txt` next to each `.cmix` file of the cases.
- The engine shows the same text: the lookup operation `StepsText` (step 2.2). The owner reads its tooltip.
- The Studio writes the same text to the Log each time the list changes, when the Preferences toggle "Write the render
  list to the Log" is on (step 1.12).
- How to read a difference:

| What the owner sees | Which part is wrong |
|---|---|
| The tooltip text equals the `.steps.txt` file, and the wall is wrong. | The patch. |
| The tooltip text differs from the Log text of the Studio. | The sync. |
| The Log text differs from the `.steps.txt` file of an unchanged case. | Core (`RenderStepProcessor`). |

### The target viewer

- One Integer `Debug Target` in the new process (step 2.4). At -1 it does nothing. At n it sends the texture of target n
  to the Preview.
- The owner steps from target 0 up and compares each target with the line of the step that writes it. The first wrong
  target names the wrong step.
- The target viewer becomes the Preview of a selected item later (step 9.10).

### The cases and their twins

- The cases are Core code, so the unit tests and the wall use the same data and no user file is in the repository.
  `StackCasesProject` (new, in `CMiX.Core.Tests/Support`, the pattern of `ProjectWithEveryItem`) builds the cases.
- The test `StackCasesFileTests.Write_TheCases_SavesTheProjectFiles` saves them with `ProjectSerializer` to the folder
  of the variable `CMIX_STACK_CASES`. It takes the output mappings (resolutions and channels of the venue) from the
  `.cmix` file of the variable `CMIX_STACK_BASE`, and writes the cases on top. It is skipped when a variable is not
  set (the pattern of `CMIX_SAMPLE_PROJECTS`).
- No case is hidden. The owner shows one case with its Solo toggle: a Solo on a root group mutes the other root
  groups (Q10).
- A live change that today's Studio cannot make (a move of a filter, a hide of a nested item) is a second variant of
  the case in the file, for example C1b.
- Each case Cn has a twin Tn in today's shapes, with the same picture. The twin has the blend mode `Difference`. The
  owner Solos Cn and Tn together (two Solos keep both visible: `IsHidden_TwoSoloedLayers_KeepsBothVisible`). The
  wall must be black. A shape that shows is the fault. To see the picture of the case, the owner removes the Solo of
  the twin. The twins need the blend between root items, which the old path does not do (step 0.4). The new venue
  chain fixes it in step 2.8, and C0b proves it in 2.9. The twins are used from phase 3 on. Phase 2 compares with the
  switch.
- The pictures have a number or a colour that the owner can read on the wall: `CheckerBoard` with 8 squares across
  the wall, `Mosaic` on `CheckerBoard` (blocks; before the cases are written the owner checks that the default `Mosaic` on the
  default `CheckerBoard` shows blocks that differ from the squares, else the cases set a `CellSize` that does), `TexCoord` (the ramp from 0 to 1) for every seam and tile check, and
  primary colours for the blend checks.

| Case | Stack, top to bottom | Twin (blend `Difference`) | The wall must show | First used |
|---|---|---|---|---|
| C0a Baseline | Group on output 1: `Blur` in `TextureModifierManager`; Scene A (quad with a red `Rectangle`), Scene B (quad with `CheckerBoard`) | None. The switch is the compare. | A blurred red rectangle over a blurred checker, the same with the switch on and off. | 2.3 |
| C0b Outputs and blend | Group P on output 1 (quad with a red `Rectangle`), Group Q on output 2 (quad with `CheckerBoard`); Group R on output 1 (Add, 50 %, quad with a red `SolidColor`) over Group S on output 1 (quad with a blue `SolidColor`) | None. The switch is the compare. | Wall 1: the red rectangle; in the R and S zone the colour (0.5, 0, 1) with the switch on. The old path shows no blend (0.4), so this part has no compare with the switch off. Wall 2: the checker, the same with the switch on and off. | 2.9 |
| C0c Today's parts | Group with an `Alpha` modifier at 50 %: a mask layer (quad with a `Rectangle`, `IsMask`, `AllBelow`), a layer with `Mosaic` in its own filters (quad with `CheckerBoard`), a layer with an entity whose texture `CheckerBoard` has `Blur` in its own filters | None. The switch is the compare. | The same picture with the switch on and off. | 2.9 |
| C1 Filter between two items | Group: red `Rectangle`, `Mosaic`, `CheckerBoard` | Scene (quad with the red `Rectangle`) over Scene (quad with `CheckerBoard`, `Mosaic` in the own filters of the scene) | The checker is in blocks. The red rectangle on top keeps its sharp edges. | 5.2 |
| C1b Filter at the top | Group: `Mosaic`, red `Rectangle`, `CheckerBoard` | Group with `Mosaic` in its `TextureModifierManager` over the two scenes of T1 | The rectangle and the checker are both in blocks: the rectangle has stepped edges. | 5.2 |
| C2 Texture in a stack | Group: red `Rectangle` (Add, 50 %), blue `SolidColor`. No scene. | Scene (Add, 50 %, quad with the red `Rectangle`) over Scene (quad with the blue `SolidColor`) | Blue. Inside the rectangle the colour (0.5, 0, 1). | 3.2 |
| C3 Nested group | Group A: red `Rectangle`, Group B (`Blur`, `CheckerBoard`) | Scene (quad with the `Rectangle`) over Scene (quad with `CheckerBoard`, `Blur` in its own filters) | A blurred checker under a sharp red rectangle. | 4.1 |
| C4 Root filter over two outputs | A file of its own, `root-filter-case.cmix`. Root: T4a, T4b, `Mosaic`, `CheckerBoard` (output 1), red `Rectangle` (output 2) | T4a and T4b, above the filter: two groups with `Mosaic` in their `TextureModifierManager`, a scene with the quad of `CheckerBoard` on output 1, and of the red `Rectangle` on output 2 | Wall 1: the checker in blocks only. Wall 2: the red rectangle with stepped edges only. No part of one picture is on the other wall. | 6.3 |
| C4b Root filter hidden | A file of its own, `root-filter-hidden-case.cmix`: C4 with `Mosaic` hidden, and twins with no filter | Two groups with the quads of C4 and no filter | Both pictures with their own colours. | 6.4 |
| C5 Entity wears a composable | Scene: a cube that wears Group B of C3. Beside it, a cube that wears `CheckerBoard` with `Blur` in its own filters. | None. The second cube is the compare. | The two cubes look the same: the blurred checker, whole on each face, on every peer. | 8.4 |
| C6 Own filters | Group: `CheckerBoard` with `Mosaic` in its own filters, Scene with `Blur` in its own filters (quad with a red `Rectangle`) | Scene (quad with `CheckerBoard`, the texture with `Mosaic` in its own filters) over Scene (quad with the `Rectangle`, `Blur` in its own filters) | The checker in blocks. The rectangle blurred. The checker not blurred. | 6.1 |
| C7 Mask | Group: red `Rectangle` (`IsMask`, `AllBelow`), `Mosaic`, `CheckerBoard` | Mask layer (quad with the `Rectangle`, `IsMask`, `AllBelow`) over Scene (quad with `CheckerBoard`, `Mosaic` in its own filters) | The blocks inside the rectangle only. Black outside. | 5.2 |
| C7b Mask above a filter | Group: red `Rectangle` (`IsMask`, `OneBelow`), `Mosaic`, `CheckerBoard` | Mask layer (`OneBelow`) over Scene (quad with `CheckerBoard`, `Mosaic` in its own filters) | The blocks inside the rectangle only. | 5.2 |
| C8 Hide and Solo in a nested group | Group A: Group B (Scene X with a red `Rectangle` quad, Solo on; `Mosaic`; Scene Y with a `CheckerBoard` quad), Scene Z hidden (quad with a blue `SolidColor`) | Scene (quad with the red `Rectangle`) | The red rectangle only, with sharp edges: the Solo on X mutes `Mosaic` and Y (Q10). No checker, no blue. | 4.1 |
| C9 One texture in two groups | Group A (Add) on output 1: `Gradient`. Group B on output 1: the same `Gradient` item. | Group: Scene (Add, quad with the same `Gradient`) over Scene (quad with the same `Gradient`) | The gradient at two times its brightness. | 3.2 |
| C10 Worn and on the wall | Root: Scene S (a cube that wears Group W), Group W on output 1 (`Echo`, a `Rectangle` that an LFO moves) | None. The owner compares the two trails. | The trail on the wall and the trail on the cube are each of their own picture. No trail of the cube picture shows on the wall picture. | 8.5 |

### The failure tables

Each VL step has one table per case: what the owner sees, and which part is wrong. The first row that matches is the
answer. When no row matches, the owner opens the target viewer and finds the first wrong target.

### The regression line

After each VL step, the owner Solos each earlier case with its twin. Each wall is black. The owner notes three
numbers against step 0.3: the frame time, the count of targets (`TargetCount`, name per Q14) and the video memory.

### The way back

- The VL work of phases 2 to 8 is on a branch. The owner commits the `.vl` files after each green sub step. The way
  back is a checkout of the three patch files: `CMiX_ENGINE.vl`, `CMiX_ENGINE.Definitions.vl` and `dl_pm.vl`.
- Two steps have no way back:
  - Step 1.2: `SyncProtocol.Version` goes from 7 to 8 (the first new part), so an older engine build no longer talks
    to the Studio. Before 1.2: a tag `stack-before-protocol-8` and an export of the last good build.
  - Step 9.4: the filters of a group move into its stack at load. The old path then draws no filter of a group, and a
    file saved after 9.4 does not open right in an older build. Before 9.4: a tag `stack-before-filter-move`, an
    export of the last good build, and one full show replayed on the desktop on the new path (the gate).
- The switch stays on the old path in the saved patch until the end of phase 8.
- Phase 10 removes the old path. It starts only after one show on the new path at Dataland. Until then the switch
  stays, so at the site the owner can flip each machine back to the old path. After 9.4 the old path draws no filter
  of a group: the full way back at the site is then the export of `stack-before-filter-move` with a file saved before
  9.4.

## The design in one page

Agreed in the talk. A change of a rule is a question for the owner.

- Every item of a stack is a composable. Three kinds: Group (today `Composition`, nests at any depth), Scene (today
  `Layer`: entities, cameras, lights, AO, reflection) and Texture (every `ITextureSource`). A texture has blend,
  opacity and mask only when it is in a stack. No container composable holds a source.
- The root stack is the top of the tree. There is no Project row.
- The front is at the top of every stack.
- A filter is a row in a stack. It acts on everything below it in its parent. There is no Filters group row.
- A texture or a scene with filters shows its source as its last row: a `Source` row for a texture, a `Scene` row
  for a scene (it holds the entities, the cameras and the lights). The filter nearest the source runs first. With no
  filter there is no source row.
- To add an entity to a stack makes its Scene in the same action. Ctrl+G groups the selection.
- An entity wears textures, or the texture of any composable.
- Cameras, lights and textures can be in many places, with a mark.
- A root item has an Output setting. Outputs are never parent rows. A drop to the root keeps the output that the item
  was showing on. A nested item keeps no hidden output value.
- The Output setting acts only on a use at the root. A use inside a group follows the output of the group (Q11).
- A Solo mutes every other row of the same stack, filter rows included. The children of the soloed row stay on (Q10).
- A root filter acts on each output separately. Core turns it into one hidden group per run of consecutive root items
  of one output below it, with the filter at the top of each group. The engine sees only groups.
- A filter popover per area (9.11a): toggles for Filters, Entities, Cameras, Lights, Modifiers and "On the wall now". Sources is its own design (9.11b). The output mark is in Later.

## What the code does today

Each line was read on 2026-12-22.

Core (`CMiX.Core`):

| Type | File | What it holds today |
|---|---|---|
| `ComposableBase` | `Compositing/ComposableBase.cs` | `Compositing`, `Mask`, `TextureModifierManager`, `ModifierManager`. Base of `Composition` and `Layer`. |
| `IComposable` | `Compositing/IComposable.cs` | `Compositing`, `Mask`; extends `IModifiable` and `ITextureModifiable`. |
| `Composition` | `Compositing/Composition.cs` | `LayerManager`, `SelectedOutput` (number of the output, from 1), `SelectedOutputMapping`, `Project`. `FromModel` sets `SelectedOutput` to 1 when `SelectedOutputMapping` is null. |
| `Layer` | `Compositing/Layer.cs` | `ModelEntityManager`, `CameraManager`, `LightManager`, `AmbientOcclusion`, `LocalReflection`, `GetSharedItems`, `GetItemsBlockingMove`. |
| `Project` | `Compositing/Project.cs` | `CompositionManager`, `OutputMappingManager`. No filter list. |
| `MaskSettings` | `Compositing/MaskSettings.cs` | `IsMask`, `MaskMode` (`OneBelow`, `AllBelow`), `MaskChannel`, `Invert`. |
| `TextureSourceBase` | `Texturing/Sources/TextureSourceBase.cs` | Media sources (`VideoPlayer`): `TextureModifierManager`, modulators. No blend, no mask. |
| `TextureSourceShaderBase` | `Texturing/Sources/TextureSourceShaderBase.cs` | Shader sources (`BubbleNoise`): `TextureModifierManager`, `TextureResolution`. No blend, no mask. |
| `TextureFilterBase` | `Texturing/Filters/TextureFilterBase.cs` | `Blend`, `SampleMode`, `SamplerState`, `TextureSelectors`. No mask. A filter is an `Item`, so it has `Hidden`. |
| `Entity`, `FullscreenQuad` | `Entities/` | `ITexturable`: `Texture.DiffuseTexture.TextureManager` and `Texture.MaskTexture.TextureManager`. |
| `ListRules.CanHold` | `Prefabs/Managers/ListRules.cs` | One rule per owner type. A filter needs an `ITextureModifiable` owner, a texture needs an `ITexturable` owner. |
| `RenderListProcessor` | `Engine/RenderListProcessor.cs` | `CompositionIds`, `SelectedCompositionId`, `ProjectId`, `GetItemIds(Layer)`, `GetCameraIds(Layer)`, `GetVisibleIds`, `GetTextureSourceIds(Guid)`. Its constructor takes `Project`, `VisibleItemsProcessor` and `TextureListProcessor`. The patch calls each member one time. |
| `TextureListProcessor` | `Engine/TextureListProcessor.cs` | The textures of one composition. `IsUnder` goes up from list to owner and stops at the first `Composition`. |
| `VisibilityProcessor` | `Engine/VisibilityProcessor.cs` | `IsHidden = prefab.Hidden.Value \|\| mutedBySolo.Contains(id)`. A Solo mutes every other item of each list that holds the soloed item. |
| `UpdateOrderProcessor` | `Engine/UpdateOrderProcessor.cs` | Rows of types: modulators, modifiers, textures, entities, `Layer`, `Composition`, `Project`. |
| `PrefabManager.CopyOf` | `Prefabs/Managers/PrefabManager.cs` | A copy of a `Composition` gets new textures. Every other copy shares its textures. The copy keeps only the ids of `ControlRepository.Textures` (`ITextureSource` only). |

Three failures of today's code with the new shapes, each proved by a line:

- A filter cannot go into the root stack. `ListRules.CanHold(typeof(Project), typeof(Blur))` is false:
  `(isFilter && typeof(ITextureModifiable).IsAssignableFrom(ownerType))`, and `Project` is not `ITextureModifiable`.
- A texture cannot go into a stack. `ListRules.CanHold(typeof(Composition), typeof(BubbleNoise))` is false:
  `(isTexture && typeof(ITexturable).IsAssignableFrom(ownerType))`, and `Composition` is not `ITexturable`.
- A texture under a nested group is never drawn. `TextureListProcessor.IsUnder` returns at the first composition:
  `if (list.Owner is Composition composition) return composition.ID == compositionId;`, and the engine asks only for
  the root ids (`RenderListProcessor.CompositionIds`). Step 1.8 adds the test first.

Engine (`CMiX.Engine/CMiX_ENGINE.Definitions.vl`), verified by the names of the nodes:

- `ComposableProcessor` (banner at line 57184). It takes `EngineService` as an input pin. `CMiX_ENGINE.vl` line 757
  and `dl_pm.vl` line 1050 call it. Its main patch, per composition: `DrawTextures`, then `LayerManager` and `Items`,
  per layer `RenderLayer`, `TextureFXManager`, `SetTexture`; then `RenderComposition`, `TextureFXManager`,
  `SetTexture`. Then one `RenderComposable` over `Compositions` with the pins `Composables` and `Tex Coord`, then
  `RenderOutput` (pins `Composition Texture` and `UVLayer Composite`), then `SetOutput` on `Project`.
- `Preview (Internal)` is a part of `ComposableProcessor`. It reads `SelectedComposition`, then `Render` of the engine
  `Composition`. Only the old path fills that texture with `SetTexture`.
- `Tile (Internal)` makes the `Tex Coord` of each composition from its render context (`TextureCoordinate`,
  `RenderingTilingInfo`, `UVParameters`, then `Reverse`).
- `RenderComposition (Internal)`: `RenderTexture`, `FullscreenQuadRenderer`, `RenderComposable`,
  `Background (Composable)`, `TEXCOORD` with `FromValue`.
- `RenderComposable`: `ForEach (Max)` with `NextComposables`, `ComposableMask`, `ComposableAlpha`,
  `ComposableVisibility`, `MaskSetAlpha`, `UVLayerComposite`, `NormalBlend`, `GetBlendParameters (FromComposition)`.
  It reads `Compositing` and `Mask` through the Core interface `IComposable`, and `ModifierManager` through
  `IModifiable`. So a texture source that is an `IComposable` fits. The engine texture sources are not
  `IEngineComposable`, so a copy must take Core items plus a spread of textures.
- `CreateRenderContext`: reads `SelectedOutputMapping`, then `GetResolution (FromOutMapping)`,
  `GetTexCoord (FromOutputMapping)` (it reads `TexcoordSemantic`) and `GetTexCoordTiling`. So the resolution and the
  tile of a picture come from its output.
- `TextureFXManager`: takes one `ITextureModifiable` view model and a texture, and runs `ForEach` over
  `TextureModifierManager` `Items`. It takes each filter from the lookup `Items` and calls its operation `Filter`. The
  state and the output texture of a filter are in the engine class of the Core item, one per Core id.
- `DrawTextures`: `TextureSources` of the lookup, `TextureSpace`, `Render`, `TextureFXManager`, `SetTexture`. So the
  own filters of a texture run here.
- `EngineControlLookup`: operations `Compositions`, `SelectedComposition`, `TextureSources`, `LayerItems`,
  `CameraItems`, `Project`, `Items`. It calls `CompositionIds`, `SelectedCompositionId`, `GetTextureSourceIds`,
  `GetItemIds`, `GetCameraIds`, `GetVisibleIds`, `ProjectId`.
- The engine classes `Composition` and `Layer` implement `IEngineComposable` (operation `Render`) and have a
  `Texture` slot with `SetTexture`. `TypeRegistry` finds the engine class of a Core item by the name of its type
  (`GetTypeName`, `Name`, `IsAssignableTo`, `IEnginePrefab`).
- The entity texture (`Texture` definition): `DiffuseTexture`, `MaskTexture`, `RenderTexture`, `ComputeTexture`.
  No blend between the textures of an entity.

Parent repository (`D:\GitHub\dl_performance_mode`):

- `dependencies/extensions/CMiX.Extensions.vl`: `DatalandPrimaryOutput`, `DatalandEditorOutput` and
  `DatalandReplicaOutput` draw the venue mesh (`Mesh`, `MeshRenderer`, `RenderEntity`, `TilingInfo`). The patch names
  `RenderOutput` (4), `Composition Texture` (3), `UVLayer Composite` (3) and `TEXCOORD` (4).
- `dl_pm.vl`: names `ComposableProcessor` (1) and the engine class `CMiX.Engine.Compositing.Composition` (2).

Facts that this plan does not prove. A step proves each one before a step uses it:

| Fact | Proved in |
|---|---|
| Which filter of a list runs first today. | 0.1 |
| The delay of an output switch comes from the rebuild of the venue shader. | 0.2 |
| A group and its duplicate with the blend `Difference` give a black wall. | 0.4 |
| A filter with `Hidden` true is not in the lookup `Items` (`VisibleItemsProcessor.GetVisibleIds` leaves it out). | 1.6, test `GetVisibleIds_AHiddenFilter_IsNotListed` |
| `ComposableAlpha` and `ComposableVisibility` find the modifiers of a texture from its view model only. | 3.2 |
| A value change inside `Transactions.Begin()` joins the undo step of a list move. | 9.2 |
| Every claim about Avalonia in phase 9 (a layout, a pseudo class, a pixel place). | A probe test in the step, before the owner reads the result. |

## The render list

Pattern: a flat command list, as the display list of a compositor. Reference: the render pass list of a frame graph.
The simplest option is good enough here: Core walks the tree, the engine runs a list. VL has no recursion.

Core gives the engine, for each render context, one flat list of steps in render order. A step writes one texture
target. A later step reads the targets of earlier steps. All names here are new. `TargetCount` and `RenderOutputPicture` wait for
Q14 and Q15.

```csharp
// CMiX.Core/Engine/RenderStepKind.cs
public enum RenderStepKind
{
    Scene,     // Render one scene, then its own filters.
    Texture,   // Take the picture of one texture source. DrawTextures made it, with its own filters.
    Blend,     // Blend the items over the target below them.
    Filter,    // Run a row of filters on one target.
}

// CMiX.Core/Engine/RenderStep.cs
public sealed record RenderStep(
    RenderStepKind Kind,
    Guid ItemId,                  // The scene, the texture or the group. Empty for a hidden group.
    int Target,                   // The target that the step writes.
    int Source,                   // Blend: the target under the items. Filter: the target that it reads. -1 for none.
    IReadOnlyList<Guid> ItemIds,  // Blend: the items, back first. Filter: the filters, the first to run first.
    IReadOnlyList<int> Targets);    // Blend: the target of each item.

// CMiX.Core/Engine/RenderOutputPicture.cs. One picture on the venue mesh.
public sealed record RenderOutputPicture(Guid ItemId, int Target, int Output);

// CMiX.Core/Engine/RenderStepProcessor.cs
public class RenderStepProcessor
{
    public IReadOnlyList<int> Outputs { get; }                    // The render contexts: the worn ones first (negative), then the outputs in use.
    public IReadOnlyList<RenderStep> GetSteps(int output);        // In render order.
    public IReadOnlyList<Guid> GetTextureSourceIds(int output);   // The textures that the steps of the context read.
    public IReadOnlyList<RenderOutputPicture> OutputPictures { get; }            // Back first.
    public int TargetCount { get; }
}
```

The steps are per render context because the resolution and the tile are per context. A venue output is a context
with its number, from 1. A worn composable is a context of its own with a negative number (-1, -2, ...), at its own
resolution, not tiled (phase 8). The engine loop has two fixed levels, as today: for each context, for each step.

One example. The stack of the group `Background` of the mockup, top to bottom: `Cube` (scene), `vignette.png`
(texture, mask), `BubbleNoise` (texture), `Kuwahara` (filter), `Clouds` (group).

```
Scene   Cube         -> 0
Texture vignette.png -> 1
Texture BubbleNoise  -> 2
...                          the steps of Clouds end with:
Blend   Clouds       -> 5    items of Clouds, back first
Blend   (run)        -> 6    Source -1, ItemIds [Clouds], Targets [5]
Filter  [Kuwahara]   -> 7    Source 6
Blend   Background   -> 8    Source 7, ItemIds [BubbleNoise, vignette.png, Cube], Targets [2, 1, 0]
Picture Background, target 8, output 1
```

The rules of the walk:

- A hidden item, an item muted by solo (`VisibilityProcessor.IsHidden`) and a hidden list (`PrefabManager.Hidden`)
  give no step. A hidden filter gives no step: this is the bypass of the Later section, for free.
- A Solo mutes every other row of its stack, filter rows included. The own filters and the source of the soloed row
  stay on (Q10).
- A filter splits its stack. The items below it blend to one target, the filter runs on that target, and the result is
  the `Source` of the blend of the items above it. Filters that touch are one `Filter` step.
- The own filters of a scene or a texture (its `TextureModifierManager`) run inside its `Scene` or `Texture` step,
  as today.
- A root filter: from the bottom of the root stack to the top, each root filter replaces the output pictures below it with
  one hidden group per run of consecutive output pictures of one output. A hidden group is a `Blend` step and a `Filter`
  step with an empty `ItemId`. Its output picture has normal blend and full opacity.
- A mask item (`MaskSettings.IsMask`) stays an item of its `Blend` step. The engine applies it, as today.
- The output of a use: a use at the root shows on `SelectedOutput` of its item. A use inside a group shows on the
  output of the root item above it (`OutputRules.OutputOf`, Q11).

## Names

Kept, with the reason:

| Name | Reason |
|---|---|
| `ManagerData.Items`, `ID`, `SelectedIndex`; `PrefabManager.SelectedItem`, `ManagerData`; `ControlRepository.Controls`, `GetControl` | The VL patches use them. No change in this plan. |
| `ComposableBase`, `IComposable`, `CompositingSettings`, `MaskSettings`, `TextureModifierManager`, `ModifierManager` | The engine reads them, and the word Composable is the word of the design. |
| `Composition`, `Layer`, `LayerManager`, `CompositionManager`, `ModelEntityManager`, `CameraManager`, `LightManager` | Kept until phase 10 so that the old path runs. Then see Changed. |
| `SelectedOutput`, `Composition.SelectedOutputMapping`, `OutputMapping.TexcoordSemantic` | `CreateRenderContext` and `GetTexCoord (FromOutputMapping)` read them. `SelectedOutput` keeps its name when it moves to the base class, so its part ID stays. |
| `TextureSourceShaderBase.TextureResolution` | A shader source keeps its own part. Step 8.2 adds the same name to `ComposableBase` only: a shader source does not derive from `ComposableBase`, so the two do not meet. |
| `RenderListProcessor` and its members, `TextureListProcessor.GetTextureSourceIds(Guid)` | The old path. Removed in 10.1. |
| `PrefabManager.CopyOf` | The rule stays: a copy of a group gets its own textures. Step 8.1 adds: a copy of an entity shares the composables that it wears. |
| `Layer.GetItemsBlockingMove` | The rule stays: the siblings are the items of the stack that the scene leaves. |

Added, all new, each a proposal (candidates in brackets):

| Name | Where | What |
|---|---|---|
| `IStack` | `CMiX.Core/Compositing` | The role "owns a stack": `PrefabManager Stack { get; }`. `Project` and `Composition` have it. `ListRules`, `RenderStepProcessor` and the tree ask for it. (`IStack`, `IStackOwner`, `IComposableList`) |
| `RenderStepProcessor`, `RenderStep`, `RenderStepKind`, `RenderOutputPicture` | `CMiX.Core/Engine` | The render list. Family: `RenderListProcessor`. (`RenderStepProcessor`, `RenderOrderProcessor`, `StackListProcessor`). `RenderOutputPicture` and `TargetCount` per Q15 and Q14. |
| `RenderStepProcessor.GetWornTarget` | `CMiX.Core/Engine` | The target of a worn composable, -1 when no entity wears it. (`GetWornTarget`, `GetTargetOfWorn`) |
| `RenderStepText` | `CMiX.Core/Engine` | The render list as lines of text. Static, pure functions. (`RenderStepText`, `RenderListText`) |
| `ComposableBase.TextureResolution` | `CMiX.Core/Compositing` | The resolution of a worn composable (Q3). The name of the shader sources. |
| `OutputRules` | `CMiX.Core/Rendering` | The rules of the output of an item: the output that a place shows on, the output after a move, a use that follows its group. Pattern `...Rules`. |
| `StackRules` | `CMiX.Core/Compositing` | The rules of the stack actions: add content with its scene, group the selection, move with the output rule. The verbs per Q17. |
| `ComposableLoopRules` | `CMiX.Core/Compositing` | Refuses a composable that would render itself. Family: `TextureLoopRules`. |
| `Project.PreviewItem` | `CMiX.Core/Compositing` | The id of the item that the Preview shows, a synced value (Q8). (`PreviewItem`, `PreviewItemId`) |
| `InterfaceSettings.LogRenderList`, `InterfaceState.LogRenderList` | `CMiX.Studio.Avalonia/Shell/Settings` | The Preferences toggle of Q12, off by default. Family: `ShowKeyHints`. (`LogRenderList`, `WriteRenderListToLog`) |
| `RenderStepLog` | `CMiX.Studio.Avalonia/Shell/Logs` | Writes the render list to the `Log` after each change, when the toggle is on. Family: `ExpressionErrorWatcher`, `LutErrorWatcher`. (`RenderStepLog`, `RenderListWatcher`) |
| `StackCasesProject`, `StackCasesFileTests`, `RenderStepProcessorTests`, `RenderStepTextTests`, `OutputRulesTests`, `StackRulesTests`, `ComposableLoopRulesTests` | `CMiX.Core.Tests` | The test project and the tests. |
| `CMIX_STACK_CASES`, `CMIX_STACK_BASE` | Test variables | The folder of the case files, and the base `.cmix` file with the output mappings of the venue. |
| `ComposableSwitch` | Engine, VL process | The wrapper with the switch `New Path` (Q9). (`ComposableSwitch`, `RenderPathSwitch`) |
| `StackProcessor` | Engine, VL process | The new loop beside `ComposableProcessor`. (`StackProcessor`, `RenderStepRunner`) |
| `Outputs`, `Steps`, `OutputPictures`, `TextureSourcesOfOutput`, `StepsText` | Engine, operations of `EngineControlLookup` | The render list in the lookup. The names follow `Compositions` and `TextureSources`. |
| `Debug Target` | Engine, pin of `StackProcessor` | The target viewer. |
| `Tree.Group` | Studio shortcuts | Ctrl+G. No key uses G today (searched in `CMiX.Studio.Avalonia`, `CMiX.UI` and `docs/DEVELOPMENT.md`). |

Changed, in phase 10 only (Q1):

| Old | New | Compiler does not check |
|---|---|---|
| `Composition`, `CompositionModel` | `Group`, `GroupModel` | `$type` of the project file, the engine class name that `TypeRegistry` matches (Q16), the views `Composition.axaml`, `SettingsComposition.axaml`, `TabComposition.axaml`, `dl_pm.vl`. |
| `Layer`, `LayerModel` | `Scene`, `SceneModel` | `$type`, the engine class name (Q16), the views `Layer.axaml`, `TabLayer*.axaml`, `TabLayers.axaml`, `TreeLayers.cs` (a different meaning: check before the rename). |
| `Composition.LayerManager`, `Project.CompositionManager` | `StackManager` | The JSON keys, the part IDs (they come from the property name), the VL nodes `LayerManager` (2) and `CompositionManager` (1). |

## Phases

Complexity: 1 goes to a Sonnet subagent, 2 to 4 to an Opus subagent, 5 to the main agent. A step marked VL is done
by the owner in vvvv: the agent writes no patch XML. For a VL step the complexity says how much of the patch
changes. An owner step has complexity 1. Each step is one commit. The tests of a step are tier 1: the named tests
plus `TestNameTests`. Each VL step ends with the regression line (How to test the engine patch) and a commit of the
`.vl` files by the owner.

### Phase 0: proofs before the work (4 steps)

**0.1 The filter order today. Complexity 1. Owner, no code.**
Done on 2026-12-22: the top filter runs first today (see Q6). The test: an entity with a `CheckerBoard` texture, `Blur`
above `Mosaic` in its filters. Hard block edges: the top filter runs first. Soft block edges: the bottom filter runs
first. Then the two filters swap places, and the edges must change.
Result: one line in this plan under Q6. When the top filter runs first today, step 1.5 walks the filter lists from
the top, and step 9.4 turns the filter lists of an old file over at load. The layers do not turn over (Q6).

**0.2 The delay of an output switch. Complexity 1. Owner, no code.**
The owner switches `SelectedOutput` of a composition on the wall and counts the frames of the freeze, three times.
Done on 2026-12-22 on the desktop: no freeze is visible when the output changes from the Studio. The desktop mesh has
no UV channel for output 2, so the venue shader may not rebuild there as it does at Dataland, where the owner saw a
delay before. Step 7.3 checks the freeze again at the site.
The test needed an engine fix first: `TilingInfo.GetTexCoordTiling` now uses `GetValueOrDefault`, with the first
value of the dictionary as the default, so an output with no UV channel in the mesh no longer crashes
`CreateRenderContext`. Step 2.3 keeps this fallback.

**0.3 The baseline numbers. Complexity 1. Owner, no code.**
The owner opens a real show project in a Release build and notes the frame time and the video memory of the engine
on the desktop.
Result: the two numbers. Every regression line compares with them.

**0.4 The twin method on the old path. Complexity 1. Owner, no code.**
Done on 2026-12-22: the twin method fails on the old path. Two compositions on one output never blend today: with
`Difference` or `Add` on either one, the output does not change, and each one alone shows the same picture. The blend
of the composition reaches `UVLayerComposite` (`GetBlendParameters (FromComposition)`), but the result is not the blend
of the two. Two layers in one composition blend right: a layer copy with `Difference` gives black. The owner decided
to fix the blend between root items in the new venue chain (step 2.8). The twin method starts after 2.9.

### Phase 1: Core, the stack model and the render list (12 steps)

The old path is not touched. No VL node turns red: no name changes. `SyncProtocol.Version` goes from 7 to 8 in
step 1.2, the first step that adds a part. This is the first point of no return (How to test the engine patch, The way
back). The Studio and the engine update together.

**1.1 `IStack` and the rules of a stack. Complexity 2.**

```csharp
// Before, ListRules.CanHold
|| (isFilter && typeof(ITextureModifiable).IsAssignableFrom(ownerType))
|| (isTexture && typeof(ITexturable).IsAssignableFrom(ownerType))

// After
var isStack = typeof(IStack).IsAssignableFrom(ownerType);
...
|| (isFilter && (isStack || typeof(ITextureModifiable).IsAssignableFrom(ownerType)))
|| (isTexture && (isStack || typeof(ITexturable).IsAssignableFrom(ownerType)))
```

```csharp
// New, Compositing/IStack.cs
public interface IStack
{
    PrefabManager Stack { get; }
}

// Composition.cs and Project.cs: an explicit member, so ItemIds does not see a second part.
PrefabManager IStack.Stack => LayerManager;         // Composition
PrefabManager IStack.Stack => CompositionManager;   // Project
```

Tests: `ListRulesTests` gets `CanHold_AFilterInTheRootStack_IsTrue`, `CanHold_ATextureInAGroup_IsTrue`,
`CanHold_AGroupInAGroup_IsTrue`. `UniqueIdTests` stays green (the explicit member adds no part).
Studio: no visible change.

**1.2 The output on every composable, `OutputRules`, and the load. Complexity 3. Point of no return 1.**
Before this step: the tag `stack-before-protocol-8` and an export of the last good build.

```csharp
// Before, Composition.cs
public GenericValue<int> SelectedOutput { get; set; }

// After, IComposable.cs and ComposableBase.cs (the model property moves to ComposableModelBase)
// The number of the output, from 1. 0 for an item that is not in the root stack.
GenericValue<int> SelectedOutput { get; }
```

```csharp
// Before, Composition.FromModel
if (SelectedOutputMapping is null)
    SelectedOutput.Value = 1;

// After: 0 is the value of a nested item and stays.
if (SelectedOutput.Value != 0 && SelectedOutputMapping is null)
    SelectedOutput.Value = 1;
```

```csharp
// New, Rendering/OutputRules.cs
public class OutputRules
{
    // The output that the items of a stack show on: the output of the root item above the stack.
    public int OutputOf(PrefabManager stack);
    // The output of an item after a move: the shown output in the root stack, 0 in every other stack.
    public int OutputAfterMove(PrefabManager source, PrefabManager target);
}
```

`Composition.SelectedOutputMapping` stays for the old path. `CompositionModel.SelectedOutput` moves to
`ComposableModelBase` with the same JSON key and the default `new(1)` for a composition, `new(0)` for a layer.
`SyncProtocol.Version` becomes 8 (the new part `SelectedOutput` on `Layer`).
Before the step: `ProjectFileCompatibilityTests` with `CMIX_SAMPLE_PROJECTS`.
Tests: `OutputRulesTests` (`OutputOf_ANestedStack_GivesTheOutputOfItsRootItem`,
`OutputAfterMove_ToTheRoot_KeepsTheShownOutput`, `OutputAfterMove_IntoAGroup_GivesZero`),
`CompositionTests.FromModel_ANestedGroup_KeepsOutputZero` (it loads two times: the second load also gives 0),
`ModelNamesTests`, `ControlRoundTripTests`, `UniqueIdTests`.
Studio: the Output setting of a composition still works. An old project opens with each composition on its output.

**1.3 A texture source is a composable. Complexity 3. Depends on Q2.**

```csharp
// Before
public abstract partial class TextureSourceBase : Item, ITextureModifiable, IModulatable, IDisposable
public abstract partial class TextureSourceShaderBase : TextureShaderBase, ITextureSource

// After: both get the parts of a composable.
public abstract partial class TextureSourceBase : Item, IComposable, IModulatable, IDisposable
public abstract partial class TextureSourceShaderBase : TextureShaderBase, ITextureSource, IComposable
// in both constructors
Compositing = parts.Make<CompositingSettings>();
Mask = parts.Make<MaskSettings>();
ModifierManager = parts.Make<PrefabManager>();
SelectedOutput = parts.Value<int>();
```

The models get the same four properties: `TextureSourceShaderModel`, and each model of a media source
(`VideoPlayerModel` and the others that derive from `ItemModel`; the step lists them first, and a shared base
record for them is a question when there are more than two).
`AlphaModifier` and `ComposableVisibilityModifier` have `[ModifierPanel(typeof(IComposable))]`, so the Add menu of a
texture offers them after this step. `TreeGroup.GroupsOf` adds a Modifiers group for each `IModifiable`, so each
texture in today's tree also gets a Modifiers group row. It goes in phase 9 (Q5).
Before the step: `ProjectFileCompatibilityTests` with `CMIX_SAMPLE_PROJECTS`.
Tests: `ModelNamesTests`, `UniqueIdTests`, `ControlRoundTripTests`, `TwoPeerTests` for one shader source and one
media source, `DuplicateItemTests`, `ResetTests`.
Studio: 1. A texture opens as before. 2. Its Add Modifier menu shows Alpha and Visibility. 3. A texture shows a
Modifiers row in the tree. 4. An old project opens (the new parts take their defaults).

**1.4 The output of a shared use. Core, complexity 3. Depends on Q11.**
One texture can be at the root and in a group. It has one `SelectedOutput`. The value acts only on its use at the
root. A use in a group follows the output of the group.

```csharp
// Before, OutputRules (step 1.2)
public int OutputAfterMove(PrefabManager source, PrefabManager target);

// After
// The output of one use: SelectedOutput at the root, the output of the group above it in any other stack.
public int OutputOf(IControl item, PrefabManager stack);
// True for a use in a group: the inspector shows Output greyed out, with the output of the group.
public bool FollowsItsGroup(PrefabManager stack);
// A move into a group gives 0 only when the item has no other use at the root.
public int OutputAfterMove(IControl item, PrefabManager source, PrefabManager target);
```

Tests: `OutputRulesTests` (`OutputOf_AUseInAGroup_IgnoresTheOutputOfTheItem`,
`OutputOf_AUseAtTheRoot_GivesTheOutputOfTheItem`,
`OutputAfterMove_IntoAGroupWithAnotherUseAtTheRoot_KeepsTheOutput`, `FollowsItsGroup_TheRootStack_IsFalse`).
Studio: no visible change.

**1.5 The render list of today's shape. Complexity 4. Depends on 0.1.**
New files: `RenderStepKind.cs`, `RenderStep.cs`, `RenderOutputPicture.cs`, `RenderStepProcessor.cs`, and the registration
`services.AddSingleton<RenderStepProcessor>();` in `AddCMiXCore`, next to `RenderListProcessor`.
This step handles: root groups, their scenes, the own filters of a scene (inside its `Scene` step), and the filters
in `Composition.TextureModifierManager` as one `Filter` step on top of the stack. The filter order comes from 0.1.

```
// Composition "Main" on output 1: filters [Blur]; layers, top first: B, A (B in front)
Scene  A       -> 0
Scene  B       -> 1
Blend  Main    -> 2   Source -1, ItemIds [A, B], Targets [0, 1]
Filter [Blur]  -> 3   Source 2
OutputPictures: (Main, 3, 1)
```

Tests, `RenderStepProcessorTests`: `GetSteps_TwoScenesInAGroup_BlendsThemBackFirst`,
`GetSteps_AGroupWithFilters_RunsThemAfterTheBlend`, `GetSteps_AHiddenScene_LeavesTheListAndComesBack` (it calls
two times: hide, then show), `GetSteps_ASoloOnAScene_ListsOnlyTheSoloedScene`, `Outputs_TwoGroupsOnTwoOutputs_ListsBoth`,
`OutputPictures_TwoGroups_AreBackFirst`, `GetSteps_AHiddenGroup_GivesNoStepOfItsItems`.
Studio: no visible change.

**1.6 Textures, nested groups and filters between items. Complexity 4.**
The walk takes every `IComposable` and every `ITextureFilter` of an `IStack`. A texture gives a `Texture` step, a
nested group gives its own steps and one `Blend`, a filter splits the stack (see The render list).

```
// Group: Rectangle, Mosaic, CheckerBoard (case C1)
Texture CheckerBoard -> 0
Blend   (run)        -> 1   Source -1, ItemIds [CheckerBoard], Targets [0]
Filter  [Mosaic]     -> 2   Source 1
Texture Rectangle    -> 3
Blend   Group        -> 4   Source 2, ItemIds [Rectangle], Targets [3]
```

Tests: `GetSteps_AFilterBetweenTwoItems_ActsOnTheItemBelowOnly`, `GetSteps_TwoFiltersThatTouch_AreOneStep`,
`GetSteps_ATextureInAStack_GivesATextureStep`, `GetSteps_AGroupInAGroup_BlendsTheInnerGroupFirst`,
`GetSteps_AFilterAtTheBottom_GivesNoStep` (nothing is below it), `GetSteps_AHiddenFilter_GivesNoStep`,
`GetSteps_AnEmptyGroup_GivesNoStep`, `GetSteps_AMaskAboveAFilter_MasksTheFilteredTarget`,
`GetSteps_ATextureInTwoGroups_GivesATextureStepInEach`, `GetSteps_ASoloInAStack_MutesTheSiblingFilters`,
`GetSteps_ASoloOnAScene_KeepsItsOwnFilters`, `GetSteps_AHiddenSoloedItem_GivesNoStep` (Q10); in
`VisibleItemsProcessorTests`: `GetVisibleIds_AHiddenFilter_IsNotListed`.
Studio: no visible change.

**1.7 Root items of every kind, and root filters. Complexity 4.**
A root scene and a root texture give an output picture with their own target. A root filter gives hidden groups per run.

```
// Root: X (output 1), F, A (output 1), B (output 4), C (output 4), D (output 1)
// OutputPictures, back first:
(hidden {F; D},    output 1)
(hidden {F; B, C}, output 4)
(hidden {F; A},    output 1)
(X,                output 1)
```

Tests: `OutputPictures_ARootFilter_MakesOneHiddenGroupPerRunOfOneOutput`, `OutputPictures_TwoRootFilters_NestTheRuns`,
`OutputPictures_ARootFilterWithNothingBelow_AddsNothing`, `GetSteps_ARootFilterOverTwoOutputs_RunsInEachOutput`,
`OutputPictures_ARootTexture_HasItsOwnOutput`, `GetSteps_ATextureAtTheRootAndInAGroup_ShowsEachUseOnItsOwnOutput` (Q11).
Studio: no visible change.

**1.8 The textures per output, and the guard of the old path. Complexity 3.**
The old path gives every item of `LayerManager` to `RenderComposable` through `Items` and `Cast`. A root group that
holds a texture or a filter can give an error node. So the old path gets only a composition that holds only layers.

```csharp
// Before, RenderListProcessor
public IReadOnlyList<Guid> CompositionIds => items.GetVisibleIds(project.CompositionManager);

// After: the old path gets only what it can draw.
public IReadOnlyList<Guid> CompositionIds
{
    get
    {
        var drawable = project.CompositionManager.ManagerData.Items
            .OfType<Composition>()
            .Where(composition => composition.LayerManager.ManagerData.Items.All(item => item is Layer))
            .Select(composition => composition.ID)
            .ToHashSet();
        return items.GetVisibleIds(project.CompositionManager).Where(drawable.Contains).ToArray();
    }
}
```

`RenderStepProcessor.GetTextureSourceIds(int output)` gives the textures that the steps of the output read, the
textures that their filters read (`TextureFilterBase.TextureSelectors`, as `AddWithFilterInputs` today), and the
textures of the entities of their scenes. It does not stop at the first composition.
Tests: first the failing test `GetTextureSourceIds_ATextureUnderANestedGroup_IsListed`, then
`GetTextureSourceIds_ATextureOnTwoOutputs_IsListedInBoth`, `GetTextureSourceIds_AFilterInput_FollowsItsTexture`;
in `RenderListProcessorTests`: `CompositionIds_ARootTextureAndARootFilter_AreNotListed`,
`CompositionIds_ACompositionThatHoldsATexture_IsNotListed`.
Studio: no visible change.

**1.9 The list changes only after a change. Complexity 3.**
The engine asks each frame. The processor keeps its lists and makes them again after `VisibilityProcessor.Changed`,
`ControlRepository.ListsChanged`, a `CollectionChanged` of a stack or of a filter list, and a change of
`SelectedOutput` (the pattern of `VisibleItemsProcessor.Entry` and `CollectionTracker<IPrefab>`). It raises one
`Changed` event after it makes them again (steps 1.12 and 2.2 use it).
Tests: `GetSteps_NoChange_GivesTheSameList` (same reference on the second call),
`GetSteps_AMoveInAStack_GivesANewOrder`, `GetSteps_AnOutputChange_MovesTheStepsToTheNewOutput` (each calls two
times after the change: the second call gives the same list as the first), `Changed_OneMove_IsRaisedOneTime`.
Studio: no visible change.

**1.10 The test project. Complexity 2.**
`StackCasesProject` builds the cases and their twins of How to test the engine patch: C0a to C9, without C5 and C10
(they come in 8.2). `StackCasesFileTests` writes `stack-cases.cmix`, `root-filter-case.cmix` and
`root-filter-hidden-case.cmix`, with the output mappings of the file of `CMIX_STACK_BASE`.
`RenderStepProcessorTests.GetSteps_EveryCase_ReadsOnlyTargetsWrittenBefore` runs over every case.
Studio: the owner sets `CMIX_STACK_CASES` and `CMIX_STACK_BASE`, runs the test, opens `stack-cases.cmix`. Today's
tree shows the cases as compositions, every item of a `LayerManager` as a row. C0a is on the wall through the old
path, at the resolution of the venue.

**1.11 The render list as text. Complexity 2.**

```csharp
// New, Engine/RenderStepText.cs
public static class RenderStepText
{
    // One line per step, in the form of the examples of the plan, with the names of the items.
    public static string Of(RenderStepProcessor processor, ControlRepository repository);
}
```

`StackCasesFileTests` writes `<case file>.steps.txt` next to each `.cmix` file.
Tests: `RenderStepTextTests` (`Of_CaseC1_GivesTheLinesOfThePlan`), and
`RenderStepProcessorTests.GetSteps_EveryCase_MatchesItsExpectedSteps` pins the text of each case.
Studio: no visible change. The owner opens `stack-cases.steps.txt` and reads one block per case.

**1.12 The render list in the Log. Studio, complexity 2. Depends on Q12.**
Compared with the nearest Preferences toggle, "Show key hints": the same frame (an `ExpanderIndented` card in the
Interface tab of `DialogPreferences`), the same input (`ToggleButtonCaptioned`), the same state chain
(`InterfaceSettings.ShowKeyHints`, `InterfaceState.ShowKeyHints`, `OnShowKeyHintsChanged` writes the file). New: the
card "Log", the caption "Write the render list to the Log", and the default off.

```xml
<!-- Before, DialogPreferences.axaml, tab Interface -->
<ui:ExpanderIndented x:Name="footerCard" Header="Footer" Background="{DynamicResource SurfaceCardBrush}">
    <ui:ToggleButtonCaptioned x:Name="showKeyHintsToggle" Caption="Show key hints" ... />
</ui:ExpanderIndented>

<!-- After: one more card in the same StackPanel -->
<ui:ExpanderIndented x:Name="logCard" Header="Log" Background="{DynamicResource SurfaceCardBrush}">
    <ui:ToggleButtonCaptioned
        x:Name="logRenderListToggle"
        Caption="Write the render list to the Log"
        IsChecked="{Binding Interface.LogRenderList, Mode=TwoWay}" />
</ui:ExpanderIndented>
```

`RenderStepLog` (new, `Shell/Logs`, registered in `AddCMiXStudio`) listens to `RenderStepProcessor.Changed`. When
`InterfaceState.LogRenderList` is true, it writes `RenderStepText.Of` as one `Log.Info` entry. The step proves with a
test that one entry holds the lines.
Tests: `InterfaceStateTests` (`LogRenderList_Default_IsOff`, `LogRenderList_Change_IsSaved`),
`DialogPreferencesTests` (the toggle binds), `RenderStepLogTests` (`Changed_ToggleOn_WritesOneEntry`,
`Changed_ToggleOff_WritesNothing`, each with two changes), `SizeLiteralTests`, `ColorLiteralTests`,
`XmlnsPrefixTests`, `SectionColorTests`, `ExpanderLookTests`.
Studio: 1. Preferences, Interface: the card Log shows under Footer with the toggle off. 2. Turn it on, move a layer:
the Log shows the steps. 3. Turn it off, move a layer: no new entry. 4. Restart the Studio: the toggle keeps its
value. 5. The card has the look of the Footer card.

End of phase 1: the owner checks that today's show project opens and renders as before (old path).

### Phase 2: engine, the flat loop on today's data (9 steps)

Nothing changes on the wall. Cases C0a, C0b, C0c. The switch is off in the saved patch.

**2.1 The switch. VL, complexity 2.**
The owner patches: the wrapper `ComposableSwitch` in `CMiX_ENGINE.Definitions.vl`, with the Boolean `New Path` and an
If. Off: `ComposableProcessor`. On: `StackProcessor` (empty in this step). The call site in
`CMiX_ENGINE.vl` line 757 calls `ComposableSwitch`. `dl_pm.vl` is out of this plan (owner, 2026-12-23). Done: 01e963673.
Load: a real show project. The owner sees: the show as before with `New Path` off; a black wall with `New Path` on;
no red node.

| What the owner sees | Which part is wrong |
|---|---|
| The show with `New Path` on. | The If does not select by the Boolean. |
| A frame of freeze at each flip. | Both processes run one frame together. Note it: it is allowed. |

**2.2 The render list in the lookup. VL, complexity 2.**
Today: `EngineControlLookup` holds the node `RenderListProcessor` and the operations `Compositions`, `LayerItems`,
`CameraItems`, `TextureSources`.
Change: none to these.
The owner patches: one new node `RenderStepProcessor` in `EngineControlLookup` (from the same service provider),
and five new operations that resolve ids to engine objects: `Outputs`, `Steps` (of one output), `OutputPictures`,
`TextureSourcesOfOutput`, and `StepsText` (the text of `RenderStepText.Of`).
Load: `stack-cases.cmix`, Solo C0a. The owner sees: the tooltip of `StepsText` equals the block C0a of
`stack-cases.steps.txt`, and the tooltip of `Steps` shows four steps.

| What the owner sees | Which part is wrong |
|---|---|
| `StepsText` is empty. | The lookup takes another `RenderStepProcessor` than the one of the service provider. |
| The text lists every case. | The Solo does not reach the engine peer: the sync. |
| The text differs from the Studio Log (1.12). | The sync. |

**2.3 The render context per output, and the target viewer. VL, complexity 3.**
Today: `CreateRenderContext` reads `SelectedOutputMapping` of a composition.
The owner patches, in `StackProcessor`: for each number of `Outputs`, a copy of `CreateRenderContext` that takes the
`OutputMapping` of the number (`Project.OutputMappingManager.Items`, index number minus 1).
Done on 2026-12-23 (f253d42e4): `RenderContexts` holds one context per output. At `Debug Tile` -1, 0 and 1 the rendering
resolution, `IsTiled` and the UV tile are correct. The array of targets and `Debug Target` moved to 2.4: no step writes
a target before 2.4.
The fake tile: in `DefaultTilingInfo` (the tiling of a desktop: `CalculateTiling` with `Position in Comp` 0, 0 and
`Is Tiled` false), one Integer `Debug Tile`. At -1 it works as today. At 0 or 1 `Is Tiled` is true, `Tile Res` is 60% of
the width and the full height, and `Position in Comp` moves the tile. At 0 it gives the left half of the composition plus 10% of the width as overlap. At
1 it gives the right half plus the same overlap. Offset and size are in composition UV, so the old and the new path
get the same tile. The patch is saved with `Debug Tile` at -1.
Done on 2026-12-23: `UV Tile Size` is 0.6, 1 and `UV Tile Offset` is 0, 0 at tile 0 and 0.4, 0 at tile 1. `Position in Comp`
is the center of the tile, in units where the height is 2 and 0 is the center: tile 0 is at x -0.711 and tile 1 at
x 0.711 (for 1920 x 1080 and a width of 0.6).
Held: with `New Path` off, the old path squeezes the whole picture into the tile. It does not crop. The tile aware
sources are not tested in vvvv (docs/tiled-rendering.md section 6). Step 2.8 replaces that chain, so the old path is
not fixed. With `New Path` on, tile 0 must show the left 60% of the picture, cut and not squeezed.
Load: C0a. The owner sees: the resolution and the tile in the tooltip of the new context equal those of the old
`CreateRenderContext` for C0a, at `Debug Tile` -1, 0 and 1.

| What the owner sees | Which part is wrong |
|---|---|
| The resolution of a new project (not the venue). | The cases file was written with no `CMIX_STACK_BASE`. |
| The same tile at `Debug Tile` 0 and 1. | The tile does not come from `GetTexCoordTiling`, or `Debug Tile` does not reach it. |
| Tile 0 or 1 shows a part shifted or doubled against the full picture (-1). | The tile offset or size, or `TexCoord` of the source (docs/tiled-rendering.md rule 1). |
| Output 1 has the resolution of output 2. | The index: number minus 1. |

**2.4 `DrawTextures` per output, and the `Scene` step. VL, complexity 3.**
The owner patches: `DrawTextures` with `TextureSourcesOfOutput`. For a `Scene` step: `RenderLayer`, then
`TextureFXManager` with the layer (as today), into the target `Target`. The targets of one output are a `Dictionary` of target number to texture.
The Integer `Debug Target`: at n it sends the texture of target n to the Preview output.
Load: C0a. The owner sees with the target viewer: target 0 shows scene B (the checker), target 1 shows scene A (the red
rectangle). Each target holds the whole scene, squeezed into the size of the tile: `FullscreenQuadRenderer` ignores
the camera. The crop to the tile comes with the venue chain (2.8), as in the old path: `Tile` gives the tiled
texture coordinates to `Tex Coord` of the last `RenderComposable`. `DebugTile` changes no target.
Done on 2026-12-23 (4c0aa62e1, 3d2244601): the texture sources of each output draw, and `Debug Target` shows the scene
targets.

| What the owner sees | Which part is wrong |
|---|---|
| Target 0 shows the checker. | The `Target` of the step, or the order of `Steps`. |
| A target is black. | `RenderLayer` gets no camera or no item: `GetItemIds` and `GetCameraIds` of the layer. |
| A target has the size of the composition on a tiled peer. | The render context of 2.3 is not given to `RenderLayer`. |

**2.5 The `Blend` step. VL, complexity 4.**
The owner patches: a copy of `RenderComposable` that takes Core items (`IComposable` and `IModifiable`) plus a spread
of textures, because the engine texture sources are not `IEngineComposable`. A `Blend` step calls the inside of
`RenderComposition` (`RenderTexture`, `FullscreenQuadRenderer`, the copy): the composables come from `ItemIds`, the
texture of each one from `Targets`.
Load: C0a. The owner sees: target 2 shows the red rectangle over the checker, with no blur, squeezed as in 2.4.
Done on 2026-12-23 (6faf86604): the copy is `RenderComposableTextures`; the Blend `If` reverses the composables and
reads the textures of `Targets` from the dictionary.

| What the owner sees | Which part is wrong |
|---|---|
| The checker over the rectangle. | The order of `ItemIds` and `Targets` (back first). |
| Only one of the two. | The `ForEach (Max)` count of the copy. |
| The blend mode or the opacity of a layer has no effect. | The copy does not read `Compositing` of the Core item. |

**2.6 The `Filter` step. VL, complexity 3.**
The owner patches: a copy of `TextureFXManager` that takes the filters from `ItemIds`, not from
`TextureModifierManager` `Items`, and reads the target `Source`.
Load: C0a. The owner sees: target 3 with `New Path` on, and the Preview with `New Path` off, show the same blurred
picture.
Done on 2026-12-23 (12fab286c): the copy is `TextureFXFilters`, one `ForEach` over `ItemIds` with `ResolveOne` and
`CastAs`; Color Curves added at run time changes target 3 and turns no node red.

| What the owner sees | Which part is wrong |
|---|---|
| Target 3 is sharp. | The copy reads no filter from `ItemIds`. |
| Target 3 is blurred two times. | The own filters of the layer run in the `Filter` step too. |

**2.7 The Preview on the new path. VL, complexity 2.**
Today: `Preview (Internal)` is a part of `ComposableProcessor` and reads `Render` of the engine `Composition`.
The owner patches: `StackProcessor` calls `SetTexture` on the engine `Composition` of each root group with the
texture of its last target, and calls `Preview (Internal)` itself. `Debug Target` at -1 gives the normal Preview.
Load: C0a, then select C0b in the Studio. The owner sees: the Preview shows the selected composition on both paths.
Done on 2026-12-23 (11eaf7d83): a `ForEach` over `OutputPictures` calls `SetTexture` when the dictionary of the output
holds the target and the item is a `Composition`; a second `If`, with `NOT` of the `Debug Target` lookup, runs `Preview`.

| What the owner sees | Which part is wrong |
|---|---|
| The Preview is frozen with `New Path` on. | `Preview (Internal)` does not run in `StackProcessor`. |
| The Preview shows the case before the selection. | `SetTexture` is not called on the selected composition. |

**2.7b One blend and one filter loop for both paths. VL, complexity 3.**
Added on 2026-12-23: the owner cleans up as the work goes, and keeps a final cleanup for the parts that stay.
The owner patches, in two commits:
1. `RenderComposableTextures` takes the composables, the textures and `Tex Coord` back first, with no `Reverse`
   inside. The Blend `If` loses its `Reverse`. The old `RenderComposable` keeps its `Reverse` and its `ForEach` with
   `Render`, then calls `RenderComposableTextures`. `Tex Coord` stays as it comes: `Tile (Internal)` gives it back first.
2. `TextureFXFilters` takes the filters, not their ids: `TextureFXManager` has the filters (`Items`, `OfType`) and
   no ids. The Filter `If` finds the filters from `ItemIds` with `ResolveOne` and `CastAs`, as the Blend `If` does.
   `TextureFXManager` calls `TextureFXFilters` and keeps no loop of its own.
Done on 2026-12-23: part 1 (a288bd4c7), part 2 (a4f350632). C0a gives the same picture with `New Path` on and off.
Load: C0a. The owner sees: the same picture with `New Path` on and off, and target 3 blurred.

| What the owner sees | Which part is wrong |
|---|---|
| The checker over the rectangle. | The composables are front first: a `Reverse` is missing or doubled. |
| The old path is sharp. | `TextureFXManager` gives no ids to `TextureFXFilters`. |

**2.8 The venue chain from the output pictures. VL, complexity 3.**
Today: `Tile (Internal)` per composition, then `RenderComposable` over `Compositions` with `Tex Coord`, then
`RenderOutput`, then `SetOutput`.
The owner patches: the same nodes in `StackProcessor`, fed from `OutputPictures`: the composable of an output picture is `ItemId`,
its texture is the target `Target`, its `Tex Coord` comes from `Tile (Internal)` with the context of `Output`. An output picture
with an empty `ItemId` blends normal at full opacity (it comes in phase 6).
The chain also fixes the bug of 0.4: each output picture blends with its blend mode and amount over the result of the
output pictures behind it on the same output, not over the background. Before the patch, the main agent reads the old
chain (`RenderComposable`, the `If` with `NormalBlend` and `UVLayerComposite`) and names the link that loses the
blend.
Load: C0a. The owner sees: with `New Path` on, the wall and the editor output show C0a, and only `StackProcessor` is
on `SetOutput`.

| What the owner sees | Which part is wrong |
|---|---|
| The picture is on the wrong place of the mesh. | The `Tex Coord` of the output picture: `Tile (Internal)` gets the wrong context. |
| The picture is the same on every peer. | The tile of `Tile (Internal)`. |
| The wall is black, the Preview shows C0a. | `SetOutput` still takes the old process. |
| C0b: the R and S zone is red or blue, not (0.5, 0, 1). | The chain blends each output picture over the background, as the old path (0.4). |

Done on 2026-12-23 (c0dae5269): `StackProcessor` feeds `RenderComposableTextures` from `OutputPictures` (composable, texture, and the
context of `Output` through `Tile`) and sends `Output 2` to `UVLayer Composite`. In CMiX_UI only `CMiXCompositionOutput`
reads `SetOutput`, and it shows `Composition Texture`: the mesh output of dl_pm is the only reader of `UVLayer Composite`.
`Tile` reads a texture coordinate that a fullscreen quad does not have, so the debug view of the blend uses a copy of
`RenderComposableTextures` with `TEXCOORD` and `FromValue`. C0b with P and Q hidden: purple. The Preview is stretched on
both paths: a held point for the venue chain, not a bug of this step.

**2.9 Live check. Owner, complexity 1.**
On the wall with `stack-cases.cmix`, cases C0a, C0b and C0c, then with a real show project. The owner flips
`New Path` on each machine.
1. The picture is the same with the switch on and off, also in the blend zones of two projectors.
2. A hide, a solo, a move of a layer and a change of blend mode act the same on both paths.
3. The regression line: the frame time and the video memory against 0.3, and `TargetCount`.
4. The Preview shows the selected composition on both paths.
5. A `dotnet publish` of the export project passes.

C0b:

| What the owner sees | Which part is wrong |
|---|---|
| Wall 2 shows the red rectangle. | `Outputs` or the context per output (2.3). |
| The R and S zone is (0.5, 0, 0.5). | The blend mode of the output picture: the venue chain reads normal blend (2.8). |
| The R and S zone is blue. | The order of `OutputPictures`. |

C0c:

| What the owner sees | Which part is wrong |
|---|---|
| The whole checker shows, no mask. | The mask in the copy of `RenderComposable` (2.5). |
| The checker is not in blocks. | The own filters of the layer in the `Scene` step (2.4). |
| The checker of the entity is sharp. | `DrawTextures` runs no own filter of a texture (2.4). |
| The group is at full strength. | The `Alpha` modifier of the output picture: `ModifierManager` is not read (2.8). |

The VL work of phase 2 merges after this check.

Desk part done on 2026-12-23 (d763c3fba): C0c gives the same four parts on both paths, the four actions of point 2 act
the same, and the Preview is the same on both paths. Each `RenderComposableTextures` of the new path takes a black
`BackgroundColor`. The Release build of `CMiX_ENGINE.Definitions.vl` passes. Held for later: the export of point 5
stops in the entry point, because the `Application` of `CMiX_ENGINE.vl` has input pins (a wrapper app with no inputs
fixes it); points 1 and 3 and C0b on two walls wait for Dataland.

### Phase 3: textures as stack items (2 steps)

**3.1 The composable sections of a texture in the inspector. Studio, complexity 3.**
The live checks of this phase change the opacity of a texture. Today no inspector shows blend, opacity or mask for a
texture: `SectionsComposable` is used only in `Views/Compositing/Composition.axaml` and `TabLayerPostFX.axaml`.

```xml
<!-- Before, the inspector of a texture source -->
<!-- its own settings only -->

<!-- After: the sections of a composable above its own settings, for a texture in a stack -->
<ViewsCompositing:SectionsComposable IsVisible="{Binding IsInStack}" />
```

The step first reads how `Composition.axaml` gives `SectionsComposable` its `DataContext`, and names the property
that says "in a stack". A texture under an entity does not show the sections.
Tests: a probe test that measures the place of the sections, `SizeLiteralTests`, `ColorLiteralTests`,
`XmlnsPrefixTests`, `StyleCopyTests`, `SectionColorTests`, `ExpanderLookTests`.
Studio: 1. Select `Rectangle` of C2: Blend, Opacity and Mask show above its settings. 2. Select the `Gradient` of the
entity of C0c: they do not show. 3. A change of the opacity writes the value (the undo history shows it). 4. The
sections have the look of the sections of a composition.

Done on 2026-12-23 (bc609b677, 9e6e0db35, 73384d07d): the part is `SettingsComposable`, not `SectionsComposable`.
`PanelComposable` holds the settings box and an optional body; the Composition, the Layer, a texture (template
`IComposable`) and `ListComposable` use it. `TreeNode.IsInStack` says "in a stack". Before it, the Modifiers group of
the inspector became a `PanelSectionBody`, and `TreeGroup` finds a texture by `ITextureSource`. Studio check open.

**3.2 The `Texture` step. VL, complexity 3.**
Today: a texture reaches a composition only through an entity (`RenderFullscreenQuad`, `RenderEntity`).
The owner patches: in the step loop, `Texture` takes the texture of the engine source (`GetTexture`, drawn by
`DrawTextures`) and writes the target. A source with `TextureSpace.Composition` (a media source draws the whole
picture) must go to the tile of the peer, as a fullscreen quad does today. A source with `TextureSpace.Tile` is
already the tile.
The owner also checks the open fact: `ComposableAlpha` and `ComposableVisibility` find the modifiers of a texture
from its view model.
Load: `stack-cases.cmix`. Solo C2, then C2 and T2, then C9 and T9.
The owner sees: C2 blue, inside the rectangle (0.5, 0, 1), the same on every peer, with no seam in a blend zone. A
change of the opacity of `Rectangle` in the inspector (3.1) acts at once. C2 with T2: black. C9 with T9: black.

Done: 5cb8cb3a7. The `NextComposables` pins of `ComputeMask` and `ComposableMask` and the `CastAs` of the `Blend`
step and of the pictures loop take `IEnginePrefab`, so a texture blends with layers. The desk checks pass on one
peer. Held: the tile conversion of a `TextureSpace.Composition` source and the seam check at Dataland.

C2:

| What the owner sees | Which part is wrong |
|---|---|
| No picture. | The `Texture` step does not write its target. |
| A seam in the blend zone. | The tile conversion of a source with `TextureSpace.Composition`. |
| Inside the rectangle (0.5, 0, 0.5). | The blend mode of the texture is not read: `Compositing` of the Core item. |
| Inside the rectangle (1, 0, 1). | The opacity or the modifiers of the texture are not read. |

C9:

| What the owner sees | Which part is wrong |
|---|---|
| The gradient at its normal brightness. | One use is missing: `GetTextureSourceIds` or a `Texture` step per use. |
| A shape with the twin on. | The two uses read two different textures: `DrawTextures` draws the source two times. |

### Phase 4: nested groups (1 step)

**4.1 A group in a group. VL, complexity 2, and the live check.**
Core gives the steps since 1.6. A `Blend` step reads the target of an inner `Blend` step. The engine class
`Composition` of an inner group has no texture of its own: the target holds it.
The owner patches only what C3 shows as wrong.
Load: `stack-cases.cmix`. Solo C3, then C3 and T3, then C8 and T8.
The owner sees: C3 a blurred checker under a sharp red rectangle. A change of the opacity of Group B fades the
checker only. C3 with T3: black. C8: the red rectangle only, with its own colour. C8 with T8: black.

Done 2026-12-23 with no change of the patch: the steps of 2.5 and 3.2 already read an inner target. All the checks
pass on one peer.

C3:

| What the owner sees | Which part is wrong |
|---|---|
| A sharp checker. | The inner `Filter` step does not run, or reads the wrong target. |
| A blurred rectangle. | The inner target is read as the whole stack. |
| The opacity of Group B fades the rectangle too. | The `Blend` of Group A takes the opacity of Group B. |

C8:

| What the owner sees | Which part is wrong |
|---|---|
| The rectangle has stepped edges. | A Solo does not mute a sibling filter row: Core, `VisibilityProcessor`. |
| The checker shows. | The Solo inside a nested group does not reach the walk. |
| The blue shows. | A hidden item inside a nested group gives a step. |

### Phase 5: filters between items (2 steps)

**5.1 The `Source` of a blend. VL, complexity 3.**
Today: `RenderComposition` starts the chain with `Background (Composable)`, a colour.
The owner patches: when `Source` of a `Blend` step is not -1, the chain starts with the texture of that target in
place of the background colour. A mask with `AllBelow` then also masks that texture: it is everything below.
Load: C1. The owner sees: the checker in blocks, the red rectangle on top with sharp edges.

**5.2 Live check. Owner, complexity 1.**
Load: `stack-cases.cmix`. Solo each case, then each case with its twin: C1, C1b, C7, C7b.
1. C1: the checker is in blocks, the rectangle keeps its sharp edges. With T1: black.
2. C1b: the rectangle and the checker are both in blocks. With T1b: black.
3. C7: the blocks inside the rectangle only. With T7: black.
4. C7b: the blocks inside the rectangle only. With T7b: black.
5. The regression line: C1 to C3, C8 and C9 with their twins are black.

Done: 09f17956a, with 5.1. `RenderComposableTextures` and `ComputeMask` have a new input `Below`: the start of the
blend chain. The `Blend` step gives it the `Source` target, else the black background. `ComputeMask` has no
`SelectMixType` and no `If` now: `NormalBlend` always runs. A `OneBelow` mask that is the first item of a blend masks
`Below` (`IsFirst` from the `Index` of the `ForEach (Max)`). All the checks pass on one peer. Held: the new path is
about one pixel off from the old path. Thin lines stay at the edges with the twins (C1, C1b, C2, C3, C7, C7b, C9).

C1:

| What the owner sees | Which part is wrong |
|---|---|
| Both pictures filtered. | The `Source` of the blend is the whole stack (5.1). |
| No filter. | The `Filter` step does not run. |
| No rectangle. | The order of `Targets` of the upper blend. |

C1b:

| What the owner sees | Which part is wrong |
|---|---|
| Only the checker is in blocks. | Core: the filter at the top is read as a filter between two items. |

C7:

| What the owner sees | Which part is wrong |
|---|---|
| The blocks show outside the rectangle. | The mask does not reach the `Source`. |
| Nothing shows. | The mask hides the `Source` target: the mask mode is read as inverted. |

C7b:

| What the owner sees | Which part is wrong |
|---|---|
| The blocks show outside the rectangle. | `OneBelow` does not take the `Source` target as the item below. |

### Phase 6: own filters, and root filters (4 steps)

**6.1 Own filters of a texture and of a scene in a stack. VL, complexity 1, and the live check.**
`DrawTextures` runs the own filters of a texture, and the `Scene` step runs the own filters of a scene. So nothing
is new in the patch.
Load: Solo C6, then C6 and T6. The owner sees: the checker in blocks. The checker is on top and covers the
picture: with a lower opacity of the checker, the rectangle under it shows blurred. With T6: black.

Done 2026-12-23 with no change of the patch. All the checks pass on one peer. With T6, the thin lines of the held
one pixel offset show at the block edges.

| What the owner sees | Which part is wrong |
|---|---|
| The checker blurred. | The own filters of the scene run on the whole stack. |
| The checker not in blocks. | `DrawTextures` does not run the own filters of a texture in a stack. |

**6.2 One engine filter per `Filter` step. VL, complexity 4. Depends on Q7.**
Today: `TextureFXManager` takes each filter from the lookup `Items` and calls its operation `Filter`. The repository
holds one engine class per Core id, with its state and its output texture.
The owner patches: `StackProcessor` makes and keeps one engine filter object per pair of step and filter id, through
`TypeRegistry`. The object follows the values of its Core filter. A pair that leaves the list frees its object.
Load: a variant in `root-filter-case.cmix`: two root groups on outputs 1 and 2, each with `Echo` in its stack, and a
`Rectangle` that an LFO moves.
The owner sees: each wall has the trail of its own rectangle only.

| What the owner sees | Which part is wrong |
|---|---|
| A trail of one rectangle on the other wall. | Two steps share one engine filter object. |
| No trail. | The object is made again each frame: the key is not stable. |
| The trail stays after a hide of the group. | A pair that leaves the list keeps its object. |

Done 2026-12-23 (023a04fb9, 42d5d8940). Core gives `FilterKeys` and `RenderStep.FilterKeyOf`. The patch frees the keys of
`Filters` that are not in `FilterKeys`, and skips a filter that `ResolveOne` does not find. No `Dispose` on `StackProcessor`:
the engine never removes it. Checked on C1: hide, show and a duplicate of `Mosaic.002`. Checked 2026-12-24 with `echo-case.cmix` and two `Debug Target` pads: each output shows the trail of its own colour only.
The Add of the tree gives no filter in the `Layers` group of C1: 9.3, 9.4 and 9.7 fix it.

**6.3 Root filters: the hidden group. VL, complexity 3.**
Core gives hidden groups since 1.7: a `Blend` and a `Filter` step with an empty `ItemId`, and an output picture with an empty
`ItemId`.
The owner patches: a `Blend` step with an empty `ItemId` uses a transparent background. An output picture with an empty
`ItemId` blends normal at full opacity.
Load: `root-filter-case.cmix`, with T4a and T4b, then with the Solo of the twins removed.
The owner sees: both walls black with the twins. Without the twins: wall 1 the checker in blocks only, wall 2
the red rectangle with stepped edges only.

| What the owner sees | Which part is wrong |
|---|---|
| A part of one picture on the other wall. | The runs (Core) or the UV channel of the output picture. |
| One wall with no filter. | The hidden group of that output gives no `Filter` step: check `StepsText`. |
| A black frame around a picture. | The background of the hidden group is not transparent. |

**6.4 Root filters: the root filter hidden. Owner, complexity 1.**
Load: `root-filter-hidden-case.cmix`. The owner sees: both pictures with their own colours. With the twins: black.

| What the owner sees | Which part is wrong |
|---|---|
| A picture is filtered. | A hidden root filter gives a hidden group: Core, 1.7. |
| A picture is missing. | The output pictures with no root filter lose their output. |

### Phase 7: the output with no rebuild (4 steps)

Depends on Q4 and Q13. It changes only the new path. It comes after the phases of the stack, so phases 2 to 6 keep
one venue chain.

**7.1 The channel of an output picture as a value. Core, complexity 2.**
`RenderOutputPicture.Output` is the number already. This step adds the test that a change of `SelectedOutput` changes
`Output` of the output picture and nothing else in `OutputPictures` (`OutputPictures_AnOutputChange_KeepsTheCountAndTheOrder`), so the
shader chain keeps its length. It also pins the limit of Q13:
`OutputPictures_AnOutputChangeUnderARootFilter_ChangesTheCount`.
Studio: no visible change.

Done 2026-12-26: 7.2 and 7.3 were joined, because nine `TEXCOORD` nodes with nothing linked are not compiled. In
`Tile (Internal)`, a loop adds the nine channels, each multiplied by an `In` of 1 or 0. The owner saw no freeze and the
checker on the new output. The patch is in commit 838453367.

**7.2 Nine fixed UV channels. VL, complexity 3.**
Today: `GetTexCoord (FromOutputMapping)` gives the `TexcoordSemantic` to a `TEXCOORD` node through `FromValue`. A
new semantic makes a new shader: the venue shader rebuilds.
The owner patches, in the venue chain of `StackProcessor`: nine `TEXCOORD` nodes with fixed semantics (`Texcoord0` to
`Texcoord8`, the values of the Core enum). No selection yet: each output picture still uses its own channel.
The step first reads the four `TEXCOORD` nodes of `CMiX.Extensions.vl` and says if the parent repository changes. A
change there is a question for the owner.
Load: C0b. The owner sees: the same picture as before the step. The regression line gives the cost of nine channels.

| What the owner sees | Which part is wrong |
|---|---|
| A SharpDX error. | A tenth channel (`Texcoord9`). |
| The frame time is higher than 0.3 plus the cost that the owner accepts. | The nine channels are read per pixel of every output picture: tell the owner before 7.3. |

**7.3 The UV selected by the value of the output picture. VL, complexity 4.**
The owner patches: per output picture a UV that is selected by the number of the output picture as a value, not as a shader
permutation. A UV outside the unit square gives a transparent sample, as today.
Load: C0b. The owner switches the output of Group P from 1 to 2 in the Studio, three times.
The owner sees: the rectangle on wall 2 in the next frame, with a freeze of 0 frames (0.2 gave the number of today).

| What the owner sees | Which part is wrong |
|---|---|
| A freeze as in 0.2. | The channel is still a permutation: the shader rebuilds. |
| The picture on both walls. | The UV outside the unit square is not transparent. |

**7.4 The steps render in the context of the new output. VL, complexity 3.**
The steps of an output picture render in the context of the new output from the next frame.
Load: C0b with `TexCoord` in place of the rectangle (a variant in the file). The owner sees: the resolution of the
new output in the tooltip, and the ramp from 0 to 1 with no seam on the new wall.

| What the owner sees | Which part is wrong |
|---|---|
| The ramp has a seam or a step. | The steps still render in the context of the old output. |
| The resolution of the old output in the tooltip. | `Outputs` is not made again after the change (1.9). |

### Phase 8: entities wear composables (5 steps)

Depends on Q3.

**8.1 The rules, and the copy of a wearer. Core, complexity 3.**

```csharp
// New, Compositing/ComposableLoopRules.cs
public static class ComposableLoopRules
{
    // True when the composable holds the wearer, at any depth. The wearer would render itself.
    public static bool WouldLoop(IControl wearer, IComposable worn, ControlRepository repository);
}

// Entity.cs and FullscreenQuad.cs, after the parts are made
Texture.DiffuseTexture.TextureManager.CanAddExistingItem =
    control => control is not IComposable worn || !ComposableLoopRules.WouldLoop(this, worn, repository);
```

`ListRules.CanHold(typeof(Entity), typeof(Composition))` is true today (a type with no panel, that is no filter, no
texture and no modulator, passes the first test). So the list rule needs no change. The step adds the test that
pins it.
`PrefabManager.CopyOf` keeps only the ids of `ControlRepository.Textures` (`ITextureSource` only), so a duplicate of
an entity copies the worn group into a group that is in no stack.

```csharp
// Before, PrefabManager.CopyOf: the shared ids are the textures only.
// After: the shared ids are the textures, and each composable that the source wears and does not hold.
```

Tests: `ComposableLoopRulesTests` (`WouldLoop_TheSceneOfTheEntity_IsTrue`, `WouldLoop_AGroupAboveTheEntity_IsTrue`,
`WouldLoop_AGroupBeside_IsFalse`), `ListRulesTests.CanHold_AGroupOnAnEntity_IsTrue`,
`DuplicateItemTests.DuplicateItem_AnEntityThatWearsAGroup_SharesTheGroup`.
Studio: no visible change.

**8.2 The worn render in the list. Core, complexity 4.**
A worn composable gives its steps one more time in a render context of its own: a negative number in `Outputs`
(-1, -2, ...), not tiled, at its own resolution (`TextureResolution`, a new part on `ComposableBase`, per Q3).
`Outputs` lists the worn contexts first, in the order of their dependency (a worn composable that wears another one
comes after it), so a worn picture is ready before the scene that wears it. `RenderStepProcessor.GetWornTarget(Guid
itemId)` (new) gives the target. `SyncProtocol.Version` goes up by one (the new part).
`StackCasesProject` gets C5 and C10.
Before the step: `ProjectFileCompatibilityTests` with `CMIX_SAMPLE_PROJECTS`.
Tests: `GetSteps_AWornGroup_RendersInItsOwnContextBeforeItsWearer`, `GetWornTarget_AGroupThatNoEntityWears_IsMinusOne`,
`GetSteps_AWornGroupThatIsAlsoInAStack_RendersInBothContexts`,
`GetSteps_TwoWornGroupsWithTwoResolutions_RenderInTwoContexts`, `Outputs_AWornGroupThatWearsAnother_ComesAfterIt`.
Studio: no visible change.

**8.3 The context that is not tiled. VL, complexity 3.**
The owner patches: a negative number of `Outputs` gets a render context that is not tiled, with the resolution of
its worn composable.
Load: a variant of C5 where the cube wears a group that holds `TexCoord`. On a tiled peer, the owner sets
`Debug Target` to the target of the worn group.
The owner sees: the whole ramp from 0 to 1, on every peer, at the resolution of the inspector.

| What the owner sees | Which part is wrong |
|---|---|
| A part of the ramp, different per peer. | The worn context is tiled. |
| The resolution of output 1. | The worn context takes the output mapping, not `TextureResolution`. |

**8.4 The entity reads the target. VL, complexity 3.**
Today: the entity texture takes the items of `DiffuseTexture` `TextureManager` and calls `GetTexture` of an engine
texture source.
The owner patches: in the entity texture, an item that is no texture source takes the texture of `GetWornTarget`.
Load: Solo C5. The owner sees: the two cubes look the same, the blurred checker whole on each face, the same on two
peers whose tiles differ.

| What the owner sees | Which part is wrong |
|---|---|
| A part of the checker on a face. | The context of the worn picture is tiled (8.3). |
| A black cube. | The entity reads no target: `GetWornTarget` gives -1, or the target is read before it is written. |
| The picture of the last frame. | The worn context runs after the wall context: the order of `Outputs`. |

**8.5 Worn and on the wall at the same time. VL, complexity 3. Depends on Q7.**
A group that is worn and on the wall renders in two contexts. Its filters and its scenes run two times in one frame,
at two resolutions. The rule of 6.2 holds: each `Filter` step has its own engine filter object.
Load: Solo C10. The owner sees: the trail on the wall and the trail on the cube are each of their own picture.

| What the owner sees | Which part is wrong |
|---|---|
| The trail of the cube picture on the wall picture. | One engine filter object for the two contexts (6.2). |
| The scene of the group flickers on one of the two. | One engine `Layer` object renders in two contexts in one frame. Tell the owner: this needs a step of its own. |

End of phase 8: the owner saves the patch with `New Path` on. The switch default is the new path from here.

### Phase 9: the Studio tree and the inspector (15 steps)

The mockup is the reference for the rows. Every claim about Avalonia in this phase needs a probe test in its step.
A step that changes the UI runs `SizeLiteralTests`, `ColorLiteralTests`, `XmlnsPrefixTests`, `StyleCopyTests` and the
tests that name the control.

**9.1 Audit of the tree code. Complexity 5, main agent. A report, no edit.**
It reads each file of `Tree/Nodes`, `Tree/Drop`, `Tree/Move`, `Tree/Add`, `Tree/Entries` and `Views/Tree` that the
steps below touch, and reports:
- each place that relies on "one entry has one list" (`TreeNode.ChildManager`, the comment "the index of an item in
  its list is its index in the children", `ListPlace`, `ListAndGroup`, `TreeDropSlots`, `TreeEntryOrder.CompositionOf`);
- each use of a `TreeGroup` type (`PanelInspector.axaml` has seven group templates);
- where a view of the tree keeps state per area, for the modes (`AreaLeaf`, `TreeViewSet`, `TreeSearch`);
- the control that exists for a choice of one of four (the modes) and for a toggle in the tree toolbar
  (`ToolbarProjectTree`, which holds `clearSoloButton` with the theme `ToggleButtonSolo`). When none fits, the new
  control is a question for the owner, compared part by part with the nearest control;
- how the outliner of Blender and the layers panel of Affinity do the modes, the source row and the live filter,
  read from their manuals. When a manual does not answer, the report says so. The reference checks are not in this
  plan yet: the owner decides the steps 9.3 to 9.11 after them.
The owner reads the report. Steps 9.3 to 9.11 can change after it.

Done 2026-12-26, with a second review by a Fable agent. The steps below hold its results. What it found:
- The drag code finds the list of a row through its parent entry (`TreeMoveCount.Place`, `TreeMovePlan`,
  `TreeDragNodes.IsOneKind`). With no group entry, no drag works. So 9.3 is split in 9.3a1, 9.3a2 and 9.3b.
- The eye of a list is on the group entry (`TogglesRow.axaml`, it binds `Group.Manager`), and the engine reads it.
- The Entity, Camera and Light tabs open only from a group entry. The template of a Layer shows only `TabLayerPostFX`.
- `IsInStack` reads `Parent.Group`: a texture in a stack loses its blend section when the group entries go.
- `TreeGroup` is also the list catalogue of Add (`TreeAddCatalogue`), `TreeEntryLists` and `TreeCategories`.
- Other uses: `TreeBrightEntries`, `TreeEntry.IsShown`, `KindIconBrushConverter`, `EntryCounts`, `EntryMenuKind`,
  `EntryMenuActions`, `ProjectTree.Cursor`. 57 test files name the group types.
- Also (second review): `TreeMove`, `TreeMoveChanges`, `TreeCountedTree`, `TreeEntryKey.ModelOf`, `TreeSnapshot`,
  `TreeCardOpenState` and `TreeDroppedEntries` take the model of the parent entry as the list.
  `TreeSlots.AddInsideHiddenGroups`, `TreeSearch` and `TreeFileDropRules.IsTarget` read the group.
- `TreeDropRules` and `TreeDropText` read fixed parent levels. The file drop (`TreeFileDropRules`) has no rule yet.
- `PrefabManager.Owner` does not exist, but `PrefabManager.Collection.Owner` does (second review).
- `ProjectTree` is one singleton: the selection, the search and `IsExpanded` are the same in every tree area.
  `AreaLeaf` holds only `Key`, and `AreaSettings` saves only `Choice`.
- The cursor, the Shift range and `CloseLevel` move over every row, also the rows that a view hides.
- Sources mode is another shape of the tree, not a filter of it.
- Blender: the mode of the Outliner is a dropdown in its header. Object State "Visible" is the idea of "On the wall
  now". The modifiers are rows under their object, and a drag copies one. The manual does not say where an editor keeps
  its mode. Affinity: no view modes and no visible-only filter. Ctrl+G groups, but the manual does not say where the
  new group goes.
- Old projects do not matter here (owner, 2026-12-26). No step needs to keep a list that an old file hid.

The decisions of the owner after 9.1:
1. Decided by the owner on 2026-12-26: the `Scene` row of 9.5 has an eye, and it acts as the eye of a list today. It
   hides everything below it, and the items keep their own eye, so a show of the row again brings back what was shown.
   A filter row keeps its own eye, as today. A scene with no filter has no `Scene` row: its entities, cameras and
   lights have only their own eyes, and the eye of the scene.
2. Decided by the owner on 2026-12-26: `TabLayerEntity`, `TabLayerCamera` and `TabLayerLight` go with the group
   entries in 9.3b. A row of an entity, a camera or a light shows its own editor. Their slot dropdown was the only way
   to put an item that exists into a second scene, so 9.7 adds "Existing entity", "Existing camera" and
   "Existing light" to the Add menu of a scene (as "Link Objects to Scene" of Blender).
3. Decided by the owner on 2026-12-26: the output mark moves to Later. Bring the topic back to the owner at the end
   of phase 9.
4. Decided by the owner on 2026-12-26: the text value is `PanelSettings`, on `AreaLeaf` and on `AreaSettings`.

**9.2 `StackRules`. Core, complexity 3. Depends on Q17.**

```csharp
// New, Compositing/StackRules.cs
public class StackRules
{
    // Adds a scene with the name of the content, then the content into it. One undo step.
    public IControl AddItemInNewScene(PrefabManager stack, Type contentType);
    // Puts the items into a new group at the place of the first one. One undo step.
    public IControl GroupItems(PrefabManager stack, IReadOnlyList<IControl> items);
    // Moves an item to another stack and sets its output by OutputRules. One undo step.
    public MoveResult MoveItem(IControl item, PrefabManager source, PrefabManager target, int index);
}
```

`AddItemInNewScene` uses `PrefabManager.AddItem(Type, Action<IControl>)`: the add and the action are one undo step today.
`GroupItems` in the root stack gives the group the output of its front item, and the items get 0.
`MoveItem` wraps `PrefabManager.MoveItemToManager` and writes `SelectedOutput` in the same transaction, by
`OutputRules.OutputAfterMove(item, source, target)` (1.4). The step first proves that a value change inside
`Transactions.Begin()` joins the step, with a test.
Tests: `StackRulesTests` (`AddItemInNewScene_AnEntity_MakesItsSceneInOneUndoStep`, `GroupItems_TwoItems_KeepsTheirOrder`,
`GroupItems_Undo_PutsTheItemsBack`, `MoveItem_ToTheRoot_KeepsTheShownOutput`, `MoveItem_IntoAGroup_ClearsTheOutput`,
`MoveItem_IntoAGroupWithAnotherUseAtTheRoot_KeepsTheOutput`, `MoveItem_Undo_GivesTheOldOutputBack`), `TwoPeerTests`
for one group action.
Studio: no visible change.

Second Fable review of 9.3a, 2026-12-26, checked in the code: a row already holds its list (`TreeNode.Owner`,
`TreeNode.cs:126`, set in `TreeNode.Children.cs:23`). What the parent entry gives is the kind and the owner of the list
(`Parent.Group`), the children handlers (one `ChildManager`, list index = child index), and the list of a move
(`TreeEntryKey.ModelOf` gives the `ChildManager` of a group entry). `TreeCandidates` reads no parent entry. No tree of
today has a row whose parent entry is not its list, so no test can come before the change. The group entries stay in
9.3a1 and 9.3a2. `TreeGroup` stays as the list catalogue of Add, `TreeEntryLists` and `TreeCategories` until 9.7.

**9.3a1 Each row knows the kind and the owner of its list. Complexity 4. No visible change.**
A new part per list, `TreeList` (`Tree/Nodes/TreeList.cs`, sealed, `IDisposable`, name decided by the owner on
2026-12-26), holds the `PrefabManager`, `OwnerItem`, the kind (the type of the group until 9.6, so every block text
stays), the category, `Hidden` and the two handlers. The entry that shows the list builds it from `TreeGroup.GroupsOf`
and disposes it. A row reaches it by `TreeNode.List` (null for a group entry and the root); `Owner => List?.Manager`.
An entry holds `TreeNode.Lists` in place of `ChildManager`. The start of a list in the children is computed when an
event comes, from the children: the count of rows of the lists before it. It is never stored and never read from the
item count of another list. A reset removes only the rows of its list.

```csharp
// Before, TreeNode.Children.cs
case NotifyCollectionChangedAction.Remove:
    RemoveChildren(e.OldStartingIndex, e.OldItems!.Count);

// After
case NotifyCollectionChangedAction.Remove:
    RemoveChildren(StartOf(list) + e.OldStartingIndex, e.OldItems!.Count);

// The rows of the lists before this list. Never stored.
private int StartOf(TreeList list) =>
    Children.Count(child => child.List is not null && Lists.IndexOf(child.List) < Lists.IndexOf(list));
```

```csharp
// Before, TreeDropRules.KindOfItem and TreeDragNodes.IsOneKind
item.Item is not null ? item.Parent?.Group?.GetType() : null;
// After
item.List?.Kind;

// Before, TreeNode.IsInStack
if (Item is null || Parent?.Group?.Owner is not IStack stack)
// After
if (List?.OwnerItem is not IStack stack)
```

Then `TreeDropRules`, `TreeDropText`, `TreeDragNodes.IsOneKind` and `IsInStack` read `TreeNode.List`. `ListAndGroup`
goes. A drop Inside finds its list through one function, in `TreeDropRules`, `TreeDropSlots` and `TreeDrop`, so 9.3b
changes only that function.
Tests: the first tests build one entry of a layer with two lists (entities, cameras) through the internal constructor
of `TreeNode`, with the `ProjectTree` as host. `TreeNodeTests`:
`Children_AnAddInTheSecondListOfAnEntry_GoesAfterTheRowsOfTheFirstList`,
`Children_ARemoveInTheSecondList_RemovesOnlyItsRow`,
`Children_AMoveInTheSecondListAndItsUndo_KeepTheRowsOfTheFirstList`. `TreeDropRulesTests`:
`Drop_ARowWhoseParentEntryIsNotItsList_MovesInItsList`. Then every test class of `Tree/Drop`, `Tree/Drag` and
`Tree/Nodes` passes with no change.
Studio: no visible change. The owner checks that a drag inside a list and a drag between two lists still work, and
that a texture in a stack still shows its blend section.

**9.3a2 The entries of a move know their list. Complexity 5, main agent. No visible change.**
`TreeEntry` gets `List` (of the row) and `Lists` (of the entry), copied from the node in `TreeSnapshot`. `Moved` and
`Mirrored` keep them. `TreeMove`, `TreeMovePlan`, `TreeMoveCount`, `TreeMoveChanges`, `TreeCountedTree` and
`TreeEntryLists` find the holder and the leaving entry by the list of the entry, not by the model of the parent
entry, and add the start of the list to the index. `TreeEntryKey.ModelOf` gives the same object as today, so the open
state after a drop (`TreeCardOpenState`, `TreeDroppedEntries`) keeps working. `TreeCandidates` does not change.

```csharp
// Before, TreeMove
plan.IsLeaving(entry.Key.Model, child.Key.Model)
if (ReferenceEquals(entry.Key.Model, plan.To)) ...
// After
plan.IsLeaving(child.List, child.Key.Model)
if (entry.Lists.Contains(plan.To)) ...
```

Tests: the two theories of `TreeMoveTests` on the entry with two lists of 9.3a1:
`Of_EverySlotOfARowInTheSecondListOfItsParent_GivesTheEntriesOfTheRealDrop`,
`PlaceOf_EverySlotOfARowInTheSecondListOfItsParent_EqualsThePlaceInTheLayoutOfTheMove`. Then every test class of
`Tree/Move` and `Tree/Entries` passes with no change.
Studio: no visible change. The owner drags one row and checks that the preview line is where the row lands, and that
Ctrl+Z puts it back.

**9.4 The filters of a group move into its stack. Core, complexity 3. Point of no return 2. Runs before 9.3b (owner, 2026-12-26).**
Before this step: one full show replayed on the desktop on the new path (the gate), the tag `stack-before-filter-move`, and an export of the
last good build.
At load, the filters of `Composition.TextureModifierManager` go to the top of `LayerManager`, in an order that keeps
the picture. When 0.1 said that the top filter runs first today, this step also turns the filter lists over. The
layer lists do not turn over (Q6). `FiltersGroup` leaves the tree: `TreeGroup.GroupsOf` gives no Filters row for a composition, and its filters show
in its Layers row. The Add of a filter on a group adds it into the stack. `RenderStepProcessor` then no longer reads `Composition.TextureModifierManager`.
From this step, the old path draws no filter of a group. `SyncProtocol.Version` goes up by one.
The move at load stays simple: it keeps the test projects of this plan (`stack-cases.cmix`). Other old projects do
not matter (owner, 2026-12-26).
Tests: `CompositionTests.FromModel_FiltersOfTheGroup_GoToTheTopOfTheStack` (it loads two times: the second load moves
nothing), and C0a gives the same steps as before.
Studio: 1. `stack-cases.cmix`, with a blur on a group, shows the same wall on the new path. 2. The blur is a row at
the top of the stack. 3. A filter added to a group is a row in the stack.

**9.3b The rows of the tree. Complexity 5, main agent.**

```csharp
// Before, TreeGroup.GroupsOf
if (owner is Project project)
    groups.Add(new CompositionsGroup(project, project.CompositionManager));
if (owner is Composition composition)
    groups.Add(new LayersGroup(composition, composition.LayerManager));

// After: no group entry. The children of an entry are the items of its lists, in a fixed order.
// Project:  the root stack.
// Group:    its stack.
// Scene:    own filters, then entities, cameras, lights, modifiers (owner, 2026-12-26).
// Texture:  own filters.
// Entity:   its textures and worn composables.
// Filter:   the textures of its selectors.
```

`ProjectTree.Roots` gives the items of the root stack: no Project row. The group types `CompositionsGroup`,
`LayersGroup`, `EntitiesGroup`, `CamerasGroup`, `LightsGroup`, `TexturesGroup` leave the tree. `FiltersGroup` of a
composition is already gone (9.4 runs first), so no group row is left and every part that serves only the group
rows goes in this step. `ModifiersGroup` leaves per Q5: the modifiers become rows under their owner, and a drag of a
modifier onto another owner copies it. Until 9.11a the modifier rows show in every view; the popover of 9.11a hides them by default. Each child knows its own list from 9.3a1 and 9.3a2. The seven group templates of `PanelInspector.axaml` go, and with them
`TabLayerEntity`, `TabLayerCamera` and `TabLayerLight` (decision 2). Until 9.7 an item that exists cannot go into a
second scene. The eye of a list moves to the `Scene` row of 9.5 (decision 1). The other uses of the group types that 9.1 lists read the list of the row.
The colour by depth stays: `TreeNode.ComposableDepth` picks one of `CategoryComposable0` to
`CategoryComposable5` (a wheel of six, `CategoryPalette`), and a nested group takes the next one.
Tests: the test files that name a group type change to the rows. The step lists them before it starts.
Studio, the owner checks: 1. The first root item is the first row. The empty space below still opens the Project menu.
2. A scene shows its entities, cameras and lights directly under it. 3. A group in a group opens and closes, and
takes the next colour of the wheel. 4. A click on each kind of row selects it. A middle click shows it in the
inspector. 5. A modifier is a row under its owner. 6. A texture in a stack still shows its blend section.
7. A drag inside a list and between two lists still works.

**9.5 The source rows. Complexity 4.**
A texture with own filters shows a last row `Source`. A scene with own filters shows a last row `Scene` that holds
its entities, cameras and lights. With no filter the row is not there. The row is an entry with no item of its own
(the pattern of a group entry today: `TreeNode.Item` is null). Its inspector is the inspector of its owner.
Compared with the nearest entry, the group entry: same frame (`EntryTree`), same theme, no rename, the eye of a list, no drag;
its menu is the menu of its owner. Per decision 1, the `Scene` row has an eye: `ToggleButtonListHide`, which the
group entry has today, on the lists of entities, cameras and lights of its scene.

```csharp
// Before, TreeNode: an entry with no item is a group entry of TreeGroup.GroupsOf.
Category = item is not null ? TreeCategories.Of(item) : group?.Category;

// After: an entry with no item is a source row. Its owner gives the category, the menu and the inspector.
Category = item is not null ? TreeCategories.Of(item) : sourceOf is not null ? TreeCategories.Of(sourceOf) : null;
```

Studio: 1. Add a filter to a texture in a stack: the row `Source` appears under the filter. 2. Remove the filter:
the row goes. 3. A scene with a filter shows `Scene` with the entities inside. 4. The filter nearest the source is
the last filter row. 5. A search finds an entity inside a `Scene` row.

Change after 9.5 (owner, 2026-12-27): a texture shows no `Source` row. Its own filters are rows directly under it,
the filter nearest the source at the bottom, as Photoshop, Affinity, GIMP and Krita. The `Scene` row of a scene stays.

**9.6 The drop rules. Complexity 5, main agent.**
First, the drop table (owner, 2026-12-26): every kind of item that can be dragged (group, scene, texture, filter,
entity, camera, light, modifier) against every kind of row it can land on (the root, a group, a scene, a texture, a
filter, an entity, a camera, a light), Inside and Before or After. Each cell says the result: moved into which list, a
new scene (`StackRules.AddItemInNewScene`), or refused with which text. The owner reads and approves the table before
any edit. It then becomes one theory test, `TreeDropRulesTests.Drop_EveryKindOnEveryRow_GivesTheResultOfTheTable`,
written before the change, and it fails on the rules of today where the table says so. Case of the owner: a
FullscreenQuad dropped on a group with no scene makes a new scene with the quad.
The table, approved by the owner on 2026-12-26 (rows: the dragged kind; columns: the place):

| Dragged | Between rows of a stack (root or group) | Onto a group | Onto a scene | Onto an entity | Between rows of its own kind |
|---|---|---|---|---|---|
| Group | moves there | end of its stack | refused | worn by the entity | as column 1 |
| Scene | moves there | end of its stack | refused | worn by the entity | as column 1 |
| Texture | moves there | end of its stack | refused | into its textures | moves there |
| Filter | moves there | top of its stack | into its own filters | refused | moves there |
| Entity | new scene there, holding it | new scene at the end, holding it | into its entities | refused | moves there |
| Camera, Light | new scene there, holding it | new scene at the end, holding it | into its list | refused | moves there |
| Modifier | refused | copied to the group | copied to the scene | copied to the entity | copied there |

Every refusal shows a text. A group or a scene never goes inside itself (`ComposableLoopRules`). A shared entity does
not leave its group, as today. Ctrl+Z undoes each drop as one step. A drop at the root keeps the output the item showed.
Modifier (owner, 2026-12-26): a drop on another item copies it, as the Blender Outliner does; a drag inside the list
of its own item reorders it. Today the drop moves it. Preview: a marker row for a new scene and for a copy.
Also in this step (owner, 2026-12-26): the move preview adds or removes the `Scene` or `Source` row of 9.5 when a
drag takes the last own filter out of a scene or a texture, or brings the first one in. 9.5 leaves the case "filter"
out of `TreeMoveTests.Of_EverySlotOfTheSource_GivesTheEntriesOfTheRealDrop`; this step puts it back.
`TreeDropRules`, `TreeDropSlots` and `TreeDrop` get the mixed stack: a group, a scene, a texture and a filter can
drop between two rows of a stack, at the root too. A drop into another stack calls `StackRules.MoveItem`. An entity
dropped on a stack calls `StackRules.AddItemInNewScene` for its scene. A drop that `ComposableLoopRules` refuses shows the
text of a blocked move (`TreeDropText`).

```csharp
// Before, TreeDropRules.CanMoveBetweenListsByKind: only a list of the same kind takes the item.
KindOfItem(source) is { } kind
&& kind == KindOfItem(target)

// After: a stack takes every item that ListRules.CanHold allows for its owner.
// TreeList.OwnerItem of 9.3a1 gives the owner of the list. Core also has it: PrefabManager.Collection.Owner (ItemIds).
// Check that it is set for the lists of Project before a choice.
target.List.OwnerItem is IStack stack
&& ListRules.CanHold(stack.GetType(), source.Item!.GetType())
```

`TreeDropRules` and `TreeDropText` read fixed parent levels today. They read the nearest stack above the row in
place. A file dropped on a stack (`TreeFileDropRules`) adds its texture into that stack, with output 1 at the root.

Studio: 1. Drag a filter between two items of a group: the wall changes for the items below only. 2. Drag a nested
item to the root: its Output is the output it was showing on. 3. Drag a root item into a group on another output: it
shows on the output of the group. 4. Ctrl+Z gives the old place and the old output back. 5. A scene dropped on its
own entity is refused with a text.

**9.7 Add, and Ctrl+G. Complexity 3.**

```csharp
// Before, TreeAddCatalogue.GroupsFor
Entry(TreeAddIds.Composition, "Composition", TreeCategory.Composable),
Entry(TreeAddIds.Layer, "Layer", TreeCategory.Composable),

// After
Entry(TreeAddIds.Composition, "Group", TreeCategory.Composable),
Entry(TreeAddIds.Layer, "Scene", TreeCategory.Composable),
```

The Group entry shows only when the target is a stack (the root or a group), and the new group goes into that
stack. Today `TreeAddCatalogue.AvailableFor` adds Composition for every target, always into the root list.

```csharp
// Before, TreeAddCatalogue.AvailableFor: every target
available.TryAdd(TreeAddIds.Composition, TreeAdd.Of(TreeAddIds.Composition, "Composition", compositions, typeof(Composition)));

// After: only a stack target, into that stack
if (StackOf(target) is { } stack)
    available.TryAdd(TreeAddIds.Composition, TreeAdd.Of(TreeAddIds.Composition, "Group", stack, typeof(Composition)));
```

A texture entry of the Add panel is enabled for a stack. An item added to the root stack gets output 1: the default of a
texture is 0, and a root item on output 0 shows on no output (1.7). A content entry (Entity, Fullscreen Quad, Text) on a stack
calls `StackRules.AddItemInNewScene`. The new key `Tree.Group` (Ctrl+G) calls `StackRules.GroupItems` with
`ProjectTree.SelectedNodes` when they are in one stack, through the gate `CanRunTreeKey`. The entry menu gets
"Group". The Affinity manual does not say where Ctrl+G puts the new group: the group takes the place of the
active row (owner, 2026-12-26, the Blender way): the selected row that the inspector shows, the row clicked last. Inside
the group the rows keep their wall order, so the picture does not change. `GroupItems` of 9.2 takes the place of the
front item today, so it gets the active item as a parameter. If the active row is not in the stack of the others, Ctrl+G
does nothing. The rule is reusable: an action on several rows uses the active row as its reference. Refusals (owner, 2026-12-26): rows of two
stacks, an entity, a camera, a light or a modifier, a mix, or an item that cannot leave its stack. The entry "Group"
of the menu is greyed, and Ctrl+G writes one line to the Log that says why. Rows of two stacks are not moved together. `TreeGroup` leaves the Add catalogue here: Add reads the lists
of the target from the `TreeList` parts of 9.3a1, then the group types go.
Per decision 2, the Add menu of a scene gets "Existing entity", "Existing camera" and "Existing light". Each one opens
the list of the items of that kind in the project (`ControlRepository.ModelEntities`, `Cameras`, `Lights`, as the
slot dropdown of the old tabs), minus the items that the scene already holds. A pick calls
`PrefabManager.AddExistingItem` on the list of the scene, as one undo step. The step compares the list with the
nearest one, the slot dropdown of `ListPrefabSlot`, part by part.
Tests: `CommandBindingTests` for the new command, `AddableTypesTests`, the shortcut table test of the Studio.
Studio: 1. Shift+A on a group offers Group, Scene, the textures and the filters. 2. Add Entity on a group makes a
scene with the entity in it, and one Ctrl+Z removes both. 3. Select two items, Ctrl+G: one group holds both, in the
same order. 4. Ctrl+G on items of two stacks does nothing. 5. The Add panel opens on its search field. 6. Shift+A on
an entity or a filter offers no Group. 7. Add Group on a group puts the new group inside it. 8. In
`scene-lists.cmix`, Add on Moon, "Existing camera", Camera A: Moon holds Camera A, and a change on it changes Planet
too. 9. The list of "Existing camera" on Moon then no longer offers Camera A.

**9.8 The inspector. Complexity 4.**

```xml
<!-- Before, PanelInspector.axaml -->
<DataTemplate DataType="{x:Type TreeNodes:EntitiesGroup}"> ... </DataTemplate>
<DataTemplate DataType="{x:Type TreeNodes:FiltersGroup}"> ... </DataTemplate>

<!-- After (9.3b): the group templates are gone. The item templates stay. -->
```

The group templates go in 9.3b, and the blend section of a texture in a stack is kept there. This step adds only
Output and "Worn by". The scene keeps only `TabLayerPostFX` (decision 2). A root item shows the Output setting
(`SettingsComposition` today, for a composition only). A use in a group shows Output greyed out, with the output of
the group (`OutputRules.FollowsItsGroup`, Q11). A worn composable shows its `TextureResolution` under "Worn by"
(Q3). Today the template of a Layer shows only `TabLayerPostFX`; `TabLayerEntity`, `TabLayerCamera` and
`TabLayerLight` open only from a group entry, and 9.3b removes them (decision 2). A selected modifier row opens
its values in the inspector (Q5).
Studio: 1. A root scene and a root texture show Output. 2. A texture in a group shows Output greyed out with the
output of the group. 3. The same texture at the root shows its own Output, not greyed. 4. A group that an entity
wears shows "Worn by" with its resolution. 5. The cards of the inspector keep the look of the tree rows.

**9.9 The Preview item. Core and Studio, complexity 3. Depends on Q8.**
Today: `RenderListProcessor.SelectedCompositionId` reads `project.CompositionManager.SelectedItem`. A list selection
cannot name a nested item, a texture or a filter for the engine.

```csharp
// Before, RenderListProcessor
public Guid SelectedCompositionId => project.CompositionManager.SelectedItem?.ID ?? Guid.Empty;

// After, RenderStepProcessor: the preview item is a synced value of the project.
public Guid PreviewItemId => project.PreviewItem.Value;
```

The Studio writes `Project.PreviewItem` on each selection of the tree. A pin button in the header of the Preview
panel stops the writes while it is on, so the pin needs no sync of its own. The pin is compared with the nearest
toggle in a panel header: the header of `PanelInspector` holds its toggles in `EntryContent.Toggles` (`TogglesComposable`),
at the right end (CLAUDE.md, a control in a header is at the right end, in `Toggles`). `RenderStepProcessor` gives
the preview item a render context of its own, as a worn composable (8.2). A selected filter gives the steps of its
parent up to that filter. `SyncProtocol.Version` goes up by one (the new part).
Tests: `RenderStepProcessorTests` (`GetSteps_APreviewFilter_EndsAtThatFilter`,
`GetSteps_APreviewItem_RendersInItsOwnContext`), `PanelPreviewTests` (`Pin_On_KeepsThePreviewItem`, with two
selections), `TwoPeerTests` for the value.
Studio: 1. Select a nested group: the Preview header names it. 2. Turn the pin on, select another item: the name does
not change. 3. The pin is at the right end of the header.

**9.10 The Preview of a nested item. VL, complexity 3.** Done on 2026-12-27 (5cdf1ea6a), live check passed. Draws
Preview is saved on in the patch (owner).
The owner patches: `StackProcessor` runs the context of the preview item and sends its last target to
`Preview (Internal)`, in place of `SetTexture` of the root group (2.7). `Debug Target` stays before it.
Load: `stack-cases.cmix`. The owner selects Group B of C3, then the `Mosaic` row of C1.
The owner sees: the Preview shows the blurred checker whole; then the checker in blocks with no rectangle.

| What the owner sees | Which part is wrong |
|---|---|
| The Preview shows only the tile of the peer. | The preview context is tiled. |
| The rectangle shows for the `Mosaic` row. | Core gives the whole parent, not the steps up to the filter. |
| The Preview does not follow the selection. | The pin is on, or `Project.PreviewItem` does not sync. |

Design checked on 2026-12-27 (owner decisions): only the engine on the Studio PC draws the preview. Core:
`RenderStepProcessor.DrawsPreview` (not synced, off by default) puts the preview context into `Outputs`, after the
worn contexts and before the wall outputs; a texture preview renders whole in the context of the hidden group. The
patch sets `DrawsPreview` with a toggle next to the tile setting of the machine. VL actions, in `StackProcessor`:
`PreviewTarget` next to `OutputPictures`; `TryGetValue` on the dictionary of the targets with `PreviewTarget`, as
`Debug Target` does; its value to `RenderOutput.Composition Texture` of the second If, in place of `Preview.Render`;
remove that `Preview` node; remove the If with `SetTexture` in the ForEach over `OutputPictures` (it overwrote the worn
texture of a root group that is on the wall).

**9.10b The source list of the Preview panel. Complexity 4, design first.**
Decided by the owner on 2026-12-27, the Blender Image Editor way: the Preview panel gets a source list in its header,
next to the picker of the area. The entries are Preview, then one entry per output that the project uses (Output 1,
Output 2). The user who wants two pictures splits the area; the panel has no split of its own. The name of the item and
the pin show only for the Preview source. The source is a part of the area, not of the project. Each source has its own
Spout name (`CMiX Preview`, `CMiX Output 1`, `CMiX Output 2`); the engine with `DrawsPreview` sends them all. The
mockup is `docs/ui-kit/mockups/viewer-source.html`.

Purpose: during a show at Dataland, the operator on the Studio PC sees the whole picture of each wall output in a panel,
next to the Preview of the selected item. The wall is split over several PCs, so no PC has the whole picture today.

Findings (read on 2026-12-27):
- An output is no picture of its own. Each root item renders in the tiled context of its output, and the patch puts all
  the pictures in one mesh texture, each output at its own offset in U (a `Switch` of 2, 0 and 0, 0 in the ForEach over
  `OutputPictures`). Owner decision A: an Output entry
  shows the whole output, so the engine that draws the preview renders each used output once more, not tiled.
- The Studio has one `PreviewReceiver`, for `CMiX Preview` (`AddCMiXStudio`). Each Spout name needs its own receiver.
- `AreaLeaf` (CMiX.UI) holds only `Key`, and `AreaSettings` saves only `Choice`. The source needs one more saved field.
- `PanelChoice` values are shared by all the areas, so the source cannot live on the choice.

Phases 1 and 2 done on 2026-12-27: 51aebd72e, f9c5667c2, 35ffcc6b4, be4792f60. Tier 2: Core 5652, UI 2965, Studio 4168
passed. Changed after the owner's check (dff44941a): the ComboBox became a fixed row, the Preview toggle and the 9 slot
numbers of the Output row of the inspector (shared OutputNumberStyles), an unused number grey. Phase 3 (VL) open.
Held: Ctrl+wheel on the row can step onto a grey number (WheelStepRules in CMiX.UI does not skip disabled items).

Phase 1, Core. Complexity 4, Opus.
- `RenderStepProcessor`: when `DrawsPreview` is on, one whole context per output that a root item uses, after the
  preview context. In each one, the root items of that output and the root filters render as one stack, back first,
  in the hidden group. Two new members: the used outputs, ascending, and the target of the whole context of one output.
  ```
  BEFORE  Outputs: worn contexts, preview context, 1, 2
  AFTER   Outputs: worn contexts, preview context, whole 1, whole 2, 1, 2
  ```
- Tests: two outputs give two whole contexts, not tiled, each ends in one target; `DrawsPreview` off gives none; an item
  on output 0 gives none; a change of output rebuilds the list on the next call, and the call after it gives the same.

Phase 2, Studio. Complexity 4, Opus.
- One receiver per Spout name, made the first time that a panel asks for it, and freed when the last panel detaches.
  ```
  BEFORE  services.AddSingleton(provider => new PreviewReceiver(..., PreviewReceiver.DefaultSenderName));
  AFTER   services.AddSingleton<PreviewReceivers>();   // ReceiverOf("CMiX Output 1")
  ```
- `AreaLeaf` gets one saved text for the panel, and `AreaSettings` writes it only when it is set.
  ```
  BEFORE  { "Choice": "Preview" }
  AFTER   { "Choice": "Preview", "Source": "Output 1" }
  ```
- The Preview header: the area picker, then a ComboBox of the sources (Preview, then Output n for each used output),
  then the item name and the pin, which show only for Preview. A source whose output goes falls back to Preview.
- Tests: the list follows the outputs of the root items; the saved source comes back after a restart; a removed output
  gives Preview; two panels on one source share one receiver.
- Studio check: 1. Pick Output 1: the name and the pin go. 2. Split the area, pick Preview in one part: both show.
  3. Restart the Studio: each area keeps its source. 4. Set the only output 2 item to output 1: the panel goes to Preview.

Phase 3, VL. The owner patches, one action at a time. Complexity 3.
- In `StackProcessor`, a ForEach over the used outputs: `TryGetValue` on the targets dictionary with the target of the
  whole context, then a `SpoutSender` named `CMiX Output` and the number, with the same `ChangeFormat` as the Preview
  sender.
- Studio check: with Debug Tile off, Output 1 shows the whole wall of output 1, and the wall itself does not change.

Names decided by the owner on 2026-12-27: `RenderStepProcessor.FinalOutputs` (the used outputs) and
`GetFinalOutputTarget(int output)`, and `AreaLeaf.Source`, saved as `Source` in `AreaSettings`.
Held: the engine renders every used output, also when no panel shows it. A later step can sync the shown outputs.
Held (owner, 2026-12-27, "see later"): a source "Wall" that shows all the outputs in their places on the mesh.
Phase 3 patched by the owner on 2026-12-27: Output 1 and Output 2 show. Committed 8770788f2 (with the light and beat
relinks of other sessions) and 2f41df06b (public channels). 9.10b is done.

**9.11a The filter popover of the tree. Complexity 4.** Built on 2026-12-27: 54f07c37b, e47e9bbaa, da6f495c5,
b27efd0aa. Owner: the drag counts the shown rows, icon FilterOutline (key TreeFilter), On the wall now also hides the
rows that a solo mutes. Open: the owner's Studio check, title "Shown Rows", rename of TreeSearchFilter, the search
parent with no shown child, TreeEntry.CountOf has no caller.
Per area, a popover in the bar of `PanelSide`, as the filter popover of the Outliner of Blender (owner, 2026-12-26).
It replaces the mode dropdown. Groups, scenes and textures always show: they are the structure. The toggles:
Filters, Entities, Cameras, Lights, Modifiers, and "On the wall now", which hides the hidden items and the hidden
filters. Modifiers is off by default (Q5: the Blender way, Object Contents). The others are on by default. The cursor,
the Shift range and `CloseLevel` move over the shown rows only. A row that a toggle hides keeps its place in the list.
The state is per area. CMiX.UI only carries it as one text value of `AreaLeaf` (the Memento pattern), saved next to
`Choice` in `AreaSettings`. The Studio reads a `TreeViewSettings` from it, and each `PanelProjectTree` keeps the live
state. The text value is `PanelSettings` (decision 4). Old settings files with no value open with the defaults.

```csharp
// Before, AreaLeaf: the key of the panel only.
[ObservableProperty]
private string key;

// After: CMiX.UI carries the view state of the area and does not read it.
[ObservableProperty]
private string key;
[ObservableProperty]
private string panelSettings;

// New, Studio: the shape of that text.
public class TreeViewSettings
{
    public bool ShowsFilters { get; set; } = true;
    public bool ShowsEntities { get; set; } = true;
    public bool ShowsCameras { get; set; } = true;
    public bool ShowsLights { get; set; } = true;
    public bool ShowsModifiers { get; set; }
    public bool ShowsOnTheWallOnly { get; set; }
}
```

`ProjectTree` stays one singleton: the selection and `IsExpanded` stay shared. A row closed in one area closes in the
other.
Studio: 1. Two tree areas show two sets of toggles at one time. 2. Filters off shows no filter of a stack. 3. "On the
wall now" hides a hidden scene. 4. The arrow keys skip the rows that a toggle hides. 5. Close and open the Studio: each
area keeps its toggles. 6. A new area shows no modifier row.

**9.11b Sources mode. Moved to Later by the owner on 2026-12-27.**
Each texture one time, with its places under it. This is another shape of the tree, not a filter of the rows of
9.11a. The owner decides the design before the step.
Studio: 1. Sources mode lists a shared texture one time with two places.

**9.12 The documents. Complexity 2.**
`docs/DEVELOPMENT.md`: the sections The project tree, Duplicates and shared textures, Items, parts and IDs (the
line about `TextureListProcessor`), Keyboard shortcuts, and How to test the engine patch (the switch, the text, the
target viewer, the twins). `ARCHITECTURE.md` section 4: Composition, Layer, Composable, and the new words Stack, Group,
Scene. `docs/tiled-rendering.md`: the worn composable.
Check: a search of `TextureListProcessor`, `CompositionsGroup` and `LayersGroup` in the three documents finds only
the lines of the old path.

End of phase 9: the owner builds one real cue in the Studio with the new tree and looks at it on the wall. Then the
main agent brings back the output mark of Later to the owner.

Done on 2026-12-27: 9.12 (7b049e8a8, 0195971de), the Scene row eye hides cameras and lights (d18a62abf), the cleanup
(338e944bb). Left: the owner's real cue on the wall, then the output mark.

Cleanup at the end of phase 9 (owner, 2026-12-26): the removal of the Layers tab (a63cb1561) left three parts that no
view uses. Each stays until then, and goes if no step of phase 9 needs it again: `EditorPrefabSlot`,
`EntityDropBehavior` (the file drop of an entity list) and `PanelAddEntity`. The `Slot` entry menu stays: the rows of the
tree and the filter cards use it. Their tests go with them. The same step fixes the line of `ARCHITECTURE.md` that names the tab of a
layer. A removed file comes back from the commit before its removal.

### Phase 10: the old path goes, the names change, and the cleanup (5 steps)

Phase 10 starts only after one show on the new path at Dataland (One desktop).

**10.1 The old path goes. VL complexity 3, Core complexity 2.**
The owner removes: `ComposableSwitch` (the two call sites call `StackProcessor`), `ComposableProcessor` (after a
search in `dl_pm.vl`, which names it one time), the operations `Compositions`, `LayerItems`, `CameraItems`,
`TextureSources` of `EngineControlLookup` when nothing uses them. `Debug Target` stays.
Core removes, after the owner's patch: `RenderListProcessor.CompositionIds`, `SelectedCompositionId`,
`GetTextureSourceIds(Guid)`, `TextureListProcessor`, and `Composition.TextureModifierManager` leaves the walk (it is
empty since 9.4). `GetItemIds` and `GetCameraIds` stay when the `Scene` step still calls them.
Check: every case with its twin on the wall (black), then a search of each removed name in the three patch files.

**10.2 The rename. Complexity 4, one commit per name. Q1 is decided; depends on Q16.**
The steps of "How to rename" in `CLAUDE.md`, for `Composition` to `Group`, `Layer` to `Scene`, `LayerManager` and
`CompositionManager` to `StackManager`.

```csharp
// ControlModelJsonConverter.LegacyTypeNames
["CMiX.Core.Compositing.CompositionModel"] = "CMiX.Core.Compositing.GroupModel",
["CMiX.Core.Compositing.LayerModel"] = "CMiX.Core.Compositing.SceneModel",
```

`LegacyProperties` keeps the JSON keys `LayerManager` and `CompositionManager`. `SyncProtocol.Version` goes up by
one. The views `Composition.axaml` and `Layer.axaml` take the names of their models, for the view locator.
The owner sees these red nodes and gives each its new name: the Core types `Composition` and `Layer` (type pins and
nodes), `LayerManager` (2), `CompositionManager` (1), and the engine classes `Composition` and `Layer`, which take
the names of Q16, because `TypeRegistry` matches by name. `dl_pm.vl` names `CMiX.Engine.Compositing.Composition` two
times.
Check: `ProjectFileCompatibilityTests`, `ControlRepositoryVlMembersTests`, `OneTypePerFileTests`, `FolderWordsTests`,
then every case with its twin on the wall.

**10.3 The big cleanup. Complexity 4, then the owner's check.**
Before the step, the main agent lists every part that this plan made for a time only, reads each one, and gives the
owner the list with one line each: remove, keep, or keep as a debug tool. The owner decides per line. The list holds at
least:
- Core and Studio: the hide of the Modifiers group of a texture (`TreeGroup.IsTexture`, phase 9 shows modifiers as rows),
  the mask toggle only on a `ComposableBase` (`TogglesComposable`), the guard of `RenderListProcessor.CompositionIds`,
  the old overloads that only the old path called, and the tests that only test removed code.
- Engine: `New Path` and the two Ifs, `StepsText` and its debug If, `Debug Tile`, the debug view of the blend in
  `StackProcessor` (2.8), `Debug Target` (it becomes the Preview
  of a selected item in 9.10), the copies of `RenderComposable` and `TextureFXManager` when the old ones are gone, and
  the operations of `EngineControlLookup` that nothing calls.
- The test cases: `StackCasesProject`, the twins, the `.steps.txt` files, and the variables `CMIX_STACK_CASES` and
  `CMIX_STACK_BASE`.
- Findings held during the plan: each line of Held findings, and every finding that a step report named
  "not changed".
- Documentation: docs/DEVELOPMENT.md (section The project tree, the render list, the debug tools that stay), and the
  vocabulary of ARCHITECTURE.md section 4.
Then one commit per line that the owner chose. A search for each removed name in `.cs`, `.axaml`, `.md` and the
patches finds nothing.
Check: every case with its twin on the wall (black), and a real show as before.

**10.4 The four suites. Complexity 1.**
Each suite one time. The counts go into the answer.

**10.5 The end. Complexity 5, main agent.**
The retrospective in the answer. The session asks the owner to remove this plan, the mockup, the case files and its
scratch copy.

### Later (no steps yet)

Each one gets its own short plan when the owner asks.

- The output mark. Bring it back to the owner at the end of phase 9. The question: how the tree tells what else shows
  on the output of an item. The owner does not want an Output badge on the rows, and a line at the left of a row
  does not say which output it is. Found so far: Cubase has the agent "Show Channels that are Connected to the First
  Selected Channel" (it hides the others, a command run once). Sequoia extends the selection to the tracks routed to
  the selected tracks. The Bitwig manual has nothing. Candidates: a row menu entry "Show only this output", or
  "Select the items of this output". Mockup: `docs/ui-kit/mockups/output-mark.html`.

- Sources mode (was 9.11b). It answers "where is this texture used?": each texture and each worn group once, with its
  places under it, as the Blender File mode of the Outliner. A smaller answer: the places in the inspector of the
  texture, as "Worn by" of a group.

- Replace in place. "Replace with" in the entry menu opens the Add panel and keeps blend, mask, own filters and
  output: the new item takes the place and the `Compositing`, `Mask`, `TextureModifierManager` and `SelectedOutput`
  models of the old one, as one undo step. The entry is `MenuAnchor.ReplacesData`, so it is never under the pointer.
- A mask input on a filter, beside the stack mask. A filter gets a part with the settings of `MaskSettings` and one
  texture selector (the pattern of `TextureFilterBase.TextureSelectors`). The mockup shows it as a texture row under
  the filter with "Mask: red".
- Bypass on a filter. The render list already leaves out a filter with `Hidden` true. Only the toggle and the Off
  badge of the row are new.
- Animated output. Per Q4: a root item gets one weight per output that it can reach (modulatable values), Core
  gives one output picture per such output, and the item renders in an output only while its weight there is above 0. The
  count of output pictures stays fixed while the weights move, so the shader does not rebuild. This also ends the limit of
  Q13.
- The badges of a row (moved out of phase 9 by the owner on 2026-12-22): the output of a root item, the blend of a
  texture, Off on a hidden filter, "N uses" on an item in more than one list, and the mask toggle on a texture row.
- The linked share mark: a click on "N uses" lists the places and jumps to one. It needs the badges.
- A sharp tile (found in 2.4 on 2026-12-23). A scene texture holds the whole scene squeezed into the tile size, and
  the blend crops it, so a tile of 0.6 shows about 690 px stretched to 1152. The fix crops in the fullscreen quad:
  `ComputeTexture` gets a `Tex Coord` input from `Tile`, through `RenderAllEntities`, `RenderFullscreenQuad` and
  `Texture`, and the blend reads the whole target.

## Held findings

Found during the steps and not fixed. Step 10.3 lists each one for the owner: fix, keep, or move to its own plan.
The memory note `project_composable_tree.md` keeps a copy, because this plan file is not in git.

The picture:
- The new path is about one pixel off from the old path (5.2). Thin lines stay at the edges with the twins: C1, C1b,
  C2, C3, C7, C7b, C9. C2 has no filter, so the cause is not `Mosaic`: the size of a target or a half pixel in the
  sampling.
- T7 shows the checker grey at half brightness (5.2). The new path gives the same picture, so the cause is in the
  case or in the mask, not in the new path.
- The Preview is stretched.
- A scene target can be one frame late: the `Scene` step draws with `DrawLayer` in the same frame (3.2).
- An opaque coloured background under a soft `OneBelow` mask at the bottom of a blend gets darker at the soft edge
  (5.1). No case uses it today.

The render list and Core:
- `CompositionIds` and `GetTextureSourceIds(output)` allocate each frame.
- C3: Group B has no `Blend` step when its top item is a filter.
- The same filter object can run in two steps.
- A texture on two outputs runs its own filters two times per frame: `DrawTexturesOfOutput` runs once per output
  (6.2 review). The same problem as Q7, for own filters. Not in 6.2.
- A filter with a size in texels (`Mosaic` cells, `Blur`, `Edge`) looks different on two outputs with a different
  count of pixels per metre on the building. A colour filter (a grade) looks the same. Today too. A look decision.
- A target number with two digits shifts the `Source` column of the render list as text.
- A picture with an empty `ItemId` gives a null composable.

The Studio:
- A rename writes no entry to the Log.
- The default names of new items changed.
- A Duplicate of a composition leaves rows with no names.
- `Pouet.cmix` fails to open: "Unknown type: SequencePlayerModel".

The venue and the export:
- The tile shaders are not tested in vvvv on several machines.
- The tile conversion of a `TextureSpace.Composition` source, and the seam check at Dataland (3.2).
- Points 1 and 3 of 2.9, and C0b on two walls at Dataland.
- A background colour per output.
- The export wrapper app has no input pins (2.9, point 5).

## Saved projects

Since 2026-12-10 an old `.cmix` file may break (owner decision). What happens with this plan:

- Phases 1 to 8: an old file opens as today. The new parts take their defaults. A composition is a root group, a
  layer is a scene. A nested group keeps the output 0 at load (1.2).
- 9.4: the filters of a composition move to the top of its stack at load. When 0.1 needs it, the filter lists turn
  over. The layer lists do not turn over. A file saved after 9.4 does not open right in an older build.
- 10.2: the two `LegacyTypeNames` lines and the `LegacyProperties` keys keep an old file opening. They cost four
  lines, so the plan keeps them though a break is allowed.
- The worn resolution (8.2), the output of textures (1.3) and the preview item (9.9) are new keys with defaults.
- Before 1.2, 1.3, 8.2, 9.4 and 10.2: `ProjectFileCompatibilityTests` with `CMIX_SAMPLE_PROJECTS`.

## The wire

- No new message type. A group action, a move with its output and an add with its scene are list messages
  (`MessageAddItem`, `MessageMoveItem`, `MessageRemoveItem`) and value messages in one transaction.
- The type name of a model travels in a list message. After 10.2 an older peer does not know `GroupModel`.
- `SyncProtocol.Version`: 7 today. 8 in step 1.2 (the first new part), then one more in 8.2 (new part), 9.4 (the
  lists change), 9.9 (new part) and 10.2 (the part IDs of the stack lists change with the property name).
- The Studio and the engine update together at each of these steps.
- The switch `New Path` is not on the wire (Q9).

## VL names and red nodes

| Phase | Red nodes that the owner sees | Reason |
|---|---|---|
| 1 | None expected. | No Core name changes. `SelectedOutput` moves to the base class with the same name. |
| 2 | None from Core. `dl_pm.vl` turns red until its call site names `ComposableSwitch` (2.1). | The owner adds nodes: `ComposableSwitch`, `StackProcessor`, the operations `Outputs`, `Steps`, `OutputPictures`, `TextureSourcesOfOutput`, `StepsText`. |
| 3 to 8 | None from Core. The owner adds nodes. | New Core members only: `RenderStepProcessor`, `Outputs`, `GetSteps`, `GetTextureSourceIds`, `OutputPictures`, `TargetCount`, `GetWornTarget`. |
| 9 | None expected. | The Studio and Core rules change. 9.4 changes data, not names. 9.9 adds `PreviewItemId`. |
| 10.1 | The nodes of the removed members, when a patch still calls one. | `CompositionIds`, `SelectedCompositionId`, `GetTextureSourceIds` with an id, `TextureListProcessor`. |
| 10.2 | `Composition`, `Layer`, `LayerManager`, `CompositionManager`; the engine classes by name; `dl_pm.vl`. | The rename. |

A move of a Core type to another namespace is not in this plan. It can break vvvv with no error.

## Risks and open points

- The size of the VL work. Phase 2 is the largest patch change, in seven sittings with one check each. The switch and
  case C0a keep the show safe: the old path runs until phase 10.
- The comparison of the two paths is valid on today's shapes only. The twins give the compare on the new path alone.
- An item under a root filter blends inside its run first. Its blend mode no longer acts on the root items of
  other runs below it. This follows from the agreed rule of the hidden groups.
- One engine filter in two steps of one frame (Q7): 6.2 and 8.5.
- An output switch under a root filter rebuilds the venue shader one time (Q13).
- The cost of nine UV channels in the venue shader (7.2). The owner measures against 0.3.
- Video memory: one render texture per target at the tile resolution, plus the targets of the old path, which stay
  allocated while the switch is on. The regression line notes it at each VL step.
- The state of a step lives at its index in the `ForEach`. A hide moves every later step to another index, so
  shaders can rebuild on a hide. The owner notes a freeze at a hide in the regression line.
- A media texture in a stack on a tiled peer (3.2): the conversion from the whole picture to the tile must give the
  same texels on every peer (`docs/tiled-rendering.md`, rule 2).
- A worn composable renders two times (Q3), and a worn composable that wears another one needs the order of the
  contexts to follow the dependency (8.2). `ComposableLoopRules` refuses a loop.
- One engine `Layer` object that renders in two contexts in one frame (8.5) can need a step of its own.
- `TreeNode` with several lists per entry touches the drag, the grab, the search and the counts. 9.1 sized it: 9.3a1
  gives each row the kind and the owner of its list, and 9.3a2 gives the entries of a move their list, both with no
  visible change, so 9.3b can remove the group entries.
- `Layer.GetItemsBlockingMove` blocks a scene that shares items with a sibling. With nested stacks the owner can
  meet this block more often. The rule stays, and the text of the block names the items.
- The update order. `UpdateOrderProcessor` has the rows `Layer`, `Composition`, `Project`. A texture source is a
  composable after 1.3 and stays in the row of `ITextureSource`: `UpdateOrderProcessorTests` gets one test for it.
- The reference checks for the UX (Blender, Affinity) and the part by part compare of the modes control are not done
  in this plan. 9.1 and 9.7 do them from the manuals before the owner decides phase 9.

## Rules for every subagent

Each brief carries `CLAUDE.md`. A subagent reads its step and the code that it touches first. When it finds a
problem that can change another step or the design above, it stops and asks. The main agent checks every commit
before the next step: the message form, no trailer, only the files of the step, no em or en dash, comments in STE.
The main agent does not edit the files of a step while its subagent runs.
