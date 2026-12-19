# Audit of PrefabManager

## Purpose

`PrefabManager` is the list behind every list of the Studio: the compositions, the layers, the entities, the
modifiers, the filters, the modulators. Every add, remove, move, select, duplicate and reset of the user goes through
it, as one undo step and one message to the engine. This audit looks for a smaller constructor and a clearer shape,
with no change of behavior.

The audit read these files: `PrefabManager.cs`, `CollectionManager.cs`, `CollectionSync.cs`, `IItemList.cs`,
`ListMessageApplier.cs`, `ManagerData.cs`, `ItemListFactory.cs`, `ControlRegistry.cs`, `ReceivableControl.cs`,
`PartFactory.cs`, `UndoManager.cs`, `TransactionManager.cs`, `ChangeOrigins.cs`, `AddItemUndoCommand.cs`,
`CMiXServiceCollectionExtensions.cs`, `ShaderPreset.cs`, `SelectorPreset.axaml.cs`, `WindowContext.cs`.

## Summary

| # | Finding | Inputs after | Complexity |
|---|---|---|---|
| F1 | `Run` moves into `TransactionManager`, the `UndoManager` input goes | 10 to 9 | 3 |
| F2 | `ListMessageApplier` becomes a static class, its input goes | 9 to 8 | 1 |
| F3 | The nine commands come from `[RelayCommand]` | 8 | 2 |
| F4 | The two `AddItem` methods share one body | 8 | 1 |
| F5 | `Receive` filters the messages twice | 8 | 1 |
| F6 | `Collection` has a public setter that nothing uses | 8 | 1 |
| F7 | `SelectedItem = null` keeps its bypass, a test pins it (decided) | 8 | 1 |
| F8 | The undo checks of `DuplicateItem` and `MoveItemToManager` go (decided) | 8 | 1 |
| F9 | Small cleanups in `DuplicateItem` | 8 | 1 |
| F10 | The `PropertyChanged` lambda becomes a named method | 8 | 1 |
| F11 | `ControlRepository` is held twice | 8 | 1 |
| F12 | The hide value moves into `CollectionManager` (decided) | one fewer | 2 |
| F13 | The presets leave the list: `PresetName` syncs itself, `PresetApplier` holds the actions | none | 4 |
| F14 | `ResetItem` goes (decided: no caller), and with it the `FactoryPresets` input | one fewer | 1 |

The inputs go from 10 to 6: `UndoManager` (F1), `ListMessageApplier` (F2), `GenericValue<bool> hidden` (F12) and
`FactoryPresets` (F14) leave. The column "Inputs after" of F1 to F11 counts in the order of the table, not in the
order of the steps.

A Fable agent reviewed this report twice against the code. Its points are in the findings. The second review changed
F13 (three points), F14 and the order of the steps.

Not proposed: a parameter object that holds the inputs, and a split of the class. See the last section.

## How the inputs group today

| Group | Inputs | Use in `PrefabManager` |
|---|---|---|
| Undo | `UndoManager`, `TransactionManager`, `ChangeOrigins` | `Run`, three `IsApplying` checks, two `Load` scopes |
| The list | `CollectionManager`, `ItemListFactory`, `ListMessageApplier`, `ControlRegistry` | the items, the sync, the messages of the peer, the lookup by id |
| New items | `ControlFactory`, `FactoryPresets`, `GenericValue<bool> hidden` | add, duplicate, reset, the Hidden value |

No code calls `new PrefabManager(...)`. Every manager comes from the service provider (`parts.Make<PrefabManager>()`).
A change of the constructor changes no caller and no test.

## F1. `Run` moves into `TransactionManager`

Today, `PrefabManager` holds the `UndoManager` for two jobs: `Run` pushes a command, and three guards read
`IsApplying`. `TransactionManager` already holds the `UndoManager`, and `Run` exists only in `PrefabManager`.

Today, in `PrefabManager.cs`:
```csharp
private void Run(IUndoCommand command)
{
    using (Transactions.Begin())
    {
        command.Execute();
        UndoManager.Push(command);
    }
}

if (source is null || UndoManager.IsApplying)
```

After, in `TransactionManager.cs`:
```csharp
// Runs the command and records it, as one undo step and one message.
public void Run(IUndoCommand command)
{
    using (Begin())
    {
        command.Execute();
        _undoManager.Push(command);
    }
}
```

