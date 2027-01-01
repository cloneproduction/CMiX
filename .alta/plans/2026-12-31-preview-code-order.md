---
title: Put the code of the Preview in order
status: done
created: 2026-12-31
summary: The state of a Preview panel leaves the view and goes into a view model. The clicks become commands, the guides get their own class and view, and the folder gets two subfolders. The user sees no change.
---

# Put the code of the Preview in order

## Purpose

The operator at Dataland sees no change. The plan is for the work after this show: a fault of the Preview is found and fixed faster when the state is in one
class, with tests that need no window. It corrects the five findings of the audit of 2026-12-31 on the plan `2026-12-31-preview-zoom-channels-guides`.

## What is true today

Measured on commit `ef8abd0ad`. The limit of `ClassSizeTests` is 300 lines. At 200 lines, `ARCHITECTURE.md` says to check for two jobs.

| Class | Lines | Its jobs | Lines after, estimate | Lines after, measured |
|---|---|---|---|---|
| `PanelSide` | 258 | The panel, and the state of the Preview | 200 | 215 |
| `PanelPreview` | 242 | The frames, the place of the image, the key hints | 130 | 155 |
| `FrameGuides` | 238 | The control, and the geometry of the lines | 130 | 166 |
| `ToolbarPreview.axaml` | 234 | The bar, and the guides in the popup | 170 | 166 |
| `PreviewGuideLines` | 226 | One: the lines of each guide | Stays | 226 |
| `SpoutTextureCopy` | 230 | One: the copy of the engine image | Stays | 230 |

## The hard decisions

