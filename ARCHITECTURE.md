# CMiX architecture

This document is context for each agent that plans or changes code.
Read it before you change code. It holds what changes rarely: the projects, the shapes, the flows, the vocabulary and the design rules.

**It holds no list of classes, no count of code and no list of problems.** The code holds them, and this document says where to look. A class name here is an example or a part of a flow. `ArchitectureNamesTests` fails when a name does not exist in the code.

**How to use it.**

- Check a fact against the code before you build on it. Where the text says "not sure", read the code.
- Part 2 is a proposal. The owner has not approved it. Do not start the parked split, and do not decide an open question: ask.
- The class rules (one job, required dependencies, the tripwires, the MVVM rules) are below, after the five shapes.
- The working rules of the repository are in `.claude/CLAUDE.md`: the language, the commits, the pinned names, the tests. Read it too. `docs/DEVELOPMENT.md` is the start of the development notes. `docs/ui-library.md`, `docs/popups.md`, `docs/tree.md` and `docs/sync.md` describe the UI library, the popups, the tree and the sync in detail.
- Names that the VL patches, the saved files and the wire use do not change without a plan. The skill `cmix-rename` (`.claude/skills/cmix-rename/SKILL.md`) holds the details.

**The five shapes.**

| Shape | Definition |
|---|---|
| Model | Domain data that owns its children. It knows nothing about UI, undo or messaging. |
| ViewModel | State and commands for one piece of UI. It never references a view, never does I/O, and has no Avalonia type except the dispatcher, to post to the UI thread. |
| View | XAML plus view-only behaviour (focus, pointer, drag). It holds no logic and no data. |
| Service | One capability, a concrete class. It holds no UI state. It gets an interface only by the rule of `.claude/rules/code.md`. |
| Message | A plain record sent between parts or to the engine. No behaviour. |

**Class rules.**

- One job per class. A dependency is required and injected: no `?? new`, no null by position.
- Do not reach through objects, as `a.B.C.Count`: ask the owner of the data.
- A command is `[RelayCommand]` with `CanExecute`. A property is `[ObservableProperty]`.
- The view pushes its state (focus, pointer, drag) into the view model. The view model never asks the view.
- A gate of input, as "no shortcut while typing", is in one place of the view layer.
- A pattern only when it removes more code than it adds. Name it.
- Tripwires. Stop and ask if the class does two jobs: a class over 200 lines or with more than 5 constructor
  parameters, a method over 30 lines or with more than 3 levels, more than 7 commands on one view model.
  Split a class by job into classes, never into files: all its files count as one (`ClassSizeTests`, limit 300).

---

# Part 1: What is there now

## 1. Projects

| Project | Purpose |
|---|---|
| `CMiX.Foundation` | The base that uses no CMiX subject: undo, the sync core, the mapper of models, the base controls. The rule: a type that uses no subject is here. A subject is in `CMiX.Core`. |
| `CMiX.Core` | The domain objects, their models, the lists, the sync target of the project. The Studio and the engine both load it. |
| `CMiX.UI` | Generic Avalonia controls, behaviors, converters and the theme. It knows no domain type. |
| `CMiX.Studio.Avalonia` | The Studio application: the views of the domain objects, the project tree, the main window. |
| `CMiX.Console` | An engine without a window. It joins the sync and applies the updates. |
| `CMiX.UI.Gallery` | A window that shows each control of `CMiX.UI` in each state. |
| `CMiX.Engine` | The vvvv patches (`*.vl`), the shaders and a small helper project. The patch references `CMiX.Core` as a project. |
| `CMiX.Hap` | The HAP player for the engine, its vvvv node and its tests. See `CMiX.Hap/README.md`. |

A test project has the name of the project that it tests, with `.Tests` at the end. The references between the projects are in Part 2, section 1. The compiler and `LibraryBoundaryTests` keep them.

## 2. Shapes