After, in `PrefabManager.cs`:
```csharp
Transactions.Run(new MoveItemUndoCommand(_list, oldIndex, newIndex));
```

F1 runs after F8, F13 and F14. Then no `IsApplying` check is left in `PrefabManager`, and `TransactionManager` needs no
`IsApplying` either.

The cost: the public property `PrefabManager.UndoManager` goes. Its users:

| User | Use | After |
|---|---|---|
| `ShaderPreset.cs:55` and `:162` | `manager.UndoManager.Changed += Refresh` | `ShaderPreset` gets the `UndoManager` in its constructor, from `ShaderPresetFactory` (see F13) |
| `SelectorPresetTests` (14 lines) | `screen.Manager.UndoManager.StepCount`, `.Undo()`, `.RecordAsOneStep(...)` | `screen.Provider.GetRequiredService<UndoManager>()` |
| `ApplyPresetTests` (3 lines) | the same | the same |

F13 already gives `ShaderPreset` its `UndoManager` through `ShaderPresetFactory`, so F1 runs after F13. No VL patch reads `PrefabManager.UndoManager`:
`CMiX.Engine/*.vl`, `dl_pm.vl` and `CMiX.Extensions.vl` have 0 hits. `TransactionRuleTests` names `Capture`,
`RecordAsOneStep`, `Undo` and `Redo`, not `Push`, so `Run` in `TransactionManager` keeps that test green.
`docs/DEVELOPMENT.md:1228` says that the undo goes through `UndoManager`: the step checks that line.

Names: adds `TransactionManager.Run`. Removes `PrefabManager.UndoManager`.
Keeps `PrefabManager.Transactions` (`PrefabFileDropBehavior.cs:56` uses it).

Proof: `DuplicateItemTests`, `RemoveItemTests`, `SwapListUndoTests`, `ReorderThroughManagerTests`, `SelectorPresetTests`,
`ApplyPresetTests`, `TransactionManagerTests`. Studio check: change a preset, then Ctrl+Z. The preset name of the
shader follows the undo.

## F2. `ListMessageApplier` becomes a static class

Today, `ListMessageApplier` has an empty constructor, holds no field, and has one user: `PrefabManager`. It is a
singleton only to reach the constructor of `PrefabManager`.

Today:
```csharp
public class ListMessageApplier
{
    public ListMessageApplier()
    {

    }

    public bool Handle(CollectionManager collection, IMessage message)
```
```csharp
services.AddSingleton<ListMessageApplier>();
```

After:
```csharp
// Applies a list message of the peer to the list. Records no undo step and sends nothing.
public static class ListMessageApplier
{
    public static bool Handle(CollectionManager collection, IMessage message)
```
```csharp
public override void Receive(IMessage message) => ListMessageApplier.Handle(Collection, message);
```

CLAUDE.md allows a static class that holds pure functions and no state. `Handle` holds no state, but it is not pure:
it changes the list it gets, and for `MessageSetPresetName` it changes a shader (`ListMessageApplier.cs:50-53`).
After F13 the shader case goes, and `Handle` changes only the list it gets. Decision of the owner: static class.

Names: keeps `ListMessageApplier` and `Handle`. Removes the registration and the field `_messageHandler`.
`ARCHITECTURE.md:63` lists `ListMessageApplier` as a service: the step changes that line.

Proof: `CollectionSyncTests`, `TwoPeerTests`, `ProjectSnapshotTests`.

## F3. The nine commands come from `[RelayCommand]`

Today, the constructor builds nine commands, and the class declares nine `ICommand` properties. The class is already
`partial` and already uses `[ObservableProperty]`.

Today:
```csharp
RemoveItemCommand = new RelayCommand<IControl>(RemoveItem);
...
public ICommand RemoveItemCommand { get; }
```

After:
```csharp
[RelayCommand]
public void RemoveItem(IControl control) => RemoveFrom(Collection, control);
```

Two of the nine need care. `DuplicateItem` returns `IControl`, and the generator refuses a return value that is not a
`Task` (MVVMTK0007). `AddItem` has two overloads. The generator refuses overloads, but it may count only the overloads
that carry `[RelayCommand]`: then `AddItem(Type)` can be generated. The generator takes the name of the command from
the name of the method, so a wrapper method gives a different command name. So `DuplicateItemCommand` stays hand built,
and `AddItemCommand` too unless the probe build shows otherwise. A probe build proves both points before the step.

