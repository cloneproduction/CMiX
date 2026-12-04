# Pattern plan

Source: [docs/pattern-audit.md](../pattern-audit.md). Date: 2026-12-03. Status: reviewed against the code, not approved.

## Steps at a glance

| Phase | Steps (complexity) | Blocked by a question |
|---|---|---|
| 1. Bugs: done | 1.1 (2), 1.2 (2), 1.3 (1) | 6: keep `LocalReflection` unsaved |
| 2. Cheap guards: done | 2.1 (1), 2.2 (2), 2.3 (3), 2.4 (4), 2.5 (3), 2.5b (2), 2.6a (3), 2.6b (2) | 7: rename the converters. 3: Escape as in Blender |
| 3. Core: done | 3.1 (1), 3.2 (3), 3.5 (2), 3.6 (1), 3.8 (2), 3.9 (2), 3.10 (3). 3.3, 3.4 and 3.7 are dropped | 1: Populate and Load. 8: `UniqueNameRules` |
| 4. Sync: done | 4.1 (1), 4.2 (2), 4.3 (3), 4.4 (2), 4.5 (2), 4.6 (2) | none |
| 5. Studio: done, 5.3 held | 5.1 (3), 5.2 (2), 5.3 (1), 5.4 (3), 5.5 (3) | 5.1: question 2 |
| 6. Rule breaks: done | 6.1 (2), 6.2 (2), 6.3 (1). `EngineHost.Start` keeps its signature: the VL patch calls it | 5: `StartAsEngineInline` and `StartAsEngineOnQueue` |

Order inside a phase: 2.4 after 2.3, 2.6 after 2.5, 3.2 after 1.1 and 3.1, 3.9 after 3.6, 4.1 then 4.2 then 4.3 then 4.5, 5.3 after 5.1.

The owner decided on 2026-12-04: CMiX gets no node graph. The steps that only served the graph are dropped.

## Rules for every step

- One step is one commit. The build and the tests pass at every commit.
- Build and test in the scratch copy `D:\scratch\CMiX\<session id>`, synced with robocopy. Edit only in the repo.
- Tests per step: `--filter FullyQualifiedName~<Type>Tests` for each type that changed, plus the tests the step names.
  A step that touches `.axaml` also runs `SizeLiteralTests` and `ColorLiteralTests`. The three full suites run once, at the end of the plan.
- A step that changes a model, a JSON key or a fixed id runs `ProjectFileCompatibilityTests` with `CMIX_SAMPLE_PROJECTS` set.
- Names the vvvv patches read stay: `SyncPeer.Status` (string), `UpdateOrderProcessor.OrderedIds`, `ManagerData`, `PrefabManager`, `ControlRepository.Controls`.
  A grep of the `.vl` files found none of the other names this plan touches.
- Wire type names stay. A new field or a new hash field is safe for old readers. A changed field is not.
- Complexity: 1 goes to a Sonnet subagent, 2 to 4 to an Opus subagent, 5 to the main agent.
- A subagent that finds a problem which changes another step stops and asks.

## Open questions for the owner

Each question blocks only the step that names it.

1. Step 3.1: the verb pair of the base model helpers. Candidates: `PopulateBaseModel` and `LoadBaseModel` (3 classes use it), or `FillBaseModel` and `ReadBaseModel` (2 classes).
2. Step 5.1: the name of the shared list actions now in `TreeEdit`. Candidates: `ListEdit`, `ListActions`, keep `TreeEdit`.
3. Step 2.5: Blender cancels every modal operator with Escape and with a right press, and a cancelled value drag restores the value. Does a value drag in CMiX do the same?
4. Step 3.7: dropped with the node graph.
5. Step 6.1: the names of the two start methods of the engine, for example `StartAsEngineInline` and `StartAsEngineOnQueue`.
6. Step 1.1: `LocalReflection` has a name, a visibility and a solo that are never saved. Save them (a new JSON key), or keep them unsaved?
7. Step 2.3: the two sync converters take a `SyncPhase`. Rename them (`SyncPhaseToIsConnectingConverter`) or keep the names?
8. Step 3.8: the name of the shared name rule. A Redis address is not a prefab. Candidates: `UniqueNameRules`, `PrefabNameRules`.

## Phase 1: bugs

### 1.1 The round-trip test checks the PrefabService, and two modulators load it (cx 2)

`ValueWalker` skips the `PrefabService` in two places, so `ControlRoundTripTests` never checks the name, the visibility and the solo.
`LFOModulator.FromModel` and `RandomModulator.FromModel` never call `PrefabService.FromModel`.

```csharp
// ValueWalker.cs:72 and :114, before
private static readonly string[] SkippedSuffixes = { "Manager", "Service", "Repository", ... };
if (p.Name is "PrefabService" or "ControlRepository" or ...) continue;
// after: "Service" and "PrefabService" go. PrefabService is the only Core class whose name ends in Service.
private static readonly string[] SkippedSuffixes = { "Manager", "Repository", ... };
if (p.Name is "ControlRepository" or ...) continue;
```

```csharp
// LFOModulator.FromModel, after
ID = m.ID;
PrefabService.FromModel(m.PrefabService);
Period.FromModel(m.Period);
```

