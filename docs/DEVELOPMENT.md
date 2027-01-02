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
  - `CMiX.Foundation/Networking` holds the peer (`SyncPeer`), its options and its start. Its parts are in four folders:
    - `Messages`: what a peer sends, and its senders. Ten of its types are on the wire: a move or a new name changes the wire (`MessageNamesTests`).
    - `Sync`: the project in Redis, stored and in order. `PushPull` holds the push, the pull and the start check. `MessageApplier` applies the
      messages. `SyncRules` holds the decisions, as pure functions. `Sync/Store` holds the data in Redis (`RedisSyncStore`), `Sync/Workers` the
      background work (`OutgoingQueue`, `StreamFollower`, `StoreCheck`, `ConnectionWatcher`, `SnapshotCompactor`), `Sync/Status` the states that
      the sync panel shows, and `Sync/Peers` what a peer writes about itself (`PeerInfo`, `EngineReport`). A part of `Sync` never names `SyncPeer`.
    - `LiveValues`: the values that an engine sends many times per second, as the output of a modulator. Only the newest one counts, and none is stored.
    - `Connection`: the address, the password and the connection to Redis.
    `Sync` and `LiveValues` do not name each other. Only `Connection`, `LiveValues` and `Sync/Store` name `StackExchange.Redis` (`FolderTests`).
    `SyncPeer`, `SyncOptions` and `MainloopQueue` stay in the root: the engine patches name them.
    `ProjectSyncTarget` is in `CMiX.Core/Networking`: it knows the project.
- CMiX.Core: shared domain model and services (compositions, layers, prefabs, modulation) used by both the Studio
  and the engine. It references CMiX.Foundation.
  - `CMiX.Core/Prefabs` holds the items of the lists and the index of all items (`ControlRepository`). `Prefabs/Managers`
    holds the lists and the edits of a list (`ListEdits`). `Factories` makes, copies and names an item. `Persistence` saves and loads it (`ProjectSerializer`;
    `ModelMapper` is in `CMiX.Foundation/Persistence`).
    `Modulation/Modifiers` holds the modifiers, their bases (`Modifier`, `ModulatableModifier`, `SpreadModifier`)
    and the labels of a modifier class (`ModifierPanelAttribute`).
    `Modulation/Values` holds the values that a modulator can move (`ModulatableValue` and its vectors).
    `Modulation/Modulators` holds the modulators, their outputs, `ModulatorOutputReader` and `ModulatorPlayheadReader`.
    The root of `Modulation` holds what joins them: `ModulatorHost`, `IModulatable` and the Redis addresses.
  - In CMiX.Core, `Entities` holds the entities of a layer. `Compositing` holds the project, the compositions and
    the layers. `Tempo` holds the clock, the easing and the quantize. `Colors` holds the colors. `Text` holds the text style.
  - `Prefabs/Visibility` holds hidden and solo: which item is visible (`VisibilityProcessor`), and the visible items of one
    list (`VisibleItemsProcessor`). The tree, the Preview, the sync and the render list read it.
  - `Rendering/RenderSteps` holds the render list: its steps, its contexts, the classes that write it, and the class that
    gives it to the patch (`RenderStepProcessor`).
  - `Engine` holds what only the engine uses: `EngineHost`, the lists of ids for the patch (`Engine/Lists`), and the load of
    the GPU and the CPU (`Engine/Machine`). No other folder, and no class of the Studio or of `CMiX.Console`, reads `Engine` (`FolderTests`).
  - The namespaces of CMiX.Core follow the folders. `FolderTests` keeps it so. Five places keep another namespace:
    - `CMiX.Core/Assets/Mesh`: `Mesh`, `MeshModel` and `MeshType` have the namespace `CMiX.Core`.
      The engine patch names `CMiX.Core.Mesh`, and a move makes 24 errors in it.
    - `CMiX.Core/Modulation/Modifiers/<Kind>` (Camera, Color, Compositing, Layer, Spread, Text, Transform, Visibility)
      have the namespace `CMiX.Core.Modulation.Modifiers`. That namespace is the `$type` of every modifier
      in the saved projects.
    - `CMiX.Core/Modulation/Modulators/<Kind>` (Timed, Signal, Redis, Tracking) have the namespace
      `CMiX.Core.Modulation.Modulators`: one namespace holds all the modulators.
    - `CMiX.Core/Modulation/Values` has the namespace `CMiX.Core.Modulation`: the engine patch and the saved files
      name these values.
    - `CMiX.Core/Shaders`: see below.
  - When a Core type gets another namespace, vvvv finds the type again in most nodes. A slot whose type is pinned
    does not: choose its type again in the patch. Also raise `SyncProtocol.Version`. An old project can break for now (see Project files). A model that a preset holds still gets a line in `LegacyTypeNames`.
    To check the patch, run `build/check-patch.ps1` one time at the end of the work, in a scratch copy. It compiles the patch with the compiler of vvvv and
    prints `OK` or the errors. It does not see a node whose pins changed, and it does not prove that the engine runs.
  - `CMiX.Core/Shaders`: the enums of the pins of the uber shaders, in the namespace
    `CMiX.Shaders`. They are in CMiX.Core because vvvv cannot build a document project
    that has a project reference.
- CMiX.UI: the controls, styles and helpers of the UI that know no
  Core class. It does not reference CMiX.Core. See [ui-library.md](ui-library.md).
- CMiX.Studio.Avalonia: the Studio UI, built on Avalonia. It holds the views of
  the Core classes and uses CMiX.UI for the generic controls. This is where active UI
  work happens.
- CMiX.UI.Gallery: a window that shows a part of the controls of CMiX.UI in their states.
  [ui-library.md](ui-library.md), section The colors of the states, lists them.
- CMiX.Hap: the HAP player of the engine, with its vvvv node and its tests. See [CMiX.Hap/README.md](../CMiX.Hap/README.md).
  A part with its own vvvv node keeps its own shaders folder next to the node, as `CMiX.Hap.Nodes/shaders`.
- CMiX.Engine: the vvvv gamma patch that renders the composition output. The
  patch references CMiX.Core with a project dependency, so vvvv builds the
  project and gets its packages from it.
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

    build\run-suites.ps1 -Suites Foundation,Core,UI,Studio,Hap

It tests the last commit, not the open changes. To run some tests on the open changes, use `dotnet test` with a filter.

## The checks in `build`

- `build/hooks/commit-msg` refuses a commit message with a second line, a trailer or a dash that the rules forbid.
  Set it one time per clone: `git config core.hooksPath build/hooks`.
- `build/select-tier1-tests.ps1 -Files <files of the step>` prints the `dotnet test` lines for these files.
  `NO TEST` names a file or a type that no test covers. `MANY` names a type that more than five test classes name.
  `-Commit <commit>` does the same for one commit.
- `build/run-suites.ps1 -Suites <suites>` runs full suites on the last commit, in `D:\scratch\CMiX\suites`.
  Calls at the same time share one run. A green result answers each later call for a commit that it holds.
  For a test that fails two times, it names the commit that broke it.
- `build/check-run-suites.ps1` checks `run-suites.ps1` with a small repository and a false test run.
  Run it after each change of `run-suites.ps1`.
- `build/structure-signs.ps1` prints a warning for each folder or file that no longer fits the structure.
  Run it one time at the end of a plan. A warning stops nothing.
- `python build/measure-agent-work.py --from <day> --to <day>` prints eight numbers about the work of the agents in these days.
  It reads the transcripts of Claude Code on this machine and `git log`. `--list` also prints each session.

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
- `Publish`: publishes the Studio to `artifacts/CMiX.Studio` and copies the settings file over `connection.json`.
- `Zip`: zips the folder to `artifacts/CMiX.Studio_<version>_win-x64.zip`. This is the default target.
- `Pack`: builds the Chocolatey package in `artifacts` from the zip.
- `Push`: pushes the Chocolatey package to a feed.

This command builds `artifacts\CMiX.Studio` and the zip:

    .\build.ps1

This command ships your settings file as `connection.json`. Without the parameter, the file in `CMiX.Studio.Avalonia` ships. Keep a file with project values outside the repository.

    .\build.ps1 --settings-file C:\path\to\connection.json

The file holds only the `Redis` object. The build stops before `Clean` when the file has another key at the first level, when it has no `Redis` object, or when the Studio cannot read it. The build log names the other keys, never a value. The name of the file is free: an old `studio-settings.json` with only a `Redis` object still works as it is.

This command adds the Chocolatey package:

    .\build.ps1 Pack

This command pushes the package. Fallout also reads both values from the environment variables `FEED` and `API_KEY`.

    .\build.ps1 Push --feed <url> --api-key <key>

The file `version.txt` holds the version of the zip, the package and the executable. The package installs the Studio into `C:\tools\CMiX.Studio` and adds a desktop shortcut. The Studio needs the .NET 10 runtime (package `dotnet-10.0-runtime`). An upgrade replaces the `connection.json` of that folder. It leaves a `studio-settings.json` of an older package there, and `FirstSettings` still reads that file one time. See The Studio settings files.

## Values, defaults and reset

The default of a value lives in its model, never in the control. A model holds
each value as a named property with its default. For example, BlurModel has
`Amount = ModulatableValueModel<float>.Of(0.5f)`.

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
   - The class of a new modifier goes in the folder of its kind in `CMiX.Core/Modulation/Modifiers`, and its view
     in the same folder of `Views/Modulation/Modifiers`. A modifier that makes copies goes in `Spread`.
   - A new modifier takes one of these bases. Its model takes the base with the same name plus `Model`.
     - No value that a modulator can change: `Modifier`. With such a value: `ModulatableModifier`.
     - With the Type list and a Count (it makes instances): `SpreadModifier`.
     - Add a row to `Owners` and `SavedKeys` of `ModifierTests`, and to `ValuePaths` if it has float values.
       The tests fail without these rows.

     ```
     Modifier
     └── ModulatableModifier     + modulators
         └── SpreadModifier      + Type and Count
     ```
3. Add the row to the view. An editor shows the label of its value, so write no caption line:
   - A value: `<Modulation:DragValueModulatable DataContext="{Binding Amount}" />`.
   - A vector: `<Modulation:VectorModulatable DataContext="{Binding Scale}" />`. The owner adds its parts with
     `Bindables = [.. Scale.Bindables, UniformScale];`.
4. In a test, build the control with `ControlFactory.Create(typeof(X))`. Do not
   use `GetRequiredService<X>()`: a control that DI builds has no default.

`ModelNamesTests` fails when a property of the model is not on its control. `ResetMenuTests` (Studio tests) fails when an editor in a view has no
working Reset menu. `ValueResetMenuTests` (CMiX.UI.Tests) checks the editors alone.

A value editor shows a Reset menu only when it has a `ResetCommand`. `ListBoxIcons` and `ComboBoxPath` always have a
menu: with no `ResetCommand` it holds Copy and Paste (`ValueMenu.FollowWithOptionalReset`). The menu
does not open in edit mode. It does not open for a right-click in a popup below
the editor. A right-click on a disabled editor opens the menu of its parent. The index and the position of an
`EditorRamp` open the menu of the whole ramp.

