# Preset list plan: the preset dropdown of Blender

Written 2026-12-07, reviewed the same day. A report. No code before the owner says go for a phase.
The mockup is `docs/ui-kit/mockups/preset-row.html` (After).

## Summary

The preset dropdown of a filter card changes to the preset popover of Blender. One list by name with no group
headers. A `-` at the end of each user preset removes it. A factory preset is read-only and has no `-`. The last row
is a name field with a `+` at its end: the `+` saves the filter as a user preset with that name. An asterisk after
the name replaces the blue dot. The entries Save preset and Remove preset go away. The list shows the current preset
as selected. A new filter starts on its first factory preset, which holds the defaults of the model, as a new device
of Ableton starts on its default preset and a new Serum on Init.

The plan has five phases. Phase 0 makes the first factory preset of every filter its default, in Core. Phase 1 gives
`ListGroupedSearch` a trailing control and a selected entry, in CMiX.UI. Phase 2 changes `PresetSelection`. Phase 3
changes `SelectorPreset`. Phase 4 removes the plan and the mockup of the finished work.

## 1. What the owner sees

1. A new Mosaic card shows `Tiles`, its first factory preset. A Reset of the filter shows `Tiles` again.
   After a pick of Halftone and a drag on a pin it shows `Halftone*`.
2. A click opens the list: every preset, factory and user, in the order of their names, with no header. The list
   scrolls only above 20 entries. The current preset is selected, also when it shows the asterisk. The highlight
   starts on it.
3. A pointer over a user preset shows its `-`. A factory preset shows none. The keyboard highlight shows no `-`.
4. A click on `-` removes the file at once, with no question (D2). The list gets shorter and stays open. When it was
   the current preset, the name row shows `No preset`. A press on the name toggle, a drag and a release on an entry
   pick that entry: during the drag the toggle holds the pointer, so no `-` shows and a drag never removes a file.
5. The last row is a text field that holds `New Preset`, and a `+`. The user types `Warm Glow` and presses `+` or
   Enter. The list closes, the name row shows `Warm Glow`, and the file is in `%AppData%\CMiX\Presets\MosaicModel`.
6. The `+` is disabled while the field is empty or holds only spaces.
7. A `+` with a name that a preset already has, factory or user, saves nothing (D4). A warning line under the field
   says `The preset "Dots" exists.` A name with a character that a file name can not hold gets the line
   `A preset name can not hold "/".` The list stays open and the text of the field is selected. The next key in the
   field hides the warning.
8. Tab moves the focus from the list to the name field. A focus in the field selects its text. A right press in the
   field opens no menu.
9. Save preset in the context menu of a card opens the list, puts the focus in the name field and selects its text.
10. Two cards of one filter type: a `-` on card A, then a click on card B. Card B lists the presets without the
    removed one.

Blender: `Menu.path_menu` draws a `-` on every entry and the field `preset_name` with an `ADD` operator after the
entries. `AddPresetBase` refuses to remove a bundled file with the warning "Unable to remove default presets". CMiX
shows no `-` there, so there is no button that does nothing. An add with a name that exists, user or bundled, is
refused with the warning "Cannot create preset ..., as the name already exists" (`bpy.utils.preset_find` searches
every preset folder). Blender shows the warning in the status bar; CMiX shows it in the list, next to the field.

## 2. Facts from the code

- `SelectorPreset.axaml` holds a `ToggleButtonPopup`. Its content is a `TextBlock` of `PresetName` and an `Ellipse`
  `modifiedDot` bound to `IsModified`. Its `PopupContent` is a `ListGroupedSearch` (`Collapsible="False"`,
  `ShowsSearch="False"`), a `ContentControl` `saveEntry` with a `TextBoxEditable`, and a `Button` `removeEntry`
  bound to `RemovePresetCommand` with no parameter.
- `SelectorPreset.axaml.cs` starts the edit of `saveName` on a release or a pick of `saveEntry`. On `TextEdit.Ended`
  it saves and closes the list, or restarts the edit when the name is refused. `BeginSave()` opens the list and
  starts the edit; the context menu calls it (`ContextMenuPrefab.SavePreset`).
