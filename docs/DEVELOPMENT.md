# CMiX development notes

CMiX is a realtime graphic composition tool. It pairs a desktop Studio application, used
to build and control compositions live, with a vvvv gamma engine that renders
the output. The Studio and the engines exchange their state through a Redis
server, so composing and rendering can run on separate machines.

## Repo layout

- CMiX.Foundation: the base that uses no CMiX subject: the root types (`IControl`, `IControlModel`, `ControlRegistry`,
  `DerivedId`, `ManagerIDs`, `ReceivableControl`), `BaseControls`, `Undo`, `Persistence` (`ModelMapper`), `Networking` (the
  sync core), `Prefabs` (`IItemList`, `IItemModel`) and `Factories` (`PartFactory`). Its namespaces are `CMiX.Foundation.X`.
  The rule: a type that uses no subject is in CMiX.Foundation. A subject is in CMiX.Core.
- CMiX.Core: shared domain model and services (compositions, layers, prefabs, modulation) used by both the Studio
  and the engine. It references CMiX.Foundation.
- CMiX.UI: the controls, styles and helpers of the UI that know no
  Core class. It does not reference CMiX.Core. See "The UI library" below.
- CMiX.Studio.Avalonia: the Studio UI, built on Avalonia. It holds the views of
  the Core classes and uses CMiX.UI for the generic controls. This is where active UI
  work happens.
- CMiX.UI.Gallery: a window that shows every control of CMiX.UI in every state.
- CMiX.Hap: the HAP player of the engine, with its vvvv node and its tests. See [CMiX.Hap/README.md](../CMiX.Hap/README.md).
  A part with its own vvvv node keeps its own shaders folder next to the node, as `CMiX.Hap.Nodes/shaders`.
- CMiX.Engine: the vvvv gamma patch that renders the composition output. The
  patch references CMiX.Core with a project dependency, so vvvv builds the
  project and gets its packages from it.
  - `CMiX.Core/Prefabs` holds the items of the lists and the index of all items (`ControlRepository`). `Prefabs/Managers`
    holds the lists. `Factories` makes, copies and names an item. `Persistence` saves and loads it (`ProjectSerializer`;
    `ModelMapper` is in `CMiX.Foundation/Persistence`).
    `Modulation/Modifiers` holds the modifiers and the labels of a modifier class (`ModifierPanelAttribute`).
  - `CMiX.Foundation/Networking` holds the peer (`SyncPeer`) and its options. `Messages` holds what a peer sends and its senders.
    `Store` holds the data in Redis (`RedisSyncStore`). `Workers` holds the background work (`OutgoingQueue`,
    `StreamFollower`, `StoreCheck`, `ConnectionWatcher`, `SnapshotCompactor`). `PushPull` in the root holds the push, the pull and the start
    check. `MessageApplier` applies the messages. `SyncRules` holds the decisions, as pure functions. A part never names `SyncPeer`. `Status` holds the states that the sync panel shows. `Credentials` reads the Redis password.
    `SyncPeer`, `SyncOptions` and `MainloopQueue` stay in the root: the engine patches name them.
    `ProjectSyncTarget` is in `CMiX.Core/Networking`: it knows the project.
  - In CMiX.Core, `Entities` holds the entities of a layer. `Compositing` holds the project, the compositions and
    the layers. `Tempo` holds the clock, the easing and the quantize. `Colors` holds the colors. `Text` holds the text style.
  - The namespaces of CMiX.Core follow the folders. `FolderTests` keeps it so. Three places keep another namespace:
    - `CMiX.Core/Assets/Mesh`: `Mesh`, `MeshModel` and `MeshType` have the namespace `CMiX.Core`.
      The engine patch names `CMiX.Core.Mesh`, and a move makes 24 errors in it.
    - `CMiX.Core/Modulation/Modifiers/<Kind>` (Camera, Color, Compositing, Layer, Text, Transform)
      have the namespace `CMiX.Core.Modulation.Modifiers`. That namespace is the `$type` of every modifier
      in the saved projects.
    - `CMiX.Core/Shaders`: see below.
  - When a Core type gets another namespace, vvvv finds the type again in most nodes. A slot whose type is pinned
    does not: choose its type again in the patch. Also raise `SyncProtocol.Version`. An old project can break for now (see Project files). A model that a preset holds still gets a line in `LegacyTypeNames`.
    To check the patch, run `build/check-patch.ps1` one time at the end of the work, in a scratch copy. It compiles the patch with the compiler of vvvv and
    prints `OK` or the errors. It does not see a node whose pins changed, and it does not prove that the engine runs.
  - `CMiX.Engine/shaders`: the shaders of the engine. `shaders/TextureFX` holds the
    tile aware TextureFX shaders and the uber shaders.
  - `CMiX.Engine/csharp/CMiX_ENGINEUtils`: the C# nodes of the engine patch. The
    patch references the project with a project dependency.
  - The categories of the engine patch follow the namespaces of CMiX.Core: a definition in `CMiX.Engine.X` is the engine
    side of `CMiX.Core.X`. The C# nodes of the patch follow the same rule.
    - A helper is next to the definition that uses it. A definition with no class in CMiX.Core stays where it is.
    - Never rename an engine class that has a class in CMiX.Core: `Factory` finds it by that name.
      A move to another category is safe.
    - A new category is a canvas of the type Category. A Group is only layout.
    - When a definition moves, a node whose category is pinned turns red. Choose its type again. The patches of the
      parent repository name the definitions too.
  - `CMiX.Core/Shaders`: the enums of the pins of the uber shaders, in the namespace
    `CMiX.Shaders`. They are in CMiX.Core because vvvv cannot build a document project
    that has a project reference.
- CMiX.Console: a headless engine. It joins the sync and applies the updates,
  without a window.
- CMiX.Foundation.Tests, CMiX.Core.Tests, CMiX.UI.Tests and CMiX.Studio.Avalonia.Tests: automated
  tests for the base, the shared Core, the UI library and the Studio views respectively. A test is in
  the folder of the type that it tests. A test of a rule of the whole project is in the root.
  CMiX.Foundation.Tests references only CMiX.Foundation, so its build proves the cut. A test of the base that
  needs a subject stays in CMiX.Core.Tests.
- `build`: the Fallout pipeline that publishes the Studio (see Distribution).
- `choco`: the Chocolatey package of the Studio.
- `docs`: the notes for developers, the plans and the HTML copy of the UI (`docs/ui-kit`).

## Build

    dotnet build CMiX.Studio.Avalonia\CMiX.Studio.Avalonia.csproj

## Test

    dotnet test CMiX.Core.Tests\CMiX.Core.Tests.csproj
    dotnet test CMiX.Foundation.Tests\CMiX.Foundation.Tests.csproj
    dotnet test CMiX.UI.Tests\CMiX.UI.Tests.csproj
    dotnet test CMiX.Studio.Avalonia.Tests\CMiX.Studio.Avalonia.Tests.csproj
    dotnet test CMiX.Hap\CMiX.Hap.Tests\CMiX.Hap.Tests.csproj

## Code style

`.editorconfig` holds the formatting: CRLF, four spaces, a brace on its own line. The rules below make
the code short and easy to read.

### The order of the members

A class keeps its members by kind: the properties, then the fields, the constructors, the overrides
and the methods.

An Avalonia property is the one exception. Its `...Property` field is directly above its C# property,
with the `Get...` and `Set...` methods of an attached property between them. The two are one property,
so they stay together. The Avalonia source puts all the fields at the top; CMiX does not.

    public static readonly StyledProperty<double> EdgeSizeProperty =
        AvaloniaProperty.Register<PanelAreas, double>(nameof(EdgeSize));

    public double EdgeSize
    {
        get => GetValue(EdgeSizeProperty);
        set => SetValue(EdgeSizeProperty, value);
    }

### The body of a method

- A body of one statement has no braces. The body is on its own line, under its `if`, `else`,
  `for`, `foreach` or `while`.
- When one block of an `if` and `else` chain needs braces, every block of the chain has braces.
- A blank line separates the steps of a method: after a guard `return`, and between two groups of
  lines that do different things. Never two blank lines.
- A null check is `is null` or `is not null`, never `== null` or `!= null`. No type of CMiX overrides `==`.

        if (icon is null)
            return;

        var key = IconKey;
        if (IsChecked && !string.IsNullOrEmpty(IconKeyChecked))
            key = IconKeyChecked;

        icon.IconKey = key;
        icon.IsVisible = !string.IsNullOrEmpty(key);

### Collections, namespaces and names

- An empty or written collection is a collection expression: `return [];`, `views = []`,
  `[new(ValueKeyHints.Click, "mask")]`. Not `Array.Empty<T>()`, `new List<T>()` or `new[] { ... }`.
- A LINQ chain ends with `.ToArray()` or `.ToList()`, not with `[.. ]`: the type stays visible.
- A file has a file-scoped namespace: `namespace CMiX.UI.Areas;`.
- A type has its short name when its namespace is in the usings: `Type`, not `System.Type`.

## Distribution

The Fallout pipeline in `build/Build.cs` publishes the Studio for distribution. The script `build.ps1` restores the tool and runs it. The pipeline needs the .NET 10 SDK. The targets `Pack` and `Push` also need Chocolatey.

Targets:

- `Clean`: empties `artifacts`.
- `Publish`: publishes the Studio to `artifacts/CMiX.Studio` and copies the settings file over `studio-settings.json`.
- `Zip`: zips the folder to `artifacts/CMiX.Studio_<version>_win-x64.zip`. This is the default target.
- `Pack`: builds the Chocolatey package in `artifacts` from the zip.
- `Push`: pushes the Chocolatey package to a feed.

This command builds `artifacts\CMiX.Studio` and the zip:

    .\build.ps1

This command ships your settings file as `studio-settings.json`. Without the parameter, the file in `CMiX.Studio.Avalonia` ships. Keep a file with project values outside the repository.

    .\build.ps1 --settings-file C:\path\to\studio-settings.json

This command adds the Chocolatey package:

    .\build.ps1 Pack

This command pushes the package. Fallout also reads both values from the environment variables `FEED` and `API_KEY`.

    .\build.ps1 Push --feed <url> --api-key <key>

The file `version.txt` holds the version of the zip, the package and the executable. The package installs the Studio into `C:\tools\CMiX.Studio` and adds a desktop shortcut. The Studio needs the .NET 10 runtime (package `dotnet-10.0-runtime`). An upgrade replaces `studio-settings.json` in that folder with the shipped file.

## Values, defaults and reset

The default of a value lives in its model, never in the control. A model holds
each value as a named property with its default. For example, BlurModel has
`Strength = ModulatableValueModel<float>.Of("Strength", 0.5f)`.

`ControlFactory.Create` builds a new control, loads a default model into it, and
calls `SetDefaults()` on every new value. This takes the loaded value as the
value that Reset restores. Then it loads the real model.

To add a value to a control:

1. Add a named property with its default to the model.
2. Add a property with the same name to the control. `ModelMapper` saves and loads the property by its name.
   - The control makes the value in its constructor, with `PartFactory` and a label:
     `Amount = parts.Modulatable<float>().Labeled(nameof(Amount));`.
     A control that the whole project shares, for example `MasterBeat`, is a constructor parameter. `PartFactoryRuleTests` keeps it so.
   - A filter adds the value to the list of its type, in the order of the shader pins: `Bindables` (float),
     `BindableIntegers` (integer), `Colors` or `Switches`. An enum is in no list.
   - A modifier adds a float to `Bindables`. It adds an integer or a boolean with `Modulators.Add`.
3. In a test, build the control with `ControlFactory.Create(typeof(X))`. Do not
   use `GetRequiredService<X>()`: a control that DI builds has no default.

`ModelNamesTests` fails when a property of the model is not on its control. `ResetMenuTests` (Studio tests) fails when an editor in a view has no
working Reset menu. `ValueResetMenuTests` (CMiX.UI.Tests) checks the editors alone.

A value editor shows a Reset menu only when it has a `ResetCommand`. The menu
does not open in edit mode. It does not open for a right-click in a popup below
the editor.

The editors with a Reset menu are `SliderCMiX`, `DragValue`,
`ToggleButtonCaptioned`, `ComboBoxCaptioned` and `ToggleButtonCMiX`. Use
`ToggleButtonCMiX`, not `ToggleButton`, for a toggle that edits a value of a Core class.
Bind the `ResetCommand` of an editor to the `ResetCommand` of the value.
`DragValueInteger` is a `DragValue` for whole numbers: it starts with `IsInteger` on and
steps of 1. It takes the same bindings as `DragValue`:
`Value="{Binding Name.Value}"` and `ResetCommand="{Binding Name.ResetCommand}"`.
An editor that is one part of a group (a vector) also takes a `ResetAllCommand`, and
its Reset menu then has a Reset All entry. `ValueBindingTests` fails when a
`DragValue` or a `DragValueInteger` in an AXAML file has no `Value` binding.

The edit box of a `DragValue` and of a `SliderCMiX` (`NumericInput`) takes a number or an expression, such as `1920/3`
or `0.25*pi`. The box keeps only the result. A text that fails keeps the value. `NumericInput` raises the
bubbling routed event `EvaluationFailed` with the error. `ExpressionErrorWatcher` (Studio, `Shell/Logs`) writes it to the
footer of the Log. `ValueExpression` (`CMiX.UI/Values`) evaluates the text with NCalc. It is the only file that uses
NCalc. Paste and Copy stay numbers (`ValueText`). The operators are `+ - * / %`, brackets, and `**` for power. `^` is
XOR, as in NCalc, and it needs whole numbers: `2.5^1` and `2.0^1` fail with an error, as in Blender. An expression has
no case: `sqrt`, `Sqrt`, `PI` and `Tau` work. The constants are `pi`, `tau` and `e`. The dot is the decimal separator in
an expression. The box allows only numbers, operators and math functions: `if`, `ifs`, `in`, a ternary (`a ? b : c`) and a text in quotes give
the error "Only numbers, operators and math functions are allowed.". The cache of NCalc is off. `NCalcProbeTests` pins what NCalc 7.7.0 does, and `ValueExpressionTests` the
rules of CMiX. The clicks of the box follow Blender. A click opens the box with all the text selected. A second press
inside the box, fast or slow, places the cursor and clears the selection. A double click selects a word only when
nothing is selected.

## Transactions

One action of the user is one undo step and one message. A `TransactionManager` (`CMiX.Foundation/Undo`) makes it so.
Every change has an origin (`ChangeOrigin`). `ChangeOrigins` holds the origin as a stack: the top is the origin of the change.
With no scope open, the origin is `User`.

| Origin | Undo step | Message | When |
|---|---|---|---|
| `User` | yes | yes | The default. |
| `History` | no | yes | Undo, redo and revert. |
| `Peer` | no | no | A message from Redis. `ProjectSyncTarget.Apply` sets it. |
| `Load` | no | no | A file or a snapshot. The program puts data in place, or takes a removed item apart. |

The rules:

1. `TransactionManager.Begin` starts a transaction. A transaction in a transaction joins the outer one. Only the outer one records and sends.
2. The messages go out when the outer transaction ends. One message goes out as it is. Two or more go out as one `MessageTransaction`.
3. `ControlMessenger.Hold` holds the messages. `Undo`, `Redo` and `RecordAsOneStep` of the manager hold them too.
4. A single value edit needs no transaction.
5. A drag and a toggle stroke use no transaction: they send while they run, and record one undo step at the end.
   `ValueSync` does it for a drag, `Main.BeginStrokeCapture` for a stroke.
6. A transaction has no `await`. It runs on the UI thread.
7. An error inside a transaction loses no change. The transaction records and sends what changed.
8. `IsMomentary` is a property of the value. `IsPeerGateClosed` is a state of the connection. Neither one is an origin.

A peer applies a `MessageTransaction` part by part, in order, with the origin `Peer`. A part that throws does not stop the parts after it.
`SnapshotCompactor` treats a `MessageTransaction` as structural when one of its parts is.

A new input that sets several values at once opens one transaction:

```csharp
// MIDI sets three values: one Ctrl+Z, one message
using (_transactions.Begin())
    foreach (var (value, number) in mapped) value.Value = number;
```

A knob that moves all the time uses the drag of the value (`IDraggable.BeginDrag`), as a slider does.

## Items, parts and IDs

A control is an item or a part.

- An item sits in a list and derives from `Item`: a layer, an entity, a filter, a modulator. Its ID is in the
  project file.
- A part is a property of another control and derives from `ControlBase`: a transform, a value, a list. Its ID is
  not in the file. It comes from the ID of the owner and the name of the property:

```
Layer 8f3c...                                saved
  Compositing        Of(Layer, "Compositing")        computed
    Opacity          Of(Compositing, "Opacity")      computed
```

`ItemIds` computes the IDs with `DerivedId.Of`, so the Studio and the engine have the same ones. The name is the name
of the C# property, not the name that the user types. The project has the one fixed ID, `ManagerIDs.Project`.
`ItemIds` also gives each list its owner, `CollectionManager.Owner`: the item that the list is a part of.
`TextureListProcessor` goes up from a texture, from list to owner, to find the compositions that show it. No item stores its
composition, so an item can be in several compositions.

`ModelMapper` saves and loads a control. It copies each property that the control and its model share by name. To add
a value, add one property to the control and one to the model:

```csharp
public GenericValue<float> Speed { get; set; }                          // Blur
public GenericValueModel<float> Speed { get; set; } = new(1.0f);        // BlurModel
```

- A control with a part under another name than its model implements `IHasParts`.
- A property with a new name gives its part a new ID. Add one to `SyncProtocol.Version`. An old project can break for
  now (see Project files). A property that a preset holds keeps its old key.
- `UniqueIdTests` fails when two parts have one ID. `TwoPeerTests` fails when a value does not reach the engine.
  `ModelNamesTests` fails when a property of a model has no control property with its name.

## Presets

A preset is a set of settings of one filter. The user picks it in the preset list
of the card. A pick changes the live filter in place: the engine keeps
the filter, so the output does not blink.

A filter loads a model in two ways. `TextureShaderBase` holds both, and `ModelMapper`
finds the values.

- `FromModel` loads every part of a new instance: the ID, the name, the
  modulators, the values and the textures.
- `ApplyFrom` changes the values of a live filter. Each change is an undo step that
  goes on the wire.

The rules of an apply:

- The filter keeps its IDs, its name, its visibility, its solo and its textures.
- The filter keeps its modulators and their assignments. The modulators of the preset
  are not applied.
- `ControlCloner.CloneForLive` gives the preset the modulator assignments of the
  live filter.
- `PresetRules.KeptByPreset` names the parts that an apply keeps. `ModelMapper.LoadPartsExcept` loads the others.
- `PresetApplier.ApplyPreset` puts the apply into one `TransactionManager.Begin()`, so
  one undo gives the filter back and one message goes out. The preset name is a value of
  the filter and goes last, after the values.
- `PresetComparer` leaves out the textures and the modulators, so they do not mark
  a preset as changed.

`ApplyPresetTests` and `TextureFilterApplyTests` keep these rules.

## Duplicates and shared textures

A texture can be in many lists: each list shows the same texture. The composition
renders a texture when one of its visible lists holds it (`TextureListProcessor`).

`PrefabManager.DuplicateItem` copies an item:

- A copy of a filter, an entity or a layer shares its textures with the original.
  `ControlCloner.CloneSharing` keeps the IDs of the textures, so
  `CollectionManager.CreateOrReuse` finds them again.
- A copy of a composition gets its own textures.
- A copy of a texture is a new texture. It shares the textures that its filters read.
- Everything else in the copy is new: the modulators, the modifiers and the filters.

`DuplicateItemTests` keeps these rules.

## Project files

The Studio saves a project as a `.cmix` file. The file stores the path of every asset relative to its own folder. A project and its assets move together to another machine when the folders between them stay the same. This example has a project and an asset:

    VJ\compositions\bar.cmix
    VJ\textures\foo.jpg

The file stores the asset as `..\textures\foo.jpg`.

An asset on another drive than the project file keeps its absolute path. A project file from an older version keeps its absolute paths until the next save.

The emergency save in the temp folder holds paths relative to that folder. Open it from there and the paths work. Copy the file to another folder before you open it and the paths break.

The start check reports "Not in sync" when you open a project on a machine other than the one that pushed the Redis snapshot, because the absolute paths differ. Click Push on that machine.

For now, a project file of an older version can break. A change of a model, a JSON key or a fixed ID needs no upgrade code for a project file. Say in one line what breaks. The presets of the user keep working: a renamed model or property that a preset holds (a filter, a source, a value in it) keeps its old name, as `.claude/CLAUDE.md` says in "Names in a preset file". The upgrade code that exists stays. The owner says when this rule changes.

A project file saved before version 1.0.0 stores the Gamma of a gradient, the Frequency and Contrast of a bubble noise and the Cell Count of a checker board as plain values. `ModulatableValueUpgradeJsonConverter` reads that shape into the modulatable shape when the file opens, and the next save writes the new shape. Remove the class, its line in `ProjectSerializer.Options`, its test class and this note when no project file from before that version needs to open.

## Views and folders

One subject has one word: CMiX.Core gives it, else CMiX.UI, else the Studio. The code of a subject is in `<Subject>`,
its controls are in `Views/<Subject>`. `FolderWordsTests` keeps it so.

`ViewModelToViewTemplate` finds the view of a Core class by name. The view has the type
name of the class, for example `Blur` for the class `Blur`. It looks only at the
controls in the namespace `CMiX.Studio.Avalonia.Views`. Two views with the same name
make the locator throw.

The view of a Core class has the namespace `CMiX.Studio.Avalonia.Views`, whatever the
folder. A view can move to another folder without a change to its namespace or its
`x:Class`. The view of a Core class is in the folder that the class has in CMiX.Core. `ViewFolderTests` keeps it so.
Every other type has the namespace of its folder, so the locator does not see it. `FolderTests` keeps it so.
The folders of `Views` are:

- `Views/Modulation`: the settings of an item with its modulators (`PanelModulatable`), the card of a modifier and the Redis addresses.
  `Modulators` holds the modulator views (`LFOModulator`, ...) and four parts that only they use (`PanelBeat`,
  `PanelTiming`, `EditorFloatRange`, `SelectorRedisAddress`). `Modifiers` holds the modifier views, in the subfolders `Camera`, `Color`,
  `Compositing`, `Layer`, `Text` and `Transform`. `Editors` holds the modulatable value editors (`DragValueModulatable`, ...).
  `Assignment` holds the button that assigns a modulator (`ButtonModulatorAssign`). The controls of `Editors`,
  `Assignment` and `Modulators` that are not views keep the one namespace `CMiX.Studio.Avalonia.Views.Modulation`.
- `Views/Entities`: the views of a text and of a fullscreen quad, and the panel of an entity (`PanelEntity`).
- `Views/Compositing`: the views of a composition and of a layer, with their list, cards, settings and tabs (`TabLayerCamera`).
- `Views/Rendering`: the views of the ambient occlusion and the local reflection, and the output mappings. `Cameras` and `Lights` hold the views of a camera and of a light.
- `Views/Materials`: the views of a material. `Views/Transformation`: the views of a transform.
- `Views/Texturing`: the texture views. The subfolders `Filters` and `Sources` hold the filter and the source views.
- `Views/Assets`: the view of the asset manager. `Mesh` holds the views of a mesh and of a 3D text (`SettingsMeshBox`).
- `Views/Colors`: the ramp editor. `Views/Text`: the toggles of the text style. `Views/Presets`: the preset list.
- `Views/Tempo`: the tempo panel, the clock states, the easing and the quantize.
- `Views/Prefabs`: the lists of prefabs and of the repository, for example `ListPrefabSlot` and `SelectorPrefab`.
- `Views/Tree`: the view `PanelProjectTree` and its parts. See "The project tree" below.
- `Views/Shell`: the views of the parts that run the application:
  - `Views/Shell/Networking`: the panels, the settings and the converters of the sync.
  - `Views/Shell/Areas`: the side panel `PanelSide`, the inspector `PanelInspector`, the main tabs `PanelMainTabs` and their tabs.
  - `Views/Shell/Menus`: the main menu, the Add panels, the entry menu `ContextMenuPrefab` and its table of entries `EntryMenuActions`.
  - `Views/Shell/Keyboard`: the keys and the focus between the panels.
  - `Views/Shell/Dialogs`: the dialog window, its owner and its view locator.
  - `Views/Shell/Windows`: the main window, the toolbar window and the window dock.
  - `Views/Shell/Settings`: the settings of the shortcuts.
  - `Views/Shell/Logs`: the log of the session.

The generic controls are in CMiX.UI.

The names of the views and the controls follow the order rule in `.claude/CLAUDE.md`, section Names: the kind first, then the thing.

The `DataContext` of a value editor is the value it edits. On pointer down the editor hands it to `ValueDragSource.BeginDrag`, and the handler maps it to `IDraggable.BeginDrag`.
The test `EditorDataContextTests` pins this rule. The one exception is the `BPM` editor of `PanelTempo`.

The other folders of CMiX.Studio.Avalonia are below. The rules for a new type
are in `.claude/CLAUDE.md`, section Folders and names of the Studio.

- `Shell`: the parts that run the application. A subject of a show is at the first level of the Studio. A part that runs the application is in `Shell`. `FolderWordsTests` pins the first level. `Shell` holds:
  - `Shell/Logs`: what the Studio tells the user: `Log` keeps the latest entry for the footer and the log of the session (`All`, 100 entries), and it has `Info`, `Warning`, `Error` and `ErrorOfAction`.
  - `Shell/Prompts`: what the Studio asks the user: the save prompt `UnsavedChangesPrompt`.
  - `Shell/Settings`: the files of the user: `studio-settings.json` and, in `Shortcuts`, the shortcut file. `Theme` reads `theme.json`.
  - `Shell/Persistence`: the running project: load, save, unsaved changes, the emergency save.
  - `Shell/Networking`: the settings of the sync panel (`SyncSetup`).
  - `Shell/FileDrop`: the files that the user drops from disk: the rules of the tree (`TreeFileDropRules`) and the drop behaviors. The rules of a path (`PathDropRules`) are in `CMiX.Core/Assets`.
  - `Shell/Areas`: what each area of the main window can show (`PanelChoice`).
  - `Shell/Windows`: what the main window and the main menu bind (`Main`, `MainMenu`).
  - `Shell/Editing`: the types that join an edit of a CMiX.UI control to Core: the undo scope of a stroke (`StrokeUndoScope`), the ramp sync (`RampEditSync`), the value drag of an editor (`ValueDragOfEditor`).
  - `Shell/Themes`: `Generic.axaml`, the shared styles in `Styles`, the icons in `StudioIcons` and the converters in `Converters.axaml`.
    The control theme of a Studio control is next to its class, for example `Views/Assets/Mesh/FrameMeshShape.axaml`.
  - `Shell/DependencyInjection`: `AddCMiXStudio`, the one registration of the Studio graph that the app and the tests call.
- `Prefabs`: the edits of a list (`ListEdit`) and the reorder of a manager (`ManagerReorder`, made by `PrefabManagerToReorderTargetConverter`).
- `Presets`: the preset files of the user (`PresetFiles`), the presets of each shader type (`PresetRepository`) and the preset of one filter or shader source (`ShaderPreset`).
- `Views`: the controls and the code that reads the visual tree.
  `EnumValuesExtension` lists the values of an enum for a list (`{Views:EnumValues {x:Type P:T}}`).
  A list with its own order is a static class next to its view, as `Text3DAlignments`.
  A behavior is next to the views it serves, for example `ModulatorHoverBehavior` in `Views/Modulation`.
- `Tempo`: the master beat of the Studio: the clock sources, the tempo strip and the beat animation
  (`BeatAnimations`, `AnimatedDouble` and the beat converter).
- `Tree`: the hub, the rules, the layout math and the drag snapshots of the project tree. `Tree/Badges` holds the badges of the entries.

## The UI library

`CMiX.UI` holds what needs no Core class: the value editors, the color picker,
the text inputs, the panels, the popups, the menus, the drag code,
the converters and the theme. It does not reference `CMiX.Core` or the Studio.
`LibraryBoundaryTests` in CMiX.UI.Tests fails when it does.

A type belongs in the library when it uses no Core type and has no domain name. A
control binds to its data by property name only, for example `Value`, `Caption`
and `ResetCommand`.

An application uses the library in two steps:

1. Add `<ui:CMiXTheme />` to `Application.Styles`, after the base theme. The theme
   holds the tokens (colors, sizes, brushes, converters) and all the styles.
2. In AXAML, declare `xmlns:ui="https://github.com/cloneproduction/CMiX.UI"`. This
   one name maps all the namespaces of the library.

The folders and namespaces follow each other. Each folder has the name of one job. The top folders are
`Controls`, `Panels`, `Popups`, `Menus`, `Modes`, `Drag`, `Wheel`, `Search`, `KeyHints`, `Entries`, `FileDrop`,
`Scroll`, `Converters`, `Values`, `ColorMath`, `Positioning`, `Areas`, `Themes` and `VisualTree`. An attached property or a behavior is in
the folder of the types it serves, for example `PopupClose` in `Popups/Input`. `Popups` has three folders.
`Popups/Placement` holds where a popup opens: the anchor, the place and the rule (`PopupAnchoring`, `PopupPlacement`).
`Popups/Frames` holds what a popup looks like: the frame, the card, the tip and the title (`PopupFrame`, `TipContent`).
`Popups/Input` holds what a press does: open, close, move and pick (`OutsideClick`, `PointerAwayCloser`, `PopupPressDrag`).
`Drag` holds `ListBoxReorder`, `DragHandle` and `CursorWin32`, the one place that calls user32.
`Themes` holds `Tokens` (the colors, the sizes, the brushes and the typography), `Styles`, `ControlThemes` (with
`Menu` and `Popups`) and `Templates` (the shared data templates and items panels).

`Controls` has one folder for each type of data that an editor changes. The names
come from the value editors of vvvv:

| Folder | The data | In it |
|---|---|---|
| `Number` | one number | `DragValue`, `SliderCMiX`, `NumericInput`, `DragValueInteger`, `RangeValue` |
| `Vectors` | several numbers | `EditorVector2`, `EditorVector3`, `EditorInteger2`, `SelectorAxis3` |
| `Toggles` | on or off; `ToggleButtonPopup` is a `ToggleButton` that owns its dropdown | `ToggleButtonCaptioned`, `ToggleButtonCMiX`, `ToggleButtonPopup`, `CheckMark` |
| `Buttons` | a press | `ButtonCaptioned`, `ButtonIcon`, `ButtonMomentary`, `ButtonSurface` |
| `Choices` | one item of a fixed list | `ComboBoxCaptioned`, `ComboBoxCMiX`, `ComboBoxSearch`, `ListBoxCaptioned` |
| `Texts` | text or an address | `TextBoxEditable`, `TextBoxIP`, `IpAddressOnly`, `SelectOnFocus`, `TextBlockTrimmed` |
| `Paths` | a file or a folder | `ComboBoxPath` |
| `ColorPicker` | a color | `SelectorColor`, `ColorPickerFull`, `ColorPickerWheel`, `ColorPickerSliders` |
| `ColorRamp` | the stops of a gradient | `EditorRamp`, `RampEdit`, `RampStop` |
| `Collection` | a list of items | `Card`, `ListCard`, `EntryIcon`, `ListBoxCMiX`, `ListBoxRepository`, `ListBoxEditable` |
| `Pickers` | one item of a long list, with a search | `ListPicker`, `ListPickerSearch`, `ListGroupedSearch` |
| `Parts` | nothing: what every editor is made of | `AppIcon`, `Chevron`, `ContentCaptioned`, `ContentControlSlots`, `ContentIconName`, `ICaptioned`, `SelectorCaptioned`, `UserControlCaptioned` |

### Attached properties and behaviors

- An attached property carries a value or a switch. It is a static class with a `Changed` handler.
- An attached property holds no object of its own. When it needs one, it installs a behavior.
- A `Behavior<T>` is an object with a lifetime (`OnAttached`, `OnDetached`). It has state for each instance and its own events.
- A view declares a behavior in `Interaction.Behaviors`. A style or a control theme sets it with a `BehaviorCollectionTemplate`.
- An attached property, a behavior and a converter go into the folder of their job, next to the
  types they serve. In CMiX.UI and in CMiX.Studio.Avalonia there is no `AttachedProperties` or `Behaviors` folder. A converter
  that serves the views of many folders stays in `Converters`.
- Popup logic with no XAML face is in `CMiX.UI/Popups`: `Popups/Placement`, `Popups/Frames` and `Popups/Input`.
- An attached property that serves one control family stays with that family, as `IpAddressOnly` in `Controls/Texts`.
- A state that a control is in reaches a style through a pseudo class. The owner that knows the state sets it.
- When the owner is outside the control, it sets the pseudo class through `IPseudoClasses`.
- A variant that XAML chooses is a class.
- A class with no user is removed. A state property with no reader is not registered.
- Static state follows the rule in `.claude/CLAUDE.md`, section Code patterns. `OutsideClick` has static state because an Avalonia class handler is static.

The project tree view, `PanelProjectTree`, is made of behaviors in `CMiX.Studio.Avalonia/Views/Tree/Input`. The view declares them in
`Interaction.Behaviors`, in the order that they watch the tree, and builds one `TreeContext`: its named controls, its lifetime, its
state and its Add panel. Each behavior derives from `TreeBehavior`. It watches the `ProjectTree` of the DataContext while the view is
in the visual tree (`OnWatch`, `OnUnwatch`), and finds a peer with `Part<T>()` when an event comes.

### Heights of lists and drop downs

A list or a drop down shows a whole number of entries, so no entry is cut at the bottom, and the wheel moves it
by one entry. The height of an entry is the token `ControlHeightMD`. No file holds a height as a number. The
sizes come from the tokens in `Themes/Tokens/Geometry.axaml`:

- `ListBoxCMiX`: `MinItemCount` entries (the token `ListVisibleItems`), the spaces of `ListSpacing` between them, plus the top and the bottom of
  `ListScrollMargin`. The user can drag the strip under the list to make it taller. The height then goes by
  whole entries, and it never goes below `MinItemCount` entries. There is no largest height.
- `ListBoxEditable`: `MinItemCount` entries, or `ListEditableVisibleItems` entries when it is 0, the spaces of `ListSpacing` between them, and
  `ListEditablePadding` around them. The list has no scroll viewer, so it grows with its items.
- `ComboBox`: `ComboBoxVisibleItems` entries.

The attached property `ScrollStep` does the work for a `ScrollViewer`: `ItemHeight` is the height of an entry, `ItemSpacing` is the space between two entries and
`VisibleItemCount` is the number of entries. The wheel goes on to the panel around the list when the list is at
its start or end. To change how many entries a list shows, change its token. A new list takes its numbers from
the tokens too.

### The scale of sizes

All the sizes of the UI come from one scale in `Themes/Tokens/Geometry.axaml`. No AXAML file holds a size as
a number: the test `SizeLiteralTests` fails for a new `Height`, `MinHeight`, `MaxHeight`, `Width`, `MinWidth`, `MaxWidth`,
`Indentation`, `Opacity` or `StrokeThickness` that is a number. In every AXAML file, it also fails for a `Margin`, a `Padding`,
a `Spacing` or a `BorderThickness` that is a number.
It has a list of exceptions (`Allowed`), each with its reason, and the size of a `Window` is not checked.

XAML cannot add two tokens, so the tokens that follow `ControlHeightMD` are numbers, and `ScaleTokensTests` keeps
them in step with it:

| Token | Value |
|---|---|
| `IconSize` | `ControlHeightMD` minus 8. `ControlHeightXS` is an alias of it |
| `TextAreaHeight2` and `TextAreaHeight4` | 2 and 4 times (`ControlHeightMD` minus 2) |
| `FontSizeMD` | about half of `ControlHeightMD` |

To make the UI bigger or smaller, change `ControlHeightMD` and move the other tokens of the table by the same
amount. The test tells you which one is not in step. Even numbers keep the text and the icons on whole pixels.
The text size comes from `FontSizeMD`, which the style in `Styles/TopLevel.axaml` gives to every window and popup.
The font sizes are in `Themes/Tokens/Typography.axaml`. The opacities are in `Themes/Tokens/Opacity.axaml`.
The small parts that are not controls (`IndicatorSize`, `SplitterSize`, `ScrollBarSize` and the like) are separate
tokens and do not move with the scale.

### The content panel of a box

Every box of `ControlHeightMD` lays out its parts in one `DockPanelContent` (`Panels/DockPanelContent.cs`, its style in
`Styles/DockPanelContent.axaml`): a tree entry, a menu entry, a picker, a tab, a section header, a text field, a
DragValue and a slider.

- The box pads the panel with `PaddingContent` (4 at the start and at the end). The panel puts `SpacingContent` (4)
  between two parts. A part has no margin and no padding of its own.
- A part is an icon (`AppIcon` at `IconSize`, 16), the chevron (`Chevron`, also an icon of `IconSize`) or a text.
  A text part has `PaddingText` (1,0,1,2): 1 free at the sides, and the bottom 2 lifts the text 1 up.
- The style of the panel gives `PaddingText` to a `TextBlock` in the panel and to the `TextBlock` that a presenter in
  the panel makes. The style does not reach a presenter whose logical parent is the control. That presenter takes the
  shared templates of `Templates/DataTemplateText.axaml`.
- A framed box (an outline of 1) pads `PaddingContent` from its outer edge. The outline is inside the padding.
- A text at the start or at the end of a box, with no icon between it and the edge, starts its first glyph 8 from the
  outer edge: `PaddingContent` plus `SpacingContent`. The panel adds this inset, so no view and no token sets it.
  A text after an icon starts 25 from the edge.
- A part that hides with `IsVisible` takes its gap with it. A part that must not move the others turns transparent
  (`Opacity` 0).
- An icon button inside a field (the - and the + of a DragValue) has the theme
  `ButtonIconInField`: a box of `ControlHeightMD` with the margin `MarginHitArea` (minus `SpacingContent`). It takes
  `IconSize` of layout and keeps a hit area of 24.
- At a display scale of 175%, the `Padding` of a `TextBlock` rounds to other pixels than the `Padding` of a `Border`.
  A text that must stay on the pixel of another text (the shown text and the edit text of a name, a DragValue or a
  slider) is a `TextBlock` in a `Border` with `PaddingText`.
- `DockPanelContentTests` pins the layout. `TextInsetPixelTests` and `IconInsetPixelTests` measure the ink.

### Panels of a list

The panels in `Collection` get their data only through their own properties. They never
read the DataContext, so they know no Core class. The application sets the properties in its
own XAML, for example `Title="{Binding Name.Value}"`. The test
`CollectionPanelContractTests` fails when a binding in these files reads the DataContext.

- `Card` is an item of a list: a `Title`, a body, a toggle (`IsChecked`) and a close
  button. The header has no drag handle. A press on it follows `EntryPressRules`
  (`CMiX.UI/Entries`), the same table as an entry of the tree (`EntryTree`, through `TreeEntryPressRule`):
  a press has an `EntryPart` and the table says what it does. One difference: a click anywhere on the header
  of a `Card` opens and closes it, as a panel header in Blender.

  | Part | Click | Double click | Drag past the threshold |
  |---|---|---|---|
  | `Disclosure` | opens and closes | nothing more | nothing |
  | `KindIcon` | nothing | opens and closes | nothing |
  | `Name` | selects | renames | moves the item |
  | `Empty` (after the name or the badges) | selects | opens and closes | moves the item |
  | `Toggle` (eye, mask, close) | its action | | nothing |

  `ListCard` is a list of them with an add button. It has a `SelectedItem`, as a `ListBox`.
  The application binds it to the manager (`SelectedItem="{Binding SelectedItem, Mode=TwoWay}"`).
  A click on a header raises `Card.HeaderClicked`, the list sets `SelectedItem`, and the
  list sets `Card.IsSelected` of each card (the pseudo class `:selected`). This works when the
  `Card` is the root of the `ItemTemplate`.
- `ExpanderIndented` is a group with a header. The header is an entry of `ControlHeightMD` that draws
  `EntryContent`, as an entry of the tree and the header of `Card` do: the `Chevron` in the disclosure cell,
  the name (`Header`, a string), the `Suffix` after the name and the `Toggles` at the right end. `Suffix` and
  `Toggles` are logical children of the section, so they take its DataContext. The control
  knows no kind. In the Studio, `SectionBadges.Items` and `SectionBadges.Category` put the badges of the tree
  (`BadgesKindCount`) into the `Suffix`: a closed section shows the icon of the kind with the number of items.
  Each section keeps its own `BadgesState` and lets go of the items when it leaves the visual tree.
  `SectionBadges.CountsModulated` adds the Modulator badge with the number of modulated values. A section counts the
  editors in its body, nested sections included. A `Card` counts the values of its item (`IModulatable.Modulators.Bindables`)
  and shows the badges in its own `Suffix`. The style `Shell/Themes/Styles/SectionBadges.axaml` of the Studio sets
  `CountsModulated` on every `ExpanderIndented` and every `Card`. A host with no modulated value shows no badge, and its
  name and its toggles stay in place. A section scans its body again only when an editor loads or leaves, or when a DataContext changes,
  once per pass of the dispatcher.
- The body of a card or a section is a `PanelSectionBody`. A section in a body reaches the edges of the body.
  Its rows are inset once, by its own body. A card of a list in a body stays inset as a row.
  A section in a body has square corners at every depth, open or closed: `ExpanderIndented` gets the pseudo class
  `:bleeds` when a `PanelSectionBody` is above it, with or without padding, and its header and its content take
  `ControlPosition.None`. The filter alone in `PanelInspector` and the Mask of `SectionEntityTexture` are square too.
  A section with no body above (the root of a panel, Preferences, the Gallery) keeps `CornerRadiusAll`.
  A body with no side padding gives no inset: the sections inside it take the inset of the body above.
  A view never pads its own root: the body around it gives the inset. The detail of `ListBoxRepository` and
  each group of `PanelInspector` is a `PanelSectionBody`.
- `StackPanelSections` sets the gap between its children: two sections next to each other are `SpacingItem` apart,
  as two entries of the tree. A row and a section are `SpacingMD` apart. A hidden child takes no gap.
  A presenter or a nested `StackPanelSections` that shows a section at its edge counts as that section: the last section
  of a filter and the Blend of `PanelFilter` are `SpacingItem` apart.
  A stack that holds sections and rows is a `StackPanelSections`.
- The background of a section comes from `PanelSectionBody.Depth`, the number of bodies above it
  (`ExpanderIndentedDepth.axaml`). Depth 0 is `SurfacePanelBrush`, depth 1 is `SurfaceCardBrush`, depth 2 and more is
  `SurfaceRaisedBrush`. A body with `StartsSurface` starts the depth again at 1: the body of a `Card` and the body around
  a filter in `PanelInspector`. A view sets a `Background` on a section only when the section has another color on purpose.
- `Chevron` is the disclosure triangle of a card, a group or a menu. It draws the icon `Disclosure`, a path
  icon of `Icons.Geometries`, with `AppIcon` at `IconSize`, and it turns when `IsOpen` changes. It is a part of the
  content panel of its box, as every icon.
  `EntryIcon` is an entry with an icon, a name and a toggle. `ListBoxRepository` is a list
  with a delete button, an add area and the detail of the selected item.
- A variant of a panel is a theme, not a switch. The default theme of `Card` has a
  body that collapses, an eye and a close button. An application writes
  its own theme from the library parts (`ToggleButtonIcon`, `ToggleButtonVisibility`,
  `ButtonIcon`) and sets it with `Theme=`. A theme that does not
  use a property just leaves it out.
- The list is reordered only when the application sets `ListBoxReorder.Target` on it.
- `ListBoxEditable` is a list of items of one type, with a column of buttons on its right: add and
  remove, then move up and move down. The application sets the
  `ItemTemplate`, so an item can be a `DragValue`, a `SelectorColor` or any other editor. A button
  shows only when its command (`AddCommand`, `RemoveCommand`, `MoveUpCommand`, `MoveDownCommand`)
  is set. `AddCommandParameter` is the parameter of the add command, and the other commands get the
  selected item. When `ReorderTarget` is set, each entry has a drag handle. The `PanelRedisAddresses`
  view uses it for its list of addresses.