The most important fact: **a domain object in Core is not one shape.** It is a pair, for example:

- `Blur` is the live object. It is observable, it holds commands, it holds view state (`IsExpanded`), it converts itself to and from its model, and its values send and receive messages. The code calls it a **control** (`IControl`).
- `BlurModel` is a record with data only. This is a true Model.

The view `Blur.axaml` in the Studio binds straight to the Core `Blur`. There is no ViewModel class between them. The engine loads the same `Blur`.

Where to find each shape:

| To find | Look here | Example |
|---|---|---|
| A control | Each class that implements `IControl` | `Blur` |
| A model | Each record whose name ends with `Model`, next to its control | `BlurModel` |
| A message | The folder `CMiX.Foundation/Networking/Messages` | `MessageAddItem` |
| A service of Core | The singletons in `AddCMiXCore`. Some are also a control, as `MasterBeat`. | `UndoManager` |
| A service or a ViewModel of the Studio | The registrations in `AddCMiXStudio`. A ViewModel holds the commands of one piece of UI. | `Log`, `ProjectTree` |
| A view | The folder `Views` of the Studio. A domain view has the name of its control, and `ViewModelToViewTemplate` finds it by that name. | `Blur.axaml` |
| A generic control | `CMiX.UI`. See `docs/ui-library.md`. | `Card` |
| An undo step | The names that end with `UndoCommand` | `AddItemUndoCommand` |
| An exception to a rule | The list in the test of that rule | `StaticStateTests` |

The parts that every feature uses:

- `GenericValue<T>` is one value. It receives its message itself. The undo step, the send and the drag go through its `IValueSync`. `ModulatableValue<T>` adds the modulator and its output to a value.
- `PrefabManager` is one list of controls with its selection. It changes the list only through its `IItemList`, which sends every change. Its `Edits` (`ListEdits`) hold the edits of the list, and each edit is one undo step. The VL patches use it by name.
- `SyncPeer` is the sync of one process, and the sync panel binds to it. See `docs/sync.md`.

## 3. Flows

### A value changes (the user drags a slider)

1. **View.** `SliderModulatable` binds to `ModulatableValue<float>.Value`. The `DataContext` of the editor is the value. The editor opens a drag through `ValueDragSource.BeginDrag`. The handler that `App.Initialize` sets calls `IDraggable.BeginDrag` of that value.
2. **Value.** `ModulatableValue.Value` passes the write to `GenericValue<T>.Value`. The setter calls `IValueSync.Changing`, stores the value and calls `IValueSync.Changed`. A momentary value calls `IValueSync.Send` instead. The value builds no model and has no drag code.
3. **Message.** `ValueSync` implements `IValueSync`. Outside a drag it records the `ValueChangedUndoCommand` when the origin of the change is `User`, then it builds a `MessageValueChanged` with the id of the value and its model. During a drag it sends at most 60 times each second and records one undo step when the drag ends. The drag belongs to the one value that is dragged, so two values can be dragged at once. `ControlMessenger.SendMessage` gives it to each registered sender. The messenger drops it when the peer gate is closed or the origin sends no message.
4. **Peer.** `SyncPeer.SendMessage` drops the message if the peer is not the writer. Else it wraps it in a `MessageEnvelope`, serializes it with MessagePack and puts it in `OutgoingQueue`.
5. **Redis.** One task appends the entry to the stream `{prefix}:updates` through `RedisSyncStore`, sets the tail key and publishes a wake signal. `SnapshotCompactor` writes a new snapshot later.
6. **Engine.** `StreamFollower` reads the new entries. `MessageApplier` posts each batch to its dispatcher. In vvvv that is `MainloopQueue`, which the patch drains once for each frame. In `CMiX.Console` the apply runs inline.
7. **Apply.** `ProjectSyncTarget.Apply` asks `ControlRegistry.Find` for the control that answers to the id of the message and calls `Receive` on that one. `Apply` runs the call with the origin `Peer`, so `GenericValue.Receive` sets the value, sends nothing and records no undo step. A `MessageTransaction` applies its parts in order.
8. **Render.** The patch reads the state through `EngineHost.ServiceProvider`: `Project`, `ControlRepository`, `PrefabManager`, `ManagerData` and the processors. I did not open the patches in vvvv. I only searched them for type names. vvvv finds a type by its short name, so an old namespace in a patch still works.
A click of a `CMiXButton` follows the same path: `Send` puts a `MessageValueChanged` with the `ButtonModel` on the wire, and the button on the other peer raises `Click`.