1. **One view model per Preview panel: `PreviewArea`.** The pattern is MVVM. Reference: [MVVM, Microsoft](https://learn.microsoft.com/en-us/dotnet/architecture/maui/mvvm).
   The simplest option, to leave the state in `PanelSide`, is not good enough: the bar binds to a view, and each test of the state needs a window.
2. **`PreviewViewSettings` goes.** The zoom and the channel go to `PreviewArea`. The guides go to `PreviewGuides`.
3. **The text that is saved does not change.** The five keys `PreviewGuides`, `PreviewHidesGuides`, `PreviewGridCells`, `PreviewGridGap` and `PreviewRadialParts` stay.
4. **The names of the shortcuts do not change.** `Preview.ShowOutput1` to `Preview.ShowOutput9` stay in the file of the user.
5. **Fit and Fill also count while there is no image.** The image then comes with that mode. This removes a workaround in the bar.
   The audit proposed to make the buttons grey with no image. That is refused: each change of the channel or of the source empties the image for a moment, so the
   buttons would blink.
6. **Split by job, never by size.** No second file of a class.

```
BEFORE
┌───────────────────────────┐
│ PanelSide (view)          │  source, output, receiver, zoom, channel, guides
└──────┬─────────────┬──────┘
       ▼             ▼
┌──────────────┐ ┌──────────────┐
│ToolbarPreview│ │ PanelPreview │
└──────────────┘ └──────────────┘

AFTER
┌───────────────────────────┐
│ PreviewArea (view model)  │  source, output, receiver, channel
│ ├─ PreviewZoom            │
│ └─ PreviewGuides          │
└──────┬─────────────┬──────┘
       ▼             ▼
┌──────────────┐ ┌──────────────┐
│ToolbarPreview│ │ PanelPreview │
└──────────────┘ └──────────────┘
```

## The names

| Name | Change | Why |
|---|---|---|
| `PreviewArea` | New | Area is the word of CMiX for one part of the window (`AreaLeaf`, `AreaSettings`) |
| `PreviewGuides`, with `Shown`, `IsHidden` | New | It holds what `Guides` and `HidesGuides` hold today |
| `PanelPreviewGuides` | New view | The kind first, then what it shows |
| `PreviewGuideGeometry` | New | The geometry of one guide on the screen |
| `PreviewFrameLoop` | New | It ticks the receiver on each frame |
| `Preview/Guides`, `Preview/Spout` | New folders | Second level, so `FolderWordsTests` does not refuse them |
| `PreviewViewSettings` | Goes | Its parts have a better place |
| `PreviewZoom.ZoomIn`, `ZoomOut`, `Step` | New | The step is in the view today, and the keys read it there |
| `Main.CreatePreviewArea` | New | `Main` holds the four parts that the area needs |

No name of a VL patch, a preset or the wire changes.

## Parts check

| Piece | Nearest part | Answer |
|---|---|---|
| `PreviewArea` | `PreviewSelection`, `TreeViewSettings` | New. The first is one for the whole application, and the second is only toggles |
| `PreviewGuides` | `TreeViewSettings` | New. It makes the JSON object of a text the same way. That is the second use, so the line in "Candidates" of `docs/parts.md` stays, with the new name |
| `PanelPreviewGuides` | `ListBoxCaptioned`, `StackPanelSections` | It uses them, as the popup does today |

## The research gate

| # | Question | Answer | Proof |
|---|---|---|---|
| 1 | A choice | No | MVVM is already the rule in `ARCHITECTURE.md` |
| 2 | A library or a platform | No | Probe tests answer, see "Proofs" |
| 3 | Published knowledge | No | No algorithm changes |
| 4 | The owner | No | No reference was asked |

## Proofs

Probe tests on a copy of commit `71ddf58bc`, on 2026-12-31. No `.cs` and no `.axaml` file changed between that commit and `ef8abd0ad`. All passed.

| Claim | Result |
|---|---|
| A radio button with a command and a one way `IsChecked` follows the mode, on two rounds | It goes on, stays on at a second click, and goes off when the mode changes |
| A click on a radio button that is already on still runs its command | Yes, two clicks run it two times. So `ShowPreview` needs no click handler |
| A two way binding opens and closes `ToggleButtonPopup` | Yes. A press outside writes false back, on two rounds |
| The panel leaves the window while the popup is open | The property goes to false, and the popup stays closed when the panel comes back |
| A menu entry gives a double to a command | Yes |
| The guides in their own view keep their places | The place and the size of the six parts and of the popup are the same before and after |

## The cases

The step in the last column writes the test, or keeps it.

| Case | Result | Step |
|---|---|---|
| A panel with no `Context` | No `PreviewArea`, no error | 1.4 |
| `PanelSettings` comes before `Context` | The new area reads the text | 1.4 |
| The panel leaves the window and comes back, two times | The zoom, the channel and the guides stay. The saved text stays | 1.4 |
| The output of the source is no longer used, then comes back | Preview, then the output | 1.3 |
| 0 while an unused output shows Preview | The kept output goes | 1.3 |
| The list of the outputs writes null | Nothing changes | 1.3 |
| A number key of an unused output | Nothing changes | 1.3 |
| The channel changes while the panel is out of the window | The receiver changes at once. Today it changes when the panel comes back. No view shows it | 1.3 |
| Two panels on one source and one channel | One receiver | 1.3 |
| Fit or Fill with no image, two times | The mode changes, and the next image uses it | 2.1 |
| A fixed zoom with no image | Nothing changes, as today | 2.1 |
| The View popup is open and the panel shows another choice | The popup closes, and stays closed when the Preview comes back | 2.2 |
| A saved text of today | The same guides and options | 1.1 |

## Phase 1. The state leaves the view

### Step 1.1. The guides get their own class. Complexity 3

Files: `Preview/PreviewGuides.cs` (new), `Preview/PreviewViewSettings.cs`, `Views/Preview/FrameGuides.cs`, `Views/Preview/ToolbarPreview.axaml`,
`Views/Preview/PreviewKeyInput.cs`, `Views/Shell/Areas/PanelSide.axaml.cs`, `docs/parts.md`, `docs/DEVELOPMENT.md`.
The tests by whole word replace: `.PreviewViewSettings.Guides` gets `.Shown`, and `.PreviewViewSettings.HidesGuides` becomes `.PreviewViewSettings.Guides.IsHidden`.
The local variables that hold the settings change by hand. `PreviewViewSettingsTests` becomes `PreviewGuidesTests`.

```csharp
// before, in PanelSide. FrameGuides has the same list of names.
case nameof(PreviewViewSettings.Guides) or nameof(PreviewViewSettings.HidesGuides) or nameof(PreviewViewSettings.GridCells)
    or nameof(PreviewViewSettings.GridGap) or nameof(PreviewViewSettings.RadialParts) when !isReadingPreviewViewSettings:
    PanelSettings = PreviewViewSettings.WriteInto(PanelSettings);
    break;

// after
private void OnGuidesChanged(object? sender, PropertyChangedEventArgs e)
{
    if (!isReadingGuides)
        PanelSettings = PreviewViewSettings.Guides.WriteInto(PanelSettings);
}
```

New test: a literal text of today, with the five keys, gives its guides and its options. The text that is written has the same keys.
A change of `HasGrid` or `HasRadial` also writes: the text is then the same, so the area does not change.

### Step 1.2. The two views get only what they show. Complexity 2

Files: `Views/Preview/PanelPreview.axaml`, `PanelPreview.axaml.cs`, `Views/Preview/FrameGuides.cs`, `Views/Shell/Areas/PanelSide.axaml`, and the tests
`PanelPreviewTests`, `FrameGuidesTests`, `PreviewPanTests`, `PanelSideTests`.

```xml
<!-- before -->
ViewSettings="{Binding PreviewViewSettings, ElementName=panelSide}"
<!-- after -->
Guides="{Binding PreviewViewSettings.Guides, ElementName=panelSide}"
Zoom="{Binding PreviewViewSettings.Zoom, ElementName=panelSide}"
```

### Step 1.3. The view model of a Preview panel. Complexity 3

Files: `Preview/PreviewArea.cs` (new), `Shell/Windows/Main.cs`, `Tests/Preview/PreviewAreaTests.cs` (new). No view uses it yet: step 1.4 does.

```csharp
// The state of one Preview panel: the source, the channel, the zoom, the guides and the receiver that its views show.
public sealed partial class PreviewArea : ObservableObject
{
    public PreviewArea(PreviewSources sources, PreviewReceivers receivers, PreviewSelection selection, ShortcutMap shortcuts)

    public PreviewZoom Zoom { get; } = new();
    public PreviewGuides Guides { get; } = new();

    [ObservableProperty]
    private string? source;

    [ObservableProperty]
    private PreviewChannel channel;

    public bool ShowsPreview { get; }
    public PreviewSource? ShownOutput { get; set; }
    public PreviewReceiver Receiver { get; }

    [RelayCommand]
    public void ShowPreview() => Source = null;

    public void ShowOutput(int output) => ShownOutput = Sources.Outputs.FirstOrDefault(source => source.Output == output);

    // The panel calls these when it enters and leaves the window. PreviewSources lives longer than the area.
    public void Attach();
    public void Detach();
}
```

The tests are the rows of "The cases" for this step. They need no window.

### Step 1.4. The panel and the bar use it. Complexity 4

Files: `Views/Shell/Areas/PanelSide.axaml`, `PanelSide.axaml.cs`, `Views/Preview/ToolbarPreview.axaml`, `ToolbarPreview.axaml.cs`, `Views/Preview/PreviewKeyInput.cs`,
`docs/DEVELOPMENT.md`. `PreviewViewSettings.cs` goes.
The tests by whole word replace: `PreviewViewSettings` becomes `PreviewArea`, `ShownPreviewReceiver` becomes `PreviewArea.Receiver`, `ShownOutputSource` becomes
`PreviewArea.ShownOutput`. The tests of the bar alone get a real `PreviewArea` from `Main.CreatePreviewArea`, not an empty `PanelSide`.
Before the step: `git log` and `git status` on `PanelSide`, because the plan of the large classes also changes that file.

```xml
<!-- before -->
<ViewsPreview:ToolbarPreview DataContext="{Binding ElementName=panelSide}" />
<!-- after -->
<ViewsPreview:ToolbarPreview DataContext="{Binding PreviewArea, ElementName=panelSide}" />
```

```csharp
// before, in PanelSide: ShowsPreview, ShowPreview, ShownOutputSource, ShownPreviewReceiver, ShowSource, ListenToSources, StopListeningToSources
// after
private void CreatePreviewArea()
{
    if (Context is null)
        return;

    PreviewArea = Context.CreatePreviewArea();
    PreviewArea.Source = Source;
    ReadGuides();
}
```

A `Context` that goes to null keeps the area. Only another `Context` makes a new one, so the zoom stays when the panel leaves the window.

The owner checks in the Studio: the outputs 1 to 9 and the Preview, a split of the Preview area, and a restart with guides on.

## Phase 2. Commands in the place of clicks

### Step 2.1. The zoom has commands. Complexity 2

Files: `Preview/PreviewZoom.cs`, `Views/Preview/ToolbarPreview.axaml`, `ToolbarPreview.axaml.cs`, `Views/Preview/PreviewKeyInput.cs`, `Views/Preview/PanelPreview.axaml.cs`,
`PreviewZoomTests`, `ToolbarPreviewTests`.

```xml
<!-- before -->
Click="OnFitToggleClick"
Click="OnPreviewToggleClick"
<!-- after -->
Command="{Binding Zoom.FitCommand}"
Command="{Binding ShowPreviewCommand}"
```

```csharp
// before
public void Fit()
{
    if (!HasImage)
        return;

    Mode = PreviewZoomMode.Fit;
    Refresh();
}
// after
[RelayCommand]
public void Fit()
{
    Mode = PreviewZoomMode.Fit;
    Refresh();
}
```

`Fill` changes the same way. `SetScale` keeps its check, because its limits need the size of the image. The two click handlers go.
`Buttons_WithNoImage_ChangeNothing` becomes two tests: the mode counts, the fixed zoom does nothing.

### Step 2.2. The View popup is open or closed in the view model. Complexity 2

Files: `Preview/PreviewArea.cs`, `Views/Preview/ToolbarPreview.axaml`, `ToolbarPreview.axaml.cs`, `Views/Preview/PreviewKeyInput.cs`, `PreviewKeyInputTests`,
`ToolbarPreviewTests`, `ToolbarPreviewGuidesTests`, `PanelSideTests`.

```csharp
// before
(ShortcutCommands.PreviewOpenView, panel => ToolbarOf(panel)?.OpenView()),
private static ToolbarPreview? ToolbarOf(PanelSide panel) => panel.GetVisualDescendants().OfType<ToolbarPreview>().FirstOrDefault();
// after
(ShortcutCommands.PreviewOpenView, area => area.IsViewOpen = true),
```

The search in the view goes, with `OpenView`, `CloseView` and the `IsViewOpen` of the bar. The letter of a channel becomes `PreviewArea.ShowOrHideChannel(channel)`.

### Step 2.3. The guides of the popup get their own view. Complexity 2

Files: `Views/Preview/PanelPreviewGuides.axaml` (new), `PanelPreviewGuides.axaml.cs` (new), `Views/Preview/ToolbarPreview.axaml`, `ToolbarPreview.axaml.cs`,
`CaptionBindingTests`, `docs/DEVELOPMENT.md`.

```xml
<!-- before: 70 lines in ToolbarPreview.axaml, from the eye to the parts of the Radial -->
<!-- after -->
<ViewsPreview:PanelPreviewGuides DataContext="{Binding Guides}" />
```

The handler that refuses a right press and a Shift click moves with the list. The brief names `TextBindingTests`, because the script does not print it.

The owner checks in the Studio: the Fit button, the zoom menu, Z then R, and the guides in the popup.

## Phase 3. Shorter code and the folders

### Step 3.1. The nine outputs are written one time. Complexity 2

Files: `Shell/Settings/Shortcuts/ShortcutCommands.cs`, `ShortcutDefaults.cs`, `Views/Preview/PreviewKeyInput.cs`, `Views/Preview/PreviewKeyHints.cs`, `ShortcutCommandsTests`.

```csharp
// before, nine times in each of four places
public const string PreviewShowOutput1 = "Preview.ShowOutput1";
(ShortcutCommands.PreviewShowOutput1, "D1"),
[PreviewShowOutput1] = "Show Output 1",
(ShortcutCommands.PreviewShowOutput1, panel => ShowOutput(panel, 1)),

// after
public static string PreviewShowOutput(int output) => $"Preview.ShowOutput{output}";
.. Enumerable.Range(1, OutputMappingManager.SlotCount).Select(output => (ShortcutCommands.PreviewShowOutput(output), $"D{output}")),
```

`LabelOf` makes the label of an output from its number. `ShortcutMapTests` keeps its literal list of names: it proves that the file of the user does not change.
The words in Chinese and in Turkish stay.

### Step 3.2. The geometry leaves the control of the guides. Complexity 2

Files: `Views/Preview/PreviewGuideGeometry.cs` (new), `Views/Preview/FrameGuides.cs`, and `FrameGuidesTests` only where a name moves.

```csharp
// before: AddLine, AddCell, AddCircle, PlaceOf, ScaleX, ScaleY, LightPixels, Sharpen are in FrameGuides
// after
var geometry = PreviewGuideGeometry.Create(LinesOf(guide), Zoom, scaling);
```

### Step 3.3. The key hints leave the panel. Complexity 2

Files: `Views/Preview/PreviewKeyHints.cs`, `Views/Preview/PanelPreview.axaml.cs`, and the tests of the hints.

```csharp
// before, in PanelPreview: ListenToShortcuts, StopListeningToShortcuts, OnShortcutsChanged
// after
keyHints = new PreviewKeyHints(this, shortcuts);   // when the panel enters the window
keyHints?.Dispose();                               // when it leaves
```

### Step 3.4. The frames leave the panel. Complexity 4

Files: `Views/Preview/PreviewFrameLoop.cs` (new), `Views/Preview/PanelPreview.axaml.cs`, `docs/DEVELOPMENT.md`, and `PanelPreviewTests` only where a name moves.

```csharp
// before, in PanelPreview: Start, Stop, OnFrame, Show, UpdateZoom and five fields
// after
frames.Start(receiver);
frames.Stop();
frames.Place(zoom.ImageRect);
```

The order of `Stop` stays: the zoom gets no image, the visual goes, then the receiver detaches. A frame of an older loop does nothing. New test: Start and Stop two times
leave no attached panel on the receiver.

### Step 3.5. The two folders. Complexity 2

One move by command, with the namespace of each file and its users. The tests move the same way.

| Folder | Files |
|---|---|
| `Preview/Guides` | `PreviewGuide`, `PreviewGuideLine`, `PreviewGuideLines`, `PreviewGridGap`, `PreviewGuides` |
| `Preview/Spout` | `ChannelPass`, `D3D11Shared`, `PreviewCopy`, `SpoutCopyResult`, `SpoutSenderInfo`, `SpoutTextureCopy` |
| `Preview` | The area, the zoom, the channel, the sources, the selection, the receiver, the image |

By hand: `docs/DEVELOPMENT.md`. `Views/Preview` stays one folder.

The owner checks in the Studio, with the engine running: the image shows, a channel shows, the guides are sharp, the footer shows the keys, and the frame time does not change.

## End of the plan

- The suites of CMiX.UI and of the Studio, one time, at the same time, on a clean copy. Then `build/structure-signs.ps1`.
- The measured lines of the four classes go into the table "What is true today".

## The review gate

| # | Question | Answer | Proof |
|---|---|---|---|
| 1 | Presets | No | No model changes. The text of the area keeps its five keys, and step 1.1 tests a literal text of today |
| 2 | Sync | No | Nothing of the Preview is on the wire |
| 3 | VL patches | No | No patch uses a type of the Studio |
| 4 | The engine in a show | No | All the code runs in the Studio |
| 5 | A new shared part | No | All the new classes are in the Preview of the Studio |

Advice: no review.

## Not now

- The 112 lines of `TickOnce` in `PreviewReceiver`: done in `ff775c6d5`, outside this plan.
- The reader of the JSON object, two uses: the third use makes it shared.
- `Point`, `Size` and `Rect` of Avalonia in `PreviewZoom`: our own copies add code and no value.
- The toggles of the tree in `PanelSide`: the same fault as the Preview had. The plan of the large classes changes the tree now, so it comes after that plan.
- The name of the token `TempoTapMinWidth`, and the commit of the mockup: the owner did not answer yet.

## Status

Phase 1 is done on 2026-12-31. All tests passed, and none was skipped. No full suite ran.

| Step | Commit | Tests passed |
|---|---|---|
| 1.1 | `83775eda7` | Studio 361, Core 3, Foundation 1, Hap 2, UI 2 |
| 1.2 | `0fefc1c95` | Studio 308, Core 1 |
| 1.3 | `ce3a95737` | Studio 121, Core 3, Foundation 1, Hap 2 |
| 1.4 | `ba2dc55c9` | Studio 431, Core 1 |

`PanelSide` has 215 lines now, 258 before. The estimate was 200.

Deviations:

- `docs/DEVELOPMENT.md` did not change, because another session worked in it. Phase 3 corrects it for all the steps. Lines 801 and 1143 name
  `PreviewViewSettings`.
- Step 1.4 removed the test `FrameGuidesTests.Channel_Changed_DrawsNothingAgain`: the guides do not get the channel since step 1.2, so it could not fail.
- Step 1.4 also changed one space in `PanelPreview.axaml.cs`, a file that the step does not name.
- The channel test of a panel out of the window now expects the new receiver at once, as "The cases" says.
- No test presses a key on a panel with no `Context`: the main window always gives one.

Phase 2 is done on 2027-01-01. All tests passed, and none was skipped. No full suite ran.

| Step | Commit | Tests passed |
|---|---|---|
| 2.1 | `439218768` | Studio 299, Core 1 |
| 2.2 | `392c94471` | Studio 281, Core 1 |
| 2.3 | `de58cd03e` | Studio 332, Core 3, Foundation 1, Hap 2 |

`ToolbarPreview.axaml` has 166 lines now, 233 before phase 2. The estimate was 170. `PreviewKeyInput.cs` has 134, 144 before.

The place and the size of the five parts of the guides and of the popup content are the same before and after step 2.3.

Deviations:

- Step 2.1 also changed `PreviewKeyInputTests`: the key F with no image now changes the mode. No setter went, because none was without a use.
- Step 2.3 also corrected a measure of the tests, in `DrawnGaps.PartOf`. `GapRuleTests` opens each public view alone, so it measured the guides of the popup for
  the first time, and it refused two gaps. The view was right. The cause: the measure took the box of the list entry, then cut it with the clips of the content inside
  that entry, so it saw 3 pixels too many above and below the content. It now cuts the box only with the clips around the entry. A new test in `DrawnGapsTests`
  fails without this line. `AllowedInViews` has no new entry.
- `docs/DEVELOPMENT.md` did not change. Phase 3 corrects it. Line 554 does not name `PanelPreviewGuides`.
- Step 2.3 broke `PseudoLanguageTests.Show_EveryView_HasNoTextThatNobodyTranslates`, because the test did not open the new view. The script did not print that
  test. Commit `9e3622ac9` corrects it, after step 3.2: the test opens the guides with the Grid and the Radial on, and asserts their three captions. `NotOpened` has
  no new entry, and no text was without a translation. Studio 32, Core 1. The commits from `de58cd03e` to `f2dbe12df` fail this test.

Phase 3 is done on 2027-01-01. No test was skipped. No full suite ran.

| Step | Commit | Tests passed | Failed |
|---|---|---|---|
| 3.1 | `29e291d63` | Studio 329, Core 1 | 1, the language test of step 2.3 |
| 3.2 | `f2dbe12df` | Studio 151, Core 3, Foundation 1, Hap 2 | 0 |
| 3.3 | `4ee8b9f06` | Studio 272, UI 260, Core 1 | 0 |
| 3.4 | `bcc31f74c` | Studio 267, Core 3, Foundation 1, Hap 2 | 0 |
| 3.5 | `da42bd9a4` | Studio 564, Core 3, Foundation 1, UI 2, Hap 2 | 1 in the first run, see below |

| Class | Lines before phase 3 | Lines now |
|---|---|---|
| `PanelPreview.axaml.cs` | 249 | 155 |
| `FrameGuides` | 260 | 166 |
| `PreviewKeyInput` | 134 | 131 |
| `PreviewKeyHints` | 27 | 52 |
| `PreviewGuideGeometry` | New | 110 |
| `PreviewFrameLoop` | New | 115 |

Deviations:

- Step 3.1: the name of an output is `"Preview.ShowOutput" + output`, because `TextInCodeTests` reads the `$` form as a text for a person. `LabelOf` makes the words
  from the name with `LabelText.Of`, for each name with no label of its own. One test has a new name, and one test is new.
- Step 3.2: `LightPixels` is public in `PreviewGuideGeometry`, because the pen of the control needs it. `FrameGuides` has 166 lines, the estimate was 130.
- Step 3.3: two new tests: the hints follow the keys only in the window, on two rounds, and a window with no context has no hints.
- Step 3.4: the loop has a `Zoom` property, and its constructor gets the panel and the host. Two new tests: the count of the attached panels on two rounds, and one tick
  on each frame after a stop and a start. No test covers the check of the loop after the `await` of `Tick`. That check did not change.
- Step 3.5: in the first run, `SpoutTextureCopyTests.Copy_AChannel_WritesItsBytesAsGray(Red, 29)` failed: "Expected: 4279505940, Actual: 4278190080" (black).
  The step changed only its namespace and its usings. The class then passed 6 of 6 runs, and one more on the parent of the commit with the edits. The cause is not known.
- Step 3.5: `PanelPreviewGuides.axaml` has the prefix `previewGuides`, because `XmlnsPrefixTests` allows one namespace for each prefix.
- `docs/DEVELOPMENT.md` is correct now for all the steps. It also says that two panels share a receiver only on the same source and the same channel, and that Escape
  closes the View popup. `docs/parts.md` did not need a change.
- Other sessions committed on this branch between the steps. Steps 3.4 and 3.5 were built and tested in scratch copies. These two can go:
  `D:\scratch\CMiX\01a2cec9-d30b-7754-8df9-7e1b740f2508` and `D:\scratch\CMiX\01a2cece-5ad6-7ad3-93b8-ee959303edcb`.

The end of the plan, on 2027-01-01, on a clean copy of `da42bd9a4`:

- CMiX.UI: 3512 passed, 0 failed. Studio: 6076 passed, 1 failed, 32 skipped.
- The failed test is `PanelNetworkTests.Bindings_InEachCase_LogNoError`. Its class then passed alone, 107 of 107. The task `k8f8` has the same fault in
  `ToolbarNetworkTests`: the cause is not known.
- The black pixel of `SpoutTextureCopyTests` has a probable cause in its test sender: the task `g5jr`.
- `build/structure-signs.ps1`: no sign of the Preview.