- `TextBoxEditable` sets `ContextFlyout="{x:Null}"` (TextBoxEditable.axaml:50). A plain `TextBox` keeps the menu
  of Avalonia.
- `PresetSelection.GroupsOf` makes the groups `Factory` and `User`; a group with no preset is left out, and
  `HasPresets => Groups.Count > 0` hides the selector on a type with no preset. `Groups` is read in the constructor
  and in `ShowPreset` only. `RemovePresetCommand` removes the current preset only, after
  `IPresetRemovePrompt.AskAsync`. `CanRemove` is a property with `[NotifyPropertyChangedFor]` on `presetName`.
- `PresetFiles.Save` overwrites a user preset with the same name. `IsFree` refuses the name of a factory preset.
  `IsValidName` refuses an empty name, spaces only and the characters a file name can not hold.
- `PresetFingerprint.Of` removes `PrefabService`, the selections and the GUIDs. It keeps `PresetName`.
- `PickerGroup.HasHeader` is false for an empty header: the list then shows no header entry, and the group is open.
- `ListGroupedSearchEntries.EntryOfItemIndented` builds an entry as a `DockPanel` that holds the `TextBlock` of the
  item. `ListGroupedSearch.KindIconKey` is a `Func` property that the host sets: the pattern for a trailing control.
  The list takes the focus at each open (ListGroupedSearch.axaml.cs:195).
- `ListGroupedSearch.VisibleEntries` sets the count of entries before the list scrolls. The list has no selected
  entry today: only the highlight. The selected look of an entry is `EntrySelectedBrush` on `^:selected` in
  `CMiX.UI/Themes/ControlThemes/Entry.axaml`. A `ContentControl` has no `:selected` pseudo class.
- `PopupPressDrag.EntryOf` (PopupPressDrag.cs:139-157) walks up from the release point to the first `IsEntry`. A
  release on a control inside an entry picks that entry.
- `ButtonIcon` is a control of CMiX.UI (`CMiX.UI/Controls/Buttons/ButtonIcon.cs`) with `IconKey`.
- A new filter has `PresetName` null, so it shows `No preset`. `ControlFactory.Create(Type)` builds the default model
  and `Create(model)` carries the name through `TextureFilterBase.LoadBaseModel`. `PrefabManager.ResetItem` uses
  `Create(Type)` too. An older project without the key `PresetName` reads as null.
- The first factory preset equals the default model in three filters: ColorGrading `Neutral`, GradientMap
  `Gradient Map`, Mosaic `Tiles`. It differs in four: Displace `Displace`, Edge `Edge Sobel`, Kaleidoscope
  `Kaleidoscope`, Wave `Wave Sine`.
- Some presets set only some pins and take the model default for the others. A change of a default changes them:
  Edge `Charcoal` (Gain); Kaleidoscope `Mandala` and `Spin` (Iterations), `Mirror` (Zoom and Iterations), `Folds`
  (Zoom); Wave `Wave Square` and `Wave Saw` (Angle), `Wave Noise` (Phase). The Displace presets set every changed pin.
- `SelectorPresetTests` has 15 tests. Three assert `No preset` on a new Mosaic (lines 118, 225, 244). Tests read
  `CanRemove` as a property (268, 286, 298) and use `RemoveEntry` (261). `CommandBindingTests`
  `SelectorPreset_SaveAndRemoveEntries_...` reads `RemoveEntry`, `SaveEntry` and `SaveName` (290-295).
  `ContextMenuPrefabTests` checks only that a layer has no Save preset entry: it does not change.
- `docs/plans/presets-plan.md` has phases 1 to 3 done. Its phase 4, the patch side that the owner patches, is not
  marked done.

## 3. Decisions

- D1 Decided 2026-12-07: the name field holds the text `New Preset` when the list opens, as `preset_name` in Blender.
  The `+` saves with the text as it is. A second `+` with `New Preset` is refused (D4). A focus in the field selects
  its text, so the first key replaces it.