### A list changes (add, remove, move, select)

The view calls a command of `ListCommands`, for example `AddItemCommand`, which calls `AddItem` of `ListEdits`, the `Edits` of the `PrefabManager`. `ListEdits` asks the list for its rules, makes an undo step (`AddItemUndoCommand`) with the `IItemList` of the list, runs it and pushes it. The step calls one verb, `Insert`. `CollectionSync` implements the verb: it changes the list through `CollectionManager` (which also updates `ControlRepository`) and then sends `MessageAddItem`. `PrefabManager` gets its `IItemList` from `ItemListFactory`, which the DI binds to the messenger. It gets its `ListEdits` from `ListEditsFactory`. On the engine, `ControlRegistry` finds the manager by its `ManagerData.ID`, and `PrefabManager.Receive` gives the message to `ListMessageApplier`.

### The way back

The engine does not write to the stream. These things come back to the Studio:

- **Peer list.** Each peer writes its peer key every 2 s. The Studio lists the peers and shows the lag of each.
- **Start check, Push, Pull.** `SyncPeer.CheckStartAsync` compares the stored state with the loaded project. The menu Resolve Sync offers Send to engine (the push) and Load from engine (the pull).
- **Outputs of the modulators.** The primary engine publishes them on Redis channels. `ModulatorOutputReader` gives the newest value, and a modulated control shows it. It never changes the project. See `docs/sync.md`.
- **Messages of the engine.** The primary engine publishes values by name on Redis channels: the playheads of the modulators and the beats that it has played. `EngineMessageReader` reads them, and the modulator graphs and the beat clock of the Studio follow them. They never change the project. See `docs/sync.md`.
- **Engine values.** `DEVELOPMENT.md` says that the patch can write plain Redis keys. The Redis modulators and `RedisAddressRegistry` hold addresses for this. I did not find the place where the Studio reads such a key, and I am not sure there is one.

### Undo and redo

`UndoManager` is one singleton with two stacks and a limit, `MaxSteps`. `StepCount` and `RedoStepCount` give the sizes. `Changed` fires once after every operation that changes a stack. `Main.UndoCommand` and `RedoCommand` call it and follow `CanUndo` and `CanRedo`, so the Edit menu greys out when a stack is empty.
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
- **The selection of the tree.** `TreeSelection.SelectedNode` (`ProjectTree.Selection`). It exists only in the Studio. `TreeSelection.Select` calls `SelectChain`, which sets `SelectedItem` on each list from the node up to the root. So one click in the tree can send several select messages. A change that comes from a list goes back to the tree through `SelectFromModel`. `PanelInspector` binds to `TreeInspector.InspectedNode` (`ProjectTree.Inspector`) and shows the view of its item. `Tree.Inspect` (Space), a middle click, a drag, an add, a duplicate and a group set it. When the shown item goes away, the selected row takes its place. A selection does not move the inspector.

The tree also has a **cursor entry** for the keyboard (`TreeSelection.TargetNode`). It is not the selection.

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
| Engine message | A value with a name that the engine sends to the Studio each frame. It never changes the project. |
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
| **Repository** | `ControlRepository` is the index. `ListRepository` and `TabRepository` are views of the lists that `ProjectSession` owns. |
| **Tree, SelectorPrefab** | `ProjectTree` is the tree. `Views/Prefabs/SelectorPrefab` is another control, used in the `Mesh` view. |
| **Delete** | The rule says no `Delete` in code. The tree has `RemoveItemCommand`. Only a menu header or a button says Delete. |