- Failing today: `LFOModulator`, `RandomModulator`, `LocalReflection`, and `Layer` through its `LocalReflection`.
- `LocalReflection` has a `PrefabService`, but `LocalReflectionModel` has no key for it. Two ways, owner decision (question 6):
  a new JSON key `PrefabService` in `LocalReflectionModel` (it also changes the wire shape, and needs `ProjectFileCompatibilityTests`),
  or a line in `UnsavedPaths` of `ControlRoundTripTests` with the reason.
- Files: `CMiX.Core.Tests/ValueWalker.cs`, `LFOModulator.cs`, `RandomModulator.cs`, and `LocalReflection.cs` or `ControlRoundTripTests.cs`.
- Tests: `ControlRoundTripTests`. When other types fail, stop and report the list.

### 1.2 FullscreenQuad has a place in the update order (cx 2)

`UpdateOrderProcessor.Position` (`CMiX.Core/Processors/UpdateOrderProcessor.cs:49`) gives -1 to a kind with no row, so `FullscreenQuad` updates first.
The set of model entities is written in `ControlRepository.cs:31` and `UpdateOrderProcessor.cs:27`.

```csharp
// before
new[] { typeof(Entity), typeof(TextEntity), typeof(LightEntity), typeof(Camera) },
ModelEntities = new FilteredControls<IPrefab>(Controls, prefab => prefab is Entity or TextEntity or FullscreenQuad);
// after
public interface IModelEntity : IPrefab { }            // Entity, TextEntity, FullscreenQuad
new[] { typeof(IModelEntity), typeof(LightEntity), typeof(Camera) },
ModelEntities = new FilteredControls<IPrefab>(Controls, prefab => prefab is IModelEntity);
```

- Files: new `CMiX.Core/Compositing/IModelEntity.cs` (namespace `CMiX.Core.Compositing`, the folder of `Entity`), `Entity.cs`, `TextEntity.cs`,
  `FullscreenQuad.cs`, `UpdateOrderProcessor.cs`, `ControlRepository.cs`.
- `EntitiesGroup.cs` and `TreeAddCatalogue.cs` keep their ordered lists of types: they are the order of the add menu (see 5.2).
- `ModelEntities` keeps its element type `IPrefab`. No VL patch reads `ModelEntities`.
- Tests: `UpdateOrderProcessorTests` gets `OrderedIds_FullscreenQuad_UpdatesAfterItsTextureSources`. Run `ControlRepositoryTests`.

### 1.3 The tree search box leaves the tree when its area closes (cx 1)

```csharp
// TextBoxSearchTree.axaml.cs (Views/Tree/Toolbar), after
// Watch(ProjectTree? tree) is extracted from OnDataContextChanged.
protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
{
    base.OnAttachedToVisualTree(e);
    Watch(DataContext as ProjectTree);      // a reattach with the same DataContext raises no DataContextChanged
}
protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
{
    base.OnDetachedFromVisualTree(e);
    Watch(null);
}
```

- Tests: `TextBoxSearchTreeTests` (exists) gets `Detach_FromTheWindow_StopsTheSearchFocus`.

## Phase 2: cheap guards

### 2.1 One marker for a structural message (cx 1)

```csharp
// before, SnapshotCompactor.cs:156
if (message is IMessageManager or MessageProjectSnapshot) { StopTimer(); Request(); return; }
// after
public interface IStructuralMessage : IMessage { }
public interface IMessageManager : IStructuralMessage { }
public record MessageProjectSnapshot(...) : IStructuralMessage;
if (message is IStructuralMessage) { StopTimer(); Request(); return; }
```

- Files: new `CMiX.Core/Networking/Messages/IStructuralMessage.cs`, `CMiX.Core/Prefabs/Messages/IMessageManager.cs`,
  `CMiX.Core/Networking/Messages/MessageProjectSnapshot.cs`, `SnapshotCompactor.cs`.
- The 5 manager messages (add, remove, move, select, clear selection) stay structural, as today.
- `ProjectSyncTarget.cs:49`, `SyncPeer.Apply.cs:81` and `PrefabManager.Receive` keep their type checks: they need the concrete type.
- No wire change: only the concrete type name travels.
- Tests: `SnapshotCompactorTests`.

### 2.2 Each message kind is safe to apply twice (cx 2)

```csharp
[Theory, MemberData(nameof(MessageKinds))]
public void Apply_TheSameMessageTwice_GivesTheSameProject(IMessage message)
```

- The test calls `ProjectSyncTarget.Apply(message)` twice. It compares the `ProjectSerializer` JSON of `Project.ToModel()` after one apply and after two.
- A move needs a list of 3 or more items and a move that is not its own inverse: `Move(0,1)` on 2 items passes by mistake.
- `MessageMoveItem` fails today: it moves by index. It goes into a named exception list with its reason, like the lists of `ControlRoundTripTests`.
  The others are safe: add checks the model ID, remove works by ID, select by ID.
- The test covers a duplicate that comes right after the first copy. `AppliedMemory` covers a late duplicate.
- Files: new `CMiX.Core.Tests/MessageApplyTwiceTests.cs`.

### 2.3 The peer state is an enum (cx 3)

```csharp
// SyncPeer.Panel.cs:98, before
public string Status =>
    _run == null ? "Not started" :
    !IsConnected ? (_wasConnected ? "Reconnecting" : "Connecting") : ...
// after: the same chain gives the enum
public SyncPhase Phase => <the same chain as Status today>;
public string Status => SyncPhaseText.Of(Phase);        // the engine patch and the Console read this
```

