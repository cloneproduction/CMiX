# CMiX architecture

This document is context for Claude and for the refactorer agent (`.claude/agents/Refactorer.md` in the parent repository).
It is the map of the code. Read it before you change code.

Date of the survey: 2026-11-13. Sizes are `.cs` files and lines of C# without AXAML, counted on 2026-12-24.

**How to use it.**

- Part 1 is facts about the code at the date of the survey. Check a fact against the code before you build on it. Where the text says "not sure", read the code.
- Part 2 is a proposal. The owner has not approved it. Do not start a step of Part 2 section 4 without his approval, and do not decide an open question of section 6: ask.
- The class rules (one job, required dependencies, the tripwires, the MVVM rules) are in the agent file. This document does not repeat them and does not change them.
- The working rules of the repository are in `.claude/CLAUDE.md`: the language, the commits, the pinned names, the tests. Read it too. `docs/DEVELOPMENT.md` is the start of the development notes. `docs/ui-library.md`, `docs/popups.md`, `docs/tree.md` and `docs/sync.md` describe the UI library, the popups, the tree and the sync in detail.
- Names that the VL patches, the saved files and the wire use do not change without a plan. See "Names that do not change without a plan" in `.claude/CLAUDE.md`.

**The five shapes.** These are the definitions of the agent file.

| Shape | Definition |
|---|---|
| Model | Domain data that owns its children. It knows nothing about UI, undo or messaging. |
| ViewModel | State and commands for one piece of UI. It never references a view, never does I/O, and has no Avalonia type. |
| View | XAML plus view-only behaviour (focus, pointer, drag). It holds no logic and no data. |
| Service | One capability behind an interface. It holds no UI state. |
| Message | A plain record sent between parts or to the engine. No behaviour. |

In Part 1, a class counts as a Service when it is one capability with no UI state, with or without an interface. Most Core services have no interface.

---

# Part 1: What is there now

## 1. Projects

| Project | Purpose | References | Size |
|---|---|---|---|
| `CMiX.Foundation` | The base that uses no CMiX subject: undo, the sync core, the mapper of models, the base controls. The rule: a type that uses no subject is here. A subject is in `CMiX.Core`. | Packages only | 114 files, 6,000 lines |
| `CMiX.Core` | The domain objects, their models, the lists, the sync target of the project. The Studio and the engine both load it. | `CMiX.Foundation` and packages: CommunityToolkit.Mvvm, StackExchange.Redis, VL.Core, VL.Serialization.MessagePack, Scrutor | 562 files, 17,900 lines |
| `CMiX.UI` | Generic Avalonia controls, behaviors, converters and the theme. It knows no domain type. | Avalonia only. A test (`LibraryBoundaryTests`) keeps it free of Core. | 288 files, 22,900 lines, 89 AXAML |
| `CMiX.Studio.Avalonia` | The Studio application: the views of the domain objects, the project tree, the main window. | `CMiX.Core`, `CMiX.UI` | 567 files, 23,700 lines, 275 AXAML |
| `CMiX.Console` | An engine without a window. It joins the sync and applies the updates. | `CMiX.Core` | 2 files |
| `CMiX.UI.Gallery` | A window that shows each control of `CMiX.UI` in each state. | `CMiX.UI` | 3 files |
| `CMiX.Engine` | The vvvv patches (`*.vl`), the shaders, and the helper project `CMiX_ENGINEUtils`. The patch references `CMiX.Core` as a project. | `CMiX_ENGINEUtils` references VL.Core and VL.IO.Redis, not Core | 3 patches, 8 C# files |
| `CMiX.Hap` | The HAP player for the engine: the library `CMiX.Hap`, the vvvv node `CMiX.Hap.Nodes` and the tests `CMiX.Hap.Tests`. See `CMiX.Hap/README.md`. | Packages only: Snappier, and VL.Core and VL.Stride.Runtime for the node. It references no other CMiX project. A test (`LibraryBoundaryTests`) keeps it so. | 89 files, 5,700 lines (library and node), tests 6,950 lines |
| `CMiX.Foundation.Tests`, `CMiX.Core.Tests`, `CMiX.UI.Tests`, `CMiX.Studio.Avalonia.Tests` | The tests of the project with the same name. `CMiX.Foundation.Tests` references only `CMiX.Foundation`, so its build proves the cut. | That project | 1,900, 30,500, 41,500 and 55,700 lines |
| `build` | The build script project. | Fallout.Common | not read |

The reference graph has no cycle: `Studio` to `Core` and `UI`, and `Core` to `Foundation`. `Core` and `UI` do not know each other.

## 2. Shapes

The most important fact: **a domain object in Core is not one shape.**
`Entity`, `Layer`, `Blur` and about 120 more classes are each a pair:

- `Blur` is the live object. It is observable, it holds commands, it holds view state (`IsExpanded`), it converts itself to and from its model, and its values send and receive messages. The code calls it a **control** (`IControl`).
- `BlurModel` is a record with data only. This is a true Model.

The view `Blur.axaml` in the Studio binds straight to the Core `Blur`. There is no ViewModel class between them. The engine loads the same `Blur`.

### CMiX.Core and CMiX.Foundation

The messages, the undo and the sync core are in `CMiX.Foundation`. Of the services below, these are in `CMiX.Core`:
`ControlFactory`, `ControlRepository`, `ModulatorHost`, `AssetRepository`, the six processors, `ProjectSyncTarget` and
`EngineHost`.

| Shape | Main classes |
|---|---|
| Model | All 125 `...Model` records: `ProjectModel`, `CompositionModel`, `LayerModel`, `EntityModel`, `GenericValueModel<T>`, `ModulatableValueModel<T>`, `PrefabManagerModel`, `ManagerDataModel`, each filter, source, modifier and modulator model. Also `SyncOptions`, `SyncTimings`, `StreamPosition`, `PeerInfo`. |
| Message | `MessageValueChanged`, `MessageAddItem`, `MessageRemoveItem`, `MessageMoveItem`, `MessageSelectItem`, `MessageClearSelection`, `MessageTransaction` (the messages of one action), `MessageOnClick` (tests only), `MessageProjectSnapshot`, and the wrapper `MessageEnvelope` (all in `CMiX.Foundation/Networking/Messages`). |
| Service | `UndoManager`, `ControlFactory`, `ControlRepository`, `ControlMessenger`, `ModulatorHost` (the modulator list of one control, with the lookup and the unbinding), `ControlRegistry` (the registry of every receivable control, with `Find` by id), `AssetRepository`, the six processors (`VisibilityProcessor`, `VisibleItemsProcessor`, `UpdateOrderProcessor`, `TextureListProcessor`, `RenderListProcessor`, `AssetListProcessor`), `ProjectSyncTarget`, `RedisSyncStore`, `OutgoingQueue`, `StreamFollower`, `SnapshotCompactor`, `SnapshotWriter`, `StoreCheck`, `ConnectionWatcher`, `PushPull`, `MessageApplier`, `SyncDispatcher`, `MainloopQueue`, `EngineHost`, `WindowsCredentialStore`. |
| ViewModel | None that is only a ViewModel. |
| View | None. |

Classes that are several shapes at once, or none:

| Class | What it is |
|---|---|
| Every control: `Project`, `Composition`, `Layer`, `Entity`, `TextEntity`, `FullscreenQuad`, `Camera`, `LightEntity`, `Texture`, the 22 filters, the 11 texture sources, the 23 modifiers, the 13 modulators, the settings objects | Domain state, ViewModel (commands, `IsExpanded`) and model converter in one class. |
| `GenericValue<T>` | One value. It receives its message itself. The undo step, the send and the drag go through `IValueSync`. |
| `CMiXButton` | One click. It sends through `IValueSync` and receives its message itself. |
| `ModulatableValue<T>` | Three `GenericValue` in one: the value, the id of the modulator, the name of the output. Also commands. |
| `PrefabManager` | A list of controls. ViewModel (9 commands), undo source, message sender and receiver, model converter. The VL patches use it by name. |
| `ManagerData`, `CollectionManager`, `CollectionSync`, `IItemList` | The inner parts of a list: the items and the selection, the add and remove with the repository, and the sender. `CollectionSync` implements `IItemList`, the list that sends every change. The undo steps and `PrefabManager` see only `IItemList`. Not a shape of their own. |
| `ValueSync`, `IValueSync` | The per value part of a value: it records the undo step, sends the message and runs the drag. One `ValueSync` for each value, as `CollectionSync` is one for each list. Not a shape of its own. |
| `SyncPeer` | Service (the sync state machine) and ViewModel (the sync panel binds its properties and its `PushCommand` and `PullCommand`). One file with the public members, Start, Stop and the loops. The work is in its parts: `PushPull`, `MessageApplier`, `SyncState`, and for each run `ConnectionWatcher`, `StoreCheck`, `StreamFollower` and `SnapshotCompactor`. `SyncRun` holds the resources of one Start. |
| `MasterBeat`, `AssetManager`, `OutputMappingManager`, `RedisAddressRegistry` | Singleton and control at once. |
| `ControlBase`, `Item` | The base classes. `ControlBase` is the ID, the save and the load of a control. `Item` adds the name, hidden and solo. |
| `ControlCloner`, `ItemIds`, `ListRules`, `ModelMapper`, `DerivedId`, `ManagerIDs`, `ProjectSerializer`, `ProjectStateHash`, `SyncPeerStartup` | Static helpers. |
| The undo steps (`AddItemUndoCommand`, `ValueChangedUndoCommand`, `CompositeUndoCommand`, ...) | None of the five shapes. They are small objects with `Execute` and `Undo`. |