---

# Part 2: What it should be (proposal)

## 1. Layer rules

Projects. Keep the graph of today. It is good.

| Project | May reference | Must not reference |
|---|---|---|
| `CMiX.Foundation` | Packages without UI | `CMiX.Core`, Avalonia, `CMiX.UI`, the Studio |
| `CMiX.Core` | `CMiX.Foundation`, `CMiX.Hap`, packages without UI | Avalonia, `CMiX.UI`, the Studio |
| `CMiX.UI` | Avalonia | `CMiX.Core`, the Studio |
| `CMiX.Studio.Avalonia` | `CMiX.Core`, `CMiX.UI` | |
| `CMiX.Console`, the engine patch | `CMiX.Core` | Any UI project |
| `CMiX.Hap` | Packages only. The engine patch uses it through `CMiX.Hap.Nodes.csproj`. | Any other CMiX project |

Shapes.

| Shape | May depend on | Must not |
|---|---|---|
| Model | Other models, plain types | Anything with behaviour. View state, unless the owner decides it belongs to the show. |
| Message | Models | Controls, services |
| Service | Services, models, messages. All through the constructor, all required. | Views, Avalonia (except `Dispatcher.UIThread.Post` in the Studio), statics, `IServiceProvider` (except the two factories) |
| Control (the live domain object in Core) | Services, other controls, its model | View state (except the open state of a section), Avalonia, statics |
| ViewModel (Studio) | Controls, services | Views, Avalonia types (except `Dispatcher.UIThread.Post`), `Application.Current` |
| View | Its ViewModel or control by binding, `CMiX.UI` | Services, Redis, the undo stack |

The row "Control" is not one of the five shapes. It is in the table because the code has it today. Open question 1 decides if it stays.

A ViewModel never asks the view. The view pushes its state (focus, pointer, drag) into properties of the ViewModel. A ViewModel that must open a dialog or a notification uses a service, as `IUnsavedChangesPrompt` does today.

## 2. The standard structure for one feature

`<Name>` is the name of the domain object or of the feature. `<Area>` is its folder. For a domain object:

| File | Place | Content |
|---|---|---|
| `<Name>Model.cs` | `CMiX.Core/<Area>/` | The record. Each value has its name and its default. |
| `<Name>.cs` | `CMiX.Core/<Area>/` | The control: the values and the lists, with the names of the model. An item of a list derives from `Item`, a part from `ControlBase`. `ModelMapper` saves and loads it. No view state except the open state of a section. |
| `<Name>.axaml`, `<Name>.axaml.cs` | `CMiX.Studio.Avalonia/Views/<Area>/` | The view. The code-behind holds only `InitializeComponent`. |
| `<Name>Tests.cs` | `CMiX.Core.Tests/<Area>/` | The round trip of the model and the behaviour. |
| `<Name>ViewTests.cs` | `CMiX.Studio.Avalonia.Tests/Views/<Area>/` | The bindings and the Reset menu. |

For a feature of the Studio with no domain object (the tree, the sync panel, the main menu):

| File | Place | Content |
|---|---|---|
| `<Name>.cs`, as `ProjectTree.cs` | `<Name>/` | State and commands. One class for one job: the tree, the search and the Add catalogue are three classes. |
| `Panel<Name>.axaml`, as `PanelProjectTree.axaml` | `Views/<Name>/` | The view. Its name starts with its kind. |
| A class for its job, as `UnsavedChangesPrompt.cs` | `Shell/Logs/`, `Shell/Prompts/`, `Shell/Settings/` or `Shell/Persistence/` | What the ViewModel needs from the window or the disk. It gets an interface only by the rule of `.claude/rules/code.md`. |

The namespace follows the folder. The exceptions are in the lists of `FolderTests`.