```csharp
// SyncStatusIsConnectingConverter, before
return status is "Connecting" or "Reconnecting";
// after
return value is SyncPhase.Connecting or SyncPhase.Reconnecting;
```

- `Phase` is computed, not stored: it reads `_run`, `IsConnected`, `_wasConnected`, `_activity`, `IsJoined`, as `Status` does today.
- `_activity` becomes `SyncPhase?` ("Joining", "Pushing", "Checking", or null).
- Each of the 8 places that raises `Status` also raises `Phase` (`SyncPeer.Panel.cs:62` and `:66`, `SyncPeer.cs:96`, `:160`, `:258`,
  `SyncPeer.Connection.cs:57`, `SyncPeer.Follower.cs:52`). `Status` keeps its own `PropertyChanged`: the Console filters on it.
- `Status` keeps the same texts: the engine patch reads it, and 15 test asserts read it.
- The converters take a `SyncPhase` now. Their names follow `<Input>To<Output>Converter` (question 7).
- Files: `SyncPeer.Panel.cs`, `SyncPeer.Join.cs`, `SyncPeer.StartCheck.cs`, new `SyncPhase.cs` and `SyncPhaseText.cs`, the two converters,
  `BadgeSyncStatus.axaml`, `SettingsSync.axaml`.
- Tests: `SyncPeerStopTests`, `SyncPeerStartCheckTests`, `SyncPeerRestartTests`, `SyncPeerRedisOutageTests`, `BadgeSyncStatusTests`,
  `SyncStatusConnectTextConverterTests`, a new `SyncStatusIsConnectingConverterTests`.

### 2.4 A peer tells when it is too old (cx 4, after 2.3)

```csharp
// RedisSyncStore.WriteSnapshotAsync, after: the store writes the version itself
new HashEntry(SnapshotProtocolField, SyncProtocol.Version)
// a snapshot read, after
if (snapshot.Protocol > SyncProtocol.Version) { _updateNeeded = true; RaisePhase(); return; }
```

- `Snapshot` gets `int Protocol`. `ReadSnapshotAsync` reads the field, and 1 when it is missing.
- `UpdateNeeded` is its own field: the `finally` of the join lock clears `_activity` (`SyncPeer.Join.cs:191`), so a phase in `_activity` would not stay.
  `Phase` checks `_updateNeeded` first. `Stop` clears it.
- 3 paths read a snapshot and check the version: `ApplyStoreStateAsync` (join), `EvaluateStartAsync` (start check), `OnFollowerErrorAsync` (recovery).
  A peer that needs an update never pushes.
- `WriteSnapshotAsync` deletes the key and sets the fields in one transaction. Else a field of a newer writer stays in the hash.
- The heartbeat gets a `protocol` field too, so the peer list can show a peer that is too old. Old readers skip unknown fields.
- Files: `RedisSyncStore.cs`, `Snapshot.cs`, `SyncPeer.Join.cs`, `SyncPeer.StartCheck.cs`, `SyncPeer.Follower.cs`, `SyncPeer.Presence.cs`,
  `SnapshotCompactor.cs`, new `SyncProtocol.cs`, `CMiX.Core.Tests/InMemorySyncStore.cs`, `SyncTestHelpers.cs`.
- Tests: `SyncPeerJoinTests`, `SyncPeerStartCheckTests`, `SyncStoreContractTests`, `RedisSyncStoreIntegrationTests`.

### 2.5 Escape ends every drag mode (cx 3, question 3)

```csharp
// ListBoxReorder.cs:318 (ReorderDrag), today, the same in TreeRowDrag:150 and PanelAreas:195
private void OnKeyDownTunnel(object? sender, KeyEventArgs e)
{
    if (e.Key != Key.Escape) return;
    CancelMode();
}
// after: StartTakingClick also hooks KeyDown on the TopLevel (Tunnel, handledEventsToo: true),
// cancels the mode on Escape and sets e.Handled. The three handlers go.
```

- Only `StartTakingClick` hooks Escape. These are the drag modes: `DragGesture`, `ReorderDrag`, `TreeRowDrag`, `TreeGrab`, `AreaSplitMode`.
  `Start` keeps its press rule only: the typing modes (`TextBoxKeyGesture`, `TypingMode`, `TextEdit`) take Escape in their box,
  and `TypingMode.CancelMode` raises an Escape of its own, so a window Escape would loop.
- `TreeGrabInput` keeps its key switch for Up, Down and Enter. Its Escape case becomes `case Key.Escape: break;`,
  else its default case takes the key first.
- `DragGesture.cs` needs no edit. Its `CancelMode` already calls `Restore`. Escape during a value drag is new behaviour (question 3).
- The other Escape users (`PanelFocusCycle`, `TreeKeyInput`, `TextBoxSearchTree`, `ListGroupedSearch`, `PopupClose`) skip a handled key.
- Limit: a mode in a popup hooks the `PopupRoot`. That is the same as `ListBoxReorder` today.
- Files: `PressEndsMode.cs`, `ListBoxReorder.cs`, `TreeRowDrag.cs`, `TreeGrabInput.cs`, `PanelAreas.cs`.
- Tests: `PressEndsModeTests` gets `Escape_DuringAMode_CancelsIt` and `Escape_DuringATypingMode_LeavesItToTheBox`.
  `DragGestureTests` gets `Escape_DuringADrag_RestoresThePressValue`.
  Run `ListBoxReorderTests`, `TreeRowDragTests`, `TreeGrabTests`, `PanelAreasTests`, `PanelFocusCycleTests`, `ProjectTreeSearchExitTests`.