- A control that shows content of the application, such as `AddContent`, is a composed
  `UserControl` and not a templated control. A templated control takes over the template
  parent of the content that it shows in its template. Then a `TemplateBinding` inside that
  content, such as the owner type of the add panel of an entity, reads from the wrong
  control and finds nothing. `SectionEntityModifiersTests` keeps this case.
- A Studio control tells the library control which properties of the Core class to use.
  `ListCardModifier` is a `ListCard` of `Card` entries. `ListRepository` is a
  `ListBoxRepository` with the icon templates of the prefabs. `ModulatorHoverBehavior` tells
  a modulator that the pointer is over its panel, because the library panel knows no
  modulator.

Use `TextBlockTrimmed` instead of `TextBlock` for a name that can be long, such as the name
of a file, a folder or a prefab. The text stays on one line and ends with "..." when it does
not fit. The full text shows on hover, but only while the text is cut. `ToolTipText` replaces
the hover text, for example with the whole path of a file.

To place a new control, ask "what data does it change?". A curve editor changes a
curve, so it gets a new folder `Curve`, even when the first use is a color adjustment.
The folder follows the data, not the screen. The screen is a view in the Studio.

A folder name is also a namespace, so it must not hide a .NET or Avalonia type that
the code in `CMiX.UI.Controls` uses by its simple name. That is why the folder for
colors is `ColorPicker`, not `Color`: the code uses the Avalonia type `Color`. For the
same reason the folders of the value kinds have plural names: `Paths`, `Texts`, `Choices`,
`Toggles` and `Vectors` hide no System type such as `String`, `Boolean`, `Enum` or `Path`.
There is no folder `TextBox`: it would hide the Avalonia `TextBox`.

### Names of the controls

The name of a control starts with the standard control or the thing it is, and ends
with what makes it different: `StackPanelPositioned`, `ExpanderIndented`,
`ComboBoxCaptioned`. All the variants of a control then sit together in a list and
in the autocomplete. The Color, Popup and Drag families work the same way.

- The ending `CMiX` marks the default CMiX version of a standard control:
  `SliderCMiX`, `ListBoxCMiX`, `ToggleButtonCMiX`. It derives from the
  standard control and keeps its API. A variant with a special purpose gets its own
  word instead, as `ExpanderIndented` does. A later variant never needs a rename.
- A control with no standard equivalent has its own name: `DragValue`, `RangeValue`,
  `EditorVector2`, `SelectorColor`.
- The dimension is a digit: `EditorVector3`, `EditorInteger2`, `SelectorAxis3`. Never 2D, 3D, XY
  or XYZ.
- The kind stays at the end for converters (`...Converter`) and for a real
  `Behavior<T>` (`...Behavior`). An attached
  feature has a plain name: `IpAddressOnly`, `SelectOnFocus`, `DragHandle`, `ScrollStep`.
  Its on/off switch is `IsEnabled`.
- The word `Captioned` is at the end of a name only when the control is the standard
  control with a caption added. `ButtonCaptioned` is a `Button` and
  `ToggleButtonCaptioned` is a `ToggleButtonCMiX`, so both keep the whole API of the
  standard control. `ComboBoxCaptioned` is a `UserControl` with a `ComboBox` inside, on
  purpose. It keeps its own `SelectedItem` and sends only real picks to the bound value.
  A plain `ComboBox` loses a selection that comes before its items, and it sends an
  empty selection to the bound value while its items are replaced.
  `ComboBoxCaptionedSelectionTests` keeps this protection.
- `UserControlCaptioned` is the base of the other controls that have a `Caption`.
- The word `Value` ends the names of the editors of one value: `DragValue`,
  `RangeValue`. No standard control is called
  `Value`, so there is nothing to put first. These names stay as they are.
  `DragValueInteger` derives from `DragValue`, so its name starts with that kind.
- In the Studio, the ending `Modulatable` marks a control that takes modulators. An
  editor has a modulator button: `DragValueModulatable`, `SliderModulatable`,
  `Vector2Modulatable`. Their base is `UserControlModulatable`. The button is
  `ButtonModulatorAssign`. A panel has a list of modulators: `PanelModulatable` is the
  base of the modifier views.
- `CMiXTheme` is the one name that keeps the brand in front, like `FluentTheme` in
  Avalonia.

`ComboBoxPath` chooses a file or a folder: a list of known items, a Browse button and a
drop of files from the file explorer. It only finds the path and raises `PathChosen`
and `PathsDropped`. It does not know what the path becomes. The Studio has
`ComboBoxAssetPath`, which turns the path into an asset of its repository. The drop
is done by `FileDropBehavior`, which any control can use. `TextureDropBehavior` of the
Studio is built on it.

### Names of the styles

A style (a `ControlTheme` with an `x:Key`) is named like a control: the control it
styles first, then what makes it different. `ButtonRounded`, `ToggleButtonInlineLeft`,
`ToggleButtonExpanderIndented`.

- No `Style` ending. The key is already a style.
- The default CMiX theme of a standard control has the type as its key: `x:Key="{x:Type ListBoxItem}"`.
  A control of that type names no theme and takes it. A theme based on it is `BasedOn="{StaticResource {x:Type ListBoxItem}}"`.
- A part of a control starts with the type of the part, then the control: `ToggleButtonExpanderItem`, `ThumbSliderBrightness`.
- A style keeps no Studio word. The Studio concepts (layer, modifier, prefab) stay in
  the Studio styles.
- `ResourceReferenceTests` fails when an AXAML file names a resource key that nothing
  defines.

### The colors of the states

A control has a color for each state, and the colors come from the role brushes in `Themes/Tokens/Brushes.axaml`.
`ThemeBrushes.Derive` writes the hover and pressed brush of every role from `HoverRules` when the theme loads.
No theme writes a grey for a state. To change a grey for the whole application, change the role.

| Kind | Controls | Idle | Under the pointer | Pressed | On |
|---|---|---|---|---|---|
| Surface | button, toggle, combo box, drag value, slider, scroll bar, radio button | `SurfaceRaisedBrush` | `SurfaceRaisedHoverBrush` | `SurfaceRaisedPressedBrush` | `AccentMutedBrush`, under the pointer too |
| Entry | list item, combo item, menu item, composable item | transparent | `EntryHoverBrush` | none | selected: `AccentMutedBrush`, under the pointer too |
| Icon only | eye, power, update, mask, tabs of icons | opacity 0.6 | opacity 1 | none | opacity 1 |
| Entry of the tree | entry of `PanelProjectTree` | `EntryRestBandBrush`, a band from the indent | `EntryHoverBrush`, a 3 px left mark in the kind color at 45 % | none | selected: `EntrySelectedBrush`, a 3 px left mark in the full kind color, a white name |

Every entry of CMiX shares one look, from the `Entry...` tokens: `EntryRestBand`, `EntryHover`, `EntrySelected` and `EntrySelectedHover` are white bands with alpha. `ControlHeightMD` is the one entry height and `IconSize` is the one icon size. The chevron, the icon and the name are parts of the content panel of the entry (`DockPanelContent`), `SpacingContent` apart. The icon buttons at the end of an entry are `SpacingIcons` apart (`StackPanelIcons`). The tree entries, the list entries (the theme of the type `ListBoxItem`, based on `Entry`), the menu entries, the headers of `ExpanderIndented` and the headers of `Card` use them.

The entry of the tree has three more states. Selected: the selected surface and a 3 px left border in the kind color (`RowLeftBorderWidth`). Cursor: a white frame of 1 px. Inspected: the kind color at 18 % as the surface, 25 % under the pointer (`CategoryPalette.ListTreeEntryInspectedStrength`). Its text is `TextQuietBrush` at rest, `ForegroundBrush` under the pointer, `ActiveForegroundBrush` when selected and `TextMutedBrush` when hidden or dimmed. The colors of a drag and of the cursor come from the `ListTree...` tokens, and the color of its left mark comes from the kind of the entry (`CategoryPalette`). A card shows the hover and the selected surface on its whole area. A selected entry shows the cursor frame too. During a drag, an entry that can not take the drop has a fixed grey for its text and its icon, never an opacity.

A new control takes its colors from these tokens, in the same three steps. The project `CMiX.UI.Gallery` shows every
control in every state, and its four lists of greys change the tokens while it runs.

### The theme file

The Studio reads `theme.json` from the directory of its executable, next to `studio-settings.json`. The shape is
`ThemeSettings` and the reader is `ThemeSettingsFile`, both in `CMiX.Studio.Avalonia/Shell/Settings/Theme`. Each value is a color as
Avalonia parses it, `#RRGGBB` or `#AARRGGBB`. Each key is one role of `Themes/Tokens/Colors.axaml`:

```json
{
  "Surface": { "Window": "#161616", "Side": "#1E1E1E", "Panel": "#1E1E1E", "Card": "#282828", "Toolbar": "#282828", "Raised": "#303030", "Input": "#1D1D1D", "Popup": "#181818", "SubBand": "#18000000", "On": "#555555", "Open": "#555555", "Selected": "#1FFFFFFF" },
  "Outline": { "Widget": "#3D3D3D", "Input": "#353535", "Popup": "#3A3A3A", "Tooltip": "#242424", "Panel": "#11FFFFFF", "Separator": "#414141" },
  "Text": { "Normal": "#E6E6E6", "Quiet": "#CCCCCC", "Muted": "#989898", "On": "#FFFFFF" },
  "Accent": { "On": "#5680C2", "Muted": "#4D6490" },
  "Slider": { "Fill": "#555555" }
}
```

`Text.Normal` is the role `Text`, `Accent.On` is `Accent`. Every other key is the object name and the key name, for example
`Surface.Card` is `SurfaceCard`. At startup `App` calls `ThemeColors.Apply` with the roles of the file. It writes the Color and
the Brush of each role into `Application.Resources`, which shadows the theme. A key that the file does not name keeps the
value of the theme. The hover and pressed keys of a changed role follow by `HoverRules`. A value that is not a color is
skipped. A missing file changes nothing.

### The roles of the theme

A role is a token that has the name of what a value is for, not of the value. A style and a view read a role. They never
read a primitive, such as `#FF414144`. Two roles can have the same value: `SurfaceOn` and `SurfaceOpen` are both
`#555555`. A theme can make them different. CMiX uses roles, as Material 3 does, with the values of Blender Dark Pro.

A role is **Family + Place + State**, in this order. Each word comes from a closed list below.

- The family says what the value paints: a fill, a line, a text, an icon.
- The place says where: a card, an entry, a popup. A role that is the same in every place has no place: `Text`.
- The state says when: on, hover, selected. A role at rest has no state: `SurfaceCard`.
- A brush has the name of its color and the suffix `Brush`: `SurfaceCard` and `SurfaceCardBrush`.
- A new word goes into a list first, with one line that says what it means. A word means one thing in every family.

```
Surface  Card            the fill of a card at rest
Surface  Entry   Hover   the fill of an entry under the pointer
Outline  Popup           the line around a popup
Icon     Category Muted  the icon of a category in a muted entry
```

| Family | What it paints |
|---|---|
| `Surface` | A fill: the background of an area, a control or an entry. |
| `Outline` | A line: the border of a control, an area, or the line between two areas. |
| `Text` | The foreground of a text. |
| `Icon` | The foreground of an icon. |
| `Accent` | The one hue of the UI: the drop line, a checked check box. |
| `Status` | The color of a status: good, needs attention, bad. |
| `Category` | The hue of a kind of item of the project, one for each `TreeCategory`. |

`Category` is a palette, not a role with places: `CategoryTexture`, `CategoryFilter`, `CategoryComposable0` to `5`.

| Place | What it is |
|---|---|
| `Window` | The back of the main window, behind the panels. |
| `Side` | A side panel and the project tree. |
| `Panel` | An area of the window that holds other controls. |
| `Card` | One item of a list on its own surface: a layer, a modulator, a filter. |
| `Entry` | One horizontal line of a list, a tree or a menu. |
| `Control` | A button, a toggle, a drop down, a slider. Blender says widget. |
| `Input` | A text box and a number field. |
| `Section` | The body of an expander and the fill of a list inside a panel. Blender says panel_sub_back. |
| `Fill` | The filled part of a control: the fill of a slider, the accent as the fill of a checked box. |
| `Hint` | A text that helps and is not content: a shortcut, a key hint, a menu title, the empty line of a list. |
| `Toolbar` | A strip of controls or hints at the edge of a panel: the toolbar of the tree, the key hint strip. Blender says header. |
| `Popup` | A menu, a flyout, a drop down list, the Add panel. |
| `Tooltip` | The card of a tooltip. |
| `Separator` | The line between two areas. |
| `Category` | The icon of a category (icon roles). |
| `Label` | An icon next to a text: a tab, a menu entry, a section. |
| `Button` | The icon of an icon button. |

The states have the names of the pseudo classes of Avalonia, in the words of CMiX.

| State | Pseudo class | What it is |
|---|---|---|
| (none) | | At rest. |
| `Hover` | `:pointerover` | Under the pointer. |
| `Pressed` | `:pressed` | Held down. |
| `On` | `:checked` | A toggle, a checked button or a selected joined choice. |
| `Open` | `:open` | An open drop down or an open menu title. |
| `Selected` | `:selected` | A selected entry. |
| `SelectedHover` | `:selected:pointerover` | A selected entry under the pointer. |
| `Dragged` | | An entry that the user drags. |
| `Muted` | `:muted` | An item that the user hid or turned off. Its icon and its text go grey. |
| `Disabled` | `:disabled` | A control that does not take input. |

- A role has no word for a strength, such as Quiet, Raised, Secondary or Faint. `Muted` is only a state. A weaker or a
  stronger step is a place or a state: `TextEntry` in place of `TextQuiet`, `SurfaceControl` in place of `SurfaceRaised`,
  `TextHint` in place of `TextMuted`.
- The word is `Control`, the word of CMiX, not `Widget`.
- The size tokens follow the same grammar, with no state: `PaddingContent`, `PaddingSection`, `SpacingItem`, `SpacingIcons`.
- The four icon roles (Label, Button, Category, Status) are the places of the family `Icon`. Only Category has a color
  token of its own. Label and Button take the Foreground of their parent.

A rename of a role follows these rules:

- A role name is a key of `theme.json` (`ThemeSettings`): the family is the section, the place and the state are the key.
  A rename keeps the old key as a fallback, so that a saved theme keeps loading.
- A rename changes the UI kit: run `docs/ui-kit/tools/Update-Tokens.ps1` again.
- One family is one step and one commit. The tests that name a token get the new name.

These names do not follow the grammar yet. The new names are a proposal: no rename before the owner says go.

| Name | Proposal |
|---|---|
| `SurfaceRaised` | `SurfaceControl`: the fill of a button, a combo box, a radio |
| `SurfaceOn` | `SurfaceControlOn` |
| `SurfaceOpen` | `SurfaceControlOpen` |
| `SurfaceSelected` | `SurfaceEntrySelected` |
| `SurfaceSubBand` | `SurfaceSection` |
| `EntryRestBand` | `SurfaceEntry` |
| `EntryHover` | `SurfaceEntryHover` |
| `EntrySelected` | `SurfaceEntrySelected` |
| `EntrySelectedHover` | `SurfaceEntrySelectedHover` |
| `TreeEntryDragged` | `SurfaceEntryDragged` |
| `TreeEntryDimmedBand` | `SurfaceEntryMuted` |
| `SliderFill` | `SurfaceFill` |
| `OutlineWidget` | `OutlineControl` |
| `Separator` | `OutlineSeparator` |
| `TextQuiet` | `TextEntry`: the text of an entry at rest (tree, list, Expander header) |
| (new) | `TextEntrySelected`: the text of the selected entry and of the cursor entry, now `TextOn` |
| `TextMuted` on a hidden entry (`EntryTree`, `EntryIcon`) | `TextEntryMuted` |
| `TextMuted` on a shortcut, a tooltip, a key hint, a menu title | `TextHint` |
| `TextQuiet` on the footer and the no-match line of `PanelProjectTree` | `TextHint` |
| `ShortcutTextHoverBrush` | `TextHintHover` |
| `ActiveText` | remove, `TextOn` reads it |
| `IconMutedBrush` | `IconCategoryMutedBrush` |
| `AccentMuted` | `AccentFill`: the checked box of a toggle, the hover of `ButtonCaptioned` |
| `AccentMuted` on the caret of `TextBoxEditable` | `Accent`: a caret is a line |
| `WarningMuted` | `StatusRefused`: a target that refuses a drop, the mark of a conflict (open: a new status word) |
| `StatusConnectedBrush`, `StatusSyncedBrush` | point to `StatusSuccess` |
| `StatusDisconnectedBrush`, `StatusUnsyncedBrush` | point to `StatusDanger` |
| `StatusPendingBrush` | `StatusPending`, a new status word with a neutral value |

### Corners

A control draws its surface and its outline with one `BorderPositioned` (`CMiX.UI/Controls/Parts`). The part reads the place of the control (`PositionedControl.Position`, `Stitched` and `ColumnPosition`) and keeps round only the outer corners of a joined block. `CornerRadiusAll` in `Geometry.axaml` is the one radius, and `CornerRadiusNone` is the square corner. `theme.json` does not hold the radius. A fill that covers a part of a shape is a `BorderPositioned` with the place of the shape and `Corners="Start"` or `End`. `CornerPixelTests` measures the corners of every positioned control in a render. `CornerRuleTests` fails on another corner key, a corner number or a removed corner part in the AXAML. An exception is a line in its `Allowed` list, with its reason.

### Toggle buttons

A toggle shows that it is on in the way that fits its look. There are two families.

- A toggle with a surface (a box or a pill) turns its background to the accent color when it is on.
  These are `ToggleButtonRounded`, `ToggleButtonInlineLeft`, `ToggleButtonBox`, `ToggleButtonPopupSurface` and
  the others. They build on the base `ToggleButton` theme.
- A toggle that is only an icon has no surface. `ToggleButtonIcon` is the base of this family: the icon is dim
  while off (`OpacityIconIdle`), rests at `OpacityIconAction` while on and is lit under the pointer (1.0).
  `ToggleButtonVisibility` turns it around: checked is hidden, so checked is dim.
- A theme for one more icon toggle builds on `ToggleButtonIcon` and only sets the icon with `IconKey` in a style.
  A second icon for the on state is the same style under `:checked`. `ToggleButtonVisibility` (eye) and the
  mask toggle of the Studio do this.
- The opacity is always a style, never a value on the template. A value there beats every style, so the
  on and hover states would not show. `ToggleButtonIconTests` checks this.

### Scrolling

A click must not make a view scroll or jump. `CMiXTheme` turns off the two ways that Avalonia
scrolls on its own: `ScrollViewer.BringIntoViewOnFocusChange` (a click gives focus, and the view
scrolls to the control) and `ListBox.AutoScrollToSelectedItem` (a pick scrolls the list and the
views around it). A text box keeps its own setting. One ScrollViewer can turn the first one on
again with `BringIntoViewOnFocusChange="True"`. A change of the total height, for example a
panel above the click that grows or collapses, still moves the content. `ScrollOffsetKeep`
restores the offset when the height grows. The theme `ScrollViewerOverlayKeepOffset` applies it. `ScrollStabilityTests` shows both behaviors.

The application connects three things to the library:

- `ValueDragSource.BeginDragHandler`, set in `App.Initialize`. It needs no container. See above.
- `Icons.Register`. The library has the generic icon keys. The Studio adds its
  own in `StudioIcons.Register`, also in `App.Initialize`, before the XAML loads.
  `IconKeyTests` fails when an `IconKey` in the AXAML is not registered.
- `IReorderTarget`, the type of the attached property
  `ListBoxReorder.Target`. `ManagerReorder` implements it. `PrefabManagerToReorderTargetConverter`
  makes one for each view of a list.

The Studio has its own styles in `Shell/Themes/Generic.axaml` and its own converters in
`Shell/Themes/Converters.axaml`. They build on the library theme.

To add a control to the library:

1. Put the class in the folder of the data it changes. The namespace is the folder.
2. If it is a new namespace, add an `XmlnsDefinition` in `CMiX.UI/XmlnsDefinitions.cs`.
3. Put its control theme in `Themes/ControlThemes` and include the file in `Themes/CMiXTheme.axaml`.
   A selector style (`<Style Selector=...>`) goes into `Themes/Styles`.
4. Add a test in CMiX.UI.Tests. `ThemeTests` already loads every control with only
   `CMiXTheme`, so a missing resource fails there.

CMiX.UI.Tests has its own test application with only the base theme, the icon
styles and `CMiXTheme`. `PointerInput` is in `CMiX.UI.Tests/Support` and is linked
into the Studio tests.

The headless renderer cannot hit-test through a geometry clip. A test that presses an
editor with the mouse clears the clips first. See `ValueDragSourceTests`.

## Menus and popups

Every menu and popup has one look. The control `PopupFrame` holds it: the dark card of `SurfacePopupBrush` with the outline `OutlinePopupBrush`, no shadow, and the padding. No other file defines this look. An entry of a menu can show a shortcut, an arrow and a warning color (see `ContextMenu.axaml`).

| Popup | Theme | Use |
|---|---|---|
| Context menu | The theme of the type `ContextMenu` | A `<ContextMenu>` with no `Theme`. It opens `UnderCursor`. |
| Menu bar | The theme of the type `Menu` | A `<Menu>` with no `Theme`. |
| Menu popup | The theme of the type `MenuFlyoutPresenter` | A `MenuFlyout` with no `FlyoutPresenterTheme`. |

The themes and `PopupFrame` are in CMiX.UI. `CMiXTheme` comes after the Avalonia theme in `App.axaml`, so its type themes win. No view names a menu theme: `PopupThemeGuardTests` keeps it so.