### CMiX.Studio.Avalonia

| Shape | Main classes |
|---|---|
| View | Everything in `Views/`: one view for each Core control with the same name (`Blur`, `Layer`, `Camera`, ...), `MainWindow`, `PanelProjectTree`, `PanelInspector`, `PanelSync`, `AssetManager`, `MainMenu` (the view), `PanelFocusCycle` (moves the focus between the panels), `WindowCommands` (the window buttons), the tree parts (`PanelAdd`, `ContextMenuPrefab` with its table `EntryMenuActions`, `TogglesRow`, ...), the converters and the behaviors, among them the behaviors of the tree in `Views/Tree/Input`. |
| ViewModel | `Main`, `MainMenu`, `ProjectFile`, `ShortcutTable`, `PanelChoice`, and the tree: `ProjectTree`, `TreeNode`, `TreeGroup`, `TreeAdd`, `TreeViewHooks`. |
| Service | `ShortcutMap`, `ShortcutCommands` (the command names), `InterfaceState`, `StudioSettings`, `StudioSettingsFile`, `JsonSettingsFile`, `UnsavedChanges`, `UnsavedChangesPrompt`, `Log` (the latest entry, the log of the session and `ErrorOfAction`), `MainWindowDialogManager`, `MainWindowOwner`, `TreeDropRules`. They live in the folders `Shell/Logs`, `Shell/Prompts`, `Shell/Settings`, `Shell/Persistence`, `Shell/FileDrop`, `Tree/Drop` and `Views/Shell/Dialogs`, named for their job. |
| Model, Message | None. |

Several at once, or none:

| Class | What it is |
|---|---|
| `ViewModelToViewTemplate` | The view locator. It finds the view by the type name of the control. |
| `TreeViewHooks` | A set of callbacks, one per tree view. `TreeViewSet` in `ProjectTree` holds them and picks the active view. See `docs/tree.md`. |
| `AnimatedDouble`, `BeatAnimations` | Animation helpers. I did not read them in detail. |

### CMiX.UI

All classes are Views or view helpers: controls, panels, attached properties, behaviors, converters, the theme.
Three static entry points connect it to an application: `ValueDragSource`, `Icons` and `OutsideClick`.
`docs/ui-library.md` describes this library in detail and it matches the code I read.

## 3. Flows

### A value changes (the user drags a slider)

1. **View.** `SliderModulatable` binds to `ModulatableValue<float>.Value`. The `DataContext` of the editor is the value. The editor opens a drag through `ValueDragSource.BeginDrag`. The handler that `App.Initialize` sets calls `IDraggable.BeginDrag` of that value.
2. **Value.** `ModulatableValue.Value` passes the write to `GenericValue<T>.Value`. The setter calls `IValueSync.Changing`, stores the value and calls `IValueSync.Changed`. A momentary value calls `IValueSync.Send` instead. The value builds no model and has no drag code.
3. **Message.** `ValueSync` implements `IValueSync`. Outside a drag it records the `ValueChangedUndoCommand` when the origin of the change is `User`, then it builds a `MessageValueChanged` with the id of the value and its model. During a drag it sends at most 60 times each second and records one undo step when the drag ends. The drag belongs to the one value that is dragged, so two values can be dragged at once. `ControlMessenger.SendMessage` gives it to each registered sender. The messenger drops it when the peer gate is closed or the origin sends no message.
4. **Peer.** `SyncPeer.SendMessage` drops the message if the peer is not the writer. Else it wraps it in a `MessageEnvelope`, serializes it with MessagePack and puts it in `OutgoingQueue`.
5. **Redis.** One task appends the entry to the stream `{prefix}:updates` through `RedisSyncStore`, sets the tail key and publishes a wake signal. `SnapshotCompactor` writes a new snapshot later.
6. **Engine.** `StreamFollower` reads the new entries. `MessageApplier` posts each batch to its dispatcher. In vvvv that is `MainloopQueue`, which the patch drains once for each frame. In `CMiX.Console` the apply runs inline.
7. **Apply.** `ProjectSyncTarget.Apply` asks `ControlRegistry.Find` for the control that answers to the id of the message and calls `Receive` on that one. `Apply` runs the call with the origin `Peer`, so `GenericValue.Receive` sets the value, sends nothing and records no undo step. A `MessageTransaction` applies its parts in order.
8. **Render.** The patch reads the state through `EngineHost.ServiceProvider`: `Project`, `ControlRepository`, `PrefabManager`, `ManagerData` and the processors. I did not open the patches in vvvv. I only searched them for type names.
A click of a `CMiXButton` follows the same path: `Send` puts a `MessageValueChanged` with the `ButtonModel` on the wire, and the button on the other peer raises `Click`.