### 2.6a The toggle stroke is a temporary mode (cx 3, after 2.5)

```csharp
// ToggleDragBehavior.cs:61, before: every press ends the stroke, before the button check
EndStroke();
// after
private sealed class Stroke : IModeTemporary { ... }      // keeps each changed button with its old IsChecked
pressEnds = PressEndsMode.StartTakingClick(owner, stroke);
```

- `OnPressed` ends the stroke only on a left press. Else a right press commits before `PressEndsMode` can cancel.
- The stroke keeps the buttons it changed with their old `IsChecked`, the first button too: the press toggled it, so its old state is `!paintValue`.
- Cancel puts them back, then disposes the scope of `BeginStroke` (`BeginUndoCapture`, `MainWindow.axaml.cs:72`). No undo step stays.
- Tests: `ToggleDragBehaviorTests` gets `RightPress_DuringAStroke_GivesBackTheToggles` and `Escape_DuringAStroke_GivesBackTheToggles`. Run `ToggleDragTests`.

### 2.6b The list resize is a temporary mode (cx 2, after 2.5)

- The resize (`ListBoxCMiX.cs:158-190`) keeps `Bd.Height` at the press. Cancel sets it back. A lost capture commits, as today.
- Tests: a new `ListBoxCMiXTests.RightPress_DuringAResize_GivesBackTheHeight`.

## Phase 3: Core

### 3.1 One verb pair for the base model helpers (cx 1, question 1)

- `PopulateBaseModel` and `LoadBaseModel`: 3 bases (`Modifier`, `TextureFilterBase`, `TextureSourceBase`), 60 files.
- `FillBaseModel` and `ReadBaseModel`: 2 bases (`RedisModulatorBase`, `TrackingModulatorBase`), 7 files.
- Renaming the second pair to the first touches 7 files. No `.vl` or `.md` file uses these names. Follow "How to rename" of CLAUDE.md.

### 3.2 ModulatorBase maps its base fields (cx 3, after 1.1 and 3.1)

```csharp
// ModulatorBase, after
protected void PopulateBaseModel(IModulatorModel model) { model.ID = ID; model.PrefabService = (PrefabServiceModel)PrefabService.ToModel(); }
protected void LoadBaseModel(IModulatorModel model) { ID = model.ID; PrefabService.FromModel(model.PrefabService); }
// BeatTimedModulatorBase, after: its own pair, which calls the pair above
protected void PopulateBeatModel(IBeatTimedModulatorModel model) { PopulateBaseModel(model); model.Easing = ...; model.BeatIndex = ...; model.BeatSteps = ...; }
```

- New `IModulatorModel` in `CMiX.Core/Modulation/Modulators/`, with `ID` and `PrefabService` as `{ get; set; }`, like `IModifierModel`.
  `IPrefabModel` cannot serve: its `PrefabService` has no setter. The JSON keys stay.
- `BeatTimedModulatorBase` maps `Easing`, `BeatIndex` and `BeatSteps` only. `Center` and `Width` stay in BeatLFO and BeatRandom,
  `Quantize` stays in BeatLFO. `BeatStepModulator` does not save `Center` and `Width` today (`UnsavedPaths`): that stays an owner decision.
- Users: LFO, Random, Integrator, FFT, VisitorData, the 3 beat modulators. `RedisModulatorBase` and `TrackingModulatorBase` call the
  `ModulatorBase` pair for `ID` and `PrefabService`, so all 13 modulators share one helper.
- Tests: `ControlRoundTripTests`, `ModulatorTests`, `ProjectFileCompatibilityTests`.

### 3.3 A prefab lists its parts once: dropped

Its main use was a walk of the project for the node graph. Without the graph, 7 setters get shorter, and that is too small for a step.
The text below stays for a later need.

```csharp
// Layer.cs, before
set { _compositionID = value; ModelEntityManager.CompositionID = value; CameraManager.CompositionID = value; ... }
// after
private IHasCompositionID[] Parts => new IHasCompositionID[] { ModelEntityManager, CameraManager, LightManager, TextureModifierManager, ModifierManager };
set { _compositionID = value; Parts.SetCompositionID(value); }
```

- Most parts are a `PrefabManager`. `PrefabManager` has a `CompositionID` (`PrefabManager.cs:90`) but does not implement `IHasCompositionID`:
  it implements it in this step. Check `CompositionIDTests:84` and `RenderListProcessor.cs:59`, which filter with `OfType<IHasCompositionID>`.
- The classes have no common base. `Parts` is private in each class. Only `TextureFilterBase` has `protected virtual Parts`, which `Displace` overrides.
- Only the 7 classes with 2 parts or more change, `Layer` and `Mesh` among them. The executor lists them first.
  The 8 setters with one part (`TextEntity`, `Camera`, `LightEntity`, `Modifier`, `TextureFilterBase`, `DiffuseTexture`, `MaskTexture`, `FullscreenQuad`) stay. The order of the parts stays.