## 3. Naming rules

These add to the rules in `.claude/CLAUDE.md` and `.claude/rules/code.md`. They do not replace them.

- One word for one thing. **Control** is an `IControl`. An Avalonia control in a sentence is "UI control".
- **Model** is only a `...Model` record. Do not call a control a model or a view model.
- **Filter** for an `ITextureFilter`, in every layer. **Modifier** only for an `IModifier`.
- **List** in sentences for a `PrefabManager`. The class name stays until the owner decides (see the open questions).
- **Service** only for the Service shape. **Manager** for no new class.
- A Studio class follows the order of the words in `.claude/rules/code.md`: no name ends with `ViewModel` or `View`. A domain view has the name of its control.
- An undo step ends with `UndoCommand`: `ValueChangedUndoCommand`, `CompositeUndoCommand`.
- No `Delete` in code: `RemoveItemCommand`.
- A flag says what true means: `IsHidden` or `IsVisible`, never `Visible` that means hidden.
- **Sync** for the feature in the names of the views and the classes. Their folder is `Networking`.
- **Log** for a text to the user. **Message** only for the wire.

## 4. Parked: the split of the domain objects

The owner parked this on 2026-11-13. It is too large to do now. It is not rejected.

**The problem.** A Core control such as `Blur` is three shapes at once: the domain data, the ViewModel of its panel (`IsExpanded`, commands), and the undo source and message receiver (through its values). Every control has this pattern, and the engine loads all of it.

**The target.** Three parts in place of one class:

- `Blur` in Core: data only. No command, no view state, no undo, no messenger. The engine reads it.
- A ViewModel in the Studio for each control: the panel state and the commands. It wraps one `Blur`.
- One edit service in Core: it changes the model, records one undo step and sends one message. It replaces the undo and send code inside each `GenericValue`.

**Why it is large.** Each control gets a ViewModel. The VL patches read `PrefabManager` and `ManagerData` by name. The `...Model` records are the file format and the wire format. The engine applies a message through the value that listens for its id. The modulation (`ModulatableValue`) has no design for the split yet.

**Until the owner starts it:**

- Do not report this pattern as a finding for each class. It is known. Report it once at most, with a pointer to this section.
- Do not start the split, in whole or for one class.
- Do not make it worse. Put no new view state into a model: a model goes into the file and on the wire. The open state of a section may be in the control, because its view binds to it (`ExpanderStateTests`). Put all other view state (hovered, selected tab) and each new command for XAML in the Studio.
- A cleanup inside a Core control is still welcome when it does not depend on the split.

**A cheap first step, when the owner wants one:** move the view state (`IsExpanded` and the like) out of Core. Check first what it does to saved projects, because `IsExpanded` of a modifier is in the file.

## 5. Open questions

Only the owner can decide these. Question 1 is parked: see section 4.

1. **One class or two for a domain object?** Today `Blur` is the domain state and the ViewModel, and the engine loads both. Split it (state in Core, ViewModel in the Studio), or keep it as the one shape "control" and only take the view state out?
2. **Is view state part of the show?** `IsExpanded` of a modifier is saved and sent. Which view state belongs in the file, and does any of it belong on the wire?
3. **Is the selection of a list show state or editor state?** It is in the file, on the wire and in undo, and the patches read it. Does the engine need it, and must a selection be an undo step?
4. **Can pinned names change?** `PrefabManager`, `ManagerData` and `TextureModifierManager` are misleading, and the patches, the saved files and the wire use them. Is a rename worth a change of the patches and an entry in `LegacyTypeNames`?
5. **The lists of `ProjectSession`.** They are not in `ProjectModel`, and a snapshot empties them. Is that intended?
6. **Will an engine write again?** A value to show does not need it: `docs/sync.md` gives the path of the modulator outputs, and says why an engine must not write to the stream today. The answer changes how strict "one writer" can be in the design.