### A list changes (add, remove, move, select)

The view calls a command of `PrefabManager`, for example `AddItemCommand`. `PrefabManager` makes an undo step (`AddItemUndoCommand`) with its `IItemList`, runs it and pushes it. The step calls one verb, `Insert`. `CollectionSync` implements the verb: it changes the list through `CollectionManager` (which also updates `ControlRepository`) and then sends `MessageAddItem`. `PrefabManager` gets its `IItemList` from `ItemListFactory`, which the DI binds to the messenger. On the engine, `ControlRegistry` finds the manager by its `ManagerData.ID`, and `PrefabManager.Receive` gives the message to `ListMessageApplier`.

### The way back

The engine does not write to the stream. Five things come back to the Studio:

- **Peer list.** Each peer writes its peer key every 2 s. The Studio lists the peers and shows the lag of each.
- **Start check, Push, Pull.** `SyncPeer.CheckStartAsync` compares the stored state with the loaded project. The menu Resolve Sync offers Send to engine (the push) and Load from engine (the pull).
- **Outputs of the modulators.** The primary engine publishes them on Redis channels. `ModulatorOutputReader` gives the newest number, and a modulated number field shows it. It never changes the project. See `docs/sync.md`.
- **Beats of the engine.** The primary engine publishes the beats that it has played on one Redis channel. `MasterBeatReader` reads them, and the beat clock of the Studio follows them. It never changes the project. See `docs/sync.md`.
- **Engine values.** `DEVELOPMENT.md` says that the patch can write plain Redis keys. The Redis modulators and `RedisAddressRegistry` hold addresses for this. I did not find the place where the Studio reads such a key, and I am not sure there is one.

### Undo and redo

`UndoManager` is one singleton with two stacks and a limit of `MaxSteps` (128). `StepCount` and `RedoStepCount` give the sizes. `Changed` fires once after every operation that changes a stack. `Main.UndoCommand` and `RedoCommand` call it and follow `CanUndo` and `CanRedo`, so the Edit menu greys out when a stack is empty.
A step undoes itself through the same code as a normal edit, so the undo also sends messages to the engine. `Push` records nothing while `IsApplying` is true.
`using (transactions.Begin())` makes one action one undo step and one message: it holds the messages of the messenger and opens a capture. A transaction in a transaction joins the outer one. `ChangeOrigins` says who makes a change: `User` records undo and sends, `History` (undo, redo) only sends, `Peer` and `Load` do neither.
`using (undoManager.Capture())` groups the steps inside it into one `CompositeUndoCommand`. Captures nest; only the outermost one pushes. `CaptureScope.Revert()` undoes what the capture recorded and pushes nothing. `using (undoManager.Suspend())` records nothing inside it. `RecordAsOneStep(control, action)` runs the action with the recording suspended and pushes one `ValueChangedUndoCommand` of the whole control; `MasterBeat` and the beat modulators use it. The toggle drag of the window holds one scope per stroke: `ToggleDragBehavior.BeginStroke` opens it and the end of the stroke disposes it.
Two value steps of one control within 500 ms merge into one step. The window runs from the last push and reads the `TimeProvider`. A step that `RecordAsOneStep` pushes merges too, so two taps or two Multiply clicks within 500 ms are one step.
A selection is a step only when an item was selected before. The first selection in a list, from nothing to an item, is not a step; a clear of the selection is.
Every list step sits on `ItemListUndoCommand`. The base takes the selection before and after the change, and an undo or a redo restores it exactly. It sends a selection message only when the list does not show that selection already.
A removed control stays alive inside its step. It is disposed when the step leaves the stack.
A snapshot apply (join, pull, File Open) clears both stacks. The construction of the project records no step: a fixed control such as `OutputMappingManager` builds its values from a model before they are active.

### Selection

There are two selections, and they are linked.

- **The selection of a list.** `ManagerData.SelectedItem`. Each `PrefabManager` has one. It is saved in the file (`ManagerDataModel.SelectedIndex`), it is sent (`MessageSelectItem`), and it is an undo step (`SelectItemUndoCommand`). The VL patches read `SelectedIndex` and `SelectedItem`.
- **The selection of the tree.** `ProjectTree.SelectedNode`. It exists only in the Studio. `ProjectTree.Select` calls `SelectChain`, which sets `SelectedItem` on each list from the node up to the root. So one click in the tree can send several select messages. A change that comes from a list goes back to the tree through `SelectFromModel`. `PanelInspector` binds to `ProjectTree.InspectedNode` and shows the view of its item. Only `Tree.Inspect` (Space) and a middle click set it: a selection never moves the inspector.