- D2 Decided 2026-12-07: the `-` removes the file with no prompt, as Blender does. `PresetRemovePrompt`,
  `IPresetRemovePrompt` and `FakePresetRemovePrompt` go away in step 2.2.
- D3 Decided 2026-12-07: the list holds every preset in the order of their names, factory and user together, as
  Blender sorts its files. The sort ignores the case. The default preset of D7 stays the first one of the C# class;
  in the list it is at its place by name.
- D4 Decided 2026-12-07: a `+` with the name of any preset, factory or user, case ignored, is refused with a warning,
  as Blender does. Nothing is overwritten. To change a user preset, the user removes it with `-` and adds it again.
  The warning is a line under the field in the popup, not a dialog: a dialog would close the list.
- D5 Decided 2026-12-07: the asterisk is part of the name text: `Halftone*`. It is not a separate element.
- D6 Decided 2026-12-07: the list shows the current preset as selected, as a ComboBox, the Settings menu of Logic
  and the active brush of Blender do.
- D7 Decided 2026-12-07: the first factory preset of every filter holds the defaults of its model, and a new filter
  carries its name. `ControlFactory.Create(Type)` gives the name, so a new filter and a Reset show it. An older
  project with no `PresetName` keeps `No preset`. The name of the first preset stays its own (`Tiles`, `Neutral`),
  not `Default` or `Init`.
- D8 Decided 2026-12-07: for Displace, Edge, Kaleidoscope and Wave the model defaults take the values of the first
  factory preset. No filter has a preset named `Default`. The shader file keeps its own defaults.
- D9 Decided 2026-12-07: the property of `ListGroupedSearch` that gives the control at the end of an entry is
  `TrailingContent`, the name of `DragValue` and `SliderCMiX`. On the list it is a `Func<PickerItem, Control?>`,
  because each entry needs its own control. Its comment says so.

These behaviours follow from the review and need no answer:

- A release on a visible trailing control after a press elsewhere picks nothing and runs nothing: the trailing
  control stops the walk of `PopupPressDrag.EntryOf` (done in 9496c91ea). In the preset list the `-` is hidden
  during a drag from the toggle, so the release picks the entry under it (section 1, item 4).
- The `-` shows under the pointer only, not on the keyboard highlight. There is no key to remove a preset, as in
  Blender.
- The list scrolls above 20 entries: `VisibleEntries` takes the resource `PresetListVisibleEntries` (20).
- `Groups` is read again each time the list opens, so a `-` on one card shows on every card of the type.

## 4. Plan

Each step is one commit. The test filter of the step runs in the scratch copy before the commit. Complexity 1 goes to
a Sonnet subagent, 2 to 4 to an Opus subagent, 5 to the main agent. Every step of the Studio also runs
`~SizeLiteralTests`, `~ColorLiteralTests`, `~StyleCopyTests` and `~OneTypePerFileTests`.

### Phase 0: the default preset (Core)

| Step | What | Files | Tests | Commit | C |
|---|---|---|---|---|---|
| 0.1 | D8: the defaults of the four models take the values of their first preset, and that preset becomes `new ...Model()`. Each preset that set only some pins writes its old value of each changed pin (section 2: Charcoal, Mandala, Spin, Mirror, Folds, Wave Square, Wave Saw, Wave Noise). `PresetFingerprint.Of` also removes `PresetName`, so a model and a preset of the same values are equal. Before the commit, the step writes the fingerprint of every factory preset of the four types before and after the change, in the scratch copy, and compares them: only the first preset of each type may change. A new test: the first factory preset of every type equals the default model | `DisplaceModel.cs`, `EdgeModel.cs`, `KaleidoscopeModel.cs`, `WaveModel.cs`, their `...Presets.cs`, `CMiX.Core/Presets/PresetFingerprint.cs` | `~FactoryPresetsTests` (`For_EveryType_TheFirstPresetIsTheDefaultModel`), `~ApplyPresetTests`, `~ControlRoundTripTests`, `ProjectFileCompatibilityTests` with `CMIX_SAMPLE_PROJECTS` set | `Makes the first factory preset of every filter its default` | 3 |
| 0.2 | `ControlFactory.Create(Type)` gives a new filter the name of its first factory preset (D7). `FactoryPresets` is a constructor parameter of `ControlFactory`; both are singletons of `AddCMiXCore`. The three asserts `No preset` of `SelectorPresetTests` become `Tiles` | `CMiX.Core/Prefabs/ControlFactory.cs`, `CMiX.Studio.Avalonia.Tests/SelectorPresetTests.cs` | `~ControlFactoryTests` (new): a new Mosaic has `PresetName` `Tiles`; a new Blur has null; for every type with presets, the fingerprint of `Create(type).ToModel()` equals the first preset, so no new card shows the asterisk; `~ApplyPresetTests` (a Reset gives `Tiles`); `~SelectorPresetTests` | `Gives a new filter the name of its default preset` | 2 |