The weak point: the class ends with seven or eight generated commands and one or two hand built ones. That is two
styles in one class, for about 14 lines saved. Of all the findings, F3 gains the least.

The property type changes from `ICommand` to `IRelayCommand<T>`. The XAML binds by name, so the views do not change.
`CommandBindingTests` covers 12 bindings to these commands.

Names: keeps the nine command names. The VL patches do not use them.

Proof: `CommandBindingTests`, `ProjectTreeAddGroupsTests`, `ReorderThroughManagerTests`, `SelectorPrefabSelectionTests`.

## F4. The two `AddItem` methods share one body

Today, `AddItem(Type)` and `AddItem(Type, Action<IControl>)` repeat the create and the run.

Today:
```csharp
public void AddItem(Type type)
{
    var item = _controlFactory.Create(type);
    if (item is null)
        return;
    Run(new AddItemUndoCommand(_list, item, ManagerData.Items.Count));
}

public void AddItem(Type type, Action<IControl> afterAdd)
{
    using (Transactions.Begin())
    {
        var item = _controlFactory.Create(type);
        if (item is null)
            return;
        Run(new AddItemUndoCommand(_list, item, ManagerData.Items.Count));
        afterAdd(item);
    }
}
```

After:
```csharp
public void AddItem(Type type) => AddItem(type, _ => { });

// The add and the action are one undo step.
public void AddItem(Type type, Action<IControl> afterAdd)
{
    using (Transactions.Begin())
    {
        var item = _controlFactory.Create(type);
        if (item is null)
            return;
        Run(new AddItemUndoCommand(_list, item, ManagerData.Items.Count));
        afterAdd(item);
    }
}
```

`Run` already opens a transaction, and a transaction in a transaction joins the outer one. So the behavior of
`AddItem(Type)` stays the same.

Proof: `ProjectTreeAddGroupsTests`, `PanelAddTypesTests`.

## F5. `Receive` filters the messages twice

Today, `Receive` lists the message types that `ListMessageApplier.Handle` lists again in its switch. A new list
message needs two edits.

Today:
```csharp
public override void Receive(IMessage message)
{
    if (message is not (IListMessage or MessageSetPresetName))
        return;
    _messageHandler.Handle(Collection, message);
}
```

After:
```csharp
public override void Receive(IMessage message) => ListMessageApplier.Handle(Collection, message);
```

`Handle` returns false for a message it does not know. It throws on `null`, and `Receive` never gets `null` from the
sync target. A search of `ProjectSyncTarget` before the step proves it.

Proof: `CollectionSyncTests`, `TwoPeerTests`.

## F6. `Collection` has a public setter that nothing uses

Today:
```csharp
public CollectionManager Collection { get; set; }
```

A search for `.Collection =` finds no caller. A new collection would also break the class: the constructor
subscribes to `IdChanged` of the first collection, and `Dispose` unsubscribes from the new one.

After:
```csharp
public CollectionManager Collection { get; }
```

Proof: the build.

## F7. `SelectedItem = null` clears the selection with no message

Today, the setter clears the selection on `ManagerData` directly. The `ClearSelection` method records an undo step and
sends `MessageClearSelection`.

```csharp
if (value is null) { ManagerData.ClearSelection(); return; }
```

`ClearSelection` records the step only when an item is selected. Else it only sends the message
(`PrefabManager.cs:358`). Four views bind `SelectedItem` TwoWay to a manager, for example `ListCardComposable.axaml:18`.

So a view that sets `SelectedItem` to `null` changes the Studio and not the engine. When a `ListBox` clears its
selection during a reset of its items, this is what we want. When the user clears it, the engine keeps the old
selection. The question for the owner: is the bypass on purpose? If it is, a one line comment says so. If not, the
setter calls `ClearSelection()`.

Decision of the owner: the behavior stays, with no comment. A `null` comes only from a view that drops its selection
(the last item goes, or the panel shows another list), never from the user. The branch dates from `82c17da9c` and was
made for that echo. A call of `ClearSelection()` would record a step and send a message on each switch of the panel.

