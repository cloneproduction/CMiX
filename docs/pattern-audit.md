# Pattern audit of CMiX

Date: 2026-12-03. Branch: refactor/tree-structure. Read only: no code changed.

This audit answers two questions:

1. Which patterns does CMiX use today?
2. Main focus: where is CMiX close to a pattern but not there, and where does a pattern help the next features
   (the modulation node graph, the pool, more prefab kinds, more areas)?

Each near pattern has a today sample, an after sample, the simple option, and a complexity from 1 to 5.

## 1. Bugs found on the way

These are not patterns. They are bugs that a near pattern of this audit would have prevented. Both are checked in the code.

| Bug | Where | What the owner sees |
|---|---|---|
| `FromModel` does not read the `PrefabService` | `LFOModulator.cs:48`, `RandomModulator.cs:42` | After Open, Duplicate or a peer add, an LFO or a Random modulator loses its name, its visibility and its solo. |
| `FullscreenQuad` has no row in the update order | `UpdateOrderProcessor.cs:27` | A fullscreen quad updates before its modulators and its texture source. The engine shows the value of the frame before. |

One smaller bug: `TextBoxSearchTree` subscribes to the singleton `ProjectTree` and never unsubscribes when its area closes.

## 2. The patterns CMiX uses

The base is sound. No finding changes the whole design.

| Layer | Pattern | Where | State |
|---|---|---|---|
| Core | Command, Composite | `IUndoCommand`, `CompositeUndoCommand`, `UndoManager` | Clean |
| Core | Memento | `ToModel` and `FromModel` with the `...Model` classes | Written by hand in 128 classes |
| Core | Template Method | `ItemListUndoCommand`, `PrefabManagerBase`, `BeatTimedModulatorBase` | Clean for undo, partial for prefabs |
| Core | Factory | `ControlFactory`, `ItemListFactory`, `ManagerReorderFactory` | `ControlFactory` also keeps the names |
| Core | Prototype | `ControlCloner.CloneWithNewGuids` | Clean |
| Core | Identity Map | `ControlRepository`, `ControlRegistry` | Two maps, and scans by Guid in other places |
| Core | Live filtered view | `FilteredControls<T>` | Clean |
| Core | Scope guard | `SuppressSending`, `UndoManager.Suspend`, `Capture` | Clean |
| Core | Data oriented processors | `VisibilityProcessor`, `UpdateOrderProcessor` | Partial |
| Core | Attribute metadata | `ModifierPanel`, `ModulatorCategory`, `HiddenInMenu` | Read in 4 places |
| Sync | Ports and Adapters | `ISyncStore`, `RedisSyncStore` | Clean |
| Sync | Log and snapshot | `{prefix}:updates`, `SnapshotCompactor` | `MessageMoveItem` is not safe twice |
| Sync | Producer and Consumer | `OutgoingQueue` on a `Channel<T>` | Clean |
| Sync | Thread confinement | the dispatcher, `MainloopQueue` | Clean |
| Sync | Execute Around | `RunUnderJoinLockAsync` | Clean |
| Sync | Router by id | `ControlRegistry.Find` to `ReceivableControl.Receive` | Clean |
| Studio | MVVM | CommunityToolkit.Mvvm view models | Clean |
| Studio | View locator by convention | `ViewModelToViewTemplate` | Clean |
| Studio | State | `IModeTemporary` and `PressEndsMode`, 10 modes | Escape written by hand 4 times |
| Studio | Strategy | `DragGesture` with `IDragTarget`, `ListBoxReorder` with `IReorderTarget` | Clean |
| Studio | Builder | `ContextMenuTitled` | Clean |
| Studio | Composite | `AreaTree`, `TreeNode` and `TreeGroup` | Clean |
| Studio | Rules objects | `TreeDropRules`, `DragStartRules`, `SearchRules`, `SoloRules` | Clean |
| Studio | Type Object | `PanelChoice` | Clean |

## 3. Near patterns, ranked

The rank is the benefit for the next features. Each one starts with the simple option. The full pattern comes only when a feature needs it.

### 3.1 One list action has three code paths

Pattern: Command with a registry. Reference: the operators and the keymap of Blender.

Move Up of a row runs a different path from the tree key, from the tree menu and from the card button.

```csharp
// PrefabRowMenu.cs:274, tree right click
(manager, item) => MoveBy(manager, item, -1)
// TreeEdit.cs:23, tree key
public void MoveUp(TargetPlace place) => place.List.MoveItemTo(place.Item, place.Index - 1);
// ManagerReorder.cs:33, card button
if (index > 0) _move(index, index - 1);
```

After:

```csharp
public sealed record ListCommand(string Name, string Header, string Icon,
    Func<TargetPlace, bool> CanRun, Action<TargetPlace> Run);
new("List.MoveUp", "Move Up", "ArrowUp", place => place.Index > 0, place => place.List.MoveItemTo(place.Item, place.Index - 1)),
```

- Benefit: one fix, one place. The node graph needs Duplicate, Remove and Rename with its own key scope. It adds rows, not routes.
- Simple option: `PrefabRowMenu` and `ManagerReorder` call `TreeEdit` on a `TargetPlace`. The registry comes with the node graph.
- Risk: the menu ids (`row.move-up`) feed `MenuAnchor`. Keep them. Key bindings bind by name: `CommandBindingTests` must follow.
- Complexity: 2 for the simple option, 4 for the registry.

### 3.2 Each prefab base maps its own fields

Pattern: Template Method. Reference: GoF, Design Patterns.

The 4 prefab bases repeat ID, `PrefabService`, `ModulatorHost` and the base model. `ModulatorBase` has no base fill, so 6 modulators map the base fields themselves. Two of them forgot (section 1).
The helpers have two names for one action: `FillBaseModel`/`ReadBaseModel` and `PopulateBaseModel`/`LoadBaseModel`.

```csharp
// LFOModulator.FromModel today
ID = m.ID;
Period.FromModel(m.Period);          // PrefabService.FromModel is missing
```

After:

```csharp
// ModulatorBase
protected void FillBaseModel(IModulatorModel model) { model.ID = ID; model.PrefabService = (PrefabServiceModel)PrefabService.ToModel(); }
protected void ReadBaseModel(IModulatorModel model) { ID = model.ID; PrefabService.FromModel(model.PrefabService); }
```

- Benefit: fixes the lost names. A new modulator kind gets the base fields for free.
- Simple option: the two helpers, one verb pair, and the round-trip test of ToModel and FromModel.
- Risk: low. The JSON keys stay.
- Complexity: 2. The bug fix alone is 1.

### 3.3 Modulatable inputs are declared in three ways

Pattern: a "declare your parts" hook. Reference: the pins of vvvv and the slots of TiXL.

Modifiers and filters use a float list read by position (`Bindables[0]`, 98 copies). Sources call `Modulators.Add(...)`. Nested groups pass a list through a constructor parameter.

```csharp
Bindables = new List<ModulatableValue<float>> { bindableX, bindableY, bindableZ };
public ModulatableValue<float> X => Bindables[0];
```

After:

```csharp
public ModulatableValue<float> X { get; }
protected override IEnumerable<IModulatorBindable> Inputs => new IModulatorBindable[] { X, Y, Z };
```

- Benefit: the node graph needs a typed and named list of the inputs of each prefab. A wrong index today gives a silent bug.
- Simple option: none. The graph needs it. Do it before the pool.
- Risk: `ModifierTests` reads `Bindables`. Keep it as a read only view.
- Complexity: 3.

### 3.4 The kinds of prefab are listed in many places

Pattern: Type Object. Reference: Nystrom, Game Programming Patterns, "Type Object".

The list of model entities is written 3 times. The tree has 5 switches on the same 7 types (category, label, icon, add id). The update order missed `FullscreenQuad` because of this.

```csharp
// ControlRepository.cs:31
ModelEntities = new FilteredControls<IPrefab>(Controls, prefab => prefab is Entity or TextEntity or FullscreenQuad);
// TreeIcons.cs:38
if (type == typeof(Camera)) return CameraKey;
```

After:

```csharp
public interface IModelEntity : IPrefab { }       // Entity, TextEntity, FullscreenQuad
public sealed record TreeKind(Type Type, TreeCategory Category, string IconKey, string AddId, string Label);
```

- Benefit: a new kind is one row, not five edits. A missed switch gives a wrong icon or a wrong Add entry today, with no error.
- Simple option: the `IModelEntity` marker in Core and one `TreeKinds` table in the Studio.
- Later: one `PrefabCatalog` with the model type, the label and the category. It also replaces the lookup by the string `FullName + "Model"`.
- Risk: `ModelEntities` is a list the VL patch can read. Keep its name. Ask before you change its element type.
- Complexity: 2 for the marker and the table, 4 for the catalog.

### 3.5 A prefab lists its children by hand in four places

Pattern: Composite. Reference: GoF.

15 files set the `CompositionID` of each child by hand. The same child lists come back in `Dispose`, in `ToModel`, in `Layer.Holds` and in `TreeGroup.GroupsOf`.

```csharp
set {
    _compositionID = value;
    ModelEntityManager.CompositionID = value;
    CameraManager.CompositionID = value; ...
}
```

After:

```csharp
protected override IEnumerable<IHasCompositionID> Parts =>
    new IHasCompositionID[] { ModelEntityManager, CameraManager, LightManager };
foreach (var part in Parts) part.CompositionID = value;
```