Step 0.1, Edge, before:

```csharp
public ModulatableValueModel<float> Gain { get; set; } = ModulatableValueModel<float>.Of("Gain", 1.0f);
Factory("Edge Sobel", new EdgeModel { Method = new(EdgeMethod.Sobel), Gain = Of("Gain", 4f), Threshold = Of("Threshold", 0.5f) }),
Factory("Charcoal", new EdgeModel { Method = new(EdgeMethod.Charcoal), Threshold = Of("Threshold", 0.2f) }),
```

After:

```csharp
public ModulatableValueModel<float> Gain { get; set; } = ModulatableValueModel<float>.Of("Gain", 4.0f);
Factory("Edge Sobel", new EdgeModel()),
Factory("Charcoal", new EdgeModel { Method = new(EdgeMethod.Charcoal), Gain = Of("Gain", 1f), Threshold = Of("Threshold", 0.2f) }),
```

Step 0.1, `PresetFingerprint.Of`, before:

```csharp
if (node is JsonObject root)
    root.Remove("PrefabService");
```

After:

```csharp
if (node is JsonObject root)
{
    root.Remove("PrefabService");
    root.Remove("PresetName");
}
```

Step 0.2, before:

```csharp
var model = DefaultModelOf(type);
return Create(model);
```

After:

```csharp
var model = DefaultModelOf(type);
if (model is ITextureFilterModel filterModel)
    filterModel.PresetName = _factoryPresets.For(model.GetType()).FirstOrDefault()?.Name;
return Create(model);
```

The name `DefaultModelOf` is a sketch: the step reads the code first. Edge also takes Threshold 0.5.

### Phase 1: a trailing control and a selected entry in ListGroupedSearch (CMiX.UI)


| Step | What | Files | Tests | Commit | C |
|---|---|---|---|---|---|
| 1.1 | `ListGroupedSearch.TrailingContent`, a `Func<PickerItem, Control?>` that the host sets, as `KindIconKey`. The entry docks the control at its end, `SpacingIcons` from the end of the entry. The control shows only while the pointer is over the entry. A press on it does not pick the entry and does not move the highlight. A release on it after a press elsewhere picks nothing: `PopupPressDrag.EntryOf` stops at a control with the class `trailing` | `ListGroupedSearch.axaml.cs`, `ListGroupedSearchEntries.cs`, `ListGroupedSearch.axaml` (the style of the trailing part), `CMiX.UI/Popups/Input/PopupPressDrag.cs` | `~ListGroupedSearchTests`: the entry holds the control; a press and a release on it run its command and raise no `Picked`; a press on the text still picks; a press on the toggle and a release on the control raise no `Picked` and run no command; the control is hidden on a highlighted entry with no pointer; `~PressReleaseTests` | `Gives an entry of ListGroupedSearch a trailing control` | 3 |
| 1.2 | `ListGroupedSearch.SelectedValue`, an `object?` property: the entry whose `PickerItem.Value` equals it has the class `selected`. `Entry.axaml` gives `^.selected` the look of `^:selected` (`EntrySelectedBrush`), next to `^.highlighted`. The list opens with the highlight on it. Null selects nothing | `ListGroupedSearch.axaml.cs`, `ListGroupedSearchEntries.cs`, `CMiX.UI/Themes/ControlThemes/Entry.axaml` | `~ListGroupedSearchTests`: the entry of the value has the class `selected`, the background `EntrySelectedBrush` and the highlight at the open; a null value selects nothing; a change of the value moves the class; `~EntryTests`, `~ColorLiteralTests` | `Shows the selected entry of ListGroupedSearch` | 2 |