- Tests: `CompositionIDTests`, `TextureFilterBaseTests`, `TextureSourceTests`, `ModifierTests`.

### 3.4 Dispose reads the parts: dropped

The `Dispose` list equals the `CompositionID` list only in `Layer` and `Mesh`. The other classes dispose other members on purpose.
`DisposeAll` takes `params IDisposable[]`. The gain is too small for a step.

### 3.5 One Rekey helper in ReceivableControl (cx 2)

```csharp
// GenericValue.cs:25 and CMiXButton.cs:36, before
public Guid ID { get => _id; set { var old = _id; _id = value; _registry.Rekey(this, old, value); } }
// ReceivableControl, after
protected void SetId(ref Guid field, Guid value, ControlRegistry registry) { var old = field; field = value; registry.Rekey(this, old, value); }
// GenericValue and CMiXButton
public Guid ID { get => _id; set => SetId(ref _id, value, _registry); }
```

- `ReceivableControl` has 5 subclasses. `ModulatorBase` (13 modulators), `MasterBeat` and `PrefabManagerBase` have a plain ID,
  and `PrefabManager` rekeys on `ManagerData.ID`. A registry in the base constructor would change all of them, so ID stays on each class.
- Files: `ReceivableControl.cs`, `GenericValue.cs`, `CMiXButton.cs`.
- Tests: `GenericValueTests`, `CMiXButtonTests`, `ControlRegistryTests`.

### 3.6 Remove the Register calls that receive nothing (cx 1, before 3.9)

`LFOModulator`, `RandomModulator`, `IntegratorModulator`, `BeatTimedModulatorBase`, `MasterBeat`.

- Safe: none of them overrides `SetDefaults` or `Receive`, and none calls `Rekey`, so `ControlRegistry.Find` never returned them.
  `SetNewDefaults` made only empty calls on them.
- The `ControlRegistry registry` constructor parameter goes too. DI builds these classes, and no test calls `new` on them.
  The engine patch reads `MasterBeat` only as a property.
- Tests: `ControlRegistryTests`, `ControlRoundTripTests`, `ResetTests`, `UndoManagerTests`, `ProjectSnapshotTests`, `MasterBeatTempoTests`.

### 3.7 One way to declare modulatable inputs: dropped

The node graph needed a typed list of the inputs of each prefab. Without the graph, the cost (36 files, 4 commits) is higher than the gain.
The text below stays for a later need.

```csharp
// TranslateModifier, before
Bindables = new List<ModulatableValue<float>> { bindableX, bindableY, bindableZ };
public ModulatableValue<float> X => Bindables[0];
// after
public ModulatableValue<float> X { get; }
protected override IReadOnlyList<ModulatableValue<float>> Inputs => new[] { X, Y, Z };
```

Today: 16 modifiers and 20 filters set `Bindables =` (36 files). 9 modifiers also pass `ModifierModeSelector.Bindables` as `nestedBindables`.
`TexCoordModifier` sets `Bindables = Transform.Bindables`. 7 sources call `Modulators.Add` in the constructor.
Modifiers and filters give their list to the host in `LoadBaseModel`, the sources in the constructor.
No `.axaml`, Studio C# or `.vl` file reads `Bindables`. `ModifierTests` reads it by index, by `Count` and by `.Label`.

- 3.7a (cx 3): `protected virtual IReadOnlyList<ModulatableValue<float>> Inputs => Bindables;` in `Modifier` and `TextureFilterBase`.
  The base reads `Inputs`. The setter of `Bindables` stays, so the 36 files still build.
- 3.7b (cx 2): the 36 modifiers and filters move to named properties and override `Inputs`, about 10 files per commit.
  The nested bindables stay out of `Inputs`: `ModifierTests` checks the count and the order.
- 3.7c (cx 2): the sources move from `Modulators.Add(...)` in the constructor to `IEnumerable<IModulatorBindable> Inputs`, read in `FromModel`.
  `ControlFactory` always calls `FromModel`, so the host gets them as before.
- 3.7d (cx 1): the setter of `Bindables` goes, and `Bindables => Inputs`.
- Typed inputs (int, bool) for modifiers and filters wait for question 4.
- Tests: `ModifierTests`, `TextureFilterBaseTests`, `TextureSourceTests`, `ModulatedReadOnlyTests`, `ModulatorHostTests`, `ControlRoundTripTests`.

### 3.8 One unique name rule (cx 2, question 8)

```csharp
// 3 copies today: ControlFactory.cs:99, :197, RedisAddressRegistry.cs:50-55
do candidate = $"{baseName}.{count++:000}"; while (_names.Contains(candidate));
// after, one pure function
public static string FirstFree(string baseName, Func<string, bool> isUsed)     // starts at .001
```

- `NameControl` keeps `if (!isUsed(typeName)) return typeName;` before the call: it tries the bare type name first.
  `UniqueName` keeps its regex that strips a trailing `.NNN`.
- Tests: a new `UniqueNameRulesTests` (name after question 8), `UniqueNameTests`, `DuplicateItemTests`, `RedisAddressTests`.

### 3.9 Fixed ids are pinned after each load (cx 2, after 3.6)