- Benefit: a new child list is one line. The pool can walk the project to find every modulator.
- Simple option: one `Parts` property and one helper for `CompositionID` and `Dispose`.
- Complexity: 3.

### 3.6 The peer state is a string

Pattern: State, light form (one enum). Reference: GoF, "State".

`SyncPeer.Status` is a string. Two Studio converters compare it with `"Connecting"`. A text change in Core breaks the sync badge with no compile error.

```csharp
!IsConnected ? (_wasConnected ? "Reconnecting" : "Connecting") : ...
return status is "Connecting" or "Reconnecting";      // SyncStatusIsConnectingConverter
```

After:

```csharp
public enum SyncPhase { NotStarted, Connecting, Reconnecting, Checking, Joining, Pushing, NotInSync, Connected }
return value is SyncPhase.Connecting or SyncPhase.Reconnecting;
```

- Benefit: the compiler checks the Studio. New phases (Update needed, see 3.8) are one value.
- Risk: none on the wire. The Console keeps the text.
- Complexity: 3.

### 3.7 The kind of a message is known in five places

Pattern: a marker interface on the message. Reference: Hohpe and Woolf, Enterprise Integration Patterns, Message Router.

"Structural message" is `IMessageManager or MessageProjectSnapshot` in the compactor. A node graph message (add a link) is structural, but not a manager message. It would get the 5 s delay of a value.

```csharp
if (message is IMessageManager or MessageProjectSnapshot) { StopTimer(); Request(); return; }
```

After:

```csharp
public interface IStructuralMessage : IMessage { }
public interface IMessageManager : IStructuralMessage { }
if (message is IStructuralMessage) { StopTimer(); Request(); return; }
```

- Add one test: each message kind applied twice gives the same model. `MessageMoveItem` uses indexes and fails it today.
- Risk: interface names do not travel on the wire.
- Complexity: 1 for the marker, 2 for the test.

### 3.8 A peer with an old version fails in silence

Pattern: Tolerant Reader with a protocol version. Reference: Fowler, "TolerantReader".

When the node graph adds new model types, an old engine fails every join and retries for ever. Only the Debug output shows why.

```csharp
catch (Exception ex) { Debug.WriteLine(ex); }
var model = DecodeModel(snapshot);    // throws on a model type the old engine does not know
```

After:

```csharp
new HashEntry(SnapshotProtocolField, SyncProtocol.Version)      // old readers ignore an unknown field
if (snapshot.Protocol > SyncProtocol.Version) { Phase = SyncPhase.UpdateNeeded; return; }
```

- Benefit: the peer list of the Studio shows "update needed".
- Risk: a new hash field is safe for old readers.
- Complexity: 2.

### 3.9 The temporary mode is not finished

Pattern: State, already in place as `IModeTemporary`.

Escape cancels a mode, written by hand in 4 places (`ListBoxReorder`, `TreeRowDrag`, `TreeGrabInput`, `PanelAreas`). A value drag has no Escape. The toggle stroke and the list resize do not use `IModeTemporary`.

```csharp
private void OnKeyDownTunnel(object? sender, KeyEventArgs e)
{
    if (e.Key != Key.Escape) return;
    CancelMode();
}
```

After:

```csharp
// PressEndsMode: a right press or Escape cancels the mode.
pressEnds = PressEndsMode.StartTakingClick(listBox, drag);   // no own key handler
```

- Benefit: Escape cancels every drag, as in Blender. The wire drag, the box select and the node grab of the graph get it for free.
- Complexity: 2.

### 3.10 A control joins the registry in several ways

Pattern: Template Method and two-phase init.

`GenericValue` and `CMiXButton` copy the same ID setter with `Rekey`. Five modulators call `registry.Register(this)` but never receive a message. `CMiXButton` activates itself.

```csharp
public Guid ID { get => _id; set { var old = _id; _id = value; _registry.Rekey(this, old, value); } }
```

After:

```csharp
public abstract class ReceivableControl
{
    public Guid ID { get => _id; set { var old = _id; _id = value; Registry.Rekey(this, old, value); } }
}
// ControlFactory registers what it builds. Constructors only assign fields.
```

- Benefit: the graph sends link messages to modulators, so modulators need one way to receive.
- Simple option: move ID and Rekey into `ReceivableControl`. Remove the 5 useless `Register` calls.
- Complexity: 3.

### 3.11 A reference by Guid is resolved by a scan

Pattern: a reference object on the Identity Map. Reference: Fowler, Patterns of Enterprise Application Architecture.

`ModulatorHost.Find` scans only the local list. A modulator in the coming pool lives outside it, so the link does not resolve.