The step adds one test, `SelectedItem_SetToNull_RecordsNoStepAndSendsNoMessage` in `SelectionEchoTests`, and writes
the branch as an `if` block (CLAUDE.md: an `if` block before a one-liner). One commit, complexity 1.

## F8. The undo checks of `DuplicateItem` and `MoveItemToManager` go

Today, `DuplicateItem`, `MoveItemToManager` and `IndexToReplace` (thus `ResetItem` and `ApplyPreset`) return early
when `IsApplying` is true. `AddItem`, `RemoveItem`, `MoveItem`, `SelectAt` and `ClearSelection` do not check it.
During an undo, `UndoManager.Push` records nothing, but `Execute` runs and the message goes out.

`UndoManager` also disposes a command that it does not record (`UndoManager.cs:189-195`). So a `RemoveItem` during an
undo releases the removed item for good.

The question for the owner: is the difference on purpose? The tests do not show a case where a list action runs
during an undo. One rule for the whole class is simpler: a check in `Run`, or no check at all. A check in `Run` also
blocks `SelectAt` and `EnsureItemInCollection`, which run from the TwoWay `SelectedItem` binding. `SelectionEchoTests`
runs before that choice.

Decision of the owner: remove the checks. Commit `afc68c89b` already removed the check from the select path, because
the manager ignores a selection of the item that is already selected. The check of `IndexToReplace` goes with F14. The
checks of `DuplicateItem` and `MoveItemToManager` guard actions that only a menu or a drop starts, and these cannot run
during an undo. So no list action checks for an undo, and `PrefabManager` needs no `IsApplying`.

```csharp
// Before
if (source is null || UndoManager.IsApplying)
// After
if (source is null)
```

Proof: `DuplicateItemTests`, `SelectionEchoTests`, `ReorderThroughManagerTests`. One commit, complexity 1, before F1.

## F9. Small cleanups in `DuplicateItem`

Today:
```csharp
var factory = _controlFactory;
var copy = factory.Create(CopyOf(source));
...
var newName = factory.UniqueName(name.Value);
```

After:
```csharp
var copy = _controlFactory.Create(CopyOf(source));
...
var newName = _controlFactory.UniqueName(name.Value);
```

Proof: `DuplicateItemTests`.

## F10. The `PropertyChanged` lambda becomes a named method

Today, the constructor subscribes a lambda, and `Dispose` cannot remove it.

```csharp
Collection.ManagerData.PropertyChanged += (s, e) =>
{
    if (e.PropertyName == nameof(ManagerData.SelectedItem))
        OnPropertyChanged(nameof(SelectedItem));
};
```

After:
```csharp
Collection.ManagerData.PropertyChanged += OnManagerDataChanged;

private void OnManagerDataChanged(object sender, PropertyChangedEventArgs e)
{
    if (e.PropertyName == nameof(ManagerData.SelectedItem))
        OnPropertyChanged(nameof(SelectedItem));
}
```

`ManagerData` and the manager end together, so nothing leaks today. The gain: the constructor is shorter, and
`Dispose` can remove the handler next to `IdChanged`.

Proof: `SelectorPrefabSelectionTests`.

## F11. `ControlRepository` is held twice

Today, the constructor copies `collection.ControlRepository` into `PrefabManager.ControlRepository` (`:31`). The class
reads the copy at `:190` and `Collection.ControlRepository` at `:291` and `:397`.

After: the class reads `ControlRepository` in all three places. The public property stays: nine views bind
`ControlRepository.Textures`, `.Cameras` and others on a manager.

```csharp
foreach (var collectionManager in ControlRepository.GetCollectionManagers(control))
```

Proof: the build, `RemoveItemTests`.

## F12. The hide value moves into `CollectionManager`

Today:
```csharp
Hidden = hidden;
collection.Hidden = hidden;
```

`CollectionManager.Hidden` is null until a manager sets it (`CollectionManager.cs:21-22`). The constructor changes its
parameter, so a `CollectionManager` is not complete until a `PrefabManager` takes it. The other way:
`CollectionManager` gets the `GenericValue<bool>` in its own constructor, and `PrefabManager.Hidden` reads
`Collection.Hidden`. That removes the `hidden` input of `PrefabManager`.

```csharp
public GenericValue<bool> Hidden => Collection.Hidden;
```