The themes of the types `ContextMenu` and `MenuFlyoutPresenter` derive from the theme `MenuBasePanel`. An entry is a `MenuItem` with the theme `MenuItemContext`. An entry with the header `-` is a separator. An entry with `IsChecked` has the accent background.

A `MenuFlyout` whose entries come from a list needs one `ObservableCollection` that the code updates in place. A new `ItemsSource` does not refresh a menu that was shown before. `ButtonModulatorAssign` is an example.

`PopupThemeGuardTests` fails when a `ContextMenu`, a `Flyout` or a `MenuFlyout` in an AXAML file of the Studio or of CMiX.UI does not use one of these themes.

### Open a popup with a toggle button

A toggle that opens a dropdown is a `ToggleButtonPopup`. Its `Theme` and its `Content` give its look. Its `PopupContent` is the content of the dropdown:

```xml
<ui:ToggleButtonPopup x:Name="swapToggle" Theme="{DynamicResource ToggleButtonIconBoxed}" ui:PopupWidth.MatchesButton="False">
    <ui:AppIcon IconKey="Swap" />
    <ui:ToggleButtonPopup.PopupContent>
        <ui:ListPickerSearch ... />
    </ui:ToggleButtonPopup.PopupContent>
</ui:ToggleButtonPopup>
```

The per-use options are set on the toggle, and the popup takes them: the width (`PopupWidth.MatchesButton`, true by default), the alignment (`PopupAnchoring.Alignment`), the title (`PopupTitle.Text`) and the close rule (`PopupClose`). `TogglePopup.DropdownOf` builds the popup with a `DropdownFrame`. The popup is a logical and a visual child of the toggle, so the events of its content reach the toggle and the window. Input from inside the dropdown does not toggle the button, as in a ComboBox.

The popup is open while the toggle is checked. `TogglePopup.Toggle` sets the placement target, switches the light dismiss off before the open and sets the place `UnderButton`, so the close rules of the `PopupSession` close the popup. Avalonia reads `IsLightDismissEnabled` only in `Popup.Open()`. A value that is set after the open leaves the dismiss layer over the window. A submenu does the same. A theme that holds its own popup (ComboBox, Menu, ContextMenu) uses `TogglePopup.Toggle` or `PopupAnchoring.Place`. `PopupWiringGuardTests` fails on a `Popup` written by hand in a view outside the Themes folder.

A toggle sets the place of its popup with `PopupAnchoring.Place`. `UnderButton` is the default: it joins the toggle and the `DropdownFrame`. With `UnderCursor` the frame floats (place All), the toggle keeps all its corners, and the card takes the width of its content. The popup opens at the press on the toggle: `PopupAnchoring` keeps the press point for a button that is the target of a popup `UnderCursor`. The add menus (`ListCard` and the toggles that hold a `PanelAddTypes`) use `UnderCursor`. The search field is the anchor entry. The Add Filter button of a `ListCardModifier` (`AddPanelInterface`) is a plain `Button`: its press raises `ListCard.AddRequested`, and the list opens the Add panel of the window, with the filter categories as its headers. The other add menus (the sources, the modifiers and the modulators) keep `PanelAddTypes` in a `ToggleButtonPopup`. Near the top edge the card stays inside the window, so the search field can sit below the pointer.

### A click outside only closes

`OutsideClick` holds one rule for the whole application: a press outside the open popups (a popup, a dropdown, a menu, a flyout) only ends them. The control under the pointer gets neither the press nor its release, so a click outside does not select an entry, and a right click outside opens no menu. A press outside a popup with a value in edit mode only ends the edit, and the next press outside closes the popup. A press in a popup closes the popups that opened after it, such as a submenu. A tooltip does not count. The Studio, the Gallery and the UI tests install it at start (`OutsideClick.Install`). A control whose press only ends what it does takes the press with `OutsideClick.Take`: a right click while a name is renamed cancels the rename and does nothing else.

`PopupPressDrag` holds the rule of the press, the drag and the release, as in Blender. A press opens a ComboBox, a toggle popup, a flyout of a button, a menu of the menu bar or a context menu (on the right press). Drag to an entry and release to pick it: a ComboBoxItem or a ListBoxItem is selected, a MenuItem or a Button is clicked, and the popup closes. A release before the pointer moved `PickDistance` (4) keeps the popup open, so a click opens it and a second click picks. The entries under the dragged pointer get the class `highlighted` (a MenuItem is selected). A right press that opened a menu opens no second menu on its release. Install it after `OutsideClick` (`PopupPressDrag.Install`).

### Press and release

A control that opens a popup on a press declares it with `PopupPressDrag.Opens`. The property sets `ClickMode.Press`. The hook of `Button.Flyout`, `TogglePopup` and the style of the ComboBox use it. A press opens the popup. A release after a move of `PickDistance` (4) picks the entry under the pointer. A release before that keeps the popup open.

An entry of a popup has `PopupPressDrag.IsEntry` (the theme `Entry` sets it). A release on an entry raises `PopupPressDrag.PickEvent` on it, and the owner of the entry handles the pick.

`PressReleaseTests` keeps the contract. It opens every opener of the Studio, presses it, drags to an entry and releases, and clicks it twice. A new opener goes into `OpenerNames` of the test. `PopupWiringGuardTests` finds each `PopupAnchor.Button(name)` in C# and fails when the control of that `x:Name` does not set `PopupPressDrag.Opens`.

A tooltip never blocks the pointer. `ToolTipDefaults` closes a tooltip on `PointerEntered` of the tooltip and on a press on it.

### Close when the pointer goes away

A popup, a flyout or a context menu that `PopupAnchoring` places at a `PopupPlace` closes when the pointer moves away from it. The `PopupSession` of the popup holds this rule. `PopupClose` holds the options: set `PopupClose.ClosesOnPointerAway` to false to switch the rule off. A `ToggleButtonPopup` sets it on itself, and its popup takes it. A click on a button in the popup also closes it. `OutsideClick` owns the press outside the popup.

The session uses the class `PointerAwayCloser`. A popup that the session watches is a child of the popup that holds its target, so the pointer on the child is near the parent, and a pick in the child closes both.

The pointer is away when it is farther than `PointerAwayDistance` (the same name on `TogglePopup` and on `PopupClose`) from the content and from the control that opened it. The default is 64. The pointer on the control that opened the popup is never away, also when the control is much wider than the popup. After the user types in a text box of the popup, the popup stays open, because a close would lose the text. The rule only checks the distance when the pointer moves.

A press on the entry of a submenu, or on the entry that a flyout opens beside, counts as a press in that popup, so the popup stays open. `OutsideClick` handles `PopupSessions.OpenedEvent` and `ClosedEvent`. It turns off the light dismiss of that popup while it is open and gives it back when it closes, so `OutsideClick` is the one rule that closes it. A top entry of the menu bar is the exception: a press on it still closes its menu, and its popup keeps its light dismiss.

### Move a menu by its title

A popup that opens `UnderCursor` or `CenterOfWindow` and has a title moves by a drag of its title, as a window does. `PopupMove` holds this rule. The application installs it once. Its handlers sit on `PopupSurface`, the control that holds the title. A move past `DragStartRules.Distance` starts the drag. Then the title holds the pointer and the open submenus close. `PopupMove` calls `MoveBy` of the `PopupSession` of the popup, in device independent pixels. The card stays inside the working area of the screen, as it does on open. A click on the title does nothing. `Close` clears the move, so the next open is at the cursor or in the middle of the window. `PopupMoveTests` keeps the contract.

### Test a press on a popup

A test of a press or a drag uses the headless mouse on the top level (`MouseDown`, `MouseMove`, `MouseUp`), so the hit test runs. `RaiseEvent` on a part skips the hit test. The headless platform draws a popup inside the window, so a handler on the window never sees a press inside a popup. To test `OutsideClick`, route the press to the top level, as `PopupCloseTests` and `OutsideClickTests` do. `PopupMoveInputTests` holds the real input tests of the move.

### The four places of a popup

Every popup, flyout, menu and context menu opens with `PopupAnchoring` at one `PopupPlace`. The place is the strategy;
`PopupAnchoring.Use(host, place, anchor)` is the one entry point, and a style or a view can set `PopupAnchoring.Place`.

| Place | Anchor | Where the card goes | Users |
|---|---|---|---|
| `UnderButton` | `PopupAnchor.Button` | Joined under the button, its left edge on the left edge of the button (`PopupAnchoring.Alignment` End: the right edges). Up only when there is no room below. With `PopupTip.Shows`, the card is not joined: it keeps its corners and its tip points at the middle of the button. | ComboBox lists, toggle popups, the main menu bar, the + of the tree, the modulator dot (with a tip) |
| `UnderCursor` | `PopupAnchor.Point` | The anchor entry on the point. A menu: the entry used last (`MenuAnchor`), else the default entry, else the first entry. An Add popup: always the search field. | Context menus, Shift+A, W, Resolve Sync, the Add popups |
| `BesideEntry` | `PopupAnchor.Entry` | Beside the card that holds the entry, the first entry (or the search field) at the height of the entry. Left when there is no room on the right. | Submenus |
| `CenterOfWindow` | `PopupAnchor.Button` | The middle of the card on the middle of the window of the anchor. For a control in a popup, the window is the window that opened the popup. A press outside closes it and does nothing else (`OutsideClick`). With a title, a drag of the title moves it (`PopupMove`). | The About screen |

The options are set per use: `PopupTitle.Text` (a title row), `PopupWidth` (`MatchesButton`, `LeastWidth`, at most
`PopupMaxWidth`), `PopupTip.Shows` (a tip that points at the anchor; the gap grows by `PopupTip.Depth`) and the close
rule of `PopupClose`. An `UnderButton` popup has the width of its content, from `LeastWidth` (`PopupMinWidth` when not set) to
`PopupMaxWidth`. A `CenterOfWindow` popup has no most width: its content sets its own size. `PopupWidth.MatchesButton` makes the popup as wide as its button, for a list. It is the default of a `ToggleButtonPopup`; a toggle with a narrow button sets it to false. A new place is a question for the owner. `PopupWiringGuardTests` fails on a popup with no place,
on a `new Popup`, `new Flyout` or `new ContextMenu` outside the three folders of `CMiX.UI/Popups`, `CMiX.UI/Menus` and `PanelAdd`, and on a
`Placement` or an offset on a popup.

The rules that the shared parts keep:

1. The anchor entry is placed after the layout: a second placement runs after the arrange.
2. The side is chosen on open and held while the popup is open. A new `Use` on the same host replaces the old place.
3. A card that does not fit gets a max height and scrolls. The bounds are the working area of the screen.
4. The point under the cursor is never stale: `CursorPoint.Of` (a context request), `OfPointer` (a key while the
   pointer is over the control), `OfFocus` (a key with no pointer).
5. A popup opened from a popup is its child: the pointer on the child is near the parent, and a pick closes the chain.
6. A close gives the focus back to the control that opened the popup.
7. A pick closes the popup (`PopupClose.RaisePicked`).
8. The close rules are set per use (`PopupClose.ClosesOnPointerAway`, `PointerAwayDistance`, `ClosesOnClick`).
   With `ClosesOnClick` false, a click on a button in the popup does not close it, as the preset list of `SelectorPreset`. A click in a child closes only the child. A pick still closes it.
9. A button opens its menu on the press (`PopupPressDrag`).
10. An entry that replaces data (`MenuAnchor.ReplacesData`) is never the anchor entry.
11. A popup stays where it opens. After the first arrange, the offset of the anchor entry is fixed. A scroll, a filter or a collapsed group moves the entries, not the card. A popup `UnderCursor` keeps its position, and a drag of its title changes it.
12. The main menu bar is one target: a move along the bar keeps the menu open.

### The card, the tip and the place of a popup

A tooltip and the Add panel use one card. A menu uses the same colors. These parts are in CMiX.UI:

- `PopupCard` is the content of a tooltip or a panel: a dark card with an outline of `OutlineThickness`, the room of `PopupFrame.ShadowMargin` around it for the tip, and a tip that is hidden until the placement shows it. Its colors are the tokens `SurfacePopupBrush` and `OutlinePopupBrush` (`OutlineTooltipBrush` for a tooltip). Its padding is the token `PaddingSection`. `PopupFrame` has the same fill and outline, so a menu and a card look alike.
- `PopupTip` is the small triangle on one edge of the card. `PopupCard.Place` puts it on the edge that faces the anchor, at the offset that the placement gives. With `PopupTip.Shows`, `PopupAnchoring` gives the tip through `PopupDecorations`: it calls `PopupCard.Place` on the card of a flyout and `PopupFrame.Place` on the frame of a menu. Without it, the card or the frame hides its tip.
- `PopupPlacement.Place` is the one rule that puts a card next to an anchor. It has no UI, so a test can check numbers. It takes the anchor, the size of the card, the room that the card may use, the wanted side (top, bottom, left or right), the gap (8) and the margin (8). The card goes on the wanted side. With no room there, it goes on the opposite side. With room on neither side, it goes on the side with more room. Along the side, the card follows a point (`Along`), stops at the margin, and the tip keeps pointing at the point.
- `PopupAnchoring` holds the configuration of one host: a popup, a flyout or a context menu. At each open it makes a `PopupSession`. The session owns the open popup: the placement state and the close rules. `Dispose` ends it in one place. The XAML names stay `PopupAnchoring.Place` and `PopupAnchoring.Alignment`. `PopupAnchoring` forwards them to `PopupAnchoringOptions`.
- A context menu is built at each request and never kept, as a menu of Blender runs its `draw()` at each opening. So a menu always shows the names, the greyed entries and the shortcuts of that moment. `ContextMenuOpener.Attach(control, build)` gives a control its menu: a bubble handler of `ContextRequested` builds it, sets `ContextMenu`, and opens it with `ContextMenuTitled.OpenUnderCursor`. The menu of an inner control wins, and a build that gives null leaves the request to the parents. `ContextMenuOpener.HasMenu` tells `RightClickRules` and the key hints that a control has a menu. The tree (`TreeMenus`) and the areas (`AreaMenuOpener`) build their menus in their own handler, because they need the place of the request. A test opens a menu with `ContextMenuRequest.Open`.
- One entry of a context menu is a `MenuAction`: the id, the label, the icon, `Run`, `CanRun`, `Gesture` and `ReplacesData`. `ContextMenuTitled.Add` makes its `MenuItem`. A click runs it after the menu closes, and only when `CanRun` is true. The card keys (`CardMenuKeys`) run the same actions as the menu of the card.
- `PopupSource` gives the parts of one kind of host (`PopupSourcePopup`, `PopupSourceFlyout`, `PopupSourceMenu`): the popup, the content, the opener, and the events. Every close goes through the source.
- `PopupSessions` keeps the open popups of a window in the order that they opened. It has the one class handler of `Popup.IsOpen`. It raises `PopupSessions.OpenedEvent` and `ClosedEvent` on the window, with a `PopupEventArgs`. `OutsideClick`, `PopupPressDrag` and `PopupOwner` handle them. `PopupSessions.Of(popup)` is null for a popup that `PopupAnchoring` did not place.
- `ToolTipAnchoring` places the tooltips. Avalonia asks for the place with a callback and gives the size of the popup and the control. The class turns them into a request, runs the rule, and gives the corner of the card back. The coordinates are those of the window of the control, in device independent pixels. For a control inside a menu, the window is the popup of the menu. The room is the working area of the screen of the control. A popup is larger than its card by the room around the card (`PopupFrame.ShadowMargin`, where the tip lies), and the placement takes that room out. A popup, a flyout and a context menu use the same rule in `PopupSession`.

Avalonia asks for the place again when an offset of a tooltip or a popup changes. A change of `ToolTipAnchoring.Along` alone moves nothing. A tooltip sets `Along` from the pointer until it opens, then it stays where it opened.

### Tooltips

A tooltip is a dark card with a tip that points at the pointer. It shows a title and, for the buttons of the toolbar, the shortcut. A disabled button says why in its tooltip.

A view sets `ToolTip.Tip` and nothing else. `ToolTipDefaults` gives the control the placement when it gets a tip:

- The tooltip opens 8 pixels from the control and never covers it. It opens at the pointer along the control and its tip points at the pointer. It stays where it opened. Near the edge of the screen it stops 8 pixels from the edge. With no room below, it opens above.
- `ToolTipDefaults.Side` sets the side of one control: `Bottom` by default, `Right` or `Left` for a control in a strip at the side of the window. A tooltip at the side opens at the pointer in y.
- A control that has its own `ToolTip.Placement` keeps it. `ToolTipSourceTests` fails when an AXAML file sets the placement or an offset of a tooltip.
- A plain string shows as a title. A `TipContent` shows a title, a shortcut, a description, the reason why a control is disabled, and a footer. A line that is null is not shown. The reason has its own color.
- `ButtonIcon` builds the `TipContent` from `Tip`, `TipShortcut`, `TipDescription` and `DisabledReason`. The reason shows while the button is disabled, also when a command disables it, and the tooltip then shows on a disabled button. The toolbar of the tree binds `TipShortcut` to the shortcut map, so a changed shortcut shows in the tip.

### The Add panel

The Add panel adds something under a node of the tree. One `PanelAdd` serves a window: every place that opens it finds it with `PanelAdd.Of(control)`. It is in the Studio, and it uses the list `ListGroupedSearch` of CMiX.UI. `PanelAddTypes` is the Add popup of one type: the sources, the modifiers and the modulators of a card. It uses the same list and the same rules.

An Add popup is one flat list, with no submenu. The list has a search field, then a top header for each group, in this order: Composable (Composition and Layer), Content, Texture, Filter and Modifier. A group with categories has a sub header for each category, one step in (`PickerGroup.IsSub`): Filter, then Color, Blur, Distortion. A popup of one type, as Add Filter, shows its categories as its top headers. A header is text only. Each entry shows the kind icon of its group, then its name. The icon has the color of its kind, as in the tree (`PanelAdd.IconBrushOf`, the tone `KindSelected`). An entry that the target cannot take is hidden, and a header with no entry left is hidden too. A layer takes content (entities, fullscreen quads, text, cameras and lights), filters and modifiers. An entity takes textures and modifiers. A group of entries takes only its own kind. A long list scrolls: 16 entries show (`VisibleEntries`), and a header counts as an entry. The popup is `AddPanelWidth` (240) wide, at rest and while the user types.

The Recent group is at the top of an Add popup: the last adds that the popup can take, newest first. `RecentAddsState` keeps the ids of the last 20 different adds (`Kept`), and the popup shows the first 5 that it can take (`Shown`). A pick moves its id to the top (`Remember`). One history serves every Add popup. It is in `studio-settings.json`, key `Interface.RecentAdds`, and it stays after a restart. `MainWindow` sets it on the window with `PanelAdd.RecentAddsProperty`, and an Add popup finds it with `PanelAdd.RecentAddsOf`. When no recent add fits, the popup shows no Recent group. The id of an add is `TreeAdd.Id`, and `TreeAddIds.ForType(type)` for a type, so the tree and the cards share one history.

While the user types, the headers hide and the matches show in one level. `SearchRules.MatchesEveryWord` keeps an entry when each word of the text is in its name or in its path (`PickerItem.Path`, the headers above the entry, as "Filter Color"). The path does not show. The case and the spaces do not count: `colorgrading` finds Color Grading. The order is the entries of the Recent group (`PickerGroup.RanksFirst`), then the entries whose name holds every word, then the other matches. An entry shows once. In Tree Add, an entry shows the type of its top group in muted text at its right end (`PickerItem.TypeLabel`, as "Filter"), when the popup shows more than one top group. A popup of one type shows no label.

The search field has the focus when the popup opens. Down and Up move over the entries, Enter picks an entry, and Escape clears the text and then closes the popup. Left with an empty field closes it too.

The panel opens in two ways:

- The shortcut `List.Add` (Shift+A) is the one opener in the tree. It opens the Add panel of the target entry `UnderCursor`, with the title Add. With nothing selected, the panel offers a composition. It works on the condition of every tree shortcut (see Keyboard shortcuts).
- The Add Filter button of a filter list opens it `UnderCursor`, with the title Add Filter and the filter categories as its top headers (`TreeAddCatalogue.CategoryEntries`). A pick adds the filter to the manager of the list.

An Add popup always opens with its search field under the pointer, never with the entry picked last. The last pick is the first entry of Recent, one entry under the field. A context menu keeps its own rule: the first entry on the first open, then the entry used last.

The toolbar over the tree is hidden (`IsVisible="False"` in `PanelProjectTree.axaml`). It keeps its code, and its tests show it first. Its + opens the panel `UnderButton` with no search field, as the Add menu in the header of the Blender 3D view. The menu of an entry has no Add entry.

The menu of an entry shows Duplicate, Rename, the moves and Remove with an icon each. An entry that cannot do one of them shows it greyed, and a group entry shows all of them greyed. The entries of the entry menu are one table, `EntryMenuActions`. `EntryMenuActions.Of(kind, context)` gives the `MenuAction` list of each `EntryMenuKind` at the opening, for the item, the name box and the card of the `EntryMenuContext`. An entry that does not apply is not in the list, as Save Preset on a card that is not a shader. A new entry is one line in that table. An entry with no target is greyed: that is how the menu of a group is greyed. The id of an entry (`MenuAnchor`) is its command name of `ShortcutCommands`. The label comes from `ShortcutCommands.LabelOf`, in title case, and Preferences shows the same label.

A right click opens the menu of an entry with the entry used last under the pointer, else its first entry, and puts the target on that entry, also when the entry is already selected. A key opens the menu under the entry, at the left edge of its name: `Tree.Menu` (W) opens the menu of the target entry, and the Menu key opens the menu of the entry with the keyboard focus.

