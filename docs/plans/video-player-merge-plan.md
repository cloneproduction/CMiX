# Plan: one VideoPlayer for videos and image sequences

## Purpose

An operator at Dataland drops a HAP clip, an mp4 or a folder of images onto a layer while a show is built or changed. Today a
folder makes a `SequencePlayer`, a file makes a `VideoPlayer`, and each has its own controls. After this plan there is one
`VideoPlayer`: the operator drops anything, sees the same controls, and the engine plays it.

## What exists today

| Part | VideoPlayer | SequencePlayer |
|---|---|---|
| Core class | `CMiX.Core/Texturing/Sources/VideoPlayer.cs` | `CMiX.Core/Texturing/Sources/SequencePlayer.cs` |
| Asset | `AssetSelector.OfKind(AssetKind.Video)`, a `FileAsset` | `AssetSelector` (no kind), a `FolderAsset` |
| Seek | `SeekTarget`, float 0 to 1 | `SeekTarget`, int frame |
| Loop | `PlayMode` (Loop, PingPong, PlayOnceAndEject, PlayOnceAndHold) | `Looping`, bool |
| Rate | `Speed`, float, default 1 | `FPS`, float, default 60 |
| Other | `Volume`, `Direction` | none |
| Studio greys out | `Direction`, PingPong and PlayOnceAndEject for a video that is not HAP (`TakesHapOptions`, `HapOnlyPlayModes`) | none |
| Studio view | `Views/Texturing/Sources/VideoPlayer.axaml`, combo box on `AssetRepository.Videos` | `SequencePlayer.axaml`, combo box on `AssetRepository.ImageSequences` with `SelectsFolder="True"`, caption "Image Folder", `PlayerTransport HasLoop="True"` |
| Drop on the tree or the entity tab | `Entity` with a `VideoPlayer` | `FullscreenQuad` with a `SequencePlayer` |
| Drop on a texture slot | `VideoPlayer` | `SequencePlayer` |
| Engine class | `CMiX.Engine.Assets.VideoPlayer`: `VideoPlayer` (VL.Video) and `HapPlayer`, switched by `HapFile.IsHap` | `CMiX.Engine.Assets.SequencePlayer`: `Frames (Async)`, `SyncedPlayhead`, `TextureLoading`, a `PublicChannel` Playhead written by the primary peer |
| Engine factory (`CMiX_ENGINE.vl`) | `VideoPlayer.Create` (ViewModel) | `SequencePlayer.Create` (ViewModel, EngineControlLookup, ICMiXServiceMachineRole) |

Facts that the plan uses:
- `AssetSelector.CreateAssetFromPath` makes a `FolderAsset` for any folder. The selector of a `VideoPlayer` takes a folder
  already: `Takes` refuses only a `FileAsset` of another kind.
- `AssetListProcessor.GetAssets` gives the path of every `IAssetTextureSource`, a folder too. The engine resolves it with
  `ResolvePath` and calls `IEngineAsset.SetPath`. Nothing changes there.
- `ComboBoxPath` (CMiX.UI) has one mode: `SelectsFolder` picks a folder with Browse and accepts folders on a drop, else it
  picks and accepts files (`BrowseAsync`, `UpdateDropMode`). `FileDropMode.FilesAndFolders` exists.
- `ControlModelJsonConverter.Read` throws `JsonException("Unknown type: ...")` for a `$type` it does not know. So a project
  file that holds a `SequencePlayerModel` does not open at all once the class is gone (decided in Q6: accepted).