Decision of the owner: move the hide value into `CollectionManager`. It gets the value in its constructor and derives
its ID from the list ID (it subscribes to `ManagerData.IdChanged` for that). `UpdateHiddenId` leaves `PrefabManager`.

```csharp
// CollectionManager
public CollectionManager(ManagerData managerData, ControlRepository controlRepository,
                         ControlFactory controlFactory, GenericValue<bool> hidden)
public GenericValue<bool> Hidden { get; }

// PrefabManager
public GenericValue<bool> Hidden => Collection.Hidden;

// TextureListProcessor.cs:51
if (!list.Hidden.Value && IsUnder(list, compositionId))
```

Readers: `TextureListProcessor.cs:51` (on the list, loses its `?.`) and `VisibleItemsProcessor.cs:23` (on the manager,
no change). About 25 tests take a `CollectionManager` from the service provider: no change. The JSON key
`PrefabManagerModel.Hidden` stays. Proof: `VisibleItemsProcessorTests`,
`CollectionManagerTests`, `ProjectSnapshotTests`. One commit, complexity 2.

## F13. The presets leave the list

Today, the list carries the preset name of a shader. `PresetName` is a plain string on `TextureShaderBase`, and a
shader has no route of its own for messages. So five places of the list code know about shaders:
`IItemList.SetPresetName`, `CollectionSync.SetPresetName`, `SetPresetNameUndoCommand`, `MessageSetPresetName` with its
case in `ListMessageApplier`, and `PrefabManager` (`ApplyPreset`, `SetPresetName`, the shader branch of `ResetItem`,
the `FactoryPresets` input). A type check `if (control is TextureShaderBase)` in a list is the sign.

The fix: the shader owns its name as a part, as every prefab owns `Name`. Then the name syncs and records undo by
itself. The preset actions go to one Core class.

`TextureShaderBase` and `TextureShaderModel`, before and after:
```csharp
[ObservableProperty]
private string presetName;
public string PresetName { get; set; }

public GenericValue<string> PresetName { get; }
PresetName = parts.Value<string>();
public GenericValueModel<string> PresetName { get; set; }
```

`CMiX.Core/Presets/PresetApplier.cs`, a singleton in `AddCMiXCore`:
```csharp
public sealed class PresetApplier
{
    public PresetApplier(TransactionManager transactions, UndoManager undoManager) { ... }

    // Changes the live shader to the preset as one undo step.
    public void ApplyPreset(TextureShaderBase item, Preset preset)
    {
        var model = ControlCloner.CloneForLive(preset.Model, item.ToModel());
        using (_transactions.Begin())
        {
            item.ApplyFrom(model);
            item.PresetName.Value = preset.Name;
        }
    }

    // Sends the name and records no undo step: the values are the values of the preset already.
    public void SetPresetName(TextureShaderBase item, string name)
    {
        using (_undoManager.Suspend())
            item.PresetName.Value = name;
    }
}
```

`ShaderPreset` (Studio), before and after:
```csharp
manager.ApplyPreset(item, preset);
manager.SetPresetName(item, trimmed);

applier.ApplyPreset(item, preset);
applier.SetPresetName(item, trimmed);
```

`ShaderPreset` gets its services in its constructor, from a factory delegate in the service provider, as
`ItemListFactory` and `ValueSyncFactory` do. Decision of the owner: View-first composition stays. `SelectorPreset`
builds the view model when the toggle appears and disposes it when the toggle goes. A view model on the Core shader
would bring the preset files of the user into Core, and a Studio layer of view models would change the selection, the
drag and the tree of every shader list.

```csharp
// CMiX.Studio.Avalonia/Presets/ShaderPresetFactory.cs
public delegate ShaderPreset ShaderPresetFactory(TextureShaderBase item);

// AddCMiXStudio
services.AddSingleton<ShaderPresetFactory>(sp => item => new ShaderPreset(item,
    sp.GetRequiredService<PresetApplier>(),
    sp.GetRequiredService<UndoManager>(),
    sp.GetRequiredService<PresetRepository>()));

// ShaderPreset
public ShaderPreset(TextureShaderBase item, PresetApplier applier, UndoManager undoManager, PresetRepository presets)

// SelectorPreset.axaml.cs, before
var manager = ManagerOf(item);
if (context is null || manager is null)
    return;
shaderPreset = new ShaderPreset(item, manager, context.Presets);

// After
if (context is null)
    return;
shaderPreset = context.ShaderPresets(item);
```