- `ProjectTree.GetAddGroups` gives the groups of a node: Composable, Content, Texture, Filter and Modifier. `TreeAddCatalogue.GroupsFor` gives an entry that the node cannot take with `Enabled` false, and `PanelAdd.ToPickers` leaves it out. What a node can take comes from what it holds (`TreeGroup.GroupsOf`, see `AvailableAdds`). The composition is always there. An entry that holds a group (`TreeAdd.Group`) becomes a sub header in `PanelAdd.ToPickers`: the Filter group holds one such entry for each `FilterCategory`, in the order of the enum. `KindIconKey` gives the icon of each entry from the kind of its group (`PickerGroup.Kind`).
- The key `List.Add` is bound in the main window to `ProjectTree.AddAtTargetCommand`. It runs on the condition of every tree key (`CanRunTreeKey`, see The keys of the tree), and it calls the hook `AddAtTarget` of the active view (`TreeViewHooks`). The view opens the Add panel of the target entry (`TargetNode`) `UnderCursor`, with the title Add. The search field is on the point. The point is the pointer while the pointer is over the tree (`TreeLastPointer.IsOverTree`), else the middle of the target entry, else the middle of the focused control.
- The key `Tree.Menu` (W) is bound in the main window to `ProjectTree.OpenMenuAtTargetCommand`. It runs on the same condition. The view opens the menu of the target entry, or the menu of the project when there is no target, `UnderCursor` on the same point as `List.Add`. The entry used last is on the point. The Menu key raises `ContextRequested` with no pointer place, and the menu of the focused entry opens on the middle of the entry. A right click opens the menu with the entry used last on the pointer and puts the cursor on the clicked entry. The key `Tree.Expand` (E) runs `ProjectTree.ToggleExpandTargetCommand` on the same condition.
- `ListGroupedSearch` shows a search field and the groups. With `Collapsible` true, as in `SelectorPreset`, a click on a header opens and closes its group, and a group with more than 8 entries (`CollapseFrom`) starts closed. The Add popups set `Collapsible` false: a header only names its group, and every group is open. The list knows no type of the app: the owner gives `PickerGroup` and `PickerItem` and gets the picked entry back. The keys of the search field and the cursor over the entries are in `PickerKeys`, the part that `ListGroupedSearch` and `ListPickerSearch` share.
- `PanelAdd.Open(PopupPlace, PopupAnchor, groups, PanelAddOptions)` opens the panel at a place of `PopupAnchoring`. Only `UnderCursor` marks an anchor entry: the search field (`PanelAdd.AnchorEntry`). A pick puts the add first in Recent, closes the panel, then runs the add.
- `PanelAddOptions.ShowsSearch` (default true) shows the search field. Only the + of the hidden toolbar sets it to false.

A class with the attribute `[HiddenInMenu]` is not in the add menus. A saved project can still hold it, and it still works. To show the class again, remove the attribute.

These classes are hidden now: `RenderRandomEntityModifier`, `RenderSequenceEntityModifier` and `BillboardModifier`.

A test that opens a menu at the pointer must put the pointer at the left of the window first, so that the popup stays inside the window. A click on an entry of a popup in a headless test needs a pointer move onto the entry first.

## Keyboard shortcuts

The Studio reads its keyboard shortcuts from `%AppData%\CMiX\studio-shortcuts.json`. This file is separate from `studio-settings.json`. When the file is missing, the Studio writes it with the defaults. When the Studio cannot write it, the Studio starts with the defaults.

`ShortcutCommands` holds each command name once, as a constant. `ShortcutMap`, `ShortcutTable` and the C# code use these constants. AXAML writes the name in `Shortcuts[...]`, and `ShortcutBindingTests` checks each one.

The file maps a command name to a gesture:

    {
      "Shortcuts": {
        "Edit.Undo": "Ctrl+Z",
        "List.Rename": "Ctrl+R"
      }
    }

| Name | Default | Action |
| --- | --- | --- |
| `Edit.Undo` | Ctrl+Z | Undo |
| `Edit.Redo` | Ctrl+Shift+Z | Redo |
| `Edit.RedoAlt` | Ctrl+Y | Redo |
| `File.New` | Ctrl+N | Make a new project |
| `File.Open` | Ctrl+O | Open a project file |
| `File.Save` | Ctrl+S | Save the project |
| `File.SaveAs` | Ctrl+Shift+S | Save the project to a new file |
| `Window.NextPanel` | Ctrl+Tab | Put the focus in the next panel |
| `Window.PreviousPanel` | Ctrl+Shift+Tab | Put the focus in the previous panel |
| `Window.MaximizeArea` | Ctrl+Space | Maximize the area under the pointer, or show every area again |
| `Tree.Focus` | none | Put the focus on the cursor entry of the tree |
| `Tree.Inspect` | Space | Show an entry in the inspector, as a middle click on it. A selection never moves the inspector |
| `List.Add` | Shift+A | Open the Add panel on the target entry |
| `Tree.Menu` | W | Open the menu of the target entry under the entry |
| `Tree.Expand` | E | Expand or collapse the target entry |
| `Tree.CollapseOthers` | Alt+E | Collapse others: open the parents of the target entry and close every other entry |
| `Tree.ExpandBranch` | Shift+E | Open the target entry and every entry under it |
| `Tree.CloseLevel` | Q | Close the deepest open level of the entries that show |
| `Tree.OpenLevel` | Shift+Q | Open the shallowest closed level of the entries that show |
| `Tree.CollapseAll` | Shift+Alt+E | Close every entry of the tree |
| `Tree.Search` | Ctrl+F | Put the focus in the search field of the tree |
| `Tree.ClearSearch` | Alt+F | Clear the search of the tree and put the focus on the cursor entry. It works from anywhere, also from a text box, while a search is active and no entry is dragged or grabbed. The main menu has no access key on F for this reason |
| `List.Rename` | Ctrl+R | Rename the target entry |
| `List.Remove` | Delete | Remove the target item. A notification at the bottom of the window shows "Removed" and the name, with the `Edit.Undo` key |
| `List.Duplicate` | Shift+D | Duplicate the target item |
| `List.MoveUp` | Alt+Up | Move the target item up |
| `List.MoveDown` | Alt+Down | Move the target item down |
| `List.MoveToTop` | Ctrl+Alt+Up | Move the target item to the top of its list |
| `List.MoveToBottom` | Ctrl+Alt+Down | Move the target item to the bottom of its list |
| `List.RemoveEverywhere` | none | Remove the target item from every list. The menu says Delete Everywhere |
| `List.SavePreset` | none | Save the preset of the target item |
| `Tree.Open` | Enter | Select the entry that has the keyboard focus |
| `Tree.Reveal` | F | Reveal the selected entry: open its parents, put the cursor on it and scroll it to the middle of the tree |
| `Tree.Hide` | H | Hide or show the target entry, as a click on its eye. On a group entry, hide or show the whole list. A notification shows "Hidden:" or "Shown:" and the name, with the `Edit.Undo` key |
| `Tree.ShowAll` | Alt+H | Show every hidden entry of the tree as one undo step. A notification shows "All entries shown" with the `Edit.Undo` key. With no hidden entry, nothing changes |
| `Tree.Grab` | G | Grab the target entry, as G in Blender: the entry follows the pointer at once, with no pressed button. The arrow keys move the mark to the next valid place; after a key, the pointer takes the mark back when it moves more than 14 px. A left click or Enter puts the entry down, one undo step. A click where the entry cannot go does nothing. A right click, Escape, a focus in another panel or another window ends the grab with no move |
| `Curve.Remove` | Delete | Remove the selected points of the curve |
| `Curve.NudgeLeft` | Left | Move the selected points to the left. Shift gives a bigger step |
| `Curve.NudgeRight` | Right | Move the selected points to the right. Shift gives a bigger step |
| `Curve.NudgeUp` | Up | Move the selected points up. Shift gives a bigger step |
| `Curve.NudgeDown` | Down | Move the selected points down. Shift gives a bigger step |
| `Curve.Copy` | Ctrl+C | Copy the curve |
| `Curve.Paste` | Ctrl+V | Paste a curve |
| `Curve.GridFiner` | . | Make the grid finer |
| `Curve.GridCoarser` | , | Make the grid coarser |

The part of a name before the dot is its scope. Two names of one scope must not have the same gesture. The `Edit`, `File` and `Window` keys work in every scope, so their gestures must not be the gesture of any other name. The `List` keys also work in the tree, so a `List` name and a `Tree` name must not have the same gesture. The `Curve` keys work only while a curve editor has the focus, so a `Curve` name can have the gesture of a `List` or a `Tree` name. Their defaults come from `CurveGestureDefaults` in CMiX.UI, the defaults of `EditorCurve`. An entry with an unknown name, or with a gesture that does not parse, is ignored and the default stays. An empty gesture removes the shortcut. In the file, a digit key is `D1` to `D9` and `D0`, for example `"Ctrl+D1"`.

The panels are the side panels of the window, in the reading order of the area tree. The active area works as in Cubase: it is a state that `PanelFocusCycle` holds, and it does not follow the keyboard focus. A press in an area, Ctrl+Tab, Ctrl+Shift+Tab and the focus of a control in an area make that area active. The active area stays when the focus goes to a popup or to the window, for example after the add of a tree item. At the start the first area is active. When the active area closes, the first area becomes active. `PanelFocusCycle` marks the active `PanelSide` with the class `active`, and `PanelFocus.axaml` gives it a white frame all around (`OutlineActiveBrush`). The area under the pointer shows a subtle frame (`OutlineHoverBrush`). The pointer alone does not change the active area. Ctrl+Tab and Ctrl+Shift+Tab move the focus to the panel after and before the active panel. A click in a panel gives it the focus, also on a part that takes no focus. Each panel keeps the control that had the focus last, and the focus goes back to that control. When no control of the panel had the focus, the focus goes to the cursor entry of the tree, or to the first control of the panel. The panel keys also work while a text box has the focus. `Tree.Focus` has no default gesture. Set one on the Keymap page of Preferences.

Every tree shortcut but `Tree.Open` and `Tree.ClearSearch` has one condition. The keyboard focus comes first: the shortcut works while the tree has the focus, with the pointer anywhere. It also works while the pointer is over the tree and no other panel has the focus, for example after a click on an empty part of the window. While a control of another panel has the focus, the pointer over the tree is not enough: click the tree first. No tree shortcut works while a text box has the focus. No tree shortcut works while an entry is dragged, but `Tree.Expand`, which then opens or closes the entry under the pointer. `Tree.Open`, Enter and the arrow keys need the focus in the tree. The file holds every default since its first save, so a default of an earlier version that is still in the file gives the default of now: a `List.Duplicate` of Ctrl+D becomes Shift+D, and a `List.Rename` of F2 becomes Ctrl+R. The six `List` names had the scope `Tree` in earlier versions. A file with an old name gives its gesture to the `List` name, and the next save writes the `List` name. When the file has both names, the `List` name wins.

The Keymap page of Preferences edits the shortcuts and saves each change to the file at once, and a missing file is created on save. A red dot marks a gesture that two commands of one scope have, and its tooltip names the other command.

The footer of the main window shows the key hints of the control under the pointer, at the left. The latest entry (`PanelLog`) is centered after the hints. `PanelFooter` gives it `LogEntryMinWidth` (240) and its width is at most `LogEntryMaxWidth` (800). The entry keeps its zone while the hints are empty. An Info and a Warning end after 5 s, an Error after 10 s (`Log.LatestDuration`, `LatestErrorDuration`). The level gives the color: the icon box, and the text band at `OpacityLow` (`LogLevelStyles`). `Log.All` keeps the entries of the session, 100 at most. A click on the entry opens the Log window (`WindowLog` on `WindowOwned`, one window), a list of the log with a Copy button on each row (`ListLog`). An error of an action that the user started (Open Project, Save Project, Add Assets) uses `Log.ErrorOfAction`: it adds the Error and opens `DialogError` at `CenterOfWindow`. Any other error uses `Log.Error` and shows in the footer only. The popup moves by its title. A press outside or Escape closes it. A running temporary mode keeps the hints of its owner. `KeyHintSource.Hints` holds the hints of a control. `KeyHintPointer` finds the nearest control with hints and sets its content on the window. The `KeyHintStrip` of the footer shows it. Over the tree, the footer shows the keys of the current mode of the tree (`TreeHints`): the entries (Arrows move, Enter select, E open, W menu, Shift+A add, Ctrl+Z undo) and the search field (Enter next, Shift+Enter previous, Down to tree, Escape clear). While a popup or a menu is open, the footer shows only the hints of the control under the pointer inside it, else nothing. It shows the gestures of the shortcut file, so a changed key shows correctly. The strip takes no click and no focus. The entry takes a click. The toggle "Show key hints" in the card Footer of the Preferences hides it. The Studio saves the toggle at once in `studio-settings.json`, as `Interface.ShowKeyHints`.

While a text box has the focus, the text box gets the keys first. In the tree, the shortcuts do nothing while a name is edited.

In the tree, the arrow keys, Page Up, Page Down, Home and End move the keyboard focus from entry to entry. Left collapses an entry or goes to its parent. Right expands an entry or goes to its first child. The entry with the focus has a thin white frame. The keyboard focus does not select the entry: it writes no undo step and sends nothing to the peers. Enter or a click selects the entry. The target entry is the entry of the arrow keys, else the selected entry. The tree shortcuts and the toolbar buttons act on the target entry.

`Tree.CollapseOthers` (Alt+E) keeps the path to the target entry open. Its parents open and every other entry closes. The entry keeps its own state. The entry stays at its place on the screen, or the tree scrolls to it when it was out of view.

`Tree.CloseLevel` (Q) and `Tree.OpenLevel` (Shift+Q) act on the whole tree, one level at a time. Q closes every open entry at the greatest depth among the entries that show. Shift+Q opens every closed entry at the smallest depth among the entries that show. `Tree.ExpandBranch` (Shift+E) opens the target entry and every entry under it. `Tree.CollapseAll` (Shift+Alt+E) closes every entry. An entry that closes over the cursor entry takes the cursor. These keys write no undo step and send nothing to the peers.

After a rename or a move by key, the keyboard focus goes back to the entry. A click on another control keeps the focus where you clicked.

## The project tree

The tree shows the project: compositions, layers, entities, cameras, lights, textures, filters and modifiers as entries. The modulators are not entries: the inspector of their owner shows and adds them. The user selects, searches, adds, removes, moves and drags entries.

### What the user sees

The tree shows the project as entries. The one entry at the top is the group Compositions, and the compositions are under it. A composition holds the group Layers (with its layers under it), then its Filters and Modifiers. A layer holds Entities, Filters, Modifiers, Cameras and Lights. An item can hold textures, filters and modifiers. They are groups under the item. The modulators are not in the tree: the inspector of their owner shows and adds them. The groups Compositions and Layers have a hide button like the other groups, and they have no panel in the inspector yet. A layer dropped on a composition goes to the end of its Layers group.

Each entry has a kind: composable (a composition and a layer), entity, camera, light, texture, filter or modifier. A group has the kind of its items. The kind sets the color of the entry.

- The colors of the kinds are in `Colors.axaml`, with the names `Category` and the kind. A composable inside a composable has one more color for each level, `CategoryComposableLevel1` to `CategoryComposableLevel3`.
- An entry has one of four looks. At rest it is a faint white band from its indent, and only its icon has the color of its kind. Under the pointer the band is brighter and a 3 px mark at the left has the color of the kind at 45 %. A selected entry has a brighter surface, a 3 px mark at the left in the full color of the kind, and a white name. The cursor entry has a white frame of 1 px. An inspected entry (the entry that the inspector shows) has the color of its kind at 18 % as its surface, and 25 % under the pointer. The bands are the tokens `EntryRestBand`, `EntryHover`, `EntrySelected` and `EntrySelectedHover`. `CategoryPalette` holds the strengths of the kind color, and a test checks the contrast of the text on every kind, level and state.
- An entry is `ControlHeightMD` high, and every icon of an entry is `IconSize`. The parts of an entry are in its content panel (`DockPanelContent`, see The content panel of a box), and the icon buttons at its end are `SpacingIcons` apart. The entries of the lists, the menus and the headers of the groups and the cards of the inspector have the same height, icon size and bands as the entries of the tree. `EntryContent` (`CMiX.UI/Entries`) draws the content of an entry: the chevron, the kind icon, the name with its suffix and the toggles at the right end. The entries of the tree, the title of the inspector, the composable entries and the headers of the cards use it, and the host draws the surface around it.
- A click on the triangle of a card opens and closes the card. A click on the name selects the entry, and a double click on the name renames it. A click on the empty area after the name selects the entry. A double click on the icon or on the empty area opens or closes the card. A drag from the name or from the empty area moves the entry. A press on the eye, the mask or the triangle starts no drag. The header of a card in the inspector follows the same rule and has no drag handle (`EntryPressRules`).
- The fill of an entry starts at its indent, so no fill touches the left border of the tree. The space between two entries is 2 pixels (the token `SpacingItem`).
- A collapsed entry shows what it holds: a small square for each kind, in the color of the kind, with the number of items. An open entry shows none. A new entry, made by the user, starts open, and the entries above it open too. When a project opens, every entry starts collapsed.
- The toggles are icons inside the colored entry, at its right end, with no fill behind them. The mask toggle is the first, on a composition and a layer. The visibility toggle is the last, at the right end. A place without a toggle (a group, or the mask of an entity) stays empty, so the icons of every entry line up. A new toggle is a new slot in `TogglesRow`. A group entry (Entities, Filters, Cameras and so on) has a hide button in the place of the visibility toggle. It hides the whole list in the engine (`PrefabManager.Hidden`, applied in `VisibleItemsProcessor`). The items keep their own visibility, so showing the list again brings back what was shown. While a list is hidden, the visibility toggles of every entry below it look greyed, as if disabled, but they still work (`TreeNode.IsUnderHiddenParent`). The state is saved in the project file (`PrefabManagerModel.Hidden`) and sent to the peers; a file without it opens with the list visible.
- The title bar of the inspector has the look of the inspected entry of the tree: the color of the kind at 18 %. It shows the icon of the entry, then its name. A group shows the icon Folder. The name of an item can be edited there. At the right end are, for a composition or a layer, the mask toggle, then the visibility toggle. A group shows its name only.
- The tabs behave as normal tabs: a click on an entry of the tree does not change the selected tab. Every icon has the one size `IconSize`, also in the menus. The triangle of a card or a group is the icon `Disclosure`, a filled triangle.
- The tooltips of the entries of the tree (the eye, the mask, the hide button of a group, the numbers of a collapsed entry) are opened by the tree itself (`TreeTooltips`), not by the tooltip service of Avalonia, which did not open them in the running app. The tooltips of the toolbar still use the service.
- While an entry is dragged, the entries slide to the places of the moved tree, and the dragged entry sits at its landing place with a full width surface. One line under the entries says where the entry goes (`TreeDragSession`).
- An entry at rest is a faint band from its indent. A card (an entry with entries under it) shows its hover and its selected surface on its whole area (`FrameTreeCard`).
- Every search field is a `TextBoxSearch`. A drop-down gets one with `ComboBoxSearch.IsSearchable`, or `IsSearchable` on a `ComboBoxCaptioned` (the blend modes use it). The field filters the entries, and Enter picks the first one left.
- Every panel (the tree, the lists, the inspector and the tabs) shows its scroll bar over the content (`ScrollViewerOverlay`). The content keeps a gutter for the bar, so it does not move when the bar appears. A tab view in the inspector does not scroll on its own: the inspector scrolls it.

While you drag an entry, the entries where it can land and their direct children stay bright: for a modifier the groups Modifiers, for a filter the groups Filters, for a layer the compositions. Every other entry dims to a readable grey. The drop target has one outline in its kind colour (`FrameTreeOutline`). An entry dropped on a card goes to its list of that kind, so an entity dropped on a layer goes to its Entities. The pointer picks the nearest place, and a move of 24 pixels to the right or to the left is one level (`TreePick`). An entry drag is a pointer drag of the tree, not a drag of the system: the tree captures the pointer, so the mouse wheel scrolls the tree during the drag, Escape ends the drag without a drop, and the cursor is the move cursor (`TreeEntryDrag`). The tree scrolls while the pointer of a drag is near its top or bottom edge, and faster when it is closer to the edge. A file drag from the file manager is a drag of the system; it scrolls the tree by the edge zone when the tree takes the files. A rest of half a second next to a closed card, or the key E, opens the card. E closes again a card that this drag opened. A tree that is higher than its view has room under its last entry, so its last entry can reach the top of the view. The places come from the rules of the drop itself (`TreeDropRules`), so a bright entry always takes the drop. An entry that takes the kind of the dragged entry but refuses it by a rule (another layer of the composition also holds the entity, or the owner cannot hold the modifier) dims, takes no drop, and its tooltip gives the reason.

A collapsed entry that leads to a place for the dragged entry opens when the pointer rests on it for 0.5 s, so you can reach a place deep in the tree. `Tree.Expand` (E) during a drag opens the entry under the pointer at once, and a second E closes it again. An entry that was open before the drag stays open. An entry that the drag opened stays open after the drop and after a cancel. Escape ends the drag without a drop, also when the search box has the focus.

An entry can move inside its list. It can also move to a list of the same kind of another owner: an entity to another layer, a modifier to another entity, a filter or a texture to another owner of the same kind of list.

### The two hubs

The tree has two halves. Each half is a hub that owns small parts. A part has one job and its own state.

```
 MainWindow key bindings, toolbar, search box, inspector
            |  bind to
            v
 +------------------------------+     requests (hook calls)   +-------------------------------+
 |  ProjectTree  (state hub)    | --------------------------> |  PanelProjectTree (screen hub) |
 |  Tree                        | <-------------------------- |  Views/Tree                    |
 |  one ObservableObject,       |     hooks (TreeViewHooks,   |  one UserControl,              |
 |  six partial files           |      one set per view)      |  behaviors in Views/Tree/Input |
 +------------------------------+                             +-------------------------------+
            |  owns                                                       |  owns
            v                                                             v
   TreeSearch, TreeEdit, TreeOpenState, ...                 TreeKeyInput, TreeEntryClick, TreeMenus, ...
            |  read and write                                             |  read
            v                                                             v
   Project, PrefabManager lists, UndoManager (CMiX.Core)      PanelTreeEntries, EntryTree entries
```