```csharp
// MasterBeat, after: the style of OutputMappingManager.WithFixedIds
private void PinIds() { ID = ManagerIDs.MasterBeat; Index.ID = ManagerIDs.Index; ... }
public void FromModel(IControlModel model) { ...; PinIds(); }
```

- Today `FromModel` (`MasterBeat.cs:213`) takes the 6 ids from the file. `Project.cs:66` pins only `MasterBeat.ID` again: that line goes.
- The JSON keys and `$type` names do not change. A file with other ids gets the fixed ids at its next save.
- `MarkSaved` runs after an open, so there is no false "unsaved". A Redis snapshot from an older build gives "Not in sync" once at the start check.
- Tests: a new `MasterBeatTests.FromModel_OtherIds_KeepsTheFixedIds`, `ProjectSnapshotTests`, `ProjectStateHashTests`, `ProjectFileCompatibilityTests`.

### 3.10 One tracker for the items of a list (cx 3)

```csharp
// 3 copies today: ControlFactory.cs:38, VisibilityProcessor.cs:49, ModulatorOutputWatcher.cs:24
_tracker = new CollectionTracker<IModulator>(items, onAdded: Watch, onRemoved: Unwatch);
```

- The copies differ: `ControlFactory` untracks and tracks again on a Move and scans nothing at the start.
  `VisibilityProcessor` scans at the start and on Reset, and calls `Refresh` after each event. `ModulatorOutputWatcher` skips Move on purpose.
- The tracker skips Move, scans the current items at the start and on Reset, and calls an optional `onChanged` after each event.
  `VisibilityProcessor` uses `onChanged` for `Refresh`. `ModulatorHost.cs:50` only unbinds on a remove and stays.
- Tests: a new `CollectionTrackerTests`, `VisibilityProcessorTests`, `UniqueNameTests`, `ModulatorHostTests`.

## Phase 4: sync

Order: 4.1, then 4.2, then 4.3, then 4.5 (it touches `SyncPeer.Follower.cs` after 4.3). 4.4 and 4.6 are free.

### 4.1 One wake signal (cx 1)

```csharp
// RedisSyncStore.cs:172, StreamFollower.cs:33 and CMiX.Core.Tests/InMemorySyncStore.cs:122, today
if (_wakeSignal.CurrentCount > 0) return;
try { _wakeSignal.Release(); } catch (SemaphoreFullException) { }
// after
_wake.Set();
```

- 3 copies. The new `WakeSignal` keeps one latched wake (a wake before the wait is not lost)
  and has `WaitAsync(TimeSpan, CancellationToken)` that returns bool, as `RedisSyncStore.cs:279` uses it.
- Tests: `SyncPeerRecoveryTests`, `SyncPeerFollowerTests`, `RedisSyncStoreIntegrationTests`, `SyncStoreContractTests`.

### 4.2 One backoff for the follower and the join (cx 2, after 4.1)

The 5 loops do not retry the same way, and the difference is on purpose:

| Loop | Today | After |
|---|---|---|
| `StreamFollower.RecoverAsync` | `MinBackoff`, doubled to `MaxBackoff`, the wake ends the wait | shares `Backoff` |
| `SyncPeer.OnConnectedAsync` (join) | backoff, a connection event ends the wait only when not connected | shares `Backoff` |
| `OutgoingQueue` | fixed `RetryDelay` (500 ms) | stays: a growing delay sends late while the store says connected |
| `SyncPeer.Connection` | fixed `HeartbeatInterval` poll | stays |
| `Presence` | fixed `HeartbeatInterval`, tries during an outage | stays |

```csharp
// after
var backoff = new Backoff(timings);              // MinBackoff, NextBackoff, ended by the wake of 4.1
await backoff.WaitAsync(_wake, ct);
```

- A wait that returns at once while the store says connected makes a tight loop when calls fail (a READONLY error). `Backoff` always waits.
- `SyncPeerRecoveryTests.Reconnect_DuringAFollowerRecovery_ReadsAtOnce` wants a read within 500 ms: the wake keeps that.
- Tests: `SyncPeerRecoveryTests`, `SyncPeerFollowerTests`, `SyncPeerJoinTests`, `SyncPeerSendTests`, `SyncPeerRedisOutageTests` (port 6380 free).

### 4.3 A stale run ends by a cancel (cx 3, after 4.2)

```csharp
// SyncPeer.Join.cs:113, before
var snapshot = await store.ReadSnapshotAsync().ConfigureAwait(false);
if (!IsCurrent(run)) return;
// after
var snapshot = await run.Step(store.ReadSnapshotAsync());
```

- 25 copies: Join 17, Follower 4, Apply 2, StartCheck 1, SyncPeer.cs 1.
- `Stop` writes `_run = null` before it cancels `run.Cts`. So `Stop` calls `run.End()` next to the null write, and `Step` checks that mark.
- `run.Step(Task)` and `run.Step(Task<T>)` throw `OperationCanceledException` when the run has ended. Any other exception type
  would reach `ErrorMessage`.
- `run.ThrowIfEnded()` replaces the 2 checks that follow no store call (`SyncPeer.Join.cs:41` and `:175`).
- Every path catches the cancel today: `RunUnderJoinLockAsync`, `RunAsync`, and the follower loop. A stale follower stops sooner. That is safe.
- `DispatchCurrentAsync` stays.
- Tests: `SyncPeerJoinTests`, `SyncPeerStopTests`, `SyncPeerRestartTests`, `SyncPeerFollowerTests`, `SyncPeerRecoveryTests`, `SyncPeerStartCheckTests`.