The editors with a Reset menu call `ValueMenu.Follow`, or their base class does: `SliderCMiX`, `DragValue`,
`ToggleButtonCMiX`, `ToggleButtonCaptioned`, `ButtonMomentary`, `ComboBoxCaptioned` and `ListBoxCaptioned` (both on
`SelectorCaptioned`), `SelectorColor`, `EditorRamp`, `EditorCurve`, `EditorSteps`, `ContentCaptioned` and `TextBoxKeyGesture`. Use
`ToggleButtonCMiX`, not `ToggleButton`, for a toggle that edits a value of a Core class.
Bind the `ResetCommand` of an editor to the `ResetCommand` of the value.
`DragValueInteger` is a `DragValue` for whole numbers: its `Kind` is `NumberKind.Integer` and it
steps by 1. It takes the same bindings as `DragValue`:
`Value="{Binding Name.Value}"` and `ResetCommand="{Binding Name.ResetCommand}"`.
An editor that is one part of a group (a vector, a Min and a Max) also takes a `ResetAllCommand`, and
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
   A command that throws takes back its own part (`TransactionManager.Run`), so it is not in the step.
   An undo or a redo that throws changes nothing, and its step stays on its stack.
   An action that must be whole calls `Transaction.Revert` on an error: a move to another list (`ListEdits.MoveItemToManager`) and a drop in the tree.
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

- An item sits in a list and derives from `Item`: a scene, an entity, a filter, a modulator. Its ID is in the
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
`OutputRules` goes up from a stack, from list to owner, to find the root item above it and its output. `TextureListProcessor`
goes up from a texture, from list to owner, to find the items that show it. The two engine paths use it. No item stores
its group, so an item can be in several groups.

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

## A new filter

A filter has these files. Reflection finds the filter, its model and its view by name.

- `CMiX.Core/Texturing/Filters`: the class `X : TextureFilterBase` with `[FilterCategory(...)]`, the model
  `record XModel : TextureFilterModel`, and `XPresets` when the filter has presets.
- `CMiX.Studio.Avalonia/Views/Texturing/Filters`: the view `X.axaml`.

Add the filter by hand to these lists:

- `FactoryPresets.Lists`, when it has presets.
- `TextureRoles`, when it has a texture selector: the role of each selector. A new role needs its words (see `MissingWordTests`).
- `CMiX.Studio.Avalonia.Tests/SectionColorTests.expected.txt`, when its view has a section.
- `CMiX.Engine/CMiX_ENGINE.Definitions.vl`. The owner patches this file.

The rules of the class and the view (see also Values, defaults and reset):

- A part property is `{ get; }`. The constructor makes it with `parts...Labeled(nameof(X))`.
- A texture selector has the name `<Role>Selector`, for example `MapSelector`. List it in `TextureSelectors`.
  Its row is a `SelectorTexture` with a `Role`, at full width, with no caption. The Add button shows the role, for example Add Map.
  Each selector refuses a texture loop.
- An enum value row is `<Views:ComboBoxEnumValue Value="{Binding X}" />`. The value gives the list, the caption and the reset.
- A color row is a `ui:SelectorColor` with only a `DataContext`. The label gives the caption.
- A float value from 0 to 1 is a `SliderModulatable` with no limits written. Another number is a drag value.
- The rows Ramp, Cycles and Phase are the part `SettingsRamp`, in `Views/Texturing`. The Gradient source has its own rows: its ramp is the last row, in the order of its shader.
- A ToneMapping filter derives from `ToneMappingBase`, and its model from `ToneMappingBaseModel`.
- A renamed property keeps its old JSON key with `[JsonPropertyName]`. `FilterLegacyKeyTests` shows the test.

## A new source

A source has these files. Reflection finds the source, its model and its view by name.

- `CMiX.Core/Texturing/Sources`: the class and the model, and `XPresets` when the source has presets.
  - A shader source: `X : TextureSourceShaderBase` with `[SourceCategory(...)]`, and `record XModel : TextureSourceShaderModel`.
  - A media source: `X : TextureSourceBase`, and `record XModel : TextureSourceModel`. The base gives the category Media.
- `CMiX.Studio.Avalonia/Views/Texturing/Sources`: the view `X.axaml`. The view of a shader source is a `PanelSource`.

Both bases are an `ITextureSource`, so the class does not name it. `TextureSourceTests` and `PanelSourceTests` find
every class on a base.

Add the source by hand to these lists:

- `FactoryPresets.Lists`, when it has presets. A source with no line shows one preset "Default", made from the defaults of its model.
- `SourceCategoryAttributeTests`, with its category.
- `TextureSourceTests`: the two lists of the sources that draw, and a test of the pin lists of a shader source.
- `CMiX.Studio.Avalonia.Tests/SectionColorTests.expected.txt`, when its view has a section.
- `CMiX.Engine/shaders/TextureFX/README.md`, a row for each preset of a shader source. `PresetCoverageTests` reads it.
- `CMiX.Engine/CMiX_ENGINE.Definitions.vl`. The owner patches this file.

The rules of the class and the view are the rules of a filter (see A new filter). A source adds these:

- `Bindables`, `BindableIntegers` and `Colors` hold the parts in the order of the pins of the shader.
- The rows Time and Seed are the part `EditorSourceField`.
- A limit of a value is written on its row, for example `Maximum="8"` on an Octaves row. No control exists only to set limits.
- A vector part has no label, so its row writes its caption. `CaptionBindingTests` holds each one as an exception.
- A renamed property keeps its old JSON key with `[JsonPropertyName]`. `TypeWriterTests` shows the test.

## A new entity

An entity is an item in the Entities list of a scene, for example `Entity` (the mesh), `FullscreenQuad` or `TextEntity`.
`TextEntity` is the smallest example with a transform and modifiers. An entity has these files:

- `CMiX.Core/Entities`: the class `X : ItemModifiable, IModelEntity` for an entity with modifiers, and the model `record XModel : ItemModel`. An entity with no modifiers derives from `Item`.
  - `IModelEntity` puts it in `ControlRepository.ModelEntities`, in the Existing Entity list and in the update order. The interface has no member of its own.
  - `IModifiable` adds the modifiers (`ModifierManager`). `ItemModifiable` holds the modifier list, its open state and its `Dispose`. `ITexturable` adds the textures. An entity with more lists overrides `Dispose`: it calls the base first, then it disposes each list.
  - The constructor makes each part with `PartFactory`. The model has a property of the same name with the default (see Values, defaults and reset). `ModelNamesTests` keeps the names equal.
- `CMiX.Studio.Avalonia/Views/Entities`: the view `X.axaml`, and its test `XViewTests` in the same folder of the tests.

Add the entity by hand to these lists:

- `Tree/Kinds/TreeKinds.cs`, with its icon key in `TreeIcons` and its add id in `TreeAddIds`. A type with no line looks like an `Entity`.
- `Shell/Themes/StudioIcons.cs`, when the icon is new.
- `Tree/Add/AddableTypes.cs`: `EntityTypes`.
- `Views/Shell/Areas/PanelInspector.axaml` and `Views/Prefabs/PrefabListItemTemplates.axaml`: a `DataTemplate` in each.
- `ModifierPanel` on each modifier class that only this entity takes, as `SplitModifier`. The view names its modifiers with `PanelOwner` of `SectionEntityModifiers`.
- The lists of the tests: `TreeKindTests`, `ItemBindingTests`, `ProjectStateHashTests`, `DuplicateItemTests`, and `SectionColorTests` with its expected file.
- `CMiX.Engine/CMiX_ENGINE.Definitions.vl`. The engine has a class with the name of the entity in `CMiX.Engine.Entities`, and `RenderAllEntities` has a render node for each kind. The owner patches this file.

The rules of the class and the view:

- Every section binds its open state, as `SettingsIsExpanded`. `ExpanderStateTests` keeps it so. The open state is on the class and not on the model, so the project does not save it.
- A value that goes to the engine has the name of Stride or of the pin of the node: `Position`, `Rotation`, `Scale`, `Offset`, `UniformScale`, `FontSize`, `TextAlignment`, `ParagraphAlignment`.
- A plain vector is an `EditorVector3` with only a `DataContext`. Its label (`Labeled`) gives the caption. `VectorLabelTests` tests the label.
- A float value from 0 to 1 is a slider.
- The font row is `ComboBoxFontFamily` (`ComboBoxFontFamilyTests`). A text of several lines is a `TextBoxResizable` (`TextBoxResizableTests`).

## A new light kind

A light is a `LightEntity`. Its place and its aim come from its Transform section (`TransformSRT`). Its other values are in one class, `LightSettings`, for every kind. A light kind has no file of its own:

- `CMiX.Core/Rendering/Lights/LightType.cs`: the new value.
- `LightSettings` and `LightSettingsModel`: a value that only this kind uses, with its default in the model.
- `LightSettings.CanShowHelper`: false for a kind with no place, as an Ambient light. The Show Helper toggle hides then.
- `Views/Rendering/Lights/LightSettings.axaml`: the rows of the kind, visible for its `LightType` with `EnumMatchConverter`. A hidden row leaves no gap. `LightSettingsTests` tests the rows of each kind.
- `CMiX.Engine/CMiX_ENGINE.Definitions.vl`: the light of the kind. The owner patches this file.

The rules of the Camera, Light, Ambient Occlusion and Local Reflection cards:

- A number that makes no sense below 0 has `Minimum="0"` on its row. No control exists only to set a limit.
- The values of one group are in one `StackPanelPositioned`. The word of the group shows one time, on the first field: "Sample Count", "Bias", "Radius". `ui:ControlTitle.Text` keeps the full name of a short caption, as "Sample Bias".
- A camera has no Transform section. It turns around its Target with Yaw, Pitch and Distance.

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

A texture can be in many lists: each list shows the same texture. The render list reads a texture once for each
context whose steps use it (`RenderStepProcessor.GetTextureSourceIds`). The old engine path renders a texture when a
visible list of the group holds it (`RenderListProcessor.GetTextureSourceIds`). The two paths find the textures with
`TextureListProcessor`. Step 10.1 of the composable tree plan removes the old path: it must keep `TextureListProcessor`.

`ListEdits.DuplicateItem` copies an item:

- A copy of a filter, an entity or a scene shares its textures with the original. A copy of an entity also
  shares the groups and the scenes that it wears.
  `ControlCloner.CloneSharing` keeps the IDs of the textures, so
  `CollectionManager.CreateOrReuse` finds them again.
- A copy of a group gets its own textures.
- A copy of a texture is a new texture. It shares the textures that its filters read.
- Everything else in the copy is new: the modulators, the modifiers and the filters.

`DuplicateItemTests` keeps these rules.

## Project files

The Studio saves a project as a `.cmix` file. The file is a ZIP that holds `project.json`, the project as JSON, and `preview.png`, its picture. `ProjectArchive` reads and writes them. A file of the old form, the JSON alone, still opens, and the next save writes the ZIP. An older CMiX cannot open a ZIP file.

Save and Save As put a picture of the first used output that is not black into the file. `OutputPicture` takes it from the engine. The save waits 1 second at most. When it gets no new picture, it writes the last one. `ProjectPicture` keeps the last picture of the open project, and reads it from the file when a project opens. New, Recover and Load from Engine clear it. A project with no picture gives a file with no `preview.png`. The picture is not in `ProjectModel`, so it makes no unsaved change and no message. The copies in the autosave folder hold no picture.

Another project can open while a save waits for its picture. `ProjectFile` counts the projects that it opens, so the end of that save does not change the path or the saved state of the new project.