`WindowContext` gets `ShaderPresetFactory` as one more input (`ShaderPresets`). Every `WindowContext` comes from the
service provider (`StudioServiceCollectionExtensions.cs:50`), so no caller changes. `ShaderPreset` no longer needs
`PrefabManager`. The step searches `ManagerOf` and `WindowContext.Presets` for another user before it removes them.

Removed: `PrefabManager.ApplyPreset`, `PrefabManager.SetPresetName`, `IndexToReplace`, `IItemList.SetPresetName`,
`CollectionSync.SetPresetName`, `SetPresetNameUndoCommand`, `MessageSetPresetName` and its case in `ListMessageApplier`.
With these gone, `ListMessageApplier` knows only list messages, and F2 has no shader left in it.

The checks before the step:
- Message order: today the name goes after the values, so the engine compares the preset with the new values. A test
  proves that the messages inside one transaction keep their order.
- `Suspend()` stops the undo step and still sends the message. A test proves it.
- No VL patch reads `PresetName`. The name is `PresetApplier` (decided by the owner). It follows `ListMessageApplier`.
- `ApplyPreset` has no undo check (F8): a pick or a wheel step cannot run during an undo.

The second review found three more points:
- `ApplyFrom` would load `PresetName` itself. `ModelMapper.IsSetting` (`ModelMapper.cs:76-77`) takes every part that
  is not a list and not a member of `IPrefab`. A part `PresetName` passes, and the model of the preset holds the name
  (`Preset.cs:14`). The name message then goes out in the order of the properties, not after the values, and
  `ModelMapperTests.cs:87-94` fails. The fix: `IsSetting` skips `PresetName`, so `ApplyPreset` sets it last.
  ```csharp
  private static bool IsSetting(MappedProperty property) =>
      property.IsPart && !property.IsList && typeof(IPrefab).GetProperty(property.Name) is null
      && property.Name != nameof(TextureShaderBase.PresetName);
  ```
- A saved project with `"PresetName": "Tiles"` does not open: `ControlModelJsonConverter.cs:69` throws a
  `JsonException` on a string where a `GenericValueModel<string>` is expected. The preset files of the user have the
  same key, and `PresetFiles.ReadFile` (`PresetFiles.cs:60-70`) drops each of them without an error. One rule in
  `LegacyProperties.Upgrade` turns the string into a `GenericValueModel<string>` for both. It must run for every file,
  not only when `IsOld` is true (`LegacyProperties.cs:24-28`). Decision of the owner: no rule. Old projects with a
  preset name do not open, and old user presets leave the list. The owner removes or saves them again.
- The preset selector shows today only when the list above holds the shader (`SelectorPreset.axaml.cs:124-132`,
  `PresetList.Manager`). With `ManagerOf` gone, `PresetList` has no reader and the selector shows for every shader.
  `PresetList.cs`, its three setters (`ListCardModifier.axaml.cs:108`, `PanelMainTabs.axaml:72`,
  `SelectedTexture.axaml:10`) and `SelectorPresetTests.cs:191-207` go with it. Decision of the owner: the selector
  shows for every shader. `PresetApplier` needs no list, so a preset applies the same way in every panel. Studio
  check: the texture of an entity slot shows the preset toggle, and a pick changes the texture.

Other places that read or write the string today, and change in the step: `Preset.cs:14`, `ControlFactory.cs:99`,
`ShaderPreset.cs:59`, `ShaderPreset.cs:196-199` (it listens to `item.PropertyChanged` for `PresetName`: it must listen
to `item.PresetName.PropertyChanged`), `FakeItemList.cs:72`, `MessageApplyTwiceTests.cs:75`,
`CollectionSyncTests.cs:200`, `SelectorPresetTests.cs:278` and `:712`, `ControlRoundTripTests.cs:68`,
`FactoryPresetsTests.cs:28, 173, 201`, `PresetFilesTests.cs:43`, `CommandBindingTests.cs:324`, `ARCHITECTURE.md:62`.
The part gets its id from `ItemIds.AssignParts` (`DerivedId.Of(owner.ID, name)`), as `Name`, `Hidden` and `Solo` do.