### 4.4 Messages are built by their constructors (cx 2)

```csharp
// CollectionSync.cs:91, before (the factory calls item.ToModel() inside, MessageFactory.cs:38)
_messenger.SendMessage(_messageFactory.CreateMessage<MessageSelectItem>(Collection.ManagerData.ID, item, index));
// after
_messenger.SendMessage(new MessageSelectItem(Collection.ManagerData.ID, item?.ID ?? Guid.Empty, index));
```

- 6 callers: `CollectionSync.cs:82`, `:85`, `:88`, `:91`, `:94`, `ValueSync.cs:163`.
- `MessageAddItem` and `MessageValueChanged` still take `item.ToModel()`. Select and remove take only the ID. The wire records do not change.
- `MessageFactory` and its two registrations in `AddCMiXCore` go. `ValueWalker.cs:114` and `ARCHITECTURE.md:63`, `:114` name it: update them.
- Tests: `CollectionSyncTests`, `ValueSyncTests`, `SyncPeerSendTests`, `MoveItemTests`, `SharedItemTests`.

### 4.5 One read of the oldest entry (cx 2, after 4.3)

The gap rule is already one method, `SyncPeer.HasGap`, used by both paths. Only the read is copied.

```csharp
// Presence.cs:49 and SyncPeer.Follower.cs:60, today
var first = await store.ReadRangeAsync(StreamPosition.Zero, 1);
// after
var oldest = await store.ReadOldestAsync();
```

- `HasGap` stays. 7 stores implement `ISyncStore`: `RedisSyncStore`, `InMemorySyncStore`, and 5 in `SyncTestHelpers.cs`.
- Tests: `SyncStoreContractTests`, `RedisSyncStoreIntegrationTests`, `SyncPeerRecoveryTests`, `SyncPeerFollowerTests`.

### 4.6 A counted send block next to the peer gate (cx 2)

```csharp
// ProjectSyncTarget.cs:31, before
var wasBlocked = _messenger.IsSendingBlocked; _messenger.IsSendingBlocked = true; try { ... } finally { _messenger.IsSendingBlocked = wasBlocked; }
// after
using (_messenger.Block()) { ... }
```

- `SyncPeer` sets the gate as a level from `IsJoined` (`SyncPeer.Panel.cs:91`). A count cannot share that setter.
  So `ControlMessenger` keeps the peer gate and adds `Block()`, a counted scope. `IsSendingBlocked` reads the gate or a count above 0.
- Tests: `ControlMessengerTests`, `ProjectSyncTargetTests`, `ProjectSnapshotTests`, `SyncPeerStartCheckTests`, `SyncPeerStopTests`,
  `ValueSyncTests`, `TreeKeyCommandsTests`.

## Phase 5: Studio

### 5.1 The row menu and the tree run the same list actions (cx 3, question 2)

```csharp
// PrefabRowMenu.cs:274, before
(manager, item) => MoveBy(manager, item, -1)
// after
place => ListEdit.MoveUp(place)
```

- Today the three paths behave the same: each ends in `PrefabManager.MoveItem` as one undo step, and none changes the selection.
  The risk is that a fix reaches only one path. This step removes the copy in `PrefabRowMenu`.
- `PrefabRowMenu` builds a `TargetPlace` from its `ListTarget` and calls the list actions. `MoveBy` and the tuples of `PrefabRowMenu` go.
- `MoveToTop` and `MoveToBottom` join the shared actions. `ShowAll` stays in `TreeEdit`. The menu keeps its `Dispatcher` post.
- `ManagerReorder` stays: its Core factory (`ManagerReorderFactory`) gives it no `PrefabManager`, and it also serves the Redis address list.
- `PrefabRowMenu` is built from the static `AttachTo`, and `TreeEdit` is made with `new` in `ProjectTree`. So the shared actions are pure
  functions on a `TargetPlace`, in a static class with no state. CLAUDE.md allows that.
- The menu ids (`row.move-up`) stay: `MenuAnchor` stores them.
- Tests: `PrefabRowMenuTests`, `ProjectTreeAddGroupsTests`, `CommandBindingTests`, a new `ListEditTests` (name after question 2).

### 5.2 One table for the closed kinds of the tree (cx 2)

```csharp
// TreeIcons.cs:38, today, the same type test in TreeCategories.Of, AddableTypes.ContentEntryOf, TreeAddCatalogue.ContentCategoryOf
if (type == typeof(Camera)) return CameraKey;
// after
public sealed record TreeKind(Type Type, TreeCategory Category, string IconKey, string AddId, string Label);
TreeKinds.Of(type)?.IconKey
```

- `TreeKind` covers the 7 closed content types: Composition, Layer, Entity, FullscreenQuad, TextEntity, Camera, LightEntity.
- The add ids are explicit strings: `row.add-fullscreen-quad` is not what `TreeAddIds.ForType` gives. The labels differ from the type names ("Text", "Light").
- The fallbacks on interfaces (`IModifier`, `IModulator`, `ITextureFilter`, `ITextureSource`) stay: they are open sets.
  The plural labels of `TreeCategories.Label` stay.