Step 1.1, `ListGroupedSearchEntries.EntryOfItemIndented`, before:

```csharp
var panel = new DockPanel { Margin = new Thickness(indent, 0, 0, 0) };
panel.Children.Add(new TextBlock { Text = item.Text, ... });
```

After:

```csharp
var panel = new DockPanel { Margin = new Thickness(indent, 0, 0, 0) };
if (list.TrailingContent?.Invoke(item) is Control trailing)
{
    DockPanel.SetDock(trailing, Dock.Right);
    trailing.Classes.Add("trailing");
    panel.Children.Add(trailing);
}
panel.Children.Add(new TextBlock { Text = item.Text, ... });
```

Step 1.2, `Entry.axaml`, after (new lines next to the selected state):

```xml
<Style Selector="^.selected /template/ Border#root">
    <Setter Property="Background" Value="{DynamicResource EntrySelectedBrush}" />
</Style>
```

### Phase 2: the current preset, the list and the remove in PresetSelection

| Step | What | Files | Tests | Commit | C |
|---|---|---|---|---|---|
| 2.1 | `PresetSelection.CurrentPreset`: the factory or the user preset with the current name, or null. It changes with the name. `removeEntry` binds `CommandParameter="{Binding CurrentPreset}"`, so step 2.2 keeps the entry alive until step 3.2 | `ViewModels/PresetSelection.cs`, `Views/Controls/Presets/SelectorPreset.axaml` | `~SelectorPresetTests`: a new Mosaic has the current preset Tiles; after a pick of Dots it is Dots; after a save it is the new user preset | `Gives the preset selection its current preset` | 1 |
| 2.2 | One group with an empty header: every preset by name, case ignored (D3). No preset gives an empty list, so `HasPresets` stays false on a Blur. `Groups` is read again by `Refresh()`, which the view calls when the list opens. `RemovePresetCommand` takes the `Preset` to remove; `CanRemove(Preset?)` is a method, true for a user preset, and the attribute `[NotifyPropertyChangedFor(nameof(CanRemove))]` goes away. When the removed preset is the current one, the filter has no preset. The remove asks nothing (D2): the prompt classes, their registration and `WindowContext.RemovePrompt` go away | `ViewModels/PresetSelection.cs`, `Prompts/PresetRemovePrompt.cs`, `Prompts/IPresetRemovePrompt.cs`, `DependencyInjection/StudioServiceCollectionExtensions.cs`, `Views/Windows/WindowContext.cs`, `Views/Controls/Presets/SelectorPreset.axaml.cs`, `Tests/Support/FakePresetRemovePrompt.cs`, `Tests/Support/TestServiceProviderFactory.cs`, `Tests/SelectorPresetTests.cs` | `~SelectorPresetTests`: one group with no header, sorted by name with a user preset among the factory presets; a Blur has no group and no selector; a remove of a user preset that is not current keeps the name; a remove of the current preset shows no preset; `CanRemove` is false for a factory preset; the asserts on `CanRemove` call the method; `RemovePreset_WhenTheUserCancels_KeepsTheFile` goes away; a `Refresh()` after a remove on another selection drops the preset; `~CommandBindingTests`, `~OneTypePerFileTests` | `Lists the presets of a filter by name and removes any user preset` | 3 |

Step 2.2, before:

```csharp
groups.Add(new PickerGroup(FactoryHeader, ItemsOf(factory)));
groups.Add(new PickerGroup(UserHeader, ItemsOf(user)));

[RelayCommand(CanExecute = nameof(CanRemove))]
private async Task RemovePresetAsync()
```