The tree also has a **cursor entry** for the keyboard (`TargetNode`). It is not the selection.

### Construction

`AddCMiXCore` registers every `IControl` class as transient and the services as singletons. `ControlFactory.Create` finds the control type from the model type by name (`BlurModel` gives `Blur`), builds it from the container, loads a default model, records the defaults for Reset, loads the real model, gives its parts their IDs and its lists their owner (`ItemIds`), names it, and activates its values. A control that the container builds without the factory has no defaults and no name.

## 4. Vocabulary

| Term | Meaning in the code |
|---|---|
| Peer | One running process in the sync: the Studio, a vvvv engine or a Console. |
| Studio, engine | The one writer with the UI. A reader that renders. |
| Project | The root. It holds the root stack, the master beat, the output mappings and the Redis addresses. |
| Stack | The list of composables and filters of the project or of a group (`IStack.Stack`). The top of a stack is in front. A filter acts on everything below it, and the bottom filter runs first. |
| Group | A composable that holds a stack: groups, scenes, textures and filters. A group nests at any depth. At the root it shows on one output. Group is the word of the UI: the type is still `Composition`. |
| Scene | A composable that renders one 3D scene. It holds entities, cameras, lights, own filters and modifiers. Scene is the word of the UI: the type is still `Layer`. |
| Composition, Layer | The types of a group and of a scene. A later rename gives them the words of the UI. |
| Composable | An item of a stack that has compositing settings, mask settings and an output: a group, a scene or a texture source (`IComposable`). A group and a scene also have filters and modifiers (base class `ComposableBase`). An entity can wear a group or a scene as its texture. |
| Entity | A mesh with a transform, a material, a texture and a color. |
| Control | Any live domain object with an id and a model (`IControl`). |
| Model | The data record of a control (`...Model`). |
| Prefab, Item | A control that can sit in a list. It has a name, hidden and solo (`IPrefab`, base class `Item`). |
| Part | A control that another control owns under a property name. Its ID comes from the ID of its owner and that name. |
| Manager | A list of controls with a selection (`PrefabManager`). |
| Repository | The index of all controls by id (`ControlRepository`). |
| Value | One editable number, flag, text or id (`GenericValue<T>`). |
| Modulatable value | A value that a modulator output can drive (`ModulatableValue<T>`). |
| Modulator | A source of changing numbers (LFO, beat, FFT, Redis key, tracking) with one or more outputs. |
| Modifier | An item in a `ModifierManager` that changes its owner (transform, color, visibility). It owns modulators. |
| Texture source | Something that makes a picture: an image, a video, a noise (`ITextureSource`). |
| Filter | An effect on a picture: blur, edge, kaleidoscope (`ITextureFilter`). |
| Asset | A file or a folder on disk that a control points to. |
| Output mapping | Where a root item goes on the outputs. I did not read it in detail. |
| Master beat | The clock of the show. |
| Processor | A service that gives the engine a ready list of ids (visible items, update order, assets). |
| Transaction | One action of the user: one undo step and one message (`Transaction`, `TransactionManager`). |
| Origin | Who makes a change: `User`, `History`, `Peer` or `Load` (`ChangeOrigin`). |
| Snapshot, stream, tail | The full project in Redis. The log of messages. The id of the newest entry. |
| Panel | An area of the window or a part of a view that holds other controls (`PanelInspector`, `PanelSide`). |
| Card | One item of a list, on its own surface: a scene, a group, a modulator, a filter (`Card`). |
| Entry | One horizontal line of the UI: a scene in the project tree, a group in a list, a line of a menu (`EntryTree`, the theme `Entry`). An entry shows an item. Item stays the word of the thing in a list. |
| Recent | The group of the last adds at the top of an Add popup (`RecentAddsState`, `PanelAdd.RecentHeader`). It is off now. |

Names that collide:

| Problem | Where |
|---|---|
| **Control** means three things | A domain object (`IControl`), an Avalonia control, and the folder `Controls` of `CMiX.UI`. |
| **Model** means three things | A data record (`BlurModel`). The live control: `ControlFactory` names it `viewModelType`. A 3D model (`ModelEntityManager`, `ControlRepository.ModelEntities`). |
| **Manager** means five things | A list (`PrefabManager`), its inner part (`CollectionManager`), a singleton (`AssetManager`, `OutputMappingManager`, `UndoManager`), a view (`ListCardModifier`), a dialog helper. |
| **Entity** | `Entity` is the mesh object. The view is `PanelEntity`. `ControlRepository.ModelEntities` is `Entity`, `TextEntity` and `FullscreenQuad`. `LightEntity` is a light. |
| **Texture** | `Texture` is the pair of diffuse and mask. `ControlRepository.Textures` and `Main.TextureManager` hold texture sources. |
| **Filter = texture modifier** | The classes are filters (`ITextureFilter`, folder `Filters`). The list is `TextureModifierManager` and the interface is `ITextureModifiable`. A texture modifier is not a `Modifier`. |
| **Message** | A wire message (`IMessage`) and a dialog to the user (`DialogMessage`). The classes of the folder `Networking` say `Sync`. |
| **Command** | `...Command` is for XAML and `...UndoCommand` is an undo step. |
| **Visible, Visibility, Hidden** | `IPrefab.Hidden` and `PrefabManager.Hidden`, where true means hidden. |
| **Repository** | `ControlRepository` is the index. `ListRepository` and `TabRepository` are views of the six lists that `ProjectSession` owns. |
| **Tree, SelectorPrefab** | `ProjectTree` is the tree. `Views/Prefabs/SelectorPrefab` is another control, used in the `Mesh` view. |
| **Delete** | The rule says no `Delete` in code. The tree has `RemoveItemCommand`. Only a menu header or a button says Delete. |

## 5. Rule violations

### ViewModels and services that know views or Avalonia

| Class | What it uses |
|---|---|
| `MainMenu` | Clean since 2026-11-19: no Avalonia type. It holds `QuitCommand`, `ShowAboutCommand` and `Preferences`. |
| `WindowCommands` | Takes an Avalonia `Window` as the command parameter and changes its state. |
| `ShortcutTable`, `ShortcutMap` | Avalonia input types. |
| `PanelFocusCycle` | Uses `CMiX.Studio.Avalonia.Views` and Avalonia. |
| `UnsavedChangesPrompt` | Opens a window from `Views.Dialogs`. It sits behind an interface, so its users stay clean. |
| `ProjectTree`, `TreeNode` | No Avalonia type. The tree reaches the view through `TreeViewHooks` (one set per view) and one request event, `SearchFocusRequested`. Since 2026-11-19 the tree is a hub with parts, see `docs/tree.md`. |

Core has no Avalonia reference.

### Statics

| Static | Where | Note |
|---|---|---|
| `CrashSave.Install` | Studio | `CrashSave` is a singleton. `Install` adds its handlers to the static events of `AppDomain` and `TaskScheduler`, once per process. |
| `ValueDragSource.BeginDragHandler`, `Icons.Register`, `StudioIcons.Register` | CMiX.UI, Studio | The library has no container. `App` sets them once. |
| `GlobalInput.Install`, the `installed` flags of `OutsideClick`, `PopupPressDrag` and `PopupMove`, `PopupMove.moveCursor`, `ToolTipDefaults.applied` | CMiX.UI | One set of input handlers and one cursor per process. |
| `CursorWin32` | CMiX.UI | The platform seam: one system cursor per process. A test replaces user32 by its statics. |
| `Application.Current` | 3 converters (`KindIconBrushConverter`, `ModulatorStateToBrushConverter`, `ColorCurvesChannelToBrushConverter`), `CategoryPalette`, `MainWindowOwner`, `PopupFrame`, `PopupSession` | To find a resource or the main window. |

### Optional and hidden dependencies

- `ProjectTree`: fixed on 2026-11-19, all seven constructor parameters are required.
- `GenericValue<T>` has an empty public constructor that leaves the sync null.
- `ControlFactory` takes `IServiceProvider` and resolves types by name. A control from the container and a control from the factory are not the same.
- `ProjectSession` owns the six repository lists since 2026-11-19; `Main` and `ProjectFile` take it. The settable `MainMenu.RepositoryManagers` is gone.
- `ProjectSession` sets the fixed ids of six lists and activates them by hand.

### Models and Core that hold editor concerns

- `IsExpanded` of the 23 modifier models: the open state of a panel is in the project file and on the wire.
- `ManagerDataModel.SelectedIndex`: selection is in the file, on the wire and in undo. The engine reads it, so this can be intended. See the open questions.
- Core controls hold view state: `IsExpanded`, `IModulator.IsHovered`, five `...IsExpanded` flags on `Entity`. The engine loads all of it.
- Core controls expose `ICommand` for XAML.

### Other findings