- Tests: a new `TreeKindTests`. Run `TreeCategoryTests`, `ProjectTreeCategoryTests`, `AddableTypesTests`, `ProjectTreeAddGroupsTests`, `ProjectTreeAddsTests`.

### 5.3 The row menu of a list is an attached property (cx 1, after 5.1)

```csharp
// ListPrefabSlot.axaml.cs:17 and ListRepository.axaml.cs:16, before
prefabListBox.ContainerPrepared += (_, e) => PrefabRowMenu.AttachTo(e.Container, RowMenu);
```

```xml
<!-- after: bind by ElementName to the RowMenu property, as TabRepository.axaml:33 does -->
<ListBox views:RowMenu.Kind="{Binding RowMenu, ElementName=root}" />
```

- Only these 2 code-behinds change. The cards (`ModifierManager`, `ListCardComposable`) keep `AttachToCard`, which also hooks the shortcut keys.
  `RowComposable` attaches to itself and stays.
- The benefit is small: a new list view gets the menu in XAML. Do it only with the next list that needs a menu.
- Tests: a new case in `RepositoryBindingTests`. Run `PrefabRowMenuTests`.

### 5.4 The Assets panel drops files like the cards (cx 3)

- A new `AssetDropBehavior : FileDropBehavior`, not `PrefabFileDropBehavior`: its DataContext is `Core.Assets.AssetManager`, and it has no undo capture.
- Mode `FilesAndFolders`. It serves the 5 drop targets of today (the drop border and 4 list boxes).
  The folder walk stays off the UI thread, then the assets are added on the `Dispatcher`. `OnPathsDropped` is synchronous, so it starts the task.
- `MainViewModel` exposes `IMessageNotice`. The behavior finds it through the `MainViewModel` of its `TopLevel`, as `PrefabFileDropBehavior.cs:42` does.
  `App.MessageNotice` (`App.axaml.cs:41`, `:71`) and its comment (`App.axaml.cs:33`) go.
- Tests: `FileDropBehaviorTests`, a new `AssetDropBehaviorTests`.

### 5.5 The tree asks its views one way (cx 3)

```csharp
// ProjectTree.Commands.cs, before
private void AddAtTarget() => AddRequested?.Invoke(this, EventArgs.Empty);
// after
private void AddAtTarget() => Views.ActiveView()?.AddAtTarget();
```

- `TreeViewHooks` and `TreeViewSet` exist. 7 of the 8 events have one subscriber, `TreeScreenRequests.cs:27-33`, with the filter `AnswerWhenActive`.
  These 7 become hook actions that `PanelProjectTree.BuildHooks` fills, and `TreeScreenRequests` loses its filter.
- `SearchFocusRequested` stays an event. `TextBoxSearchTree` also answers when no tree view is attached; a hook would lose that.
- `RevealRequested` is also raised by `ProjectTree.Search.cs:76` and `:122`.
- Tests that subscribe to the events change: `ProjectTreeAddGroupsTests`, `ProjectTreeSearchOpenTests`, `ProjectTreeSearchTests`.
  Run `TreeScreenRequestsTests`, `TextBoxSearchTreeTests`, `TreeViewHooksTests`.

## Phase 6: rule breaks

| Step | Cx | Change |
|---|---|---|
| 6.1 | 2 | `SyncPeerStartup.StartAsEngine(options, queue = null, readBatch = 256)` becomes two named methods: one applies inline (the Console), one takes the queue and the read batch (`EngineHost`). `EngineHost.Start(options, readBatch = 256)` changes the same way. The names are a question for the owner. No VL patch calls them. Tests: `EngineHostTests` |
| 6.2 | 2 | `PrefabManager(reorderFactory = null)`: `AddCMiXCore` registers a `ManagerReorderFactory` that returns null, and `AddCMiXStudio` replaces it. The engine resolves `PrefabManager` through DI, so the default null is what it needs today (`EngineHostTests.Start_OfAHost_ResolvesPrefabManagerWithoutAManagerReorder`). `Modifier(nestedBindables = null)`: 8 subclasses pass none, 10 pass one. The 8 pass an empty list. Tests: `EngineHostTests`, `ModifierTests` |
| 6.3 | 1 | `CMiX.Console/Program.cs` loses its mutable static field `_pendingLine`, shared by the timer and `PropertyChanged`. `PrintInterval` is a static readonly constant and stays |

The static state of the popups (`PopupPressDrag`, `OutsideClick`) is part of `popup-places-plan.md`, not of this plan.
"Constructors only assign fields" breaks in 9 classes. It needs one design decision for two-phase init, so it is held.

## Held

The node graph is dropped. Each item waits for its own trigger.

| Item | Trigger |
|---|---|
| Command registry with one keymap route | A second editor with its own key scope |
| `ControlReference<T>` for links by Guid | The modulator pool |
| `PrefabCatalog` (kinds, models, labels) | The pool lists the modulator kinds |
| `MessageMoveItem` by item id (wire change) | Engine input |
| `ModelWatch` base behavior, input parts base | The second view of that shape |
| View state out of Core (`IsExpanded` is saved) | Owner decision |
| A joined old peer can compact a newer snapshot back to protocol 1. The update flag stays until `Stop` | The first protocol 2 |