- `ProjectTree` is the state hub. It is the one object that XAML binds. Its surface is in partial files, one for each concern. It holds the bound state and the commands. The parts hold the logic. The view uses its commands, the gate `CanRunTreeKey`, the `Tree.*` shortcuts and the requests. The view has no state of its own.
- `PanelProjectTree` is the screen hub. It builds one `TreeContext` and attaches its `TreeViewHooks` to the tree while it is in the visual tree. Its XAML declares the behaviors that do the work. It holds no logic.
- The state hub never touches the screen. When it needs the screen (reveal an entry, open a menu, start a rename, start a grab), it calls a hook action of the active view (`TreeViewSet.ActiveView`). `TreeScreenRequests` answers. `SearchFocusRequested` stays an event, because `TextBoxSearchTree` also answers when no tree view is attached.
- `TreeViewState` holds what the view knows: the pointer is over the tree, the tree has the focus, a text box has the focus, the focus is in another panel, the panel has the focus. The view pushes these values. Each view gives its own set of hooks. `TreeViewSet` holds them, picks the active view and reads the values. Two views can show one tree.
- Every key command goes through one gate, `CanRunTreeKey`, in `ProjectTree.Commands.cs`.

### Where the data comes from

A `TreeNode` is one entry. It wraps one `IControl` item of a `PrefabManager` list (a layer, an entity, a filter) or one `TreeGroup` (a list such as "Entities"). The entries follow their lists: an add, a remove or a move in the list changes the children of the entry. The tree never writes a model and never saves. It changes the project through the list methods (`AddItem`, `RemoveItem`, `MoveItemTo`, `DuplicateItem`). The undo goes through `UndoManager`, so a move in the tree is one undo step, as a move in a list.

An entry has small types: `EntryCounts` (the kind counts, the hidden count and the missing count, each one bubbles up to the parent) and `DragLook` (the look of an entry during a drag). The entry computes its own search look. The entry reports to the hub through the methods of `ITreeNodeOwner`, so the entry never holds the whole tree.

### The folders

- `Tree`: the hub `ProjectTree` and its parts. The rules, the layout math and the drag snapshots have one subfolder for each job. `Nodes` holds `TreeNode`, the groups and the counts. `Kinds` holds the kinds, their colours and icons, and their converters. `Add` holds the add catalogue. `Drag` holds one drag, its entries, its look, its note and the steps of a grab. `Drop` holds the drop rules. `Layout`, `Move` and `Entries` are the pure core of the view.
- `FileDrop`: the rules of the files from disk (`TreeFileDropRules`). The behavior, `TreeFileDropInput`, is in `Views/Tree/Input`.
- `Views/Tree`: the view `PanelProjectTree`, the entry `EntryTree`, the toolbar, the search field, the panel of the entries and the shared parts. `Views/Tree/Input`: the behaviors, with `Drag` (the drag, the grab and the drop of entries), `Focus` (the focus, the keys and the clicks) and `Scroll` (the scroll and the reveal of entries); the shared parts, the menus and the hints stay at its root. `Views/Shell/Menus`: the Add panel.

The hub, `ProjectTree`, in six partial files:

| File | Holds |
|---|---|
| `ProjectTree.cs` | The constructor, the root entry, the parts, `Roots`, `Shortcuts`, `Interface`, the hook queries, `Dispose`. |
| `ProjectTree.Commands.cs` | Every command as a `[RelayCommand]` method with its `Can...` method, `CanRunTreeKey`, `RefreshCommands`, `FocusTree`, `SearchFocusRequested`. |
| `ProjectTree.Cursor.cs` | `CursorNode`, `TargetNode`, `InspectedNode`, the cursor moves, and the order rule: the selection raises first, then the cursor moves. |
| `ProjectTree.Selection.cs` | `SelectedNode`, `Origin`, `Select`, `SelectByClick`, `SelectChain`, and the entries that Ctrl and Shift clicks add (`SelectedNodes`). |
| `ProjectTree.Search.cs` | `SearchText`, `IsSearchActive`, `SearchMatches`, the calls into `TreeSearch`. |
| `ProjectTree.Drag.cs` | `IsDragging`, `BeginDrag`, `EndDrag`, `CanDrag`, `CanDrop`, `Drop`, `DropBlock`. |

The parts of the hub, by what the user does:

| Group | Part | One job |
|---|---|---|
| Navigate | `TreeWalk` | Walks the entries: all entries, visible entries, parents, depth, find. |
| Navigate | `TreeOpenState` | Expands a branch, opens or closes a level, collapses all, collapses others, opens the parents of an entry. |
| Navigate | `TreeSearch` | The matches in tree order, the search marks of the entries, the move to the next or previous match. |
| Navigate | `TreeViewSet` | The attached views, the active view, the answers of all the hooks. |
| Edit | `TreeEdit` | Hide, show all. `ListEdit` duplicates, removes and moves one item. |
| Edit | `ListEdit` | Move up, move down, move to the top, move to the bottom. The entry menu uses the same moves. |
| Edit | `TreeAddCatalogue` | What an entry can take: `GroupsFor` for the Add panel, the toolbar + and Shift+A. |
| Edit | `TreeAddIds`, `AddableTypes`, `TreeIcons`, `TreeCategory`, `TreeGroup` | The fixed tables: add ids, labels, icons, kinds, the groups of an entry. |
| Drag | `TreeDragState` | Marks every entry with a `DragLook` while a drag runs. |
| Drag | `TreeDropRules` | The rules: where an entry can drop, and the drop itself. |
| Drag | `TreeDropText` | The words of a blocked move. |
| Drag | `TreeDrop` | The move as one undo step, the holders opened, the log entry on a block. |
| Drag | `TreeDropSlots` | The places that a grab steps through with the keys. |
| Drag | `TreeEntryOrder` | The last visible entry, the entry above, the composition of an entry. |
| Drag | `TreeFileDropRules` | Files from disk: which entry takes them and what they add. |

### The pure core, folders `Tree/Layout`, `Tree/Move` and `Tree/Entries`

The core has no Avalonia type. Most of it is records and static classes of pure functions.

- Snapshot. `TreeSnapshot.Of(roots)` copies the live `TreeNode` entries into `TreeEntry` records: key, node, depth, card, group, open, children. A `TreeEntryKey` identifies an entry: the object that the entry shows (the item, or the list of a group entry) and the key of its parent entry. The `TreeNode` is not the identity, because a move to another list builds new nodes, and one item can show under several layers.
- Layout. `TreeLayout.Of(snapshot, sizes)` gives a `TreePlace` for each visible entry: the top, the entry height, the height of its card area, the depth and the indent. An entry is full width, so a place has no x. `TreeSizes.Default` is an entry of 24, a gap of 2 (a pitch of 26) and an indent of 20 for each level. Each entry takes half of the gap above and below its box, so a press in the gap goes to the nearest entry.
- A group entry with no item is not in the snapshot. A drop Inside a card can still go to its empty list: the slot then targets the hidden group, and `TreeSlot.ShownTarget` is the key of the visible card that gets the outline.

### The drag

- `TreeSlots` lists every place in the visible tree where the dragged entry can land, from the rules of `TreeDropRules`, one slot for each list and index.
- `TreeCandidates` keeps the slots that the real drop takes for every entry of the block. It gives each one a `TreeCandidate`: the slot, the place of the moved entry, and the moved tree.
- `TreeLiveEntries` finds the entries of the live snapshot by key and by node, and the node of an item or a list. A drag makes it once for each set of candidates.
- `TreePick` picks the nearest candidate. The pointer x gives the depth: 24 px of pointer movement is one level, with a weight of 1.5 on x (`TreeDragNumbers`). The current candidate stays until another one is 6 px closer. A drag starts after 4 px.
- `TreeMove` gives the snapshot as if the block drops on the slot. An entry that the move does not change is the same object as in the live snapshot. `TreeCandidate` builds this snapshot and its layout only for the candidate that the drag shows, then keeps them.
- `TreeDrag` holds one drag: the candidates and the one that the pointer picks. `TreeDragLook` is the tree during the drag: the entries, the layout of the candidate, the light of each entry (`TreeEntryLight`) and the drop target.
- The entries slide to their places in the moved layout. The dragged entry snaps into its landing place. The entries where the drop can land, and their direct children, stay bright (`TreeBrightEntries`, `TreeLight`). The other entries dim to a fixed grey, never to an opacity. The line under the entries says where the entry goes (`TreeDragNote`).
- A rest of 500 ms next to a closed card, or the key `Tree.Expand`, opens the card (`TreeNearCard`, `TreeDragRest`). The key closes again a card that this drag opened (`TreeDragSession.ToggleNearCard`). The card stays open after the drop and after a cancel. The mouse wheel scrolls the tree during a drag, and the tree scrolls at its edges.
- A block: a drag of several selected entries moves them as one block (`TreeBlock`, `TreeDragNodes`). A slot is a candidate only when the drop takes every entry of the block. `TreeDrop.MoveBlock` reads every entry against the target before an entry moves, so a refused entry refuses the whole block. `ProjectTree.DropBlock` is one undo step.
- The drop selects the moved entries. A dropped card gets back the open state that it had before the drag, and the cards under it too (`TreeCardOpenState`). Escape cancels, and every entry slides back.
- The keyboard grab (`Tree.Grab`) steps through the same candidates with the keys (`TreeGrabSteps`). A pointer move past a distance gives the mark to the pointer (`TreeGrab.MouseTakeOver`).
- The tree has no Alt copy. A copy is Shift+D, then a drag.

### The entries, folder `Views/Tree`

- `PanelTreeEntries` is the panel of the entries. It builds an `EntryTree` control only for the entries in its entry window (`TreeEntryWindow`): the view of the scroller, and half a view above and below it. A scroll that stays inside a quarter of a view keeps the controls. `EntryOf` builds the control of an entry outside the window on demand, so a reveal, a focus or a rename finds it.
- `TreeEntryControls` holds the entry controls by key. An entry slides with a render offset (`TreeEntrySlide`): the entry gets its new top in the layout at once, and only its render moves for 160 ms, so a frame of the slide needs no layout.
- `TreeSurfaces` holds the card areas (`FrameTreeCard`) in the entry window, in tree order. The ZIndex of an area is `TreeLayers.CardArea` plus its depth, so an inner area draws over its outer area. It keeps the area of a card across the looks of a drag. An area whose card leaves the window waits hidden in `TreeSpareControls` for the next card. A card area shows only the drop target state: the hover and the selection mark the entry only. `FrameTreeOutline` is the one outline of the drop target, full width, in the kind colour.
- `TreeLayers` gives the ZIndex of each layer, from the bottom: card areas, entries, the cursor entry, the drop outline, the dragged entry. The entries take it from the styles of `EntryTree`.
- The entry uses the shared parts `TogglesRow`, `BadgesKindCount` (the icon of each kind with its count at its bottom right, white with an outline, and the orange Warning icon for a missing asset) and `TreeEntryBrush`. `TogglesRow` keeps its name: it is a horizontal strip of toggles inside an entry, not an entry.
- The other shared parts: `AnchoredEntry` and `FrameHold` keep an entry still while entries close, over a few frames. `TreeKeyHints` gives the key hints of each mode of the tree. `TreeTooltips` gives the tooltips of the entries. `TreeViewLifetime` runs a posted action only while the view is attached. `ToolbarProjectTree` is the toolbar over the entries. `TextBoxSearchTree` is the search field of the side panel.

The look of an entry is in `Views/Tree/EntryTree.axaml`. The converters `CategoryTone` and `KindIconBrush` are resources of `Shell/Themes/Converters.axaml`. The states of an entry come from the tokens `Entry...` and `Tree...` in `CMiX.UI/Themes/Tokens`. The lists and the menus share the `Entry...` tokens. An entry is ControlHeightMD (24) high. Each icon is in a square cell of the entry height. An entry with a state has its surface at full width. The classes `cursor`, `inspected` and `searchparent` come from bindings to the node, because the entries are reused.

- Rest: a faint band from the indent. Only the icon has the kind colour.
- Hover: the hover surface and a 3 px left mark in the kind colour at 45 %. A card header gets the same marks as an item. The children of a card stay at rest.
- Cursor (`TreeNode.IsCursor`): the rest band at full width and a neutral frame of 1 px inside the entry (`OutlineActiveBrush`), also on a selected entry. The frame and the drop outline frame the box of the entry, not the gap. The frame hides while the view has the class `dragging`.
- Selected: the selected surface, a 3 px left mark in the full kind colour, and a white name.
- Inspected (`TreeNode.IsInspected`): the kind colour at 18 % as the surface, 25 % on hover, and white text and toggles. A selected inspected entry keeps its left mark. The header of `PanelInspector` has the same tint.
- Search parent (`TreeNode.IsSearchParent`): a parent that the search shows only for a match below it has the dimmed look of a drag. A selected or inspected parent keeps its own look.
- Match letters: a match keeps its look, and the matched letters of its name have `AccentHoverBrush`. `TextBlockHighlighted` (`CMiX.UI`) draws them from `TreeNode.SearchHighlight`, in the name box and in the name of a group.
- Drag: an entry that cannot take the drop is dimmed, and the dragged entry has the dragged surface. The hover and the selection marks hide.

### The behaviors, folder `Views/Tree/Input`

Each part of the view is a `TreeBehavior : Behavior<PanelProjectTree>`. `PanelProjectTree.axaml` declares them in `Interaction.Behaviors`, in the order that they watch the tree. A behavior watches the `ProjectTree` of the DataContext while the view is in the visual tree (`OnWatch`, `OnUnwatch`). It finds a peer with `TreeContext.Part<T>()`.

| Group | Behaviors |
|---|---|
| Input and focus | `TreeViewStateInput`, `TreeScreenRequests`, `TreeFocusKeeper`, `TreePressFocus`, `TreeEntryClick`, `TreeKeyInput`, `TreeLastPointer` |
| Menus | `TreeMenus`, `TreeHints`, `TreeEntryTooltips` |
| File drop | `TreeFileDropInput` |
| Drag and grab | `TreeDragSession`, `TreeDragRest`, `TreeDroppedEntries`, `TreeEntryDrag`, `TreeGrab`, `TreeGrabInput`, `TreeAutoScroll` |
| Scroll | `TreeEntryReveal`, `TreeScrollAnchor`, `TreeEndRoom` |

### The clicks

The shared rule of an entry header is `EntryPressRules` in CMiX.UI. The keys of the tree are in `TreeEntryPressRule`.

- A click on the name selects the entry.
- A click on the empty area after the name or the badges selects the entry. A double click there opens or closes a card once.
- Ctrl and a click adds the entry to the selection or takes it out. Shift and a click selects the shown entries from the anchor of the selection to the entry. A Ctrl or Shift click does not open or close a card.
- A click on the chevron of a card opens or closes the card. A double click on the icon of a card opens or closes it. Neither changes the selection. The icons of an item are a part of the empty area.
- A double click on the name, or `List.Rename` (Ctrl+R), renames in place.
- A middle click selects and inspects.

### Where to go

| To change | Open |
|---|---|
| What a key does | `ProjectTree.Commands.cs`, then the part that the one-line method calls. Keys with the focus in the entries: `TreeKeyInput`. |
| The search | `TreeSearch`. Nothing else holds search state. |
| Which entry can drop where | `TreeDropRules`. The words of a refusal: `TreeDropText`. |
| How an entry looks during a drag | `DragLook` and `TreeDragLook`, then `EntryTree.axaml`. |
| What the Add menu shows | `TreeAddCatalogue` and `TreeAddIds`. |
| Where a menu or the Add panel opens | `TreeMenus`. |
| The focus after a click or a layout | `TreeFocusKeeper` and `TreePressFocus`. |
| The size or the pitch of the entries | `TreeSizes` and the `Tree...` tokens in `Geometry.axaml`. |

### The rules of the tree code

- No boolean flag parameter. Two named methods, or a small record such as `DragLook`.
- No tuple across a method boundary. A small record, such as `TargetPlace` or `RowSizes`.
- A part gets what it needs in its constructor. The constructor only assigns fields.
- The tests are the contract. A moved member keeps its name, or the tests take the new name in the same commit.

### The tree view

One view shows the `ProjectTree`: `PanelProjectTree`, a flat list of entries with a declarative drag. The entry Tree of the combo box of a side panel shows it (`PanelChoice.Tree`). Two side panels can show the tree side by side.

- The commands, the gate `CanRunTreeKey` and the search state are in `ProjectTree`. The view uses them and has no state of its own.
- During a drag the entries show the tree as if the entry were dropped on the nearest place (`TreeMove`). A rest next to a closed card opens it (`TreeDragRest`), and the line under the entries says where the entry goes (`TreeDragNote`).

### The keys of the tree

The keys of the tree are key bindings of `MainWindow`, not of the tree, so a click on another control does not stop them.

- `List.Rename`, `List.Remove`, `List.Duplicate`, `List.MoveUp` and `List.MoveDown` run `RenameSelectedByKeyCommand`, `RemoveItemByKeyCommand`, `DuplicateItemByKeyCommand`, `MoveItemUpByKeyCommand` and `MoveItemDownByKeyCommand` of `ProjectTree`. The `...ByKey` commands add `CanRunTreeKey` to the condition of the plain command. The toolbar buttons use the plain commands, without the conditions below.
- `CanRunTreeKey` is the one condition of every tree key of the window: `List.Add`, `Tree.Menu`, `Tree.Expand`, `Tree.CollapseOthers`, `Tree.Search` and the keys of the target entry. It is true when no drag runs (`IsDragging`), no text box has the focus (`IsTextBoxFocused`), and either the tree has the focus (`IsTreeFocused`), or the pointer is over the tree (`IsPointerOverTree`) and no other panel has the focus (`IsFocusInOtherPanel`). The view gives the four answers through `TreeViewHooks`. `IsFocusInOtherPanel` of a view is true when the focused control is outside the `PanelSide` of the view. The focus on the window itself, or on no control, is in no panel. With two views, the tree asks every view, and the focus is in another panel only when every view says so. During a drag, only `Tree.Expand` runs, with the focus anywhere but in a text box. A key binding checks the command at each key press, so no change event is needed.
- `Tree.Open` stays in the view, with Enter and the arrow keys (`TreeKeyInput`). They need the focus in the tree.
- `Tree.CollapseOthers` (Alt+E) runs `CollapseOthersCommand` with the same conditions and a target. The target is `ProjectTree.TargetNode`: the cursor entry, else the selected entry. The edit commands, `List.Add`, `Tree.Menu`, `Tree.Expand` and the toolbar use the same target (`TargetPlace`). The command calls the hook `CollapseOthers` of the active view. The view runs `CloseOtherEntries` itself (`TreeOpenState.CollapseOthers`). It opens the parents of the target (`TreeWalk.ParentsOf`), closes every other open entry that has children, and returns the closed entries. The target keeps its state. `TreeScreenRequests` calls `TreeScrollAnchor.CaptureEntry` for the target. When the entry is fully in view, `KeepStill` keeps it at its place while the entries close. Else `RevealEntry` runs after the close.
- `TreeFocusKeeper` gives the focus back to the entries. `focusIsInTree` is true while the focus is in the tree, and also when it goes from the tree to no control. After a lost focus, and after a layout that took away the focused entry, `GiveTheFocusBack` runs: when no control has the focus, the entry of the node, else the selected entry, takes it. A control that has the focus is left alone. `TreePressFocus` gives the focus back after a press on a toggle, and a press beside the entries focuses the cursor entry.
- `Tree.Expand` (E) during a drag runs `ProjectTree.ToggleExpandTargetCommand`, as outside a drag. While `ProjectTree.IsDragging` is true, the command calls `ProjectTree.ToggleDragEntry`, which the view sets to `TreeDragSession.ToggleNearCard`. It opens the closed card next to the landing place at once, or it closes the card of the landing place when this drag opened it. A card open before the drag stays open. A card that the drag opened stays open after the drop and after a cancel.

### The search of the tree

The search field is always shown while the panel shows the tree: it is in the bar of the panel, at the right, on the line of the button that picks what the panel shows. `Tree.Search` (Ctrl+F) puts the focus in the field and selects its text. It works on the condition of every tree shortcut (see Keyboard shortcuts). An entry matches when its name or its kind holds the text, with no regard to case, so a renamed Echo filter is found by "Echo". While the field holds text, the tree shows only the matches and their parents, and a match has a mark. A cross inside the field at its right empties it.

The parents of the matches show open, but the search does not open or close any entry. When the text is empty again, every entry shows its own open state again. The selection does not change. The parents of the selected entry and of the cursor entry open then, and the tree shows the cursor entry, so you can go on with it. With no match, the tree shows the line "No match".

Enter in the field moves the cursor entry of the tree to the next match, and Shift+Enter to the match before. At the last match, the next one is the first. The selection does not change, and the focus stays in the field. Down puts the focus in the tree on the cursor entry, and Enter there selects the entry. Escape clears the text, and Escape in an empty field gives the focus back to the entries.

Text in the field means that the search is on. Down, a click on an entry or a move to another panel keeps the text, and the tree stays filtered. While the focus is not in the field, its border has the accent color, and with the focus in the tree the footer shows "Esc clear search" and "Ctrl+F edit search". Escape in the tree clears the search: the focus and the cursor entry stay, and the parents of the cursor entry stay open. A grab, an open menu and a rename take Escape first. With no search, Escape in the tree does nothing. `Tree.ClearSearch` (Alt+F) clears the search from anywhere and puts the focus on the cursor entry.

There is no search during a drag of an entry. The box takes no text and Ctrl+F does nothing. During a search, no entry drag and no grab starts, but you can still drop a file on the shown entries.

The state hub holds the search. The view shows it.