After:

```csharp
var all = factory.Concat(user).OrderBy(preset => preset.Name, StringComparer.OrdinalIgnoreCase).ToList();
if (all.Count == 0)
    return Array.Empty<PickerGroup>();
return new[] { new PickerGroup(string.Empty, ItemsOf(all)) };

[RelayCommand(CanExecute = nameof(CanRemove))]
private void RemovePreset(Preset preset)
```

### Phase 3: the selector looks like the popover of Blender

| Step | What | Files | Tests | Commit | C |
|---|---|---|---|---|---|
| 3.1 | The asterisk (D5): `PresetSelection.DisplayName` is the name, with `*` when `IsModified`, or `No preset`. The `Ellipse` goes away | `SelectorPreset.axaml`, `ViewModels/PresetSelection.cs` | `~SelectorPresetTests`: after a pin change the name is `Tiles*`; after an undo it is `Tiles` | `Marks a changed preset with an asterisk` | 1 |
| 3.2 | The selected entry and the `-`. The list binds `SelectedValue` to `CurrentPreset` and `VisibleEntries` to the resource `PresetListVisibleEntries` (20, in `Geometry.axaml`). The code behind calls `Refresh()` when the list opens. It sets `list.TrailingContent` to a `ui:ButtonIcon` with `IconKey="Remove"`, the command `RemovePresetCommand` and the preset as parameter, for a user preset, and to null for a factory preset. The `Button` `removeEntry` goes away | `SelectorPreset.axaml`, `.axaml.cs`, `CMiX.UI/Themes/Tokens/Geometry.axaml` | `~SelectorPresetTests` with `PointerInput`: the entry of the current preset has the class `selected`, also with the asterisk; a user entry holds the `-`, a factory entry holds none; a click on `-` removes the file and the entry at once; the list stays open; `~CommandBindingTests`: `SelectorPreset_SaveAndRemoveEntries_...` drops `RemoveEntry`, and a new test `SelectorPreset_MinusOfAUserEntry_RunsTheRemovePresetCommand` checks the command of the `-`; `~PopupWiringGuardTests` | `Selects the current preset and removes a user preset with the minus of its entry` | 3 |
| 3.3 | The name field: a `DockPanelPositioned` with a `TextBox` (`ContextFlyout="{x:Null}"`) that holds `New Preset` at each open (D1) and a `ui:ButtonIcon` with `IconKey="Add"` at its end. The code behind handles the `+` and Enter: it calls `PresetSelection.TrySavePreset(name)`, which returns true when the file is written. On true it closes the list. On false it keeps the list open and selects the text of the field; `PresetSelection.NameWarning` holds the warning line (D4). A change of the text clears the warning. The `+` is disabled while the text is empty or spaces only. `IsNameAccepted` also refuses the name of a user preset (`PresetFiles.IsFree` checks the user presets too), so `PresetFiles.Save` never overwrites. Tab moves the focus from the list to the field. `BeginSave` opens the list, puts the focus in the field and selects its text. `saveEntry`, the `TextBoxEditable`, `StartSaveEdit`, `RestartSaveEdit` and `SavePresetCommand` go away | `SelectorPreset.axaml`, `.axaml.cs`, `ViewModels/PresetSelection.cs` (`NewPresetName`, `NameWarning`, `TrySavePreset`), `Presets/PresetFiles.cs`, `Tests/SelectorPresetTests.cs`, `Tests/CommandBindingTests.cs` | `~SelectorPresetTests`: a name and `+` writes the file, closes the list and shows the name; Enter does the same; a factory name and a user name, also in another case, write nothing, show the warning and keep the list open; a key clears the warning; spaces only disable `+`; a right press in the field opens no menu (it replaces `SavePreset_RightPress_CancelsAndOpensNoMenu`); Tab from the list puts the focus in the field; the `SavePresetEntry_...` tests put the focus in the field; `~PresetFilesTests`, `~CommandBindingTests` (`SaveEntry` and `SaveName` go away), `~PressRuleTests`, `~ListGroupedSearchTests` | `Saves a preset from the name field at the end of the list` | 4 |