- Five places in Core keep a namespace that differs from their folder: `Assets/Mesh`, `Modulation/Modifiers/<Kind>`, `Modulation/Modulators/<Kind>`, `Modulation/Values` and `Shaders`. `FolderTests` holds the list.
- `CMiX_ENGINE.vl` holds the name `CMiX.Core.Presentation.ViewModels.Beat.MasterBeat` 8 times. No such namespace exists in Core now. vvvv finds the type by its short name, so the nodes are not red.
- The six lists of `ProjectSession` (textures, entities, cameras, lights, beats, color palettes) are not part of `ProjectModel`. A snapshot apply empties them.

## 6. The worst classes

| # | Class | Lines | Ctor params | Commands | Why |
|---|---|---|---|---|---|
| 1 | `PrefabManager` (Core) | 350 | 9, 1 optional | 7 | List ViewModel, undo, send, receive, model converter. Every domain object has several. VL uses its names. |
| 2 | `GenericValue<T>` (Core) | 190 | 2 or 0 | 1 | Value, undo, send and receive. The drag and the send go through `IValueSync`. |
| 3 | `Main` (Studio) | 160 | 18 | 2 | A bag of everything for the bindings. It also sets ids and activates lists. It is no `IControl` now. |
| 4 | `TreeNode` (Studio) | 430 | 7 | 0 | Done in part on 2026-11-19: the counts are in `EntryCounts`, the drag look in `DragLook`, the search look computed by the entry itself, and the entry reports to the tree through `ITreeNodeOwner`. It still knows many Core types by name. |
| 5 | `ControlFactory` (Core) | 222 | 3 | 0 | Creation by name convention, defaults, activation, and the naming of prefabs with its own cache. |
| 6 | `Layer` (Core) | 137 | 10 | 0 | Stands for the pattern of all controls: five lists and view state. `ModelMapper` does `ToModel` and `FromModel`. |

---

# Part 2: What it should be (proposal)

## 1. Layer rules

Projects. Keep the graph of today. It is good.

| Project | May reference | Must not reference |
|---|---|---|
| `CMiX.Foundation` | Packages without UI | `CMiX.Core`, Avalonia, `CMiX.UI`, the Studio |
| `CMiX.Core` | `CMiX.Foundation`, packages without UI | Avalonia, `CMiX.UI`, the Studio |
| `CMiX.UI` | Avalonia | `CMiX.Core`, the Studio |
| `CMiX.Studio.Avalonia` | `CMiX.Core`, `CMiX.UI` | |
| `CMiX.Console`, the engine patch | `CMiX.Core` | Any UI project |
| `CMiX.Hap` | Packages only. The engine patch uses it through `CMiX.Hap.Nodes.csproj`. | Any other CMiX project |

Shapes.

| Shape | May depend on | Must not |
|---|---|---|
| Model | Other models, plain types | Anything with behaviour. View state, unless the owner decides it belongs to the show. |
| Message | Models | Controls, services |
| Service | Services, models, messages. All through the constructor, all required. | Views, Avalonia, statics, `IServiceProvider` (except the two factories) |
| Control (the live domain object in Core) | Services, other controls, its model | View state, Avalonia, statics |
| ViewModel (Studio) | Controls, services | Views, Avalonia types, `Application.Current`, the dispatcher |
| View | Its ViewModel or control by binding, `CMiX.UI` | Services, Redis, the undo stack |

The row "Control" is not one of the five shapes. It is in the table because the code has it today. Open question 1 decides if it stays.

A ViewModel never asks the view. The view pushes its state (focus, pointer, drag) into properties of the ViewModel. A ViewModel that must open a dialog or a notification uses a service, as `IUnsavedChangesPrompt` does today.

## 2. The standard structure for one feature

For a domain object named `X` in the area `Area`:

| File | Place | Content |
|---|---|---|
| `XModel.cs` | `CMiX.Core/Area/` | The record. Each value has its name and its default. |
| `X.cs` | `CMiX.Core/Area/` | The control: the values and the lists, with the names of the model. An item of a list derives from `Item`, a part from `ControlBase`. `ModelMapper` saves and loads it. No view state. |
| `X.axaml`, `X.axaml.cs` | `CMiX.Studio.Avalonia/Views/Area/` | The view. The code-behind holds only `InitializeComponent`. |
| `XTests.cs` | `CMiX.Core.Tests/Area/` | The round trip of the model and the behaviour. |
| `XViewTests.cs` | `CMiX.Studio.Avalonia.Tests/Views/Area/` | The bindings and the Reset menu. |

For a feature of the Studio with no domain object (the tree, the sync panel, the main menu):

| File | Place | Content |
|---|---|---|
| `Feature.cs`, as `ProjectTree.cs` | `Feature/` | State and commands. One class for one job: the tree, the search and the Add catalogue are three classes. |
| `PanelFeature.axaml`, as `PanelProjectTree.axaml` | `Views/Feature/` | The view. Its name starts with its kind. |
| `IFeatureXxx.cs` and its class | `Logs/`, `Settings/` or `Persistence/` | What the ViewModel needs from the window or the disk. |