The tests of `ApplyPresetTests` and `SelectorPresetTests` that call `PrefabManager.ApplyPreset` call `PresetApplier`.

## F14. `ResetItem` goes

Today, `ResetItem` and `ResetItemCommand` have no caller in the Studio, in `CMiX.UI`, or in a VL patch of this
repository or of `dl_performance_mode`. Only tests call them. The owner decided: remove them. A "Reset card" entry
gets its own design when it is needed.

Removed: `PrefabManager.ResetItem`, `ResetItemCommand`, `SwapAt`, the `FactoryPresets` input (`:229` is its only
reader), `ReplaceItemUndoCommand` (`:275` is its only production user), `ResetItemTests.cs` and
`ReplaceItemUndoCommandTests.cs`. `IndexToReplace` stays until F13: `ApplyPreset` uses it (`:243`).
Tests that change: `ApplyPresetTests.cs:104`, `:182-193` and `:385` (the reset of a shader goes, its cases go or call
`PresetApplier` after F13), `TransactionManagerTests.cs:277`.
Plans that name `ResetItem`: `presets-plan.md:50, 152, 161`, `preset-apply-in-place-plan.md:13, 217-218`,
`preset-and-duplicate-plan.md:14`, `preset-list-plan.md:78`.

## The constructor after F1, F2, F12, F13 and F14

Today: 10 inputs and 37 lines. After: 6 inputs and about 20 lines.

```csharp
public PrefabManager(CollectionManager collection,
                     ControlFactory controlFactory,
                     ItemListFactory listFor,
                     ControlRegistry registry,
                     ChangeOrigins origins,
                     TransactionManager transactions)
{
    ControlRepository = collection.ControlRepository;
    Transactions = transactions;
    Registry = registry;
    registry.Register(this);

    _lastManagerId = collection.ManagerData.ID;
    Registry.Rekey(this, Guid.Empty, _lastManagerId);

    Collection = collection;
    _controlFactory = controlFactory;
    _origins = origins;
    collection.ManagerData.IdChanged += OnManagerIdChanged;
    _listFor = listFor;
    _list = listFor(collection);
    Collection.ManagerData.PropertyChanged += OnManagerDataChanged;

    AddItemCommand = new RelayCommand<Type>(AddItem);
    DuplicateItemCommand = new RelayCommand<IControl>(item => DuplicateItem(item));
}
```

## Not proposed

**A parameter object for the inputs.** One class that holds the inputs makes the constructor short and hides
the needs of the class. It is the smell "Parameter Object" used as a bag. A grouped service is good only when it has
behavior of its own (Mark Seemann, "Facade Service", in Dependency Injection Principles, Practices, and Patterns,
chapter 6). F1 is that case: `Run` is behavior, and it goes to the class that already owns the undo and the messages.

**A split of the class.** `PrefabManager` has five roles: the commands of the views, the undoable list actions, the
messages of the peer, the save and the load (`ToModel`, `FromModel`, `LoadFrom`), and its id in the registry. The roles
share the same list and the same undo, and the class has 410 lines. After F1 to F5, the roles that are not list actions
are short. A split adds types and moves no logic. The VL patches read `PrefabManager.SelectedItem` and
`PrefabManager.ManagerData`, so the class keeps its name and these members in every case.

**`ChangeOrigins` out of the constructor.** `PrefabManager` uses it twice: the rename of a copy and `Dispose`. The rename
could go on the model before `Create`, but the model of each prefab holds its name in a different place. The gain is
one input for a change in every model. Not worth it.

## Order of the steps

Each step builds and passes its tests on its own, in this order.

1. F6, F9, F10, F11: one commit each, complexity 1.
2. F8: one commit, complexity 1.
3. F14: one commit, complexity 1.
4. F13: one commit, complexity 4. Needs the two tests of message order and of `Suspend()` first.
5. F2 and F5 together: one commit, complexity 1. Needs F13: the shader case leaves `ListMessageApplier` first.
6. F4: one commit, complexity 1.
7. F1: one commit, complexity 3. Needs F13: `ShaderPreset` gets its `UndoManager` from the factory.
8. F3: one commit, complexity 2. Needs the probe build first. After F14 it covers eight commands.
9. F12: one commit, complexity 2.
10. F7: one commit, complexity 1.