```csharp
private IModulator Find(Guid id) =>
    Manager.ManagerData.Items.OfType<IModulator>().FirstOrDefault(m => m.ID == id);
```

After:

```csharp
public T Target => Id.Value is { } id ? _repository.GetControl(id) as T : null;
```

- Simple option until the pool: resolve through `ControlRepository.GetControl`.
- Complexity: 4 for the full reference object.

### 3.12 Smaller near patterns

| Near pattern | Pattern | Where | Simple option | Cx |
|---|---|---|---|---|
| Retry loops written 4 times | Retry policy | `OutgoingQueue`, `StreamFollower`, `SyncPeer.Join`, `SyncPeer.Connection` | One `Backoff` class with `WaitAsync(store, ct)` | 2 |
| `if (!IsCurrent(run)) return;` 25 times | Cooperative cancel | `SyncPeer.Join.cs` (17) and others | `await run.Step(...)` throws when the run is stale | 3 |
| Track added and removed items 3 times | Observer helper | `ControlFactory`, `VisibilityProcessor`, `ModulatorOutputWatcher` | One `CollectionTracker<T>` | 2 |
| The tree talks to its views two ways | Passive View | 8 events in `ProjectTree.Requests.cs`, 8 delegates in `TreeViewHooks` | Move the 8 events into `TreeViewHooks` | 3 |
| `MessageFactory` keyed by Type, throws at run time | none needed | `MessageFactory.cs`, 6 callers | Call the record constructors. Also stops a `ToModel` of the whole item on each select | 2 |
| File drop written 3 times | Template Method | `FileDropBehavior`, `TreeFileDropInput`, `AssetManager.axaml.cs` | One `AssetDropBehavior` | 2 |
| A view watches a model by hand | Behavior with a lifecycle | `ButtonModulatorAssign`, `EditorRampValue`, `TextBoxSearchTree` | Unsubscribe on detach now. A `ModelWatch` base at the next copy | 2 |
| Row menu attached in 5 code-behinds | Attached property | `ListPrefabSlot`, `ListRepository`, `ModifierManager` and 2 more | `RowMenu.Kind` in XAML | 1 |
| Unique name loop written 3 times | Extract Class | `ControlFactory.cs:99`, `:197`, `RedisAddressRegistry.cs:47` | One `PrefabNameRules` | 2 |
| Fixed ids pinned in 3 styles | Template Method hook | `Project`, `MasterBeat`, `OutputMappingManager` | One `PinIds()` called in the constructor and in `FromModel` | 2 |
| Gap detection written twice | one rule | `Presence.cs:47`, `SyncPeer.Follower.cs:58` | One `HasGapAsync` | 2 |
| Send gate is a raw bool with two owners | Scope guard | `ControlMessenger.IsSendingBlocked` | A counted `Block()` scope | 1 |

## 4. Rule breaks found on the way

| Rule of CLAUDE.md | Where |
|---|---|
| Constructors only assign fields | `BeatTimedModulatorBase`, `PrefabManagerBase`, `ControlFactory`, `UpdateOrderProcessor`, `VisibilityProcessor`, `RedisAddressRegistry`, `Project`, `RampViewModel`, `SyncPeer` |
| No optional parameter that changes what a method does | `SyncPeerStartup.StartAsEngine(queue = null)`, `PrefabManager(reorderFactory = null)`, `Modifier(nestedBindables = null)` |
| No static state | `PopupPressDrag` (9 fields), `OutsideClick`, `ToolTipDefaults`, `App.MessageNotice`, `InteractionHost.BeginDragHandler`, `CMiX.Console/Program.cs` |
| No tuple across a method boundary | `PrefabRowMenu.cs:47`, `:147`, `:358` |
| One verb for one action | `FillBaseModel` and `PopulateBaseModel` for the same action |

One design point: 40 view state fields (`IsExpanded`, `IsHovered`) are in Core. `IModifierModel.IsExpanded` is saved, so a fold of a modifier card can mark the project as unsaved.

## 5. Proposed order

| Phase | Steps | Why first |
|---|---|---|
| 1. Bugs | Fix the two `FromModel` and the update order. `ControlRoundTripTests` exists, but `ValueWalker` skips the `PrefabService`: it must walk it | Users lose data today |
| 2. Cheap guards | 3.7 marker and apply-twice test, 3.6 sync phase, 3.8 protocol version, 3.9 Escape | Small, and each one protects the graph work |
| 3. Before the node graph | 3.2 base fields, 3.3 inputs, 3.4 kinds, 3.5 parts, 3.10 registry | The graph reads inputs, kinds and parts |
| 4. With the node graph | 3.1 command registry, 3.11 references, tree view interface | The graph is the second user |