- `ProjectTree.SearchText` holds the text. `RefreshSearch` walks the tree and sets `TreeNode.IsSearchMatch` and `TreeNode.HasSearchMatchBelow` (`ShowSearchLook`, `TreeSearch.ShowLooks` and `ClearSearchLook` raise only the properties that change). It runs when the text changes, from `ListChanged` (an add, a remove, a move or a replace of a list), and after a rename (`TreeNode.OnHeaderChanged`). With an empty text and no match before, it returns at once.
- An entry matches when `SearchRules.MatchesAny(text, Header, kind label)` is true (`TreeNode.ShowSearchLook`). `SearchRules` (`CMiX.UI/Search`) is the one rule of every search field: the tree, `ListGroupedSearch`, `ListPickerSearch` and `ComboBoxSearch`. It is `OrdinalIgnoreCase`. An empty query matches every text. The kind is `AddableTypes.LabelOf` of the type of the item, the label of the Add panel, kept in `kindLabel`. A group entry matches on its header only, and only when an entry under it matches: an empty group entry does not show (`TreeSearch`). `SearchMatches` holds the matches in tree order, and `SearchMatchCount` their number.
- The entries are reused. An entry control whose entry leaves the entry window goes to `TreeSpareControls<EntryTree>`, hidden (`IsVisible` is false, `DataContext` is null). An entry that comes into the window takes a spare control first, and a new control only when no spare is left. A focused control is not kept as a spare. The card frames use the same pool (`TreeSpareControls<FrameTreeCard>`) and paint by depth: `ZIndex` is `TreeLayers.CardArea` plus the depth, so an inner card is over an outer card. The spares go with the panel. The pattern is the recycle pool of the Avalonia `VirtualizingStackPanel`. Every reader of the panel children skips a hidden spare.
- While a search runs, every parent of a match has `HasSearchMatchBelow`, up to the root entries. A match has it only when an entry under it matches too. Every entry takes part, also an entry under a closed entry. `TreeSearchFilter.Matches` reads them: the view shows only the matches and their parents, and shows the parents open.
- The look of the search. A match keeps its normal look. `TreeNode.SearchHighlight` is the trimmed text for a match, else null. `TextBlockHighlighted.HighlightText` (`CMiX.UI/Controls/Texts`) takes it, finds the letters with `SearchRules.MatchIn` in its text, white space ignored, and draws them in `AccentHoverBrush`, in the name box of an item (`TextBoxEditable.HighlightText`) and in the name of a group. A match on the kind label only has no matched letters. The edit of a name shows no highlight. `TreeNode.IsSearchParent` is true for a parent that holds a match and does not match itself. The entry binds it to the class `searchparent` and takes the dimmed look of a drag, unless it is selected or inspected. The kind count badges (`BadgesKindCount`) follow `IsExpanded` of the node, not the open state of the filter: a closed parent that the search shows open keeps its badges.
- `TreeSearch` holds the matches. The search never changes `IsExpanded`. When the matches change during a search, the cursor goes to the first match (`MoveCursorTo`, which calls the hook `RevealEntry` of the active view). With no match, the cursor stays. The selection never changes. `MoveCursorToNextMatch` and `MoveCursorToPreviousMatch` move the cursor through the matches. When the search ends, `KeepTargetsInView` opens the parents of the selected entry and of the cursor entry (`TreeOpenState.OpenParents`), and the view reveals the cursor entry. The other entries show their own open state again. A focused entry that the filter hides loses its control, and `TreeFocusKeeper` gives the focus to the cursor entry during a search.
- The view: `TextBoxSearchTree` is the field, in the bar of `PanelSide` at the right. The bar shows it only for the `TreePanelChoice` (a data template of the choice), with the `ProjectTree` as its data context. Its width is the token `TreeSearchWidth`. The field is the shared `TextBoxSearch` with `ShowsClear`: a clear button with the theme `ButtonIconClose` (no background) is inside the field at its right while it holds text, and the text always stops before its place. A click empties the text and keeps the focus in the field. There is no number of matches in the view. `ProjectTree.FocusSearch` (`FocusSearchCommand` on `Tree.Search`, Ctrl+F) raises `SearchFocusRequested`, and the field takes the focus and selects its text. The window binding runs on the condition of every tree key (`CanRunTreeKey`). Enter runs `MoveCursorToNextMatch`, and Shift+Enter `MoveCursorToPreviousMatch`. The cursor goes to the match, and the hook `RevealEntry` brings its entry into view. The selection does not change, and the field keeps the focus. Down runs `ProjectTree.FocusTreeCommand`. Escape runs `ProjectTree.LeaveSearch`: it clears the text, and in an empty field it runs `FocusTree`. `FocusTree` gives the focus to the target entry (the hook `FocusTree` of the active view).
- The way out of the search: `ProjectTree.IsSearchActive` is true while the text holds more than spaces (`searchActive` of `RefreshSearch`). `ClearSearchText` empties the text. Escape in the entries runs it (`TreeKeyInput`, after the drag check and the name box check; a grab and a menu take Escape before the tree sees it). `ClearSearchCommand` on `Tree.ClearSearch` (Alt+F) runs `ClearSearchText` and `FocusTree`. It does not have the condition of the tree keys: it runs while `IsSearchActive` and not `IsDragging`, also from a text box. A grab handles every key at the window, so Alt+F does nothing during a grab. The XAML of `TextBoxSearchTree` binds the class `filtering` of the field while `IsSearchActive` and the focus is not in the field: the border of the field has `AccentBrush`. `TreeHints.Mode` is `Filter` while `IsSearchActive` and the focus is in the view: the key hints start with Esc "clear search" and `Tree.Search` "edit search". The main menu has no access key on F (`ProjectTreeSearchExitTests`).
- During a search, no entry drag and no grab starts. A file drop still works on the shown entries. A search with no match shows the line "No match" (`ProjectTree.HasNoSearchMatch`).
- No search during a drag: the setter of `ProjectTree.IsDragging` raises `IsDragging` and the `CanExecuteChanged` of `FocusSearchCommand`. During a drag, the command cannot run, `FocusSearch`, `MoveCursorToNextMatch` and `MoveCursorToPreviousMatch` do nothing, the field is read-only (`TextBoxSearch.IsReadOnly`), and so its clear button is disabled. Escape in the field ends the drag through `LeaveSearch` and `TreeViewSet.CancelDrag`, which the view sets to the cancel of `TreeEntryDrag` and `TreeGrab`.

### The tests of the tree

The tests of the tree have `Tree` in their name. Run them with:

    dotnet test CMiX.Studio.Avalonia.Tests\CMiX.Studio.Avalonia.Tests.csproj --filter "FullyQualifiedName~Tree"
    dotnet test CMiX.UI.Tests\CMiX.UI.Tests.csproj --filter "FullyQualifiedName~TreeTokensTests"

The second line runs the tests of the tokens of the tree.

## Engine preview

The user picks Preview in the list of a side panel. The panel shows the image that the engine sends.

### The path

1. The engine sends the final image with the vvvv `SpoutSender`. The name of the sender is `CMiX Preview`.
2. `SpoutSenderInfo` reads the 280 bytes of the sender info from Spout shared memory: handle, width, height and format.
3. `SpoutTextureCopy` opens the texture of the sender and copies it into its own texture with a keyed mutex. Avalonia refuses a texture with no keyed mutex.
4. `PreviewReceiver` reads the sender at each tick and sets the problem. `PreviewImage` imports the copy into Avalonia and updates one surface. Both are singletons. The receiver is exposed as `Main.Preview`.
5. Each `PanelPreview` shows the surface with its own visual. Two panels on Preview show the same image.

The code is in `CMiX.Studio.Avalonia/Preview` and `CMiX.Studio.Avalonia/Views/Preview`.

### The limits

- The Studio and the engine run on the same machine and on the same GPU.
- The format is R8G8B8A8 only (DXGI formats 28 and 29).
- The Studio copies once per frame of the Studio, so the preview follows the refresh rate of the monitor.
- The Studio takes no Spout lock. It never blocks the engine. A torn frame is possible.
- In headless and in software mode, Avalonia gives no GPU interop. The panel shows a message.

### The engine side

In `CMiX_ENGINE.vl`, the final texture goes to `ChangeFormat` with `R8G8B8A8_UNorm_SRgb`, scaled down to the preview size. Then it goes to `SpoutSender` with the name `CMiX Preview`.

### The messages

`PreviewReceiver.Problem` is a `PreviewProblem`. Each change writes one line to the Log. The panel shows the message while the problem is not `None`.

| Problem | Message | When |
| --- | --- | --- |
| `NoSender` | No image from the engine (sender CMiX Preview) | The engine does not run, or the patch has no `SpoutSender`. |
| `WrongFormat` | The engine sends a format that the preview cannot show. Send R8G8B8A8. | The format of the sender is not 28 or 29. |
| `OtherGpu` | Cannot open the engine image. Run the engine and the Studio on the same GPU. | The Studio cannot open the texture of the sender, or the sender is on another GPU. |
| `NoGpuPreview` | No GPU preview in this rendering mode. | Avalonia has no GPU interop, or the Studio cannot make its D3D11 device. |
| `Failed` | The preview stopped on an error. See the Log. | A tick throws, the import of the image fails, or the copy fails (a preview texture that cannot be made, an abandoned mutex). The Log line has the reason: the message of the error, or the size of the image that does not copy. |
| `DeviceLost` | GPU device reset. The preview restarts automatically. | The GPU device of the Studio or of the copy is lost. The next tick gets the GPU objects again. |

### The tests

The tests are in `CMiX.Studio.Avalonia.Tests/Preview`. The tests that need a GPU use `[GpuFact]`. They skip when no hardware D3D11 device exists.

## Modulators

### Redis addresses

The Settings panel holds the list of Redis addresses of the project. Click an address to edit it. The buttons at the side add, remove and move addresses. The project file stores the list.

The Redis Float modulator selects one address of the list in its combo box. It has one float output, `Value`. Assign a value to it in the same way as to any other modulator output. The entry of the assign menu shows the address text, or `Value` when the modulator selects nothing. A change of the selection keeps the assignments. The Reset menu of the combo box clears the selection. When you delete the selected address, the selection clears and the values bound to the modulator go back to normal in the same undo step.

Each Redis Float modulator has one range with the start values 0 and 1. The vvvv side maps the Redis value of the selected address into the range. The range stays when you select another address.

The Redis Bool modulator selects an address in the same way. It has one bool output, `Value`, for a bool such as the Play or the Do Seek of a player. It has no gain. The vvvv side decides how the Redis value becomes a bool.

The Redis Int modulator selects an address in the same way. It has one int output, `Value`, for a whole number such as the Seek Target of a player or the Count of a modifier. It has no gain. The vvvv side decides how the Redis value becomes an int.

The ID of the list comes from the ID of the project, so the Studio and the engine have the same one.

### FFT modulator

The FFT modulator reads one track of the FFT signal. The track index selects the track. It has four float outputs, `Bass`, `LowerMid`, `HigherMid` and `High`. Each band has one range with the start values 0 and 1. The vvvv side maps the band value of the track into the range of the band.

## Curves

A curve is one `GenericValue<Curve>`. The ColorCurves filter has one value per channel: `Master`, `Red`, `Green`, `Blue` and `Alpha`. The Curve modulator has one value, `Curve`. A curve syncs and undoes as every value. A drag of a point is one undo step.

### The value

[`Curve`](../CMiX.Core/Curves/Curve.cs) is a list of [`CurvePoint`](../CMiX.Core/Curves/CurvePoint.cs). Each point has `X`, `Y`, a `Shape` and a `Bend`. A curve has two points at least. X goes from 0 to 1.

The shape of a point is a [`CurvePointShape`](../CMiX.Core/Curves/CurvePointShape.cs). It means the same in both axes of the editor:

| Shape | Meaning |
|---|---|
| `Smooth` | A soft curve passes through the point. |
| `Corner` | A straight line with a kink at the point. Alt+drag bends the segment that starts at the point. |
| `Hold` | The value stays the same up to the next point. |

[`CurveMath`](../CMiX.Core/Curves/CurveMath.cs) gives the value of a curve. `ToneAt` reads a tone curve. `TimeAt` reads a time curve. [`CurvePresets`](../CMiX.Core/Curves/CurvePresets.cs) holds the preset lists `Tone` and `Time`. Each entry is a [`CurvePreset`](../CMiX.Core/Curves/CurvePreset.cs).

### The control

[`EditorCurve`](../CMiX.UI/Controls/Curves/EditorCurve.cs) draws the graph and reads the input. [`CurveEdit`](../CMiX.UI/Controls/Curves/CurveEdit.cs) holds the points and the selection. [`CurveText`](../CMiX.UI/Controls/Curves/CurveText.cs) makes the text of copy and paste.

CMiX.UI cannot reference Core. So the control has its own [`CurvePoint`](../CMiX.UI/Controls/Curves/CurvePoint.cs) and its own math in [`CurveEditMath`](../CMiX.UI/Controls/Curves/CurveEditMath.cs). [`CurveMathParityTests`](../CMiX.Studio.Avalonia.Tests/Shell/Editing/CurveMathParityTests.cs) keeps the two maths equal.

The input of the editor:

- A click adds a point. Ctrl+click adds it on the grid. A drag moves the selected points. Shift+click selects more points.
- Shift+drag moves the points by a tenth of the drag, as on a DragValue. Ctrl+drag puts the points on the grid.
- Delete removes the selection. The arrows nudge it. Shift+arrow nudges by the big step.
- Alt+drag bends a Corner segment, in the time axis.
- Comma and period change the grid.
- Ctrl+C and Ctrl+V copy and paste the curve.
- A right click opens the menu of the value: Reset, Copy, Paste, then the presets.

The keys are in the shortcut scope `Curve`. [`CurveGestureDefaults`](../CMiX.UI/Controls/Curves/CurveGestureDefaults.cs) holds the default keys. The user remaps them in Preferences. The keys act only while the editor has the focus.

### The bridge

[`CurveEditSync`](../CMiX.Studio.Avalonia/Shell/Editing/CurveEditSync.cs) keeps the points of the editor and the Core value equal in both directions. [`EditorCurveValue`](../CMiX.Studio.Avalonia/Views/Curves/EditorCurveValue.axaml) takes the value in its `Value` property. It builds the sync, and it adds the row of shape toggles. The views [`ColorCurves`](../CMiX.Studio.Avalonia/Views/Texturing/Filters/ColorCurves.axaml) and [`CurveModulator`](../CMiX.Studio.Avalonia/Views/Modulation/Modulators/Timed/CurveModulator.axaml) use it.

The ghost curves of Red, Green and Blue have the dimmed color of their channel (`ColorCurvesGhostBrushesConverter`). The ghost curves of Master and Alpha are gray. The `Channel` of the filter is view state. It writes no undo step and no message.

### The strip and the shader

[`CurveStrip.Floats`](../CMiX.Core/Curves/CurveStrip.cs) bakes the five curves of [`ColorCurves`](../CMiX.Core/Texturing/Filters/ColorCurves.cs) into one strip of 256 texels. Each texel has four floats. Texel `i` holds `x = i / (W - 1)`. R is `red(master(x))`, G and B follow the same rule, and A is `alpha(x)`.

The shader [`CMiXColorCurves_TextureFX.sdsl`](../CMiX.Engine/shaders/TextureFX/Filters/CMiXColorCurves_TextureFX.sdsl) reads the strip with `LookupCurve` in [`CMiXGradientLookup.sdsl`](../CMiX.Engine/shaders/TextureFX/Common/CMiXGradientLookup.sdsl). `LookupCurve` samples the center of the texel. The curve acts on the encoded color, so the shader encodes before the lookup and decodes after it.

### The Curve modulator

[`CurveModulator`](../CMiX.Core/Modulation/Modulators/Timed/CurveModulator.cs) plays the time curve on the beat. It has the modes Loop and Once. Loop plays the curve again and again. Once plays it one time when the user presses Play.

The length of the curve in beats comes from `BeatIndex`: 2 to the power of the index. In Seconds it is the `Seconds` value. [`CurveTimeGridConverter`](../CMiX.Studio.Avalonia/Views/Modulation/Modulators/Timed/CurveTimeGridConverter.cs) gives the editor a [`TimeGrid`](../CMiX.UI/Controls/Graphs/TimeGrid.cs): the length, the band steps, the most bands and the cells of a unit. The graph draws every other band darker, with the start of each band as a label. [`GraphBands`](../CMiX.UI/Controls/Graphs/GraphBands.cs) draws the bands, the cell lines and the labels. The step editor uses it too, with `TimeGrid.Steps(count)`: a band is 4 steps, and it has no labels. `Center` and `Width` scale the output.

The playhead of the editor shows in Loop only. It reads the steady `Phase` of `BeatAnimations` through the animated value of the master beat. The playhead follows the clock of the Studio, not the phase of the engine.

### The Step modulator

[`StepModulator`](../CMiX.Core/Modulation/Modulators/Timed/StepModulator.cs) plays a pattern of 2 to 64 steps. It plays one step for each loop of its `Timing`. `Steps` is a `GenericValue<StepPattern>` that always holds 64 values from 0 to 1. `StepCount` shows the first values only. A smaller count keeps the other values. `Direction` is a `StepDirection`. `Bipolar` is a look only.

The chain is the chain of the Curve:

| Layer | Type | Job |
|---|---|---|
| Core | [`StepPattern`](../CMiX.Core/Modulation/Modulators/Timed/StepPattern.cs), [`StepPatternMath`](../CMiX.Core/Modulation/Modulators/Timed/StepPatternMath.cs) | The value, and the math that the engine and the Studio both call. |
| CMiX.UI | [`StepsEdit`](../CMiX.UI/Controls/Steps/StepsEdit.cs), [`EditorSteps`](../CMiX.UI/Controls/Steps/EditorSteps.cs) | The values, the count and the active bar. The control draws the bars and reads the input. |
| Studio | [`StepsEditSync`](../CMiX.Studio.Avalonia/Shell/Editing/StepsEditSync.cs), [`EditorStepsValue`](../CMiX.Studio.Avalonia/Views/Modulation/Modulators/Timed/EditorStepsValue.axaml) | The sync of both directions, and the view with the tools under the graph. |

The input of the editor:

- A drag moves only the pressed bar, as a `SliderCMiX` does. Shift makes it fine. Ctrl snaps it to a tenth. A right press puts the value back. [`DragRun`](../CMiX.UI/Values/DragRun.cs) holds the running value.
- Alt and a drag paints. Each bar under the pointer takes the height of the pointer. The cursor stays shown ([`DragGesture.StartWithCursor`](../CMiX.UI/Values/DragGesture.cs)). One paint is one undo step.
- A click makes the bar active. The value of the active bar is the field under the graph, next to `StepCount`.

The four directions are Forward, Backward, PingPong and Random. `StepPatternMath.IndexAt(count, direction, cycle)` gives the step of a cycle. It clamps the count from 1 to 64. Random is a fixed hash of the cycle, so every peer plays the same step.

`Bipolar` changes the look only: the bars grow from the middle line. The stored value stays from 0 to 1. The output is `Center + (v - 0.5) * Width`, made in the engine.

The light bar is the step of `PlayheadAt`. It follows the clock of the Studio through `Timing.LoopsAt`, so it can differ from the step that the engine plays, as the playhead of the Curve.

### Timing, the LFO and the Random

[`Timing`](../CMiX.Core/Tempo/Timing.cs) is the part that holds the `Timebase` (Beats or Seconds) and the `Seconds` of a modulator. `LoopPhaseAt` gives the place in the loop: the phase of the beat in Beats, the clock wrapped on `Seconds` in Seconds. `LoopsAt` gives the number of whole loops since the last Resync, from the clock of the Studio. The Curve modulator, the Step modulator, the LFO and the Random have one. [`PanelTiming`](../CMiX.Studio.Avalonia/Views/Modulation/Modulators/Timed/PanelTiming.axaml) shows it: the Timebase list, then the beat panel or the Seconds field. Its DataContext is the modulator, because the beat panel binds to the modulator.

[`LFOModulator`](../CMiX.Core/Modulation/Modulators/Timed/LFOModulator.cs) and [`RandomModulator`](../CMiX.Core/Modulation/Modulators/Timed/RandomModulator.cs) follow the beat or the seconds. They are in the `Timed` folder with the Curve and the Step, the modulators of `TimedModulatorBase`. `Signal` holds the FFT and the Integrator. There is no Beat LFO and no Beat Random. `LegacyTypeNames` opens their old models as an LFO and a Random. The output of the LFO is `Value`, then `Cycles` and `Gate`. `Phase` moves the LFO along its wave, from 0 to 1.

The LFO card shows the wave in a read-only `EditorCurve` (`IsReadOnly`): no press, no key, no menu, no focus and no point marks. [`WaveCurve`](../CMiX.Core/Modulation/Modulators/Timed/WaveCurve.cs) gives the curve of the `WaveType`, bent by the Easing through `TweenerFloat32` of VL.CoreLib, the easing that the engine uses. The graph clips Back and Elastic easings to its box. The output does not clip.

## Sync over Redis

### The three parts

A sync has three parts: the Studio, one or more engines, and one Redis server.
A **peer** is one running process that connects to Redis: the Studio, one vvvv
engine, or one CMiX.Console.

Redis is the source of truth. All peers connect to Redis. No peer connects to
another peer.

There is one writer. Only the Studio appends to the stream and writes the
snapshot. Engines read and apply. An engine never appends and never pushes.

### The keys

All keys live under one prefix. The default prefix is `cmix:default`. Give each
show its own prefix if several shows share one server.

| Key | Type | Content |
|---|---|---|
| `{prefix}:updates` | stream | one entry per message, field `env` with the MessagePack bytes of a `MessageEnvelope` |
| `{prefix}:snapshot` | hash | `model` (the MessagePack bytes of the `ProjectModel`), `streamId` (the stream position the model is valid for), `writtenBy` (the peer ID), `writtenAt` (the UTC time), `protocol` (`SyncProtocol.Version` of the writer, 1 when missing). A write replaces the whole hash |
| `{prefix}:tail` | string | the ID of the newest entry, written in one step with the entry |
| `{prefix}:peers:{peerId}` | hash with a 6 s TTL | `name`, `role`, `host`, `lastAppliedId`, `protocol` |
| `{prefix}:wake` | pub/sub channel | an empty message after each append, to wake the readers |

### The rules

**Send.** The messenger gives the message to the peer. A transaction ends with one message: a `MessageTransaction` when it holds two or more. A peer that is not a
writer drops it. A writer wraps the message in an envelope with its peer ID and
a new message ID, serializes the envelope, and puts the bytes in one queue. One
task appends the entries in queue order, so a slider drag keeps its order. A
failed append waits 500 ms and tries the same entry again. The queue appends
only while the peer is joined and connected, and not during a push. The edits of a push
wait and go out after the project. Each edit carries the position of the Studio. Redis
refuses an edit, a snapshot or a trim when its tail is below that position. A Lua script
(`RedisScripts`) checks it and writes in one step. The entry of a push is never refused.