`ProjectFile` writes one save after the other. A save captures the project at once, then waits for the save before it, then takes its picture. When another project opened during that wait, the save writes no picture. A Save that waited for a Save As to another path writes its own file, and the project keeps the new path and its unsaved changes.

The file stores the path of every asset relative to its own folder. A project and its assets move together to another machine when the folders between them stay the same. This example has a project and an asset:

    VJ\compositions\bar.cmix
    VJ\textures\foo.jpg

The file stores the asset as `..\textures\foo.jpg`.

An asset on another drive than the project file keeps its absolute path. A project file from an older version keeps its absolute paths until the next save.

A copy in the autosave folder (an autosave copy, the copy of a crash, `quit.cmix`) holds paths relative to that folder. Recover it from there and the paths work. Copy the file to another folder before you open it and the paths break.

The start check reports "Not in sync" when you open a project on a machine other than the one that pushed the Redis snapshot, because the absolute paths differ. Click Send to engine on that machine.

For now, a project file of an older version can break. A change of a model, a JSON key or a fixed ID needs no upgrade code for a project file. Say in one line what breaks. The presets of the user keep working: see "Names in a preset file" in the skill [cmix-rename](../.claude/skills/cmix-rename/SKILL.md). The upgrade code that exists stays. The owner says when this rule changes.

A project file saved before version 1.0.0 stores the Gamma of a gradient, the Frequency and Contrast of a bubble noise and the Cell Count of a checker board as plain values. `ModulatableValueUpgradeJsonConverter` reads that shape into the modulatable shape when the file opens, and the next save writes the new shape. Remove the class, its line in `ProjectSerializer.Options`, its test class and this note when no project file from before that version needs to open.

### Auto Save and Recover

The Studio keeps copies of the project, as Blender does. The screen uses the words of Blender: Auto Save, Timer (Minutes), Temporary Files, Recover, Last Session.

- `AutoSave` runs a timer. `StudioStartup.Start` attaches it, and the close of the main window detaches it. The period is `AutoSaveState.Minutes`: from 1 to 60, 2 by default.
- One tick captures the project on the UI thread (`ProjectSession.CaptureProject`). The hash and the write run on a background task.
- A tick writes when the project has unsaved changes, and the project or the path of the copy changed since the last copy. It does nothing when Auto Save is off, or while the write of the tick before still runs.
- A failed write adds one error to the Log with `Log.Error`, so no popup opens. The next tick tries again. A second failure in a row adds no entry.
- The folder: `ProjectCopies.Folder` gives the folder that the user chose in Preferences (`AutoSave.Folder` in `preferences.json`), when it exists. Else it gives the folder `CMiX` in the temp folder of Windows.
- At the start, `AutoSave` adds one warning to the Log when the chosen folder does not exist, also when Auto Save is off. It looks at the folder on its own thread, so a network folder never holds the start.
- The names: the copy of `Show.cmix` is `Show_autosave.cmix`. The copy of a project that was never saved is `<process id>_autosave.cmix`. Two projects with the same file name share one copy.
- `CrashSave` writes its copy into the same folder as `Show_crash.cmix`, else `<process id>_crash.cmix`, with the crash log `cmix-crash.txt`. It does this also when Auto Save is off.
- An error on the UI thread that no code catches does not close the Studio. `CrashSave` adds it to the Log with `Log.Error`, so no popup opens. It writes the crash copy at the first error, then at most once each 10 seconds. An error of a task that nobody awaits writes its line in the crash log at once, and the UI thread writes the crash copy, within the same limit. An error before the main loop runs, or directly in a Windows message, still closes the Studio.
- A normal close writes `quit.cmix` into the folder (`ProjectCopies.WriteLastSession`).
- File > Recover > Auto Save (`ProjectRecovery.RecoverAutoSaveCommand`) opens the file dialog on the folder. File > Recover > Last Session (`RecoverLastSessionCommand`) opens `quit.cmix`. Both ask about unsaved changes first.
- A recovered project has no path and counts as unsaved (`ProjectFile.RecoverProjectFromPath`, `UnsavedChanges.MarkUnsaved`), so Save asks for a path. The sync does what it does after Open.
- The Studio removes no copy.

## The start page

The start page shows in the place of the areas. The title bar and the footer stay. It shows a large picture of one project, and a card for each project of the list with its name, its picture and the time of its last save. The home button of the title bar opens and closes it. `StudioStartup.Start` opens it when `Interface.ShowStartPage` in `preferences.json` is on. The code is in `Shell/Projects` (`StartPage` holds the state) and the views are in `Views/Shell/Projects` (`PanelStartPage`).

- `%AppData%\CMiX\start-page.json` holds the recent projects of this PC, the newest first, 20 at most. `RecentProjects` adds a project when it opens or gets a new path. `SettingsSave` saves the file with the other settings. A project with no path, as a recovered one, is not in the list.
- The key `ProjectsFolder` of `start-page.json` is the projects folder that the user chooses in the Preferences, on the page Interface. It is empty when the user chose none. `StartPageState` reads and writes it.
- `ProjectsFolder` finds the `.cmix` files of this folder and its subfolders, the newest first, without the copies of Auto Save. The search has its own thread and opens no file, so a drive that does not answer never holds the page.
- `ProjectChoice` decides which projects the list shows: Recent or Projects Folder, 100 at most. The list starts on Projects Folder when a folder is set and nothing is recent. After that, only the user changes the source, and it stays until the Studio closes. With no recent project, no pinned project and no folder, the page says Welcome and has no list.
- The key `PinnedProjects` of `start-page.json` holds the pinned projects, the newest pin first. `PinnedProjects` reads and writes it. They are first in the two lists, also when they are not recent and not in the folder.
- The search field of the page finds the projects that have every word in their name or their folder, in any order. It looks in all the projects of the source and in the pinned ones, before the cut to 100. `StartPage.Open` empties it. Escape in the field empties it too, and the search of the tree stays.
- An empty list says why, also when the search finds nothing (`ProjectChoiceText`). It says nothing while the folder is read for the first time.
- A right click on a card opens its menu (`ContextMenuProject`), which is on the container of the card, because the card of a file that is gone is disabled. Remove from List works in the list Recent only, and removes the recent entry and the pin, never the file.
- `StartPage.Card` is the card of the large picture. When the list is empty or the search hides the open project, the picture keeps the card that it showed before with no pointed card, as long as its file is there and its project is recent, pinned or in the folder.
- `ProjectFile.Replaced` closes the page. It comes when the session holds another project, also after a load that fails, and before the push to the engines. A file that cannot be read keeps the page and the project.
- Only `ProjectCardReader` reads a file for the cards, never on the UI thread, 4 files at a time for each drive. So a drive that does not answer holds only its own cards. A card of a file that is gone is grey and says File not found.
- A click on the card of the open project closes the page and loads nothing. Another card opens through `ProjectOpener`, one at a time.
- The page asks about unsaved changes, then `RunningShowQuestion` asks before the change reaches the engines: for a card, New, Open File and Recover Last Session. It asks when the peer can reach the engines and the number of running engines is not 0. An unknown number asks too. The File menu and its keys do not ask this question.
- The condition of this question never uses `IsInSync`: it is false for a moment at each edit, so a click in that moment would change the wall with no question.
- `RunningShow` shows a box when an engine runs another project than the Studio: the phase is `NotInSync` and an engine runs. An unknown number of engines gives no box. The box comes only after a reading of the peers on the current connection, and after the start check. Its button is Load from engine, the command of the sync menu.
- There is no box when an engine is above the tail of Redis. Redis then came back empty or with an older project, and Load from engine would send that project to the wall.
- `NewerCopy` shows a box when a copy of Auto Save or of a crash is newer than `quit.cmix` and than the recent project of the same name. It reads the disk one time, at the start and before the first Auto Save, on its own thread. Each project that opens hides the box until the next start.
- While the page shows, the keys that act on the areas stop: Undo, Redo, `Window.MaximizeArea`, the keys of a panel and the keys of the Preview. The `File` keys and `Tree.ClearSearch` work.

## Views and folders

The rules for a folder and its name are in [.claude/rules/code.md](../.claude/rules/code.md), section Folders and names of the Studio.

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
  Each modulated control of `Editors` shows the value of the engine, see [sync.md](sync.md).
  `Modulators` holds the modulator views (`LFOModulator`, ...) and six parts that only they use (`PanelBeat`,
  `PanelTiming`, `PanelCenterWidth`, `EditorStepsValue`, `EditorFloatRange`, `SelectorRedisAddress`). `Modifiers` holds the modifier views, in the subfolders `Camera`, `Color`,
  `Compositing`, `Layer`, `Spread`, `Text`, `Transform` and `Visibility`. `Spread` also holds the Count field that only its views use (`EditorSpreadCount`). `Editors` holds the modulatable value editors (`DragValueModulatable`, ...).
  `Assignment` holds the button that assigns a modulator (`ButtonModulatorAssign`). The controls of `Editors`,
  `Assignment` and `Modulators` that are not views keep the one namespace `CMiX.Studio.Avalonia.Views.Modulation`.
- `Views/Entities`: the views of a text and of a fullscreen quad, and the panel of an entity (`PanelEntity`).
- `Views/Compositing`: the view of a group (`Composition`), the view of a scene (`TabLayerPostFX`), and the parts of a composable: its panel (`PanelComposable`), its toggles, its settings and the Output setting (`SettingsOutput`).
- `Views/Rendering`: the views of the ambient occlusion and the local reflection, and the output mappings. `Cameras` and `Lights` hold the views of a camera and of a light, each with the view of its settings.
- `Views/Materials`: the views of a material. `Views/Transformation`: the views of a transform.
- `Views/Texturing`: the texture views. The subfolders `Filters` and `Sources` hold the filter and the source views.
- `Views/Assets`: the view of the asset manager. `Mesh` holds the views of a mesh and of a 3D text (`SettingsMeshBox`).
- `Views/Colors`: the ramp editor. `Views/Curves`: the curve editor of a value (`EditorCurveValue`).
- `Views/Text`: the toggles of the text style and the font row (`ComboBoxFontFamily`). `Views/Presets`: the preset list.
- `Views/Preview`: the panel of the engine preview (`PanelPreview`), its bar (`ToolbarPreview`), the guides of the View popup (`PanelPreviewGuides`) and the lines on the image (`FrameGuides`).
- `Views/Tempo`: the tempo panel, the clock states, the easing and the quantize.
- `Views/Prefabs`: the lists of prefabs and of the repository, for example `ListPrefabSlot` and `SelectorPrefab`.
- `Views/Tree`: the view `PanelProjectTree` and its parts. See [tree.md](tree.md).
- `Views/Shell`: the views of the parts that run the application:
  - `Views/Shell/Networking`: the panels, the settings and the converters of the sync.
  - `Views/Shell/Areas`: the side panel `PanelSide`, the inspector `PanelInspector`, the main tabs `PanelMainTabs` (Entities, Textures, Cameras and Lights) and the Project panel `TabSettings`.
  - `Views/Shell/Menus`: the main menu, the Add panels, the entry menu `ContextMenuPrefab` and its table of entries `EntryMenuActions`.
  - `Views/Shell/Keyboard`: the keys and the focus between the panels.
  - `Views/Shell/Dialogs`: the dialog window, its owner and its view locator.
  - `Views/Shell/Windows`: the main window, the toolbar window and the window dock.
  - `Views/Shell/Projects`: the start page (`PanelStartPage`), its large picture and its cards.
  - `Views/Shell/Settings`: the settings of the shortcuts (`SettingsShortcut`), of Auto Save (`SettingsAutoSave`) and of the start page (`SettingsStartPage`).
  - `Views/Shell/Logs`: the log of the session.