- `PlayerTransport.HasLoop` is true only in `SequencePlayer.axaml`. Its Loop row binds `Looping`.
- Blender keeps two strip types: Add > Movie for a movie file, Add > Image/Sequence for stills or numbered files picked in the
  file browser ([Movie Strip](https://docs.blender.org/manual/en/latest/video_editing/edit/montage/strips/movie.html),
  [Image/Sequence Strip](https://docs.blender.org/manual/en/latest/video_editing/edit/montage/strips/image.html)).
  CMiX goes further on the owner's word: one player for all, so the operator does not choose.

## Decisions already taken

| Decision | Source |
|---|---|
| One player, the user does not choose the kind | owner, 2026-12-21 |
| A sequence is a folder of images, as today | the code (`PathDropRules.Classify`, `FolderAsset`) |
| A dropped folder adds an `Entity`, as a video does | owner, 2026-12-21 |
| Options that do not apply grey out, they do not hide | owner, 2026-12-21 (stable layout) |
| The defaults are the same for every kind | owner, 2026-12-21 |
| The engine finds the kind itself; the Studio checks it too, because the engine sends nothing back | owner, 2026-12-21 |
| Old projects can break | owner, 2026-12-10 (memory) |
| Q1: the kind is `MediaKind`, with `MediaKinds.Of` and `VideoPlayer.MediaKind` | owner, 2026-12-21 |
| Q4: one `FPS` value on the player, greyed out for a video and for HAP, default 60. | owner, 2026-12-21 |
| The controls go from top to bottom in the order of how many kinds use them. | owner, 2026-12-21 |
| Q6: no legacy code. A project file that holds a `SequencePlayer` does not open after step 4.4. | owner, 2026-12-21 |
| Q5: `PlayerTransport.HasLoop` and its Loop row go: code that nothing uses is removed. | owner, 2026-12-21 |
| Q3: `Speed` greys out for a sequence. A smooth speed for sequences is a later engine task. | owner, 2026-12-21 |
| Q2: no choice of what to browse. The combo box of the player takes a drop of a file or a folder. Browse opens the file dialog. A picked or dropped image means its folder, played as a sequence. Elsewhere (tree, entity tab, texture slot) a dropped image stays an `Image` source. | owner, 2026-12-21, after a search: no standard dialog picks both ([FILEOPENDIALOGOPTIONS](https://learn.microsoft.com/en-gb/windows/win32/api/shobjidl_core/ne-shobjidl_core-_fileopendialogoptions), [Avalonia discussion 15714](https://redirect.github.com/AvaloniaUI/Avalonia/discussions/15714)); TouchDesigner takes a file or a folder in one File parameter ([Movie File In TOP](https://docs.derivative.ca/Movie_File_In_TOP)); Resolume takes a dropped folder ([stills](https://resolume.com/support/en/stills)) |

## Questions for the owner

All six are answered. The answers are in the table above.

## Names

| Name | Keep, change or add | Reason |
|---|---|---|
| `VideoPlayer` (Core, model, view, engine) | keep | The one player. The VL patches name it. |
| `SequencePlayer`, `SequencePlayerModel`, view `SequencePlayer` | remove | Merged into `VideoPlayer`. |
| engine `CMiX.Engine.Assets.SequencePlayer` | remove (owner) | Its body moves into the engine `VideoPlayer`. |
| `MediaKind` and `MediaKinds.Of(path)`, `MediaKinds.Of(asset)` (Q1) | add | One rule for the Studio and the engine. |
| `VideoPlayer.MediaKind` | add | The kind of the selected path, for the bindings. Not `Kind`: `AssetSelector.Kind` exists. |
| `VideoPlayer.FPS` (`GenericValue<float>`) | add | The rate of a sequence (Q4). |
| `VideoPlayer.TakesHapOptions`, `HapOnlyPlayModes` | change to `TakesDirection`, `TakesSpeed`, `TakesVolume`, `TakesFPS`, `PlayModesNotTaken` | One flag per control. The rule is per kind, not per HAP. |
| `AssetRepository.Media` | add | One list for the combo box: videos and sequences. Name is a question inside step 1.3. |
| `PlayerTransport.HasLoop` | remove (Q5) | No user after the merge. |
| `ComboBoxPath.SelectsFolder` | change to `Accepts`, of the type `FileDropMode` (Q2) | The drop of the player takes both. `FileDropMode` already has Files, Folders and FilesAndFolders: no copy of the enum. |
| `ComboBoxPath.BrowseAsync` | keep | Folders opens the folder dialog; Files and FilesAndFolders open the file dialog. |

## Phases

Rules for every step: one commit, the build and the tier 1 tests pass, the message is one line in third person, no
trailer. The Studio is checked by the owner after each phase that changes the UI. The engine phase is the owner's own VL
work; I name nodes, I write no VL XML.

Order: Core and Studio first, while `SequencePlayer` still exists. Then the owner patches the engine. Then the drop rule
and the removal, because the removal turns the old engine nodes red.

Gap between phase 2 and phase 3: the Studio can pick a folder in a `VideoPlayer`, but the engine plays it only after phase
3. A dropped folder still makes a `SequencePlayer` until step 4.1, so only a folder picked by hand in a `VideoPlayer` plays
nothing in that time.

The two engine files `CMiX_ENGINE.vl` and `CMiX_ENGINE.Definitions.vl` hold uncommitted changes of the owner today. The
owner commits or keeps them apart before phase 3, so phase 3 is its own change.

### Phase 1: Core, the merged player beside the old one

**1.1 Add `MediaKind` and `MediaKinds`.** Complexity 2.
- Files `CMiX.Core/Assets/MediaKind.cs` (enum) and `CMiX.Core/Assets/MediaKinds.cs` (static, pure functions, no state).
- The rule follows the asset rules of the Studio, so a path of another machine gives the same answer as today:
  - empty path: None;
  - any folder: ImageSequence (as `AssetSelector.CreateAssetFromPath`, which makes a `FolderAsset` for any folder);
  - a path with a video extension (`AssetTypes.TryResolve` gives `AssetKind.Video`): Hap when `HapFile.IsHap`, else Video.
    A missing file gives Video, so its HAP options grey out, as today (`FileAsset.IsHap` is false for a missing file);
  - anything else: None.
- Two functions:
  ```csharp
  public static MediaKind Of(string path)   // the engine: reads the file head once
  public static MediaKind Of(IAsset asset)  // the Studio: FolderAsset, or FileAsset with its IsHap; no second read
  ```
- `ImportType` is not needed: CMiX.Core is a forward project of the engine.
- Before and after, in the engine patch (owner, phase 3). The call stays inside the `Cache` on the path, so the disk is read
  only on a path change:
  ```text
  Before: Path -> ToString -> HapFile.IsHap -> Switch Index (two inputs)
  After:  Path -> ToString -> MediaKinds.Of -> Switch Index (three inputs)
  ```
- Tests `MediaKindsTests`: a HAP fixture is Hap; an mp4 name of a missing file is Video; a temp folder with one png is
  ImageSequence; an empty temp folder is ImageSequence; a text file and an empty path are None; `Of(asset)` gives the same
  kind as `Of(path)` for a `FileAsset` and a `FolderAsset`.
- Check: the tests. No visible change.

**1.2 Add `FPS` and `MediaKind` to `VideoPlayer`, and one flag per control.** Complexity 3.
```csharp
// Before
public bool TakesHapOptions => AssetSelector.Asset is not FileAsset file || file.IsHap;

// After: mediaKind is a field, set from the path when the path changes
public MediaKind MediaKind => mediaKind;
public bool TakesDirection => mediaKind is MediaKind.None or MediaKind.Hap;
public bool TakesVolume => mediaKind is not MediaKind.ImageSequence;
public bool TakesSpeed => mediaKind is not MediaKind.ImageSequence;   // Q3
public bool TakesFPS => mediaKind is MediaKind.None or MediaKind.ImageSequence;   // Q4
```
- The field is set from `AssetSelector.FilePath` when the path changes, never from `AssetSelector.Asset`: in
  `AssetSelector.FromModel` the path changes before the asset is in the repository, so `Asset` is null at that moment.
  It uses `MediaKinds.Of(asset)` when the repository has the asset, else `MediaKinds.Of(path)`.
- `PlayModesNotTaken`: Hap and None take all; Video refuses PingPong and PlayOnceAndEject; ImageSequence refuses PingPong
  and PlayOnceAndEject. PlayOnceAndHold on a sequence is `Loop` false on `SyncedPlayhead`; the owner checks it in phase 3.
- `VideoPlayerModel` gets `GenericValueModel<float> FPS = new(60f)`. `FPS` is `.Labeled(nameof(FPS))`.
- The `ModulatorHost` order stays: Floats [SeekTarget, Speed, Volume], Booleans [Playing, DoSeek]. `FPS` is not modulatable,
  as in `SequencePlayer`.
- The view binds `TakesHapOptions` and `HapOnlyPlayModes` today (`VideoPlayer.axaml`, Play Mode and Direction). A wrong
  binding gives no build error, so this commit also changes those two bindings to `PlayModesNotTaken` and
  `TakesDirection`, and `VideoPlayerModulationViewTests` follows.
- Tests:
  - `VideoPlayerTests`: one test per kind for the flags and the play modes; one for the events on a change from a file to a
    folder; one that loads a model with a folder path through `FromModel` and reads the flags of a sequence.
  - `TextureSourceTests`: the defaults test adds FPS 60.
  - `VideoPlayerModulationViewTests`: the two greyed out tests keep passing.
- Check: an mp4 still greys out Direction, PingPong and PlayOnceAndEject in the Studio.

**1.3 One asset list for the player.** Complexity 2.
```csharp
// Before
public SortableObservableCollection<FolderAsset> ImageSequences { get; } = [];

// After, in AssetRepository.Add
if (asset is FolderAsset folder) { ImageSequences.Add(folder); Media.Add(folder); return; }
```
- A new `SortableObservableCollection<IAsset>` that holds the videos and the image sequences. `AssetRepository` has only
  `Add` and `FindByPath`: no asset leaves a list today, so there is no remove path to follow.
- Name candidates for the owner inside this step: `Media`, `Playables`, `VideoSources`. Recommended the word of Q1.
- The asset manager (`AssetManager.axaml`) keeps its own "Image Sequences" list. It does not change.
- Tests in `CMiX.Core.Tests/Assets/AssetTests.cs`: a video and a folder both land in the list; an image does not.
- Check: the tests. No visible change.

### Phase 2: Studio

**2.1 `ComboBoxPath` takes a drop of files, folders or both.** Complexity 2.
```xml
<!-- Before -->
<ViewsAssets:ComboBoxAssetPath SelectsFolder="True" ... />
<!-- After -->
<ViewsAssets:ComboBoxAssetPath Accepts="Folders" ... />
```
```csharp
// Before
if (SelectsFolder) { ...folder dialog... }
_drop.Mode = SelectsFolder ? FileDropMode.Folders : FileDropMode.Files;
// After
if (Accepts == FileDropMode.Folders) { ...folder dialog... }
_drop.Mode = Accepts;
```
- `Accepts` is a `FileDropMode`, default `Files`. No new control, no popup: Browse stays the one button it is.
- Every user of `SelectsFolder` moves to `Accepts` in the same commit (`git grep -nw SelectsFolder`).
- Tests: `ComboBoxPathTests` for the three modes (the drop mode, and which dialog Browse opens through the seam
  `BrowseAsync`); `ComboBoxAssetPathTests` keeps passing; `SizeLiteralTests`, `ColorLiteralTests`.
- Studio check: the Browse button of an Image still opens the file dialog; of the old SequencePlayer it still opens the
  folder dialog.

**2.2 The combo box of the player takes the folder of an image.** Complexity 2.
```csharp
// Before, AssetSelector.CreateAssetFromPath
if (kind != Kind)
    return null;
// After
if (Kind == AssetKind.Video && kind == AssetKind.Image)
    return new FolderAsset(Path.GetDirectoryName(path));
if (kind != Kind)
    return null;
```
- The rule is in `AssetSelector`, so a Browse pick (`OnPathChosen`) and a drop (`OnPathsDropped`) both follow it.
  `SetAssetFromPath` first looks for the folder in the repository, so the same folder is not added twice: it must search
  with the folder path, not the image path.
- `ComboBoxAssetPath` gives the Browse dialog the video and the image extensions when `Kind` is Video.
- The drop rules of the tree, the entity tab and the texture slot (`PathDropRules`) do not change: there an image stays an
  `Image` source.
- Tests: `AssetSelector` tests for an image path (gives its folder), a second image of the same folder (no second asset),
  and a video path (unchanged); `ComboBoxAssetPathTests` for a dropped image.
- Studio check: in a VideoPlayer, Browse shows videos and images; picking one image of a folder plays the folder.

**2.3 The VideoPlayer view shows the merged controls.** Complexity 3.
```xml
<!-- Before -->
<ViewsAssets:ComboBoxAssetPath ItemsSource="{Binding AssetRepository.Videos}" ... />
<!-- After -->
<ViewsAssets:ComboBoxAssetPath ItemsSource="{Binding AssetRepository.Media}" Accepts="FilesAndFolders" ... />
<ui:DragValue Caption="{Binding Label}" DataContext="{Binding FPS}" IsEnabled="(the TakesFPS of the player, see below)" ... />
```
- Order of the controls, by how many kinds use them (HAP, video, image sequence):

  | Control | HAP | Video | Sequence | Kinds |
  |---|---|---|---|---|
  | Transport (Play, Do Seek) | yes | yes | yes | 3 |
  | Path | yes | yes | yes | 3 |
  | Seek Position | yes | yes | yes | 3 |
  | Play Mode | all modes | some modes | some modes | 3 |
  | Speed | yes | yes | no | 2 |
  | Volume | yes | yes | no | 2 |
  | Direction | yes | no | no | 1 |
  | FPS | no | no | yes | 1 |

  A tie keeps the order of today: the transport and the path stay on top, Speed before Volume, Direction before FPS.
- `IsEnabled` on Speed, FPS, Direction and Volume from the flags of 1.2. `DisabledItems` of Play Mode from
  `PlayModesNotTaken`.
- Speed, FPS and Volume set their `DataContext` to their own value. A plain `{Binding TakesSpeed}` then looks on the value,
  not on the player, and fails with no error. The binding must reach the player, the `DataContext` of the view. A probe
  test runs before the owner reads this step: it proves the binding form and that the control greys out.
- The tooltip of a greyed control names the reason: "HAP only", "Not for an image sequence", "Image sequences only". The
  text of each tooltip is a question for the owner in this step.
- `AssetSelector.OfKind(AssetKind.Video)` stays: a folder is always taken, and an image gives its folder (2.2).
- Tests `VideoPlayerModulationViewTests`: one test per kind for the enabled state of each control; the combo box lists a
  video and a folder.
- Studio check (owner):
  1. Pick a HAP clip: all controls are enabled, FPS is grey.
  2. Pick an mp4: Direction is grey, PingPong and PlayOnceAndEject are grey in the list.
  3. Pick a folder of images: Speed, Volume and Direction are grey, FPS is enabled.
  4. The layout does not move between the three.
  5. The combo box lists the videos and the folders of the project.
  6. A drop of a folder, of one image of a folder, and of a video on the combo box each picks the right media.

### Phase 3: engine (owner, VL)

Core still has `SequencePlayer`, so nothing is red yet. I name the nodes; the owner patches.

**3.1 The engine `VideoPlayer` gets the inputs of the sequence.** Complexity 5 (owner).
- `CMiX.Engine.Assets.VideoPlayer.Create` gets the pins `EngineControlLookup` and `ICMiXServiceMachineRole`, as
  `SequencePlayer.Create` has. The factory in `CMiX_ENGINE.vl` links them, as it does for `SequencePlayer.Create`.

**3.2 The body of the sequence becomes a third player inside the engine `VideoPlayer`.** Complexity 5 (owner).
- Move `Frames (Async)`, `SyncedPlayhead`, `Clock`, `TextureLoading`, `ChangeFormat`, the `PublicChannel` Playhead and the
  `IsPrimary` `If` into a process beside `VideoPlayer` and `HapPlayer`.
- Mapping of the values:
  | SequencePlayer read | VideoPlayer read |
  |---|---|
  | `SequencePlayer.Playing` | `Booleans[0]` (Playing) |
  | `SequencePlayer.DoSeek` then `TogEdge` | `Booleans[1]` (DoSeek) then `TogEdge` |
  | `SequencePlayer.SeekTarget` (frame) | `ToInt32(Floats[0] * (Frame Count - 1))`, as the HAP player |
  | `SequencePlayer.Looping` | `VideoPlayer.PlayMode.Value` `=` Loop |
  | `SequencePlayer.FPS.Value` | `VideoPlayer.FPS.Value` |
- `Frame Count` of `Frames (Async)` is 0 before the folder is read: clamp `Frame Count - 1` at 0.
- The `Switch` on the output takes three inputs, with the `MediaKind` as the index (cast to an integer).
- The three players get the same path each frame, as in the current patch: each one fails on a path that is not its own.
  Check that `Frames (Async)` with a file path, and `HapPlayer` with a folder path, stay quiet (no exception, no log spam).

**3.3 The Playhead channel.** Complexity 4 (owner).
- `CMiX_ENGINE.Definitions.vl` collects the Playhead channels with `OfType` `SequencePlayer` then `OutputChannel`. It becomes
  `OfType` `VideoPlayer`, and the engine `VideoPlayer` exposes `OutputChannel`.

The engine `SequencePlayer` stays until step 4.3: until step 4.1, a dropped folder still makes a Core `SequencePlayer`.

Checks in vvvv after phase 3 (owner):
1. A folder of images plays, at the FPS of the Studio, with the Play toggle and Do Seek.
2. Seek Position 0, 0.5 and 1 shows the first, the middle and the last image.
3. Play Mode Loop loops; PlayOnceAndHold stops on the last image.
4. Switch from a folder to an mp4 to a HAP clip and back: each plays, the mp4 sound stops at the switch.
5. Two peers: the sequence stays in step, as before (the primary writes the Playhead).

### Phase 4: the drop rule and the removal

**4.1 A dropped folder makes a `VideoPlayer` on an `Entity`.** Complexity 2. After phase 3, so the engine plays it.
```csharp
// Before
case Kind.ImageFolder:
    AddTextured(entities, typeof(FullscreenQuad), typeof(SequencePlayer), path);
// After
case Kind.ImageFolder:
case Kind.Video:
    AddTextured(entities, typeof(Entity), typeof(VideoPlayer), path);
```
- `TextureTypeOf`: `Kind.ImageFolder` gives `typeof(VideoPlayer)`.
- The comment at the top of `PathDropRules` and of `TextureDropBehavior` changes with it.
- Tests: `PathDropRulesTests`, `EntityDropBehaviorTests` and `TextureDropBehaviorTests` expect a `VideoPlayer` for a folder,
  on an `Entity` where an item is added. Their folder tests get new names that say `VideoPlayer`. `TreeFileDropTests` has
  no folder case today: add one.
- Studio check: drop a folder of images on the tree, on the entity tab and on a texture slot. Each adds a VideoPlayer, the
  first two inside an Entity.

**4.2 Move the tests that use `SequencePlayer` only as a host.** Complexity 2.
- `RedisModulatorTests.CanBind_AValueOfARealControl_FollowsTheOutputType`: the int case uses `Blur.Samples`; the bool case
  uses `VideoPlayer.Playing`.
- `RedisAddressTests`: the int test uses `Blur.Samples`, the bool test `VideoPlayer.Playing`.
- `ModulatorOutputChoiceTests`, `RedisModulatorViewTests`, `ToggleResetTests`, `ComboBoxAssetPathTests`,
  `AssetListProcessorTests`: `VideoPlayer` with a folder where the test needs a folder.
- `TextureSourceTests.FromModel_OfAFolderAsset_LoadsAnImageSequence` moves to `VideoPlayer`. The other `SequencePlayer`
  cases of `TextureSourceTests` (the type list, the `InlineData` lines, the model round trip) go in 4.4.
- `PlayerTransportTests` uses `SequencePlayer` with `hasLoop: true`: these tests go in 4.5 (Q5).
- Each test keeps its name when it still says the truth; else it gets a name in the form `Method_Scenario_Result`.
- Check: the tests of the moved classes.

**4.3 Remove the engine `SequencePlayer`.** Complexity 4 (owner).
- Remove `SequencePlayer.Create` from the factory in `CMiX_ENGINE.vl` and the class `CMiX.Engine.Assets.SequencePlayer`.
- Check: vvvv opens with no red node, and a folder still plays through the engine `VideoPlayer`.

**4.4 Remove the Core `SequencePlayer`.** Complexity 2.
- Remove `SequencePlayer.cs`, `SequencePlayerModel.cs`, `Views/Texturing/Sources/SequencePlayer.axaml(.cs)`,
  `SequencePlayerViewTests.cs`, the three lines of `CaptionBindingTests`, the case of `SourceCategoryAttributeTests` and the
  remaining cases of `TextureSourceTests`.
- `git grep -nw SequencePlayer` in this repository gives no hit in `.cs`, `.axaml`, `.md` and `.vl`, apart from finished
  plans (phase 5). In the parent repository, the search leaves out `backup_onebelow_bake/` and
  `dependencies/submodules/CMiX/`: both are copies that name `SequencePlayer` and are not loaded.
- Check: the Add menu of a texture slot (Media) shows no "Sequence Player". The owner opens vvvv: no red node.

**4.5 Remove `PlayerTransport.HasLoop` and its Loop row (Q5).** Complexity 1.
- With its tests. A separate commit, so 4.4 stays one change.

### Phase 5: end (complexity 2)

- The four suites once (tier 2).
- `docs/DEVELOPMENT.md`: one paragraph "One VideoPlayer" with the kinds and the greyed controls.
- `docs/plans/vl-categories-plan.md` and `modulated-values-plan.md` name `SequencePlayer`. Ask the owner whether those plans
  are finished, then remove them or fix the line.
- Retrospective in the answer. Remove this plan when the owner confirms the work is done.

## Risks

| Risk | Proof or check |
|---|---|
| `MediaKinds.Of` reads the disk on the UI thread | `Of(asset)` reads nothing: `FileAsset.IsHap` is read once when the asset is made. `Of(path)` reads the head of one file, only on a change of the path (1.2), and a folder is never listed. In the engine, the call stays in the `Cache` on the path (1.1). |
| An idle player keeps a file open | Phase 3 check 4. The current patch already relies on it for VL and HAP. |
| PlayOnceAndHold on a sequence does not hold | Phase 3 check 3. If it fails, PlayOnceAndHold joins the refused play modes of a sequence. |
| A refused play mode stays selected after a change of file | `ComboBoxCaptioned` keeps the selection and shows it grey. The engine reads `Loop` as `PlayMode = Loop`, so PingPong and PlayOnceAndEject play once on a video and on a sequence. Decided 2026-12-21: no fallback rule. |
| Old projects | Decided (Q6): a project file with a `SequencePlayer` does not open after step 4.4. |