**Receive.** One follower task reads the entries after the last applied
position. It waits for the wake signal, or for 250 ms, whichever comes first.
The follower skips an entry that the peer sent itself, but it still moves its position
forward. The peer also skips an entry with a message ID that it applied before.
It remembers the last 1000 message IDs for this. The follower applies one read
batch, up to 256 entries, in one action on the dispatcher. On the Studio that
is the UI thread. On the vvvv engine it is the mainloop.

**Join.** The peer reads the snapshot and applies the model. It then replays
the stream from the snapshot position to the tail, in batches of 256 entries.
The replay after a snapshot also applies the entries that the peer sent itself, because the snapshot can be older.
Then it starts the follower. An engine joins by itself and tries again until it
succeeds.

**Push.** Only the Studio pushes. It drops the queue, captures the loaded
project, appends it as one snapshot entry, writes the snapshot key with the ID
of that entry, and trims the stream to that ID. The running peers get the
entry. A late peer gets the snapshot. A push that fails while the Studio is connected
shows "Not in sync". A push that fails in an outage is sent again at the reconnect.
A project that the user opens during a push is pushed after it.

**Pull.** Only the Studio pulls, and only while it is not joined. A pull is a
join: the Redis state replaces the loaded project. A pull of older data also pushes (see Gap).

**Compaction.** Only the Studio compacts. After a structural edit it writes a
new snapshot at once. A `MessageTransaction` is structural when one of its parts is. After a value change or a selection it writes a new snapshot 5 s later.
More of these messages in that window do not restart the timer. The compactor then
trims the stream. It keeps every entry that is younger than 60 s, so a peer
that lags a little does not lose entries. The compactor waits with the capture
while own entries are not applied yet, so the snapshot position is never below
the entries of the edits that the snapshot holds.

**Gap.** A peer has a gap when the snapshot position is ahead of its own
position, and the oldest entry in the stream is newer than its own position.
The entries in between are trimmed, and only the snapshot has the state. An
empty stream has no gap. A tail below the own position is older data, for example
after Redis restarts on an old file. Every peer checks both on each store check.
On older data the Studio and the engines keep their project and leave the joined state.
An engine joins again when the tail is above its position again, after a push.
A pull of older data pushes the project at once, before any edit, so it reaches every engine. When that push
fails, the Studio shows "Not in sync" and the next pull pushes again. A start check that finds the same project in
older data pushes it too. A joined Studio that sees an engine ahead of the tail, for example after a restart of the
Studio or a clock that went back, pushes the project one time more. After a gap an engine joins again by itself from the store. The Studio keeps
its project, leaves the joined state and shows "Not in sync", until the user pushes or pulls. A push that waits
for its retry goes first. Data of another version shows "Update needed" or "Older data in Redis".

**Stale pause.** A follower that made no read for 30 s checks the gap before it
applies anything. This catches a process that was suspended.

**Reconnect.** The Redis client reconnects by itself. The follower waits with a
backoff from 1 s to 10 s and checks the gap before it reads again. It never replaces
the project of the Studio. A joined Studio runs the store check before it shows "Connected" and sends
the edits of the outage, so no edit hides older data. A reconnect
wakes the follower, so it does not sleep out the backoff. An engine that shows a project
runs the store check first, then it reads on, joins or waits. A compaction that
failed during the outage runs again when the store is back. A push of a joined
Studio that failed stays pending, and the Studio pushes again with the state
at the reconnect. A Stop and a Start forget it. The Studio also
writes the snapshot again when the store check finds no snapshot, for example
after a Redis restart without the data.

**Store check.** Every peer writes its own peer key every 2 s with a 6 s TTL. The
Studio reads the peer list and shows the lag of each peer, the difference
between the tail and the position of that peer. Engines do not read the list.

**Follower.** After a join or a push that failed, a joined peer reads again. It
checks the gap first.

**Start check.** The Studio runs a check after it connects. On an empty store it
pushes without a click, because there is no show to lose. When the stored state
equals the loaded project, the Studio is in sync and empties the queue. In every other case the state
shows "Not in sync", sending is blocked, and the user clicks Push or Pull.

**Protocol.** `SyncProtocol.Version` is the version of the data in the store. A peer
loads only a snapshot of its own version, and it ignores a message of another version. A peer of an older version ignores a `MessageTransaction`. On a newer one it shows "Update needed", until the store holds
a version that it can load. On an
older one it shows "Older data in Redis": the Studio can push over it and cannot pull, and
an engine joins by itself after the push.

**Type names on the wire.** MessagePack writes assembly-qualified type names. A move of a message type or a model type
between projects changes the wire. Studio and engine update together, and `SyncProtocol.Version` goes up.

**In sync.** A peer is in sync when it is connected, joined, and its position
equals the tail.

**The UI and the engine mainloop.** No Redis call runs on the UI thread. The
one accepted UI pause is the apply of a large snapshot, because the controls
are bound to the UI. The engine patch uses one `EngineHost` object. `Create`
makes it. `Start (Options, Read Batch)` builds the services and starts the
engine peer with a `MainloopQueue`. The getters `ServiceProvider` and
`MainloopQueue` give the rest of the patch what it needs. `Start` runs once,
and a second call throws. The patch drains the queue once per frame with
`Drain`. Every apply, every event and every property change of the peer then
run on the mainloop. The read batch is the number of entries that one such
action applies. The default is 256. A larger value gives a faster catch-up and
a longer frame. A patch that stops draining stalls the peer. `Dispose` calls
`SyncPeer.Stop` and then `Close` on the queue, so the peer stops at once. `Stop`
ends the `SyncRun` of the last `Start`. The `Dispose` of the patch must call it. `CMiX.Console` has no mainloop, has no
`EngineHost`, and applies inline.

### The Studio settings file

The Studio reads `studio-settings.json` from the directory of its executable.
The file holds a `Redis` object with nine fields:

```json
{
  "Redis": {
    "Ip": "127.0.0.1",
    "Port": 6379,
    "Database": 0,
    "UseCredentialManager": false,
    "CredentialName": "",
    "User": "default",
    "Password": "",
    "KeyPrefix": "cmix:default",
    "PeerName": "Studio"
  }
}
```

A missing file, an empty file or a broken file gives the fallbacks. An empty
field gives the same fallback:

| Field | Fallback |
|---|---|
| `Ip` | `127.0.0.1` |
| `Port` | `6379` |
| `Database` | `0` |
| `UseCredentialManager` | `false` |
| `CredentialName` | empty |
| `User` | `default` |
| `Password` | no password |
| `KeyPrefix` | `cmix:default` |
| `PeerName` | `Studio` |

When `UseCredentialManager` is true and `CredentialName` is not empty, the Studio
reads the generic credential with that name from the Windows Credential Manager.
The user name and the password of the credential replace `User` and `Password`.
When the credential does not exist, the file values apply. The sync panel shows
the user name and its source in the Redis line: `from file`,
`from credential <name>`, or `from file, credential <name> not found`. The
Sync page of Preferences disables User and Password while the toggle is on and the
name is not empty.

The password of a generic credential is stored as UTF-16, the form that the
Control Panel and `cmdkey` write. A credential that another tool stored as UTF-8
reads wrong. Example:

    cmdkey /generic:cmix_redis /user:alice /pass:secret

The same file holds an `Interface` object (`InterfaceSettings`, read and written by `InterfaceState`):

```json
{ "Interface": { "ShowKeyHints": true, "Areas": { "Choice": "Tree" } } }
```

`Areas` is the tree of the areas of the main window (see The areas). A save of one key keeps the other keys of the
file, also the `Redis` object.

### Preferences

Edit > Preferences opens `WindowPreferences`, an OS window that the main window owns, in the middle of the main window.
It is a window and not a popup, so the user can copy a value from another application while it stays open, as in Blender.

- What goes in Preferences: a setting of the user or of the machine. It is saved in `studio-settings.json` or in its own
  file, never in the `.cmix` project.
- What stays on the main UI: the data of the project, and the live state of a show (the sync status, Push and Pull).
- The pages and the state that each binds: Interface (`InterfaceState`), Keymap (`ShortcutTable`), Sync (`SyncSetup`).
  `Preferences` holds these three and the selected `PreferencesPage`. A change applies at once. There is no OK.
- The rules of the window: `MainWindow` shows one `WindowPreferences` on `Preferences.OpenRequested`, or activates the
  open one. A button in a page never closes it. The close button of its title bar and Escape close it. A drag of the
  title bar moves it. `WindowOwned` gives the title bar, the moves and the first size of the pages, `WindowOwnedWidth` and
  `WindowOwnedHeight`. The window has no least size. `WindowOwnedOpener` keeps one window open. `WindowLog` uses the same two types.
- The look: the section strip is on `SurfaceWindowBrush`. The class `text` of `TabControlVertical` gives the page
  `SurfacePanelBrush`. Each page groups its settings in `ExpanderIndented` cards on `SurfaceCardBrush`.
- The load rule of the Sync page: `SyncSetup.LoadConnectionOnce` loads the saved values at the first show of the page.
  The typed values stay when the window closes. Revert (`LoadConnectionCommand`) loads the saved values again.
- To add a page: add a value to `PreferencesPage`, add a `TabItem` to `DialogPreferences` in the same order, and show a
  state that `Preferences` holds. Add a test to `DialogPreferencesTests`.

### The areas

The main window shows a tree of areas, like Blender. The words:

| Word | Meaning |
|---|---|
| Area | One leaf of the tree. One `PanelSide` with its picker at the top. |
| Choice | What the area shows: a `PanelChoice`. The tree holds only its `Key`. The `Name` is the caption in the list. |
| Split | One branch of the tree: a direction, a ratio and two children. |
| Edge | The line between the two children of a split. Drag it to resize. Right click it for the Area menu. |
| Area menu | The Area entries in the context menu of an area. |
| Maximize | The area under the pointer fills the window. |

A workspace (a saved tree with a name) is not part of the code yet.

At first the Tree is on the left and the Inspector is on the right. Right click an edge or an area to split, join, swap, close or maximize. Ctrl+Space maximizes the area under the pointer. Edit > Preferences opens the Preferences window (`Preferences.OpenCommand`). The shortcuts are on its Keymap page. The Connection button of the Sync settings opens it on the Sync page (`Preferences.OpenPageCommand`).

Each area shows one `PanelChoice`: `Tree`, `Tabs`, `Assets`, `Inspector`, `Settings`, `Tempo` or `Network` (`PanelChoice.All`). Each
choice is its own type, and `PanelSide` picks the view with a data template. To add a choice, add a type, add it to
`All` and add a data template. The choice Settings has the key `Settings` and the caption Project. It shows the data
of the project: Output Mappings and Redis Addresses. No menu entry opens it: the user picks it in the area list. The choice Network shows the sync with the peers (`PanelSyncManagement`).

#### The folders

`CMiX.UI/Areas` holds the code. `PanelAreas` is the control. `GridSplitterEdge` is the line that you drag. `AreaLeastHeight` is the least height that a content asks for.

| Folder | Holds |
|---|---|
| `Tree` | Which areas there are: `AreaTree`, `AreaNode`, `AreaLeaf`, `AreaSplit`, `AreaSide`, `SplitDirection`. |
| `Layout` | Where each area goes: `AreaLayout`, `SplitAxis`. |
| `Splitting` | The split mode: `AreaSplitMode`, `AreaSplitPreview`. |
| `Menus` | The right click: `MenuArea`, `AreaMenuOpener`. |

`Tree` and `Layout` never name `PanelAreas`. `LibraryBoundaryTests` keeps it so.

#### The tree

`AreaTree` has the `Root` and `Maximized`. A node is an `AreaLeaf` or an `AreaSplit`. A leaf holds only a `Key`, the `Name` of a choice.
The tree never knows what an area shows. A split has a `SplitDirection`, a `Ratio` (the share of the first child) and two children.
`SplitDirection.Horizontal` puts the children side by side. `SplitDirection.Vertical` puts one above the other. The menu words follow
Blender: a Vertical Split makes a vertical edge, so it uses `SplitDirection.Horizontal`.

A node knows its `Parent`. A node that changes tells its parent, up to `AreaTree.Changed`. The panel and `InterfaceState` listen to this one event.

| Operation | Result |
|---|---|
| `SplitArea(area, direction)` | A new area with the same key goes after the area. The ratio is 0.5. |
| `SplitAreaAt(area, direction, ratio)` | As `SplitArea`, with the ratio given. A ratio that is not a share throws. |
| `JoinArea(split, keep)` | One child of the split takes the place of the split. |
| `SwapAreas(split)` | The two children change places and the ratio turns around. |
| `CloseArea(area)` | The other child of the parent split takes the place. |
| `MaximizeArea(area)` | `Maximized` is the area. The root does not change. |
| `RestoreAreas()` | `Maximized` is empty. |

#### The layout

`AreaLayout` is a pure function from the tree to rectangles. It knows no control. It gets the size of an edge, the pixel scale and the
least height of a leaf. `Place` gives each node its bounds in whole pixels, so each gap has the same size on screen. `RatioAt` gives the ratio
for a point, and each area keeps one pixel. `LeastHeightOf` gives the least height of a node: the sum of two stacked areas and their edge, or
the larger of two areas side by side. The width is free, down to one pixel.
`SplitAxis` exchanges X and Y of a stacked split, so the code of a split knows only X.

#### The panel

`PanelAreas` puts its children where `AreaLayout` says. Each leaf has a host that shows `LeafTemplate`. Each split has an edge, a `GridSplitterEdge`.
The styles are in `Themes/Styles/Areas.axaml`.

`ShowTree` makes the children equal to the nodes of the tree. The hosts come first, in reading order, so the Tab key follows the screen. The
edges come after them, so an edge lies over a content that is wider than its area. The preview of the split mode is the last child. A host stays
a child from the time its leaf comes into the tree to the time it leaves. A split, a join, a swap and a maximize do not move a host.

An edge is a child of the panel. A `GridSplitter` is a `Thumb`, and a `Thumb` handles every press. So `GridSplitterEdge` gives only a left press
to the `Thumb`. A right press stays not handled, so `PopupPressDrag` raises `ContextRequested` on the edge. A left press starts the drag.
During the drag the panel writes the ratio into the split. Escape or a right press gives back the ratio of the press (`AreaEdgeDrag`). The settings change in memory. The file is saved when the window closes.

The leaf is the data context of its host. In `MainWindow.axaml` the template makes a `PanelSide` whose `Choice` binds to `Key` through
`KeyToPanelChoiceConverter`. The `PanelSide` binds its `Context` to `$parent[Window].DataContext`, the `Main`.

An area is never lower than the bar of its content, as in Blender, so the picker of the panel stays visible. `PanelSide` sets
`AreaLeastHeight.Value` in `MeasureOverride` to the measured height of its bar plus the outline of its surface. The measured size does not
depend on the room of the area. A value read from the bounds would follow the area down at every layout pass.

#### The Area menu of an edge

A right click on an edge opens the Area menu. `MenuArea.EdgeEntries` builds the entries, with the title Area:

```
Vertical Split          splits the area under the pointer, side by side
Horizontal Split        splits the area under the pointer, top to bottom
----
Join Right / Join Down  keeps the first child, which grows right or down
Join Left / Join Up     keeps the second child, which grows left or up
Swap Areas
```

The words of the join entries follow the direction of the split. `AreaMenuOpener` opens the menu of an edge or of a host.

#### The split mode

A split entry does not split at once. It first shows every area when one is maximized. Then `PanelAreas.StartSplit` starts the split mode, as in Blender: a line follows the pointer.
`AreaSplitMode` (an `IModeTemporary`) holds the target area and the ratio of the line. The pointer can move into any
area: the area under the pointer becomes the target, it gets lighter, and the line goes into it. Over an edge or a gap, the mode keeps its last
area and line. A line on an edge of the area gives no split. For a split top to bottom, the line keeps the least height of the area from the top
edge and from the bottom edge. In an area lower than two least heights, the line is in the middle.

`AreaSplitPreview` draws the highlight and the line. The highlight takes the pointer and shows the resize cursor of the edge that the click
creates. The line takes no pointer. The brush of the highlight is `EntryHoverBrush`. The size of the line is `SplitterIndicatorSize`
and its brush is `OutlineWidgetHoverBrush`.

`PressEndsMode.StartTakingClick` ends the mode. A left press anywhere calls `AreaTree.SplitAreaAt` on the target area with the ratio of the line.
The content under the pointer does not get the click. A right press or Escape cancels, and no menu opens.

#### The Area entry of every area

With one area there is no edge. So the entries of the Area menu are in the context menu of every area:

- Vertical Split and Horizontal Split.
- A line.
- Toggle Maximize Area, with the gesture of `PanelAreas.MaximizeGesture`.
- Close Area. The other child of the parent split takes the place. The entry is disabled on the root.

`PanelAreas` puts the entries in two places. The content needs no attribute.

1. A menu of `ContextMenuTitled` raises the bubbling event `ContextMenuTitled.EntriesRequestedEvent` on its owner each
   time it opens. The menu watches its own `IsOpen`, because `Open` raises no `Opening`. Each host handles the event:
   it adds a line and the entry Area, with the entries as its submenu. The next opening removes these entries first, so the
   menu has one Area entry. A menu that is not built with `ContextMenuTitled` gets no Area entry. The Area menu of the
   host gets no Area entry either.
2. A right click that no content handles bubbles to the host as `ContextRequested`. The host then opens a menu with
   the title Area and the entries.

A text box keeps its right click, because that click cancels its edit. A popup keeps its right click too.

#### Maximize

Ctrl+Space is `Window.MaximizeArea` in `ShortcutMap`. `MainWindow.axaml` binds it to `ToggleMaximizeCommand` of
`PanelAreas`. The command maximizes the area under the pointer (`AreaUnderPointer`, the host that the pointer entered
last). When an area is maximized, the command restores the tree. The host of the maximized area fills the
`PanelAreas`, so the menu and the tempo strip stay. The other hosts and the edges hide. They stay
in the window, so a restore keeps the ratios. `Maximized`
is not saved.

#### The JSON of the areas

`InterfaceSettings.Areas` is an `AreaSettings`. A leaf has `Choice`. A split has `Direction` (`Horizontal` or
`Vertical`), `Ratio`, `First` and `Second`. `InterfaceState` copies the tree into the settings at each `AreaTree.Changed`.

```json
{ "Interface": { "Areas": { "Direction": "Horizontal", "Ratio": 0.3,
    "First": { "Choice": "Tree" }, "Second": { "Choice": "Inspector" } } } }
```

A node that is not valid gives a leaf with the Tree. A name that no choice has gives the Tree.

A file with no `Areas` gives the default tree: the Tempo area above the Tree area and the Inspector area, side by side.

### Load

Up to 42 peers give about 275 commands per second while the show is idle, and
about 3,000 commands per second while the user drags a slider.

The Studio finds the peers with a SCAN over the whole database. Give CMiX its
own database number in the settings file if other tools fill the same database
with many keys.

### The headless engine

`CMiX.Console` is an engine without a window. It takes these arguments:

    --ip <address>      Redis server address. Default 127.0.0.1.
    --port <number>     Redis server port. Default 6379.
    --db <number>       Redis database index. Default 0.
    --user <name>       Redis user name. Default default.
    --password <text>   Redis password. Default empty.
    --prefix <text>     Key prefix for the store. Default cmix:default.
    --name <text>       Peer name. Default is the machine name.
    --credential <text> Name of a generic credential in the Windows Credential Manager.
                        Its user name and password replace --user and --password. Default empty.
    --help              Show this usage text.

The Console prints the user name and its source after it reads the arguments.

It prints the status, the applied count and the positions when they change.

To run two engines for a test, start it twice with two names:

    CMiX.Console --name Engine-1
    CMiX.Console --name Engine-2

Both join, and the peer list of the Studio shows both with lag 0.

### The tests

`CMiX.Core.Tests/README-redis.md` tells you how to run the sync tests. The fast
set skips the tests that need a server:

    dotnet test CMiX.Core.Tests\CMiX.Core.Tests.csproj --filter "Category!=Redis"

The Redis set needs a Redis or a Memurai on `127.0.0.1:6379`:

    dotnet test CMiX.Core.Tests\CMiX.Core.Tests.csproj --filter "Category=Redis"

The tests skip when no server answers.

### How to get engine input back

Today an engine does not write. To let an engine send values, do this:

1. Register the engine peer with the messenger again in
   `SyncPeerStartup.StartAsEngineInline` and `StartAsEngineOnQueue`, and set `IsWriter`.
2. Handle the own entries of the engine after a snapshot apply. Keep a set of
   the message IDs that the engine sent since the last snapshot apply. An own
   entry that the snapshot overwrote is applied again. An own entry that came
   after the snapshot is skipped.
3. Make `MessageMoveItem` safe to apply twice, or make the compactor wait for
   the own entries on the engine too.

## Tiled Rendering

The design of tiled rendering is in `docs/tiled-rendering.md`.

## Shader library

The shader library is described in `CMiX.Engine/shaders/TextureFX/README.md`.
The enums of the shader pins are described in `CMiX.Core/Shaders/README.md`.

## Design research

`docs/ui-kit/` holds the HTML copy of the UI and the design mockups. The pages load the kit files, so open them through a local server, not as files:

```
python -m http.server 8765 --bind 127.0.0.1 --directory docs/ui-kit
```

Then open `http://127.0.0.1:8765/index.html`. This page is the menu of the UI kit and of every mockup, for a presentation:

- The menu on the left shows the pages by group: UI kit, tree research, modulation research.
- Arrow down or right opens the page after. Arrow up or left opens the page before.
- P or the Present button hides the menu.
- Each page has its own address, for example `index.html#nested-boxes`.
- Open alone opens the page in a new tab.

A click in a page gives the keys to the page. Click the menu to use the keys of the menu again.

The research of the modulation graph is in `docs/modulation-graph-research.md`.