The generic controls are in CMiX.UI.

The names of the views and the controls follow the order rule in `.claude/rules/code.md`, section The order of the words: the kind first, then the thing.

The `DataContext` of a value editor is the value it edits. On pointer down the editor hands it to `ValueDragSource.BeginDrag`, and the handler maps it to `IDraggable.BeginDrag`.
The test `EditorDataContextTests` pins this rule. The one exception is the `BPM` editor of `PanelTempo`.

The other folders of CMiX.Studio.Avalonia are below. The rules for a new type
are in `.claude/rules/code.md`, section Folders and names of the Studio.

- `Shell`: the parts that run the application. It holds:
  - `Shell/Logs`: what the Studio tells the user: `Log` keeps the latest entry for the footer and the log of the session (`All`, 100 entries), and it has `Info`, `Warning`, `Error` and `ErrorOfAction`.
  - `Shell/Prompts`: what the Studio asks the user: the save prompt `UnsavedChangesPrompt`, and the question before a change of a running show (`IRunningShowPrompt`).
  - `Shell/Settings`: the files of the user: `connection.json`, `preferences.json`, `state.json`, `start-page.json` and, in `Shortcuts`, the shortcut file. `Theme` reads `theme.json`.
  - `Shell/Persistence`: the running project: load, save, unsaved changes, the emergency save.
  - `Shell/Projects`: the start page and the recent projects (see The start page).
  - `Shell/Networking`: the connection settings of the sync (`SyncSetup`), the facts of the network (`NetworkStatus`), its traffic and its problems, the engines (`EngineList`) and their lines on the screen (`EngineSlots`).
  - `Shell/FileDrop`: the files that the user drops from disk: the rules of the tree (`TreeFileDropRules`) and the drop behaviors. The rules of a path (`PathDropRules`) are in `CMiX.Core/Assets`.
  - `Shell/Areas`: what each area of the main window can show (`PanelChoice`).
  - `Shell/Windows`: what the main window and the main menu bind (`Main`, `MainMenu`).
  - `Shell/Editing`: the types that join an edit of a CMiX.UI control to Core: the undo scope of a stroke (`StrokeUndoScope`), the sync of an editor with a Core value (`EditSync`, the base of `CurveEditSync`, `StepsEditSync` and `RampEditSync`), the lifetime of that sync in a value view (`EditSyncLifetime`), the value drag of an editor (`ValueDragOfEditor`).
  - `Shell/Themes`: `Generic.axaml`, the shared styles in `Styles`, the icons in `StudioIcons` and the converters in `Converters.axaml`.
    The control theme of a Studio control is next to its class, for example `Views/Assets/Mesh/FrameMeshShape.axaml`.
  - `Shell/DependencyInjection`: `AddCMiXStudio`, the one registration of the Studio graph that the app and the tests call.
- `Prefabs`: the commands of a list (`ListCommands`, given to a view by `ListCommand`) and the reorder of a manager (`ManagerReorder`, made by `PrefabManagerToReorderTargetConverter`).
- `Presets`: the preset files of the user (`PresetFiles`), the presets of each shader type (`PresetRepository`) and the preset of one filter or shader source (`ShaderPreset`).
- `Views`: the controls and the code that reads the visual tree.
  `EnumValuesExtension` lists the values of an enum for a list (`{Views:EnumValues {x:Type P:T}}`).
  A list with its own order is a static class next to its view, as `Text3DAlignments`.
  One exception: `BlendModeOrder` is next to its enum in `CMiX.Core/Shaders`, because several views use it.
  The Studio shows an enum value with spaces: `ColorBurn` is Color Burn. `EnumToDisplayNameConverter` gives the text with its context (`BlendMode|Color Burn`),
  so use it only inside `{ui:Text ...}`. The style
  `EnumValueStyles` (in `Shell/Themes/Styles`) sets it on every `ComboBoxCaptioned` and `ListBoxCaptioned`. A new list of enum values in one of them needs nothing.
  A value with a `[Description]` shows that text: `SRgb` is sRGB. The search of a list finds an entry by its code name and by the text that it shows.
  A behavior is next to the views it serves, for example `ModulatorHoverBehavior` in `Views/Modulation`.
- `Preview`: the engine preview: the state of a panel (`PreviewArea`), the sources, the zoom and the receiver (see Engine preview). `Preview/Guides` holds the guides and their lines. `Preview/Spout` holds the info of the Spout sender and the copy of its texture.
- `Tempo`: the master beat of the Studio: the clock sources, the tempo strip and the beat animation
  (`BeatAnimations`, `AnimatedDouble`, see The beat clock of the Studio). The beat converter `BeatToLitPadConverter` is in `Views/Tempo`.
- `Tree`: the hub, the rules, the layout math and the drag snapshots of the project tree. `Tree/Badges` holds the badges of the entries.

## Language

The Studio shows English, 简体中文 or Türkçe. The user picks the language on the Interface page of Preferences, and the screen changes at once. The key of a word is the English text. `preferences.json` keeps the code of the language (`Interface.Language`).

### How to write a text

| Where | Write |
|---|---|
| A fixed text in XAML | `{ui:Text Play}`, `{ui:Text 'Add a channel'}` |
| A bound English text | `{ui:Text {Binding Name}}` |
| A sentence with a value | `{ui:Text 'Clock source: {0}', Value={Binding Name}}`. A text that starts with `{0}` needs `{}` first: `'{}{0} missing asset(s)'` |
| A `Caption` | `Caption="Language"`, plain English. The control translates it where it draws it |
| A text in C# | `UiText.Of("Scene")`, `UiText.Format("Cannot put {0} in {1}", item, owner)` |
| A control that C# makes | `UiText.Binding("Close")` |

`UiText.Of` and `UiText.Format` read the language one time. A text that stays on the screen needs a binding, or its owner makes it again on `LanguageWatcher.Changed`. A line of the Log keeps the language that it had when it was written. A thread other than the UI thread gets English. Never give these functions a text of the user.

### How a word is found

`TextTable` ignores upper and lower case. A key can have a context before a `|`: `BlendMode|Screen`. The table looks for `BlendMode|Screen`, then for `Screen`. Add a context only when one English word needs two words in another language. With no word, the screen shows the English text without the context. An axis letter or a number at the end stays: `Scale X` uses the word of `Scale`.

### How to add or correct a word

The words are in `CMiX.Studio.Avalonia/Language`: `Texts.zh-Hans.resx` (Chinese) and `Texts.tr.resx` (Turkish). The two files have the same keys. To correct a word, change its `<value>`. To add a word, run `MissingWordTests`: it gives the line to add to each file, with an empty `<value>`. Put the line in the order of the names, with no case, and write the word.

A Turkish word gets no ending after a `{0}`: the ending changes with the name. Write `Hedef: {0}`. Capitals come from `UiText.ToUpper`, because the Turkish capital of i is İ. A search finds a Turkish letter with or without its mark: `isik` finds `Işık`.

| Test | What it keeps |
|---|---|
| `MissingWordTests` | Each text of CMiX has a word, or it stays in English |
| `StaleWordTests` | Each key of a file is a text that CMiX shows |
| `TextsFileTests` | The order, no double key, no empty word, the same `{0}` places and line breaks, no new space at an end |
| `TextLiteralTests` | No view writes a text with no `{ui:Text}` |
| `PseudoLanguageTests` | No view shows a text that did not go through the table. A new view must open in this test |
| `PresetWordTests` | The factory presets of one shader have different names in each language (context `Preset\|`) |

### The name of an item

The project keeps the English name. The screen shows the default name of a type in the language of the Studio: in XAML `{StudioPrefabs:ItemName}`, in C# `ItemNames.Of(item)`. The copy numbers stay: `Blur.001`. A name that the user typed is never translated. One limit: a user who types `Blur` on a Blur sees 模糊. A rename box gets `ShownText`, so a rename with no change writes nothing. A search finds an entry by its English name and by the shown name.

### What stays in English

The names of products and formats, the names of persons and algorithms, the letters of an axis or a channel, and the names of the keys in a key hint. The list is in `NamesInEnglish` (`CMiX.Studio.Avalonia.Tests/Support`), with a reason for each group.

### How to add a language

Add the file `Texts.<code>.resx` next to the others. In `LanguageChoice`, add the choice and add it to `All`. The application needs no other change. Also:

- `LanguageChoiceTests` lists the choices, so add the new one there.
- `MissingWordTests`, `StaleWordTests`, `TextsFileTests` and `PresetWordTests` list the files or the codes. Add the new one there, else nothing checks it.
- `StudioFonts` gives the Chinese letters a Chinese font. A language with such letters, for example Japanese, needs a look there.

## The UI library

The library `CMiX.UI` is described in [ui-library.md](ui-library.md): the folders, the sizes, the panels of a list, the names of the controls and the styles, the colors, the theme file, the roles, the corners and the scrolling.

## Menus and popups

The menus and the popups are described in [popups.md](popups.md): the close rules, the press and the release, the four places of a popup, the tooltips and the Add panel.

## Keyboard shortcuts