The namespace follows the folder, with the one known exception of the domain views.

## 3. Naming rules

These add to the rules in `.claude/CLAUDE.md`. They do not replace them.

- One word for one thing. **Control** is an `IControl`. An Avalonia control in a sentence is "UI control".
- **Model** is only a `...Model` record. Do not call a control a model or a view model.
- **Filter** for an `ITextureFilter`, in every layer. **Modifier** only for an `IModifier`.
- **List** in sentences for a `PrefabManager`. The class name stays until the owner decides (see the open questions).
- **Service** only for the Service shape. **Manager** for no new class.
- A Studio class follows the order of the words in `.claude/CLAUDE.md`: no name ends with `ViewModel` or `View`. A domain view has the name of its control.
- An undo step ends with `UndoCommand`: `ValueChangedUndoCommand`, `CompositeUndoCommand`.
- No `Delete` in code: `RemoveItemCommand`.
- A flag says what true means: `IsHidden` or `IsVisible`, never `Visible` that means hidden.
- **Sync** for the feature in the names of the views and the classes. Their folder is `Networking`.
- **Log** for a text to the user. **Message** only for the wire.

## 4. Order of the cleanup

The order goes from low risk to high risk. The steps for the classes that only the Studio uses, for `GenericValue<T>` and for `SyncPeer` are done, and they are not in the table. A Core service comes first. Then the Core classes with pinned names. The pattern of all controls is last, because it needs the answers to the open questions.

| Step | Class | First action | Why here | Complexity |
|---|---|---|---|---|
| 1 | `ControlFactory` | Move the naming of prefabs into its own service. | Core, and no name on the wire or in a patch changes. | 2 |
| 2 | `PrefabManager` | Separate the commands for XAML from the list logic. | VL pins its names. | 5 |
| 3 | `Layer` and all controls | Depends on the open questions 1 and 2. | The largest change. It touches every saved file and both peers. | 5 |

## 5. Parked: the split of the domain objects

The owner parked this on 2026-11-13. It is too large to do now. It is not rejected.

**The problem.** A Core control such as `Blur` is three shapes at once: the domain data, the ViewModel of its panel (`IsExpanded`, commands), and the undo source and message receiver (through its values). About 120 classes have this pattern, and the engine loads all of it.

**The target.** Three parts in place of one class:

- `Blur` in Core: data only. No command, no view state, no undo, no messenger. The engine reads it.
- `BlurViewModel` in the Studio: the panel state and the commands. It wraps one `Blur`.
- One edit service in Core: it changes the model, records one undo step and sends one message. It replaces the undo and send code inside each `GenericValue`.

**Why it is large.** Each of the 120 classes gets a ViewModel. The VL patches read `PrefabManager` and `ManagerData` by name. The `...Model` records are the file format and the wire format. The engine applies a message through the value that listens for its id. The modulation (`ModulatableValue`) has no design for the split yet.

**Until the owner starts it:**

- Do not report this pattern as a finding for each class. It is known. Report it once at most, with a pointer to this section.
- Do not start the split, in whole or for one class.
- Do not make it worse: put no new view state (expanded, hovered, selected tab) and no new command for XAML into a Core control or a model. Put it in the Studio.
- A cleanup inside a Core control is still welcome when it does not depend on the split.

**A cheap first step, when the owner wants one:** move the view state (`IsExpanded` and the like) out of Core. Check first what it does to saved projects, because `IsExpanded` of a modifier is in the file.

## 6. Open questions

Only the owner can decide these. Question 1 is parked: see section 5.

1. **One class or two for a domain object?** Today `Blur` is the domain state and the ViewModel, and the engine loads both. Split it (state in Core, ViewModel in the Studio), or keep it as the one shape "control" and only take the view state out?
2. **Is view state part of the show?** `IsExpanded` of a modifier is saved and sent. Which view state belongs in the file, and does any of it belong on the wire?
3. **Is the selection of a list show state or editor state?** It is in the file, on the wire and in undo, and the patches read it. Does the engine need it, and must a selection be an undo step?
4. **Can pinned names change?** `PrefabManager`, `ManagerData` and `TextureModifierManager` are misleading, and the patches, the saved files and the wire use them. Is a rename worth a change of the patches and an entry in `LegacyTypeNames`?
5. **The six lists of `ProjectSession`.** They are not in `ProjectModel`, and a snapshot empties them. Is that intended?
6. **Will an engine write again?** A value to show does not need it: `docs/sync.md` gives the path of the modulator outputs, and says why an engine must not write to the stream today. The answer changes how strict "one writer" can be in the design.