Step 3.3, the popup content, before:

```xml
<ContentControl x:Name="saveEntry" Theme="{StaticResource EntryWithContent}">
    <ui:TextBoxEditable x:Name="saveName" />
</ContentControl>
<Button x:Name="removeEntry" Command="{Binding RemovePresetCommand}" Content="Remove preset" Theme="{StaticResource ButtonItem}" />
```

After:

```xml
<ui:DockPanelPositioned>
    <ui:ButtonIcon x:Name="addPreset" DockPanel.Dock="Right" IconKey="Add" IsEnabled="{Binding CanSave}" />
    <TextBox x:Name="newName" ContextFlyout="{x:Null}" Text="{Binding NewPresetName}" />
</ui:DockPanelPositioned>
<TextBlock Classes="warning" Text="{Binding NameWarning}" IsVisible="{Binding NameWarning, Converter={x:Static ObjectConverters.IsNotNull}}" />
```

Step 3.3, the code behind, after:

```csharp
private void Save()
{
    if (selection == null)
        return;

    if (selection.TrySavePreset(newName.Text ?? string.Empty))
        toggle.IsChecked = false;
    else
        newName.SelectAll();
}
```

The color of the warning line comes from a token of the warning role; the step looks for it in the theme first.

What to look at in the Studio after phase 3:
1. A new Mosaic card shows `Tiles`. A pick of Dots shows `Dots`. A drag on Cell Width shows `Dots*`. Ctrl+Z shows `Dots`.
2. The list has no Factory and no User header. Dots is selected in it, also as `Dots*`.
3. A user preset shows a `-` under the pointer. A factory preset shows none.
4. The field holds `New Preset`. A `+` with `tiles` shows the warning line and keeps the list open.
5. Save preset in the context menu of a Blur card opens the list with the focus in the name field.

### Phase 4: remove the finished plan

| Step | What | Files | Tests | Commit | C |
|---|---|---|---|---|---|
| 4.1 | After the owner says yes: remove this plan and the mockup, and write the facts of the preset list into docs/DEVELOPMENT.md. `docs/plans/presets-plan.md` goes too, only when the owner says its phase 4 (the patch side) is done | `docs/plans/preset-list-plan.md`, `docs/ui-kit/mockups/preset-row.html`, `docs/DEVELOPMENT.md`, maybe `docs/plans/presets-plan.md` | none | `Removes the finished preset plan` | 2 |

### Later, not in this plan

- Factory presets as JSON files that the owner saves from the Studio, in place of the C# classes `...Presets`. This
  is a separate decision. With this plan the list shows both kinds the same way, so the change does not touch the UI.
- The previous and the next preset with arrows beside the name row, for a live show.
- An apply in place, in place of the swap of the filter: the engine then keeps its node.

## 5. Risks

- Step 0.1 changes defaults that other presets use. The fingerprint check before the commit and the explicit old
  values keep every other preset as it is.
- A release on the `-` must not pick or remove: step 1.1 tests the press on the toggle and the release on the `-`.
- A `TextBox` in a popup: a key in the field must not go to the list or to the shortcuts of the window. Step 3.3
  tests that a typed `A` is in the field and opens no menu.
- The `TextBox` holds no temporary mode, so `IModeTemporary` does not apply: a press outside closes the list and
  drops the typed name. This is the same as Blender.
- A `-` removes a file with no prompt and no undo (D2). A click on the `-` of the wrong entry loses that preset.
  The `-` shows only under the pointer, so a click on the name never removes.
- No overwrite (D4): a user who changed a user preset must remove it and add it again, two actions in place of one.
  This is the same as Blender.
- An apply swaps the filter instance. The card of the new instance builds a new selector, so the list closes after a
  pick, as today.
- A user preset with the name of a later factory preset: `IsFree` refuses only a new save. The list then shows two
  entries with one name. This is the risk today too.

## 6. Tests at the end

The three suites once.