The Studio reads its keyboard shortcuts from `%AppData%\CMiX\studio-shortcuts.json`. This file is separate from the other settings files. When the file is missing, the Studio writes it with the defaults. When the Studio cannot write it, the Studio starts with the defaults. When the Studio cannot read it, the Studio starts with the defaults, and the next save first copies the file to `studio-shortcuts.json.unread`.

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
| `Window.MaximizeArea` | Ctrl+Space | Maximize the area under the pointer, or show every area again |
| `Tree.Focus` | none | Put the focus on the cursor entry of the tree |
| `Tree.Inspect` | Space | Show an entry in the inspector, as a middle click on it. A selection never moves the inspector |
| `List.Add` | Shift+A | Open the Add panel of the tree on the target entry. On the header of a card, press the add button of its list |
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
| `Tree.Hide` | H | Hide or show the target entry, as a click on its eye. A notification shows "Hidden:" or "Shown:" and the name, with the `Edit.Undo` key |
| `Tree.ShowAll` | Alt+H | Show every hidden entry of the tree as one undo step. A notification shows "All entries shown" with the `Edit.Undo` key. With no hidden entry, nothing changes |
| `Tree.Grab` | G | Grab the target entry, as G in Blender: the entry follows the pointer at once, with no pressed button. The arrow keys move the mark to the next valid place; after a key, the pointer takes the mark back when it moves more than 14 px. A left click or Enter puts the entry down, one undo step. A click where the entry cannot go does nothing. A right click, Escape, a focus in another panel or another window ends the grab with no move |
| `Tree.Group` | Ctrl+G | Put the selected rows into a new group, as one undo step. The group takes the place of the active row (the selected row that the inspector shows), and the rows keep their order in it. Rows of two stacks, an entity, a camera, a light or a modifier, and a scene that shares items with the scenes of its stack do not go into a group: the key writes the reason to the Log, and the entry Group of the menu of a row is greyed |
| `Preview.Fit` | F | Show the whole image. It stays fit when the panel changes its size |
| `Preview.Fill` | Shift+F | Fill the panel with the image |
| `Preview.ZoomIn` | + | Zoom in around the middle of the panel, one step of the wheel. The plus of the numpad works too |
| `Preview.ZoomOut` | - | Zoom out around the middle of the panel, one step of the wheel. The minus of the numpad works too |
| `Preview.Zoom100` | NumPad1 | One pixel of the image on one pixel of the screen |
| `Preview.Zoom50` | NumPad2 | Zoom to 50% |
| `Preview.Zoom25` | NumPad4 | Zoom to 25% |
| `Preview.Zoom200` | Ctrl+NumPad2 | Zoom to 200% |
| `Preview.Zoom400` | Ctrl+NumPad4 | Zoom to 400% |
| `Preview.ShowPreview` | 0 | Show the Preview source, as a click on the Preview toggle |
| `Preview.ShowOutput1` to `Preview.ShowOutput9` | 1 to 9 | Show the output. An output that is not used changes nothing |
| `Preview.OpenView` | Z | Open the View popup. Then R, G, B or A shows that channel and closes the popup, and the letter of the channel that shows gives All. The letters are fixed |
| `Preview.ShowGuides` | Shift+Alt+Z | Hide or show all the guides. The View popup can be open, and it stays open |
| `Curve.Remove` | Delete | Remove the selected points of the curve |
| `Curve.NudgeLeft` | Left | Move the selected points to the left. Shift gives a bigger step |
| `Curve.NudgeRight` | Right | Move the selected points to the right. Shift gives a bigger step |
| `Curve.NudgeUp` | Up | Move the selected points up. Shift gives a bigger step |
| `Curve.NudgeDown` | Down | Move the selected points down. Shift gives a bigger step |
| `Curve.Copy` | Ctrl+C | Copy the curve |
| `Curve.Paste` | Ctrl+V | Paste a curve |
| `Curve.GridFiner` | . | Make the grid finer |
| `Curve.GridCoarser` | , | Make the grid coarser |

The part of a name before the dot is its scope. Two names of one scope must not have the same gesture. The `Edit`, `File` and `Window` keys work in every scope, so their gestures must not be the gesture of any other name. The `List` keys also work in the tree, so a `List` name and a `Tree` name must not have the same gesture. The `Curve` keys work only while a curve editor has the focus, so a `Curve` name can have the gesture of a `List` or a `Tree` name. The `Preview` keys have the same rule. `Tree.Focus` and `Tree.ClearSearch` also run while another panel is active, so their gestures must not be the gesture of any other name. The defaults of the `Curve` keys come from `CurveGestureDefaults` in CMiX.UI, the defaults of `EditorCurve`. An entry with an unknown name, or with a gesture that does not parse, is ignored and the default stays. An empty gesture removes the shortcut. In the file, a digit key is `D1` to `D9` and `D0`, for example `"Ctrl+D1"`.

The panels are the side panels of the window. The keys go to the panel under the pointer, as in Blender, and every panel follows the same rules (`PanelFocusCycle`):

- The pointer that goes into a panel makes it the active panel, with no click. No key changes the panel. Tab goes around in its panel.
- The pointer over no panel, for example over the title bar or between two panels, makes no panel active. Then no key of a panel works. The `Edit`, `File` and `Window` keys still work.
- When the pointer leaves the window, the last panel is active again, so the keys work while the operator looks at the output on another screen.
- A text box in edit, an open menu, a drag and another window in front, such as Preferences, keep the keys.
- At the start, and when the active area closes, the first panel after the Tempo strip is active until the pointer moves.
- Each panel has a current item that gets the keys. In the tree it is the cursor entry. In the Assets panel it is the selected asset, else the first one. In the Tabs panel it is the shown tab. In each other panel it is the title of a section or a card (`PanelCurrentItem`). When the pointer comes back, it is the last title, or the title of the section that held the last focused control. So a key never changes a value of the project by accident.
- Up and Down go to the title above and below. Space opens or closes the section. The title with the keys has a thin white frame, as the cursor entry of the tree.
- A panel with no such item, for example the Log or the Preview, is active with no focus. The keys then do nothing in the tree. The `Preview` keys need no focus.
- When no control has the focus, for example after a menu closes, the current item gets it.

`PanelFocusCycle` marks the active `PanelSide` with the class `active`, and `PanelFocus.axaml` gives it a white frame all around (`OutlineActiveBrush`). `Tree.Focus` has no default gesture. Set one on the Keymap page of Preferences.

Every tree shortcut but `Tree.Open` and `Tree.ClearSearch` has one condition, also `List.Add`: no text box has the focus and the panel of a tree has the focus. The panel of a tree gets the focus when the pointer goes into it, so a shortcut acts in the tree that the user points at. No tree shortcut works while an entry is dragged, but `Tree.Expand`, which then opens or closes the entry under the pointer. `Tree.Open`, Enter and the arrow keys need the focus in the tree. The file holds every default since its first save, so a default of an earlier version that is still in the file gives the default of now: a `List.Duplicate` of Ctrl+D becomes Shift+D, and a `List.Rename` of F2 becomes Ctrl+R. The six `List` names had the scope `Tree` in earlier versions. A file with an old name gives its gesture to the `List` name, and the next save writes the `List` name. When the file has both names, the `List` name wins.

The `Preview` keys act on the active panel, and only while it shows the Preview. `PreviewKeyInput` runs them on the `PreviewArea` of that panel. The main window gives them each key that no key binding took. They do nothing while a text box has the focus, a popup is open or a drag runs. While the View popup is open, only its letters, `Preview.ShowGuides` and Escape work. Escape closes the popup.

The Keymap page of Preferences edits the shortcuts and saves each change to the file at once, and a missing file is created on save. A red "!" marks a gesture that two commands have and that can conflict, and its tooltip names the other command.

The page draws a keyboard above the lists (`PanelShortcutKeyboard`, with its state in `ShortcutKeyboard`):

- The box "Area" picks the Project Tree, the Preview or the Curve Editor. The left card has the shortcuts of that area, and the card Global has those that work everywhere. The List keys also work in the tree, in the card Entries.
- A key has the looks of a control: brighter (`SurfaceOn`) with a name when it does something with the shown modifiers, and faded (`OpacityDisabled`) when it has no shortcut. A dot marks a key that has more shortcuts with other modifiers. A red "!" marks a conflict.
- A key that the user holds, a modifier that is on and the key of the line under the pointer have the white outline (`OutlineActive`). A click on Ctrl, Shift or Alt locks the modifier.
- A key that the user holds or points at lights its lines in the lists. A press or a click opens the card of the first line and scrolls to it. A card stays open or closed until the Studio ends. Escape closes the window.
- `KeyboardLayout` draws the keyboard of the language that Windows has now (`IKeyboardLanguage`). The American keyboard has a sign key beside Enter that gives `\`. Each other keyboard gets the European shape, with an Enter of two rows. A gesture with no key on that keyboard shows in the lists only.
- A new command needs a short name in `ShortcutCommands.KeyLabelOf` when its label has no room on a key. `PanelShortcutKeyboardTests` fails on a cut name.

The title bar of the main window is one line of `TitleBarHeight` (32): the home button of the start page, the main menu, the name of the project, the sync status and the window buttons (`TitleBarButtonWidth`, 46). `PanelTitleBar` puts the name in the middle and moves or cuts it when the sides need the room. The sync status is `ButtonSyncStatus`, as in the bar of the Network panel: when the projects are not in sync, it is a button that opens Resolve Sync. Below a width of 640 it shows its dot only. A drag of the bar moves the window. A double click maximizes it, or restores it.

The footer of the main window shows the key hints of the control under the pointer, at the left. The latest entry (`PanelLog`) is centered after the hints. `PanelFooter` gives it `LogEntryMinWidth` (240) and its width is at most `LogEntryMaxWidth` (800). The entry keeps its zone while the hints are empty. An Info and a Warning end after 5 s, an Error after 10 s (`Log.LatestDuration`, `LatestErrorDuration`). The level gives the color: the icon box, and the text band at `OpacityLow` (`LogLevelStyles`). `Log.All` keeps the entries of the session, 100 at most. A click on the entry opens the Log window (`WindowLog` on `WindowOwned`, one window), a list of the log with a Copy button on each row (`ListLog`). An error of an action that the user started (Open Project, Save Project, Add Assets) uses `Log.ErrorOfAction`: it adds the Error and opens `DialogError` at `CenterOfWindow`. Any other error uses `Log.Error` and shows in the footer only. The popup moves by its title. A press outside or Escape closes it. A running temporary mode keeps the hints of its owner. `KeyHintSource.Hints` holds the hints of a control. `KeyHintPointer` finds the nearest control with hints and sets its content on the window. The `KeyHintStrip` of the footer shows it. Over the tree, the footer shows the keys of the current mode of the tree (`TreeHints`): the entries (Arrows move, Enter select, E open, W menu, Shift+A add, Ctrl+Z undo) and the search field (Enter next, Shift+Enter previous, Down to tree, Escape clear). Over the image of the Preview, the footer shows the keys of the zoom and the sources (`PreviewKeyHints`). While a popup or a menu is open, the footer shows only the hints of the control under the pointer inside it, else nothing. It shows the gestures of the shortcut file, so a changed key shows correctly. The strip takes no click and no focus. The entry takes a click. The toggle "Show key hints" in the card Footer of the Preferences hides it. The Studio saves the toggle in `preferences.json` one second after the change, as `Interface.ShowKeyHints`.

While a text box has the focus, the text box gets the keys first. In the tree, the shortcuts do nothing while a name is edited.

In the tree, the arrow keys, Page Up, Page Down, Home and End move the keyboard focus from entry to entry. Left collapses an entry or goes to its parent. Right expands an entry or goes to its first child. The entry with the focus has a thin white frame. The keyboard focus does not select the entry: it writes no undo step and sends nothing to the peers. Enter or a click selects the entry. The target entry is the entry of the arrow keys, else the selected entry. The tree shortcuts act on the target entry.

`Tree.CollapseOthers` (Alt+E) keeps the path to the target entry open. Its parents open and every other entry closes. The entry keeps its own state. The entry stays at its place on the screen, or the tree scrolls to it when it was out of view.

`Tree.CloseLevel` (Q) and `Tree.OpenLevel` (Shift+Q) act on the whole tree, one level at a time. Q closes every open entry at the greatest depth among the entries that show. Shift+Q opens every closed entry at the smallest depth among the entries that show. `Tree.ExpandBranch` (Shift+E) opens the target entry and every entry under it. `Tree.CollapseAll` (Shift+Alt+E) closes every entry. An entry that closes over the cursor entry takes the cursor. These keys write no undo step and send nothing to the peers.

After a rename or a move by key, the keyboard focus goes back to the entry. A click on another control keeps the focus where you clicked, until the pointer goes into another panel.

## The project tree

The project tree is described in [tree.md](tree.md): what the user sees, the two hubs, the drag, the entries, the behaviors, the keys and the search.

## Engine preview

The user picks Preview in the list of a side panel. The panel shows the image that the engine sends.

The bar of the panel (`ToolbarPreview`) binds to the `PreviewArea` of the panel. It holds the sources: the Preview toggle, then the numbers 1 to 9 of the output slots, as the Output setting of the
inspector. A number whose output no visible root item uses (`OutputRules.UsedOutputs`) is greyed and cannot be clicked. Preview shows
the item of the tree, with its name and the pin. An output shows the whole picture of that output. The source is saved per area in `state.json` (`Source` of `AreaSettings`). A source whose output
is no longer used shows Preview, and comes back when its output comes back. A click on the Preview toggle removes that kept output, so the panel stays on Preview.
At the right end, the Fit button is on while the image is fit, and the zoom button shows the percent and opens a menu: Fit, Fill and 25% to 400%. Fit and Fill also work while there is no image: the next image then comes with that mode. A fixed zoom does nothing with no image. The View button opens a popup with the channels (All, R, G, B and A) and the eight guides (`PanelPreviewGuides`, which binds to `PreviewGuides`). The options of the Grid and of the Radial show only while that guide is on. The eye hides all the guides, and a new guide shows them again. The guides, their options and the eye are saved with the area (`PanelSettings` of `AreaSettings`). The zoom and the channel are not saved.

The image fits the panel, and a checkerboard shows behind its transparent parts. Each side panel has its own zoom (`PreviewZoom` in `PreviewArea`), which stays when the source changes and is not saved. The wheel zooms at the pointer, the middle drag moves the image, and Ctrl with the middle drag zooms at the point of the press (`PreviewPan`).

### The path

1. The engine sends the final image with the vvvv `SpoutSender`. The name of the sender is `CMiX Preview`. Each used output has its own sender, `CMiX Output 1`, `CMiX Output 2`.
2. `SpoutSenderInfo` reads the 280 bytes of the sender info from Spout shared memory: handle, width, height and format.
3. `SpoutTextureCopy` opens the texture of the sender and copies it into its own texture with a keyed mutex. Avalonia refuses a texture with no keyed mutex.
4. `PreviewReceiver` reads one sender at each tick and sets the problem. Its `PreviewCopy` owns the copy and checks the GPU. Its `PreviewLog` writes the problem to the Log. Its `PreviewImage` imports the copy into Avalonia and updates one surface. `PreviewReceivers` gives one receiver per sender and channel, made on the first ask. `PreviewSources` holds the source list. Both are singletons.
5. Each `PanelPreview` shows the surface of the receiver of its source with its own visual. Its `PreviewFrameLoop` ticks the receiver on each animation frame while the panel is visible, and shows the surface. Two panels on one source and one channel share one receiver.

The code is in `CMiX.Studio.Avalonia/Preview`, with the subfolders `Guides` and `Spout`, and in `CMiX.Studio.Avalonia/Views/Preview`.

### The limits

- The Studio and the engine run on the same machine and on the same GPU.
- The format is R8G8B8A8 only (DXGI formats 28 and 29).
- The Studio copies once per frame of the Studio, so the preview follows the refresh rate of the monitor. A hidden panel, as behind the start page, makes no copy.
- The Studio takes no Spout lock. It never blocks the engine. A torn frame is possible.
- In headless and in software mode, Avalonia gives no GPU interop. The panel shows a message.

### The engine side

Only the engine on the Studio PC draws the preview. The patch sets `RenderStepProcessor.DrawsPreview` on that machine. It is not synced and not saved. With `DrawsPreview` on, the render list holds two more kinds of context, both whole and not tiled:

- The preview context renders the item that the Preview shows (`Project.PreviewItem`). `PreviewTarget` is the target of its last step.
  - A group, a scene or a texture renders whole. Another item, as an entity or an own filter, gives its nearest owner that renders.
  - A filter of the stack of a group shows that group up to the place of the filter. A hidden filter shows the items below its place.
  - A root filter shows its result on the output of the nearest item below it: the wall of that output, made from the root items up to the filter. With no item on an output below it, the Preview is empty.
- The final context of an output renders the steps of the wall of that output, then the blend of its pictures. So a root filter runs one time for each run of items of the output, and the final image is the picture of the wall. `FinalOutputs` lists the outputs that have one, from the lowest. `GetFinalOutputTarget(output)` gives the target of its last step.

`GetResolution(context)` gives the resolution of these contexts and of the worn contexts. A final context has the resolution of its output. The preview context has the resolution of the output that its item shows on. A composable that is only worn has its own resolution (`TextureResolution`).

The engine keeps one filter object for each key of `FilterKeys`. A key holds the id of the filter and the key of its step (`RenderStep.FilterKeyOf`). The key of a step starts with what its context renders: the number of an output of the wall, `worn/` and the id of the worn composable, `preview/` or `final/`. So a key stays the same when the number of a context changes, and a filter with a memory, as Echo, keeps its pictures.

`Project.PreviewItem` is in the project file and on the wire. `ProjectStateHash.ComputeWithoutSelection` leaves out `PreviewItem` and the `SelectedIndex` of each list. `UnsavedChanges` and `AutoSave` use it, so a click on a row of the tree does not make the Studio ask to save. The file still holds both. The sync keeps `ProjectStateHash.Compute` with both (`ProjectSyncTarget.AreSame`): the selection travels to the engine (`MessageSelectItem`).

In `CMiX_ENGINE.Definitions.vl`, `StackProcessor` gives the texture of `PreviewTarget` to `CMiXCompositionOutput`. There it goes to `ChangeFormat` with `R8G8B8A8_UNorm_SRgb`, then to `SpoutSender` with the name `CMiX Preview`. No node there makes the image smaller. In `StackProcessor`, a ForEach over `FinalOutputs` sends the texture of `GetFinalOutputTarget` through `ChangeFormat` to a `SpoutSender` with the name `CMiX Output` and the number of the output.

### The messages

`PreviewReceiver.Problem` is a `PreviewProblem`. Each change writes one line to the Log. The panel shows the message while the problem is not `None`. A hidden panel does not read its sender, so a sender that is lost in that time gives its message only after the panel shows again.

| Problem | Message | When |
| --- | --- | --- |
| `NoSender` | No image from the engine (sender CMiX Preview), with the sender of the source | The engine does not run, or the patch has no `SpoutSender`. |
| `WrongFormat` | The engine sends a format that the preview cannot show. Send R8G8B8A8. | The format of the sender is not 28 or 29. |
| `OtherGpu` | Cannot open the engine image. Run the engine and the Studio on the same GPU. | The Studio cannot open the texture of the sender, or the sender is on another GPU. |
| `NoGpuPreview` | No GPU preview in this rendering mode. | Avalonia has no GPU interop, or the Studio cannot make its D3D11 device. |
| `Failed` | The preview stopped on an error. See the Log. | A tick throws, the import of the image fails, or the copy fails (a preview texture that cannot be made, an abandoned mutex). The Log line has the reason: the message of the error, or the size of the image that does not copy. |
| `DeviceLost` | GPU device reset. The preview restarts automatically. | The GPU device of the Studio or of the copy is lost. The next tick gets the GPU objects again. |

### The tests

The tests are in `CMiX.Studio.Avalonia.Tests/Preview`, with the same subfolders, and in `CMiX.Studio.Avalonia.Tests/Views/Preview`. The tests that need a GPU use `[GpuFact]`. They skip when no hardware D3D11 device exists.

## How to test the engine patch

The engine has two paths. The old path is `ComposableProcessor`. The new path is `StackProcessor`: it runs the render list of `RenderStepProcessor`, one flat list of steps for each render context.

Six classes of `CMiX.Core/Rendering/RenderSteps` make the render list:

- `RenderStepProcessor` keeps the list, makes it again after a change, and gives it to the patch.
- `RenderStepWatcher` says that something the list reads has changed.
- `StackStepWriter` writes the steps of the root stack, of the groups and of the worn composables.
- `PreviewStepWriter` writes the steps of the preview item and of the final outputs.
- `RenderList` holds the steps and the pictures. `RenderContexts` holds the numbers and the names of its contexts.

### The switch

- `ComposableSwitch` in `CMiX_ENGINE.Definitions.vl` holds the Boolean `New Path`. Off: `ComposableProcessor` runs. On: `StackProcessor` runs. The two never run at the same time.
- `CMiX_ENGINE.vl` calls `ComposableSwitch`. `dl_pm.vl` of the parent repository still calls `ComposableProcessor`, so it runs the old path.
- The owner sets the switch by hand on each machine. The Studio does not show the switch and does not sync it. The saved patch has `New Path` on.

### The render list as text

- `RenderStepText` writes the steps of each context as lines, with the names of the items.
- The engine shows the same text: `RenderStepProcessor.StepsText`, read by the operation `StepsText` of the patch.
- The Studio writes the same text to the Log after each change, when the Preferences toggle "Write the render list to the Log" is on (`InterfaceState.LogRenderList`, `RenderStepLog`). It is off by default.
- `StackCasesFileTests.Write_TheCases_SavesTheProjectFiles` saves the cases of `StackCasesProject` as `.cmix` files, and a `.steps.txt` file next to each. Set `CMIX_STACK_CASES` to the folder of the files, and `CMIX_STACK_BASE` to a `.cmix` file that gives the output mappings of the venue. The test skips when a variable is not set.

| What you see | Which part is wrong |
| --- | --- |
| The text of the engine equals the `.steps.txt` file, and the wall is wrong. | The patch. |
| The text of the engine differs from the text in the Log of the Studio. | The sync. |
| The text in the Log differs from the `.steps.txt` file of a case that did not change. | Core (`StackStepWriter`, for a preview `PreviewStepWriter`). |

### The target viewer

- `StackProcessor` has two Integer pins, `Debug Target` and `Debug Target 2`. At -1 a pin does nothing. At n it shows the texture of target n.
- Step from target 0 up and compare each target with the line of the step that writes it. The first wrong target names the wrong step.

### The cases and their twins

- `StackCasesProject` (`CMiX.Core.Tests/Support`) builds the cases in Core code, so the unit tests and the wall use the same data. No user file is in the repository.
- Each case has a twin in the shapes of the old path, with the same picture and the blend mode `Difference`. Solo the case and its twin together: the wall must be black. A shape that shows is the fault. Remove the Solo of the twin to see the picture of the case.
- After each change of the patch, Solo each case with its twin. Each wall must be black.

## Modulators

### Redis addresses

The Project panel holds the list of Redis addresses of the project. Click an address to edit it. The buttons at the side add, remove and move addresses. The project file stores the list.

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

[`EditorCurve`](../CMiX.UI/Controls/Curves/EditorCurve.cs) holds the curve and its settings. [`CurveDrag`](../CMiX.UI/Controls/Curves/CurveDrag.cs) takes the pointer, [`CurveKeys`](../CMiX.UI/Controls/Curves/CurveKeys.cs) takes the keys, and each part of the graph draws itself: [`CurveGrid`](../CMiX.UI/Controls/Curves/CurveGrid.cs), [`CurveGhosts`](../CMiX.UI/Controls/Curves/CurveGhosts.cs), [`CurveLine`](../CMiX.UI/Controls/Curves/CurveLine.cs), [`CurvePointMarks`](../CMiX.UI/Controls/Curves/CurvePointMarks.cs) and [`CurvePlayhead`](../CMiX.UI/Controls/Curves/CurvePlayhead.cs). [`CurveEdit`](../CMiX.UI/Controls/Curves/CurveEdit.cs) holds the points and the selection. [`CurveText`](../CMiX.UI/Controls/Curves/CurveText.cs) makes the text of copy and paste.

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

[`CurveEditSync`](../CMiX.Studio.Avalonia/Shell/Editing/CurveEditSync.cs) keeps the points of the editor and the Core value equal in both directions. [`EditorCurveValue`](../CMiX.Studio.Avalonia/Views/Curves/EditorCurveValue.axaml) takes the value in its `Value` property. It builds the sync, and it adds the row of shape toggles. `EditorStepsValue` and `EditorRampValue` take their value in the same way: the sync lives while the view is in the window, and a new value makes a new sync. [`EditSync`](../CMiX.Studio.Avalonia/Shell/Editing/EditSync.cs) is the base of the three syncs: it does not load a value that the editor already shows, and it writes only a value that differs. In CMiX.UI, the data of an Editor control is an `IEditorData`, and the control follows its `Changed` event with an `EditorDataWatcher`. The views [`ColorCurves`](../CMiX.Studio.Avalonia/Views/Texturing/Filters/ColorCurves.axaml) and [`CurveModulator`](../CMiX.Studio.Avalonia/Views/Modulation/Modulators/Timed/CurveModulator.axaml) use it.

The ghost curves of Red, Green and Blue have the dimmed color of their channel (`ColorCurvesGhostBrushesConverter`). The ghost curves of Master and Alpha are gray. The `Channel` of the filter is view state. It writes no undo step and no message.

### The strip and the shader

[`CurveStrip.Floats`](../CMiX.Core/Curves/CurveStrip.cs) bakes the five curves of [`ColorCurves`](../CMiX.Core/Texturing/Filters/ColorCurves.cs) into one strip of 256 texels. Each texel has four floats. Texel `i` holds `x = i / (W - 1)`. R is `red(master(x))`, G and B follow the same rule, and A is `alpha(x)`.

The shader [`CMiXColorCurves_TextureFX.sdsl`](../CMiX.Engine/shaders/TextureFX/Filters/CMiXColorCurves_TextureFX.sdsl) reads the strip with `LookupCurve` in [`CMiXGradientLookup.sdsl`](../CMiX.Engine/shaders/TextureFX/Common/CMiXGradientLookup.sdsl). `LookupCurve` samples the center of the texel. The curve acts on the encoded color, so the shader encodes before the lookup and decodes after it.

### The Curve modulator

[`CurveModulator`](../CMiX.Core/Modulation/Modulators/Timed/CurveModulator.cs) plays the time curve on the beat. It has the modes Loop and Once. Loop plays the curve again and again. Once plays it one time when the user presses Trigger. The ends of the curve are free in both modes: a looping curve with ends at different heights jumps at the loop point.

The length of the curve in beats comes from `BeatIndex`: 2 to the power of the index. In Seconds it is the `Seconds` value. [`CurveTimeGridConverter`](../CMiX.Studio.Avalonia/Views/Modulation/Modulators/Timed/CurveTimeGridConverter.cs) gives the editor a [`TimeGrid`](../CMiX.UI/Controls/Graphs/TimeGrid.cs): the length, the band steps, the most bands and the cells of a unit. The graph draws every other band darker, with the start of each band as a label. [`GraphBands`](../CMiX.UI/Controls/Graphs/GraphBands.cs) draws the bands, the cell lines and the labels. The step editor uses it too, with `TimeGrid.Steps(count)`: a band is 4 steps, and it has no labels. `Center` and `Width` scale the output.

The playhead of the editor shows in both modes. In Loop it reads the steady `Phase` of `BeatAnimations` through the animated value of the beat of the modulator. In Once it runs from the last Trigger to the end of the curve and waits there. In Loop in Beats, the playhead follows the beats of the engine (see The beat clock of the Studio). In Seconds and in Once, it follows the message `playhead` of the engine (see The playheads of the engine in `docs/sync.md`), else the clock of the Studio. Pause of the master beat holds the clock of the Studio, so the pulse of the beat and every playhead hold too.

### The Step modulator

[`StepModulator`](../CMiX.Core/Modulation/Modulators/Timed/StepModulator.cs) plays a pattern of 2 to 64 steps. It plays one step for each loop of its `Timing`. `Steps` is a `GenericValue<StepPattern>` that always holds 64 values from 0 to 1. `StepCount` shows the first values only. A smaller count keeps the other values. `Direction` is a `StepDirection`. `Bipolar` is a look only.

The chain is the chain of the Curve:

| Layer | Type | Job |
|---|---|---|
| Core | [`StepPattern`](../CMiX.Core/Modulation/Modulators/Timed/StepPattern.cs), [`StepPatternMath`](../CMiX.Core/Modulation/Modulators/Timed/StepPatternMath.cs) | The value, and the math that the engine and the Studio both call. |
| CMiX.UI | [`StepsEdit`](../CMiX.UI/Controls/Steps/StepsEdit.cs), [`EditorSteps`](../CMiX.UI/Controls/Steps/EditorSteps.cs) | The values, the count and the active bar. The control holds the settings and the hover. [`StepsDrag`](../CMiX.UI/Controls/Steps/StepsDrag.cs) takes the pointer, [`StepsColumns`](../CMiX.UI/Controls/Steps/StepsColumns.cs) and [`StepsBars`](../CMiX.UI/Controls/Steps/StepsBars.cs) draw. |
| Studio | [`StepsEditSync`](../CMiX.Studio.Avalonia/Shell/Editing/StepsEditSync.cs), [`EditorStepsValue`](../CMiX.Studio.Avalonia/Views/Modulation/Modulators/Timed/EditorStepsValue.axaml) | The sync of both directions, and the view with the tools under the graph. |

The input of the editor:

- A drag moves only the pressed bar, as a `SliderCMiX` does. Shift makes it fine. Ctrl snaps it to a tenth. A right press puts the value back. [`DragRun`](../CMiX.UI/Values/DragRun.cs) holds the running value.
- Alt and a drag paints. Each bar under the pointer takes the height of the pointer. The cursor stays shown ([`DragGesture.StartWithCursor`](../CMiX.UI/Values/DragGesture.cs)). One paint is one undo step.
- A click makes the bar active. The value of the active bar is the field under the graph, next to `StepCount`.

The four directions are Forward, Backward, PingPong and Random. `StepPatternMath.IndexAt(count, direction, cycle)` gives the step of a cycle. It clamps the count from 1 to 64. Random is a fixed hash of the cycle, so every peer plays the same step.

`Bipolar` changes the look only: the bars grow from the middle line. The stored value stays from 0 to 1. The output is `Center + (v - 0.5) * Width`, made in the engine.

The light bar is the step of `PlayheadAt`, from `Timing.LoopsAt`. In Beats it changes with the beat, and `StepModulator` adds the difference between the loops of the engine and the loops of the beat, so the step number is the number of the engine. In Seconds the light bar follows the message `playhead` of the engine. With no engine, the light bar goes on from its last step.

### The beat clock of the Studio

[`BeatAnimations`](../CMiX.Studio.Avalonia/Tempo/BeatAnimations.cs) counts the beats that were played, with the fraction. At each tick it takes the beats of the engine from [`MasterBeatReader`](../CMiX.Core/Tempo/MasterBeatReader.cs) (see `docs/sync.md`). When the engine sends none, its own clock goes on from the last place. A BPM change keeps that place. A Resync starts at 0. Each animated value gets its loops and its phase from this one number. The pads and the flash of the tempo strip read the same loops, so they count the beats of the engine.

The modulators in Seconds, the step number of a Step modulator and the Curve in Once do not use these beats. They follow the message `playhead` of the engine (see `docs/sync.md`).

### Timing, the LFO and the Random

[`Timing`](../CMiX.Core/Tempo/Timing.cs) is the part that holds the `Timebase` (Beats or Seconds) and the `Seconds` of a modulator. `LoopPhaseAt` gives the place in the loop: the phase of the beat in Beats, the time since the start wrapped on `Seconds` in Seconds. `LoopsAt` gives the number of whole loops: the loops of the beat in Beats, the loops since the start in Seconds. The modulator gives the time since the start, from `TimedModulatorBase.TimeSinceStart`: the start that the engine gave, else the last Resync. The Curve modulator, the Step modulator, the LFO and the Random have one. [`PanelTiming`](../CMiX.Studio.Avalonia/Views/Modulation/Modulators/Timed/PanelTiming.axaml) shows it: the Timebase list, then the beat panel or the Seconds field. Its DataContext is the modulator, because the beat panel binds to the modulator.

[`LFOModulator`](../CMiX.Core/Modulation/Modulators/Timed/LFOModulator.cs) and [`RandomModulator`](../CMiX.Core/Modulation/Modulators/Timed/RandomModulator.cs) follow the beat or the seconds. They are in the `Timed` folder with the Curve and the Step, the modulators of `TimedModulatorBase`. `TimedModulatorBase` holds the beat, the Center, the Width and the `Timing` of the four. `EasedModulatorBase` adds the Easing for the LFO, the Random and the Step. The Curve modulator has no Easing: its curve is the shape. `Signal` holds the FFT and the Integrator. `LegacyTypeNames` opens the old models Beat LFO and Beat Random as an LFO and a Random. The output of the LFO is `Value`, then `Cycles` and `Gate`. `Phase` moves the LFO along its wave, from 0 to 1.

The LFO card shows the wave in a read-only `EditorCurve` (`IsReadOnly`): no press, no key, no menu, no focus and no point marks. [`WaveCurve`](../CMiX.Core/Modulation/Modulators/Timed/WaveCurve.cs) gives the curve of the `WaveType`, bent by the Easing through `TweenerFloat32` of VL.CoreLib, the easing that the engine uses. The graph clips Back and Elastic easings to its box. The output does not clip.

A new timed modulator has three files, and no list to change:

- The class, in `CMiX.Core/Modulation/Modulators/Timed`: it extends `EasedModulatorBase` when it has an Easing, else `TimedModulatorBase`. It writes `PlayheadAt` with `TimeSinceStart`, its `Outputs` and its own values. `RandomModulator` is the shortest example. The Add menu finds it because it is an `IModulator`.
- The model, next to the class: `<Class>Model`, a record of `EasedModulatorModelBase` or `TimedModulatorModelBase`, with one property for each own value, of the same name.
- The view, in `Views/Modulation/Modulators/Timed`: it has the name of the class. It holds `PanelCenterWidth`, `PanelTiming`, its own fields and, with an Easing, the `Easing` view.

The engine needs a patch for the new modulator. A change of a model raises `SyncProtocol.Version`.

## Sync over Redis

The sync is described in [sync.md](sync.md): the three parts, the keys, the rules, the load, the headless engine and the tests.

## The Studio settings files

The Studio keeps its settings in `%AppData%\CMiX`, next to the shortcuts. Each file has one class and one `SettingsFile`:

| File | Holds | Class |
|---|---|---|
| `connection.json` | the Redis connection | `ConnectionSettings` |
| `preferences.json` | the preferences of the interface and the autosave | `PreferencesSettings` |
| `state.json` | the areas, the last added types and the engine count of the Network panel | `StateSettings` |

A missing file takes its first settings from `FirstSettings`. The next save writes them, also with no change. The values of `studio-settings.json` move one time: only when `preferences.json` and `state.json` are both missing at the start. `connection.json` does not count:

- `connection.json` takes the `Redis` object of `studio-settings.json` in `%AppData%\CMiX`. When that file is missing, it takes the one of the `studio-settings.json` that an older package left in the directory of the executable. Without old settings, it takes the shipped `connection.json`, in the directory of the executable.
- `preferences.json` takes the language, the key hints, the start page, the render list log and the autosave of the same file.
- `state.json` takes the areas, the last added types and the engine count of the same file.

So the shipped `connection.json` gives the first Redis connection of a new user without old settings. After that, a change of the shipped file changes nothing for this user.
`studio-settings.json` is the file from before these three files (`StudioSettings`). Only `FirstSettings` reads it, and only until `preferences.json` or `state.json` exists. The Studio never writes it. When you remove only `state.json`, you get the default areas, not the old ones. When the old file of the user is damaged, its values do not move, and the `studio-settings.json` in the directory of the executable is not used. The Log says so, with the way back: repair the file, delete the three new files, and start the Studio again.

`connection.json` holds a `Redis` object with nine fields:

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

The Studio saves a change one second after the last change, when the main window closes, and after an error that no code
catches (`SettingsSave`). When a write fails, the Log says it one time per file and session, and the next save tries again.
A change goes through `SettingsFile.Change`. Connect saves `connection.json` at once, and no other file.

An empty file, a broken file or a locked file gives the fallbacks, never the first settings. Before the first save over a
file that it could not read, the Studio copies this file to `<name>.unread`. When the copy fails, the Studio writes nothing.
A file can also appear after the start, for example on a slow network drive. When the user changed nothing, the Studio leaves
this file alone. Else it first copies the file to `<name>.unread`. A missing file with no first settings gives the fallbacks.
An empty field gives the same fallback:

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

`preferences.json` holds an `Interface` object (`InterfaceSettings`, read and written by `InterfaceState`):

```json
{ "Interface": { "ShowKeyHints": true, "ShowStartPage": true, "LogRenderList": false, "Language": "en" } }
```

`ShowStartPage` opens the start page at the start, also when the key is missing. `LogRenderList` writes the render list to the Log after each change.
A save of one key keeps the other keys of the file.

The same file holds an `AutoSave` object (`AutoSaveSettings`, read and written by `AutoSaveState`):

```json
{ "AutoSave": { "IsEnabled": true, "Minutes": 2, "Folder": "" } }
```

These values are the defaults. An empty `Folder` gives the folder `CMiX` in the temp folder of Windows (see Auto Save and Recover).

`state.json` holds its values at the root (`StateSettings`):

```json
{ "EngineListCount": 10, "Areas": { "Choice": "Tree" }, "RecentAdds": ["entry.add-text-entity"] }
```

`EngineListCount` is the number of engines that the list of the Network panel shows. `Areas` is the tree of the areas of the main window (see The areas).
`InterfaceState` reads and writes these two. `RecentAdds` holds the ids of the last types that the user added, newest first
(`RecentAddsState`, see The Add panel in [popups.md](popups.md)).

## Preferences

Edit > Preferences opens `WindowPreferences`, an OS window that the main window owns, in the middle of the main window.
It is a window and not a popup, so the user can copy a value from another application while it stays open, as in Blender.

- What goes in Preferences: a setting of the user or of the machine. It is saved in `preferences.json` or in its own
  file, never in the `.cmix` project.
- What stays on the main UI: the data of the project, and the live state of a show (the sync status, Send to engine and Load from engine).
- The pages and the state that each binds: Interface (`InterfaceState` and `StartPageState`), Save & Load (`AutoSaveState`), Keymap (`ShortcutTable`), Sync (`SyncSetup`).
  `Preferences` holds these five and the selected `PreferencesPage`. A change applies at once. There is no OK.
- The rules of the window: `MainWindow` shows one `WindowPreferences` on `Preferences.OpenRequested`, or activates the
  open one. A button in a page never closes it. The close button of its title bar and Escape close it. A drag of the
  title bar moves it. `WindowOwned` gives the title bar, the moves and the first size of the content: `FirstWidth` and `FirstHeight`.
  The theme sets them to `WindowOwnedWidth` and `WindowOwnedHeight`. Preferences sets its own, `WindowPreferencesWidth` and
  `WindowPreferencesHeight`. `WindowFit` keeps the window inside the working area of the screen when it opens.
  The window has no least size. On the Keymap page only the lists scroll, and in a low window the keyboard becomes smaller (`PanelKeyboardLists`). `WindowOwnedOpener` keeps one window open. `WindowLog` uses the same two types.
- The look: the section strip is on `SurfaceWindowBrush`. The class `text` of `TabControlVertical` gives the page
  `SurfacePanelBrush`. Each page groups its settings in `ExpanderIndented` cards on `SurfaceCardBrush`.
- The load rule of the Sync page: `SyncSetup.LoadConnectionOnce` loads the saved values at the first show of the page.
  The typed values stay when the window closes. Revert (`LoadConnectionCommand`) loads the saved values again.
- To add a page: add a value to `PreferencesPage`, add a `TabItem` to `DialogPreferences` in the same order, and show a
  state that `Preferences` holds. Add a test to `DialogPreferencesTests`.

## The areas

The main window shows a tree of areas, like Blender. The words:

| Word | Meaning |
|---|---|
| Area | One leaf of the tree. One `PanelSide` with its picker at the top. |
| Choice | What the area shows: a `PanelChoice`. The tree holds only its `Key`. The `Name` is the caption in the list. |
| Split | One branch of the tree: a direction, a ratio and two children. |
| Edge | The line between the two children of a split. Drag it to resize. Right click it for the Area menu. |
| Area menu | The Area entries in the context menu of an area. |
| Maximize | The area under the pointer fills the window. |

At first the Tempo is at the top. Under it, the Tree is on the left and the Inspector is on the right. Right click an edge or an area to split, join, swap, close or maximize. Ctrl+Space maximizes the area under the pointer. Edit > Preferences opens the Preferences window (`Preferences.OpenCommand`). The shortcuts are on its Keymap page. A press on `Sync error` in the Network panel opens it on the Sync page (`Preferences.OpenPageCommand`).

Each area shows one `PanelChoice`: `Tree`, `Tabs`, `Assets`, `Inspector`, `Settings`, `Tempo`, `Network`, `Log` or `Preview` (`PanelChoice.All`). Each
choice is its own type, and `PanelSide` picks the view with a data template. To add a choice, add a type, add it to
`All` and add a data template. The choice Settings has the key `Settings` and the caption Project. It shows the data
of the project: Output Mappings and Redis Addresses. No menu entry opens it: the user picks it in the area list. The choice Network shows the engines and the state of the sync (`PanelNetwork`, and `ToolbarNetwork` in the bar).

### The folders

`CMiX.UI/Areas` holds the code. `PanelAreas` is the control. `GridSplitterEdge` is the line that you drag. `AreaLeastHeight` is the least height that a content asks for.

| Folder | Holds |
|---|---|
| `Tree` | Which areas there are: `AreaTree`, `AreaNode`, `AreaLeaf`, `AreaSplit`, `AreaSide`, `SplitDirection`. |
| `Layout` | Where each area goes: `AreaLayout`, `SplitAxis`. |
| `Splitting` | The split mode: `AreaSplitMode`, `AreaSplitPreview`. |
| `Menus` | The right click: `MenuArea`, `AreaMenuOpener`. |

`Tree` and `Layout` never name `PanelAreas`. `LibraryBoundaryTests` keeps it so.

### The tree

`AreaTree` has the `Root` and `Maximized`. A node is an `AreaLeaf` or an `AreaSplit`. A leaf holds a `Key`, the `Key` of a choice, and two texts
that the panel of the area reads and writes: `Source` (the output of a Preview panel) and `PanelSettings` (the toggles of a tree and the guides of a Preview panel). `TreeViewSettings` and `PreviewGuides` each replace only their own keys in that text.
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

### The layout

`AreaLayout` is a pure function from the tree to rectangles. It knows no control. It gets the size of an edge, the pixel scale and the
least height of a leaf. `Place` gives each node its bounds in whole pixels, so each gap has the same size on screen. `RatioAt` gives the ratio
for a point, and each area keeps one pixel. `LeastHeightOf` gives the least height of a node: the sum of two stacked areas and their edge, or
the larger of two areas side by side. The width is free, down to one pixel.
`SplitAxis` exchanges X and Y of a stacked split, so the code of a split knows only X.

### The panel

`PanelAreas` puts its children where `AreaLayout` says. Each leaf has a host that shows `LeafTemplate`. Each split has an edge, a `GridSplitterEdge`.
The styles are in `Themes/Styles/Areas.axaml`.

`ShowTree` makes the children equal to the nodes of the tree. The hosts come first, in reading order, so the Tab key follows the screen. The
edges come after them, so an edge lies over a content that is wider than its area. The preview of the split mode is the last child. A host stays
a child from the time its leaf comes into the tree to the time it leaves. A split, a join, a swap and a maximize do not move a host.

An edge is a child of the panel. A `GridSplitter` is a `Thumb`, and a `Thumb` handles every press. So `GridSplitterEdge` gives only a left press
to the `Thumb`. A right press stays not handled, so `PopupPressDrag` raises `ContextRequested` on the edge. A left press starts the drag.
During the drag the panel writes the ratio into the split. Escape or a right press gives back the ratio of the press (`AreaEdgeDrag`). The settings change in memory. The file is saved one second after the last change (see The Studio settings files).

The leaf is the data context of its host. In `MainWindow.axaml` the template makes a `PanelSide` whose `Choice` binds to `Key` through
`KeyToPanelChoiceConverter`. The `PanelSide` binds its `Context` to `$parent[Window].DataContext`, the `Main`.

An area is never lower than the bar of its content, as in Blender, so the picker of the panel stays visible. `PanelSide` sets
`AreaLeastHeight.Value` in `MeasureOverride` to the measured height of its bar plus the outline of its surface. The measured size does not
depend on the room of the area. A value read from the bounds would follow the area down at every layout pass.

### The Area menu of an edge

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

### The split mode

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

### The Area entry of every area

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

### Maximize

Ctrl+Space is `Window.MaximizeArea` in `ShortcutMap`. `MainWindow.axaml` binds it to `ToggleMaximizeCommand` of
`PanelAreas`. The command maximizes the area under the pointer (`AreaUnderPointer`, the host that the pointer entered
last). When an area is maximized, the command restores the tree. The host of the maximized area fills the
`PanelAreas`, so the menu and the tempo strip stay. The other hosts and the edges hide. They stay
in the window, so a restore keeps the ratios. `Maximized`
is not saved.

### The JSON of the areas

`StateSettings.Areas` is an `AreaSettings`, saved in `state.json`. A leaf has `Choice`. A split has `Direction` (`Horizontal` or
`Vertical`), `Ratio`, `First` and `Second`. `InterfaceState` copies the tree into the settings at each `AreaTree.Changed`.

```json
{ "Areas": { "Direction": "Horizontal", "Ratio": 0.3,
    "First": { "Choice": "Tree" }, "Second": { "Choice": "Inspector" } } }
```

A node that is not valid gives a leaf with the Tree. A key that no choice has gives the Tree.

A file with no `Areas` gives the default tree: the Tempo area above the Tree area and the Inspector area, side by side.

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
