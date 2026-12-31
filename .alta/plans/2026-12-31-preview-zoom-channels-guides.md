---
title: Zoom, channels and guides in the Preview
status: done
created: 2026-12-31
summary: The Preview gets zoom, pan, fit, a checkerboard, one channel at a time, eight composition guides and Blender keys. The render, the project and the sync do not change.
---

# Zoom, channels and guides in the Preview

## Purpose

The operator at Dataland builds a realtime composition and looks at it in the Preview, before and during a show. Today the image always fits the panel,
so a detail, an edge or the transparency cannot be checked. After this plan the operator zooms into the image, sees where it is transparent,
looks at one channel, and puts composition guides over it. Nothing of this reaches the wall.

Mockup, approved step by step by the owner: `docs/ui-kit/mockups/preview-view.html`.

## What the owner decided

- Blender comes first for the keys. F is Fit, not Home.
- 1 to 9 show the outputs and 0 shows the Preview. The mockup has four outputs. CMiX has nine, so the keys go to 9.
- The checkerboard is always there. There is no choice of a black background.
- Eight guides. One eye shows or hides them all.
- No gain, no gamma, no metrics, no handles on objects. No full screen: Ctrl+Space exists.
- All the buttons of the bar stay in a narrow panel. The owner looks at it again after some use.
- Zoom, checkerboard, channels and keys come first. The guides come after.

## What the owner sees

| Action | Result |
|---|---|
| Wheel, or Ctrl and middle drag | Zooms at the pointer |
| Middle drag | Moves the image |
| The Fit button, or F | The whole image, and it stays fit when the panel changes its size |
| The zoom button | A menu: Fit, Fill, 25%, 50%, 100%, 200%, 400%, with their keys |
| The View button, or Z | A popup: the channels, the guides |

100% is one pixel of the image on one pixel of the screen, also when Windows scales the screen to 150% or 175%.

### The keys

They work while the Preview is the active panel. Each one is on the Keymap page of the Preferences, but the letters inside the View popup.

| Name | Default | Origin |
|---|---|---|
| `Preview.Fit` | F | Blender, Movie Clip editor. In the CMiX tree, F reveals the selected entry |
| `Preview.Fill` | Shift+F | CMiX, a variant of F |
| `Preview.ZoomIn`, `Preview.ZoomOut` | + and - | Blender, on the numpad. The key of the numpad works too. On an American keyboard it is the key `=`, with no Shift |
| `Preview.Zoom100`, `Preview.Zoom50`, `Preview.Zoom25` | NumPad1, NumPad2, NumPad4 | Blender |
| `Preview.Zoom200`, `Preview.Zoom400` | Ctrl+NumPad2, Ctrl+NumPad4 | Blender |
| `Preview.ShowPreview` | 0 | The owner |
| `Preview.ShowOutput1` to `Preview.ShowOutput9` | 1 to 9 | The owner |
| `Preview.OpenView` | Z | The Z menu of the 3D view of Blender |
| `Preview.ShowGuides` | Shift+Alt+Z | Blender, the key of the overlays |

With the View popup open: R, G, B or A shows that channel and closes the popup. The letter of the channel that shows gives All.

## The research gate

| # | Question | Answer | Proof |
|---|---|---|---|
| 1 | A choice | Yes, done | The keys and the zoom come from Blender. See "Sources" |
| 2 | A library or a platform | No | The clip, the keys, the shader and its cost are proved by probes. See "Proofs" |
| 3 | Published knowledge | No | The guides are lines at fixed parts of the image. The owner approved them on the mockup |
| 4 | The owner | Yes, done | The owner asked for the search. It is done in this session |

### Sources

- [The default keymap of Blender](https://github.com/blender/blender/blob/main/scripts/presets/keyconfig/keymap_data/blender_default.py): the keys above, read in the file.
- [The Image Editor of Blender](https://docs.blender.org/manual/en/4.2/editors/image/navigating.html): what the zoom entries do.
- [The rules of the Material system icons](https://m1.material.io/style/icons.html): the five guide icons that Material does not have.

## Proofs

Probes of 2026-12-31. The GPU probe ran alone, on an RTX 4070 Ti, with no engine.

| Claim | Proof |
|---|---|
| A channel costs little | 1920 x 1080: the copy of today 0.012 ms, a channel 0.025 ms. 3840 x 2160: 0.042 ms and 0.083 ms. With All, the code of today runs and the cost does not change |
| The gray values are exact | A pixel with R 20, G 100, B 200, A 128 gives 14, 64, C8, 80 in hex, for a sender in format 28 and in format 29 |
| The Studio needs no new package | `d3dcompiler_47.dll` of Windows compiles the shader in 4 ms |
| A change of channel makes a new device | 18 to 23 ms, and 6 to 10 ms to free it, on the UI thread, one time per change. The first device of the program takes 109 ms. A change of the output does the same today |
| The panel cuts the zoomed image | A visual of 300 in a host of 100 with `ClipToBounds`: nothing outside. Without it, the image covers the window. `imageHost` does not have it today |
| A sibling after the host draws over the image | The same probe. So the guides and the message are over the image |
| The keys reach the window | With the Preview active, no control has the focus, and each key of the table comes to a handler of `MainWindow` with `Handled` false |
| F does not collide with the tree | With the tree active, `Tree.Reveal` takes F. With the Preview active, its command cannot run |
| An open popup leaves the letters to the window | R, A and Z reach the window with the popup of the tree filter open. G still runs `Tree.Grab` there. It cannot in the Preview: the tree is not active |

Not proved, because the engine does not run:

- The alpha of the engine. Avalonia reads the color as already multiplied by the alpha. If the engine sends it not multiplied, a soft edge is too bright over the checkerboard. The owner checks it at the end.
- The size of the sent image. `docs/DEVELOPMENT.md` says "scaled down to the preview size". The patch shows no resize. Step 1.2 compares the size in the sender with the size of the output, and corrects the sentence.

## Parts check

| Piece | Nearest part | Answer |
|---|---|---|
| The tools in the bar | `ToolbarNetwork` | New `ToolbarPreview`, the same kind. The bar of today moves into it with no change |
| The Fit button | `ToggleButtonIconBoxed` | Use it. It is on while the image is fit |
| The zoom menu | `MenuFlyout` with `MenuItem` | Use it: an entry shows its shortcut |
| The View popup | `ToggleButtonPopup`, as the filter of the tree | Use it, with `PopupTip.Shows`, `PopupClose.ClosesOnClick="False"` and `PopupClose.ClosesOnPointerAway="False"` |
| The channels | `ListBoxCaptioned` | Use it |
| A guide in the popup | `ListBoxItem` (the look `Entry`) with `ContentIconName` | Use them, in a `ListBox` that selects several |
| The eye of the guides | `ToggleButtonVisibility` | Use it. On is hidden, as everywhere |
| The checkerboard | `CheckerboardBrush` | Use it |
| The lines of the guides | `EditorGraphBase` | New `FrameGuides`. A graph has axes and values, and the guides have none |
| The saved choice of the guides | `TreeViewSettings` | New `PreviewViewSettings`, the same family, in the `PanelSettings` of the area |
| The keys | `ShortcutMap`, `PanelFocusCycle` | Extend them: one more scope, and the active panel can be read |
| The middle drag | `AreaEdgeDrag` with `IModeTemporary` | New `PreviewPan`, by the same rules. No drag of CMiX moves a view today |

## Names

| Name | Where | What it is |
|---|---|---|
| `PreviewZoom`, `PreviewZoomMode` (Fit, Fill, Free) | `Preview` | The scale and the center. Pure numbers, no Avalonia control |
| `PreviewViewSettings` | `Preview` | What one Preview panel shows: its `PreviewZoom`, its channel, its guides |
| `PreviewChannel` (All, Red, Green, Blue, Alpha) | `Preview` | The word of `MaskChannel`, `InvertChannel` and `PulseChannel` |
| `ChannelPass` | `Preview` | The shader that writes one channel as gray |
| `PreviewGuide`, `PreviewGuideLines` | `Preview` | The eight guides, and the lines of each one |
| `ToolbarPreview`, `FrameGuides`, `PreviewPan`, `PreviewKeyInput`, `PreviewKeyHints` | `Views/Preview` | The views and their input. The nearest names: `ToolbarNetwork`, `TreeKeyInput`, `TreeKeyHints` |
| `PreviewReceivers.ChannelReceiverOf` | | Added. `ReceiverOf` stays and gives All, so its 14 uses do not change |
| `SpoutTextureCopy.CreateForChannel` | | Added. `Create` stays |
| `PanelFocusCycle.Active` | | Added, read only |
| `Icons.Register(string key, string path)` | CMiX.UI | Added, for the five icons with a path |

No name of a patch, a preset or the wire changes. One new word in the code: guide. Zoom is a word of CMiX already (`ZoomModifier`). See question 2.

## The rules of the zoom

`PreviewZoom` keeps the mode, the scale (pixels of the screen per pixel of the image) and the center: the point of the image in the middle of the panel, from 0 to 1.

| # | Case | Result |
|---|---|---|
| 1 | Fit, and the panel or the image changes its size | The whole image, centered |
| 2 | Fill, and the panel changes its size | The panel is full, the image centered |
| 3 | Zoom at a point | The point of the image under the pointer stays there. The mode becomes Free |
| 4 | Free, and the panel changes its size | The scale and the center stay |
| 5 | Free, and another output has another size | The scale and the center stay, as a part of the image |
| 6 | Pan far away | The center stops at the edge of the image, so the image never leaves the panel |
| 7 | Zoom far in or out | Stops at 1600%, and at 5% or the scale of Fit when that is smaller |
| 8 | 100% on a screen at 175% | One pixel of the image is one pixel of the screen. At every zoom the four sides of `ImageRect` are on whole pixels of the screen, so no line shows between the image and the checkerboard |
| 9 | No image, or a panel with no size | No scale, no checkerboard, no guides. The keys and the wheel change nothing. When the image comes, the mode of before is used |
| 10 | The sender stops, then comes back | The same view as before |

The zoom and the channel are not saved: the Studio starts with Fit and All. The guides are saved with the area. No undo step, as in Blender.

## Phase 1. Zoom, pan, checkerboard, keys

### Step 1.1. The numbers of the zoom. Complexity 3
Files: `Preview/PreviewZoom.cs`, `Preview/PreviewZoomMode.cs`, `Preview/PreviewZoomTests.cs` (all new).

```csharp
public sealed class PreviewZoom : ObservableObject
{
    public void Fit();
    public void Fill();
    public void SetScale(double scale);                     // around the middle of the panel
    public void ZoomAt(Point point, double factor);
    public void PanBy(Vector distance);
    public void Update(Size panel, PixelSize image, double renderScaling);
    public Rect ImageRect { get; }                          // in the panel, empty with no image
    public double Scale { get; }                            // 1 is 100%
    public PreviewZoomMode Mode { get; }
}
```

Tests: one per row of the table above, and row 9 twice in a row.
Commit: `Adds the zoom of the preview`

### Step 1.2. The panel shows the zoom and the checkerboard. Complexity 3
Files: `Preview/PreviewViewSettings.cs` (new, holds only the zoom now), `PanelPreview.axaml`, `PanelPreview.axaml.cs`, `PanelSide.axaml`, `PanelSide.axaml.cs`, `PanelPreviewTests.cs`, `docs/DEVELOPMENT.md`.

```csharp
// Before
var scale = Math.Min(bounds.Width / source.ImageWidth, bounds.Height / source.ImageHeight);
visual.Size = size;
visual.Offset = new Vector3D((bounds.Width - size.X) / 2, (bounds.Height - size.Y) / 2, 0);
// After
zoom.Update(imageHost.Bounds.Size, new PixelSize(source.ImageWidth, source.ImageHeight), top.RenderScaling);
visual.Size = zoom.ImageRect.Size;
visual.Offset = zoom.ImageRect.Position;
```

```xml
<!-- Before -->
<Panel x:Name="imageHost" />
<!-- After -->
<Canvas ClipToBounds="True"><Border x:Name="checkerboard" Background="{DynamicResource CheckerboardBrush}" /></Canvas>
<Panel x:Name="imageHost" ClipToBounds="True" />
```

`PanelSide` owns one `PreviewViewSettings` and gives it to the panel, as it does with `TreeViewSettings`. The border moves only when `ImageRect` changes, not on each frame.
Tests: the border has the place of the image, and no border shows with no image.
The owner checks: a composition with a soft transparent edge over the checkerboard. The edge must not be too bright. The owner does this check at the end of the plan. With a bright edge, a new step decides if the engine or the Studio multiplies.
The owner also checks the size of the sent image at the end. The step writes in `docs/DEVELOPMENT.md` only what the patch shows: no node there makes the image smaller.
Commit: `Shows a checkerboard behind the preview`

### Step 1.3. The wheel and the middle drag. Complexity 3
Files: `Views/Preview/PreviewPan.cs` (new), `PanelPreview.axaml.cs`, `PreviewPanTests.cs` (new).

One step of the wheel is 1.15. The drag captures the pointer. The release of the middle button, a lost capture and the removal of the panel each end it. A right press or Escape puts the view back. The hand cursor shows during the drag.
Tests with the headless mouse: the point under the pointer stays, the drag moves by its distance, each way to end works twice, and a drag ends when the panel leaves the window.
Commit: `Adds the wheel zoom and the middle drag to the preview`

### Step 1.4. The bar of the Preview gets its own view. Complexity 3
Files: `Views/Preview/ToolbarPreview.axaml(.cs)` (new), `PanelSide.axaml`, `PanelSide.axaml.cs`.

The look does not change. The bindings change: today they find `PanelSide` by its name, and the click handler is in `PanelSide`. The new view gets the `PanelSide` as its DataContext, with compiled bindings, and calls a method of it.

```xml
<!-- Before -->
<RadioButton x:Name="previewToggle" Click="OnPreviewToggleClick" IsChecked="{Binding ShowsPreview, ElementName=panelSide, Mode=TwoWay}" ... />
<!-- After, in ToolbarPreview with x:DataType="Areas:PanelSide" -->
<RadioButton x:Name="previewToggle" Click="OnPreviewToggleClick" IsChecked="{Binding ShowsPreview, Mode=TwoWay}" ... />
```

```csharp
// After, in ToolbarPreview. PanelSide.ShowPreview sets Source to null, as the handler of today does.
private void OnPreviewToggleClick(object? sender, RoutedEventArgs e) => (DataContext as PanelSide)?.ShowPreview();
```

The names `previewToggle`, `outputNumbers`, `headerContent` and `pinToggle` stay. Three test files find these names in the visual tree and must pass unchanged: `PanelSideTests`, `PanelPreviewTests`, `ItemNameViewTests`.
Commit: `Moves the bar of the preview into ToolbarPreview`

### Step 1.5. The Fit button and the zoom menu. Complexity 3
Files: `ToolbarPreview.axaml(.cs)`, `StudioIcons.cs`, the two files of texts, `ToolbarPreviewTests.cs` (new).

The buttons are at the right end, after the pin. The zoom button shows the percent.
The default panel is 442 wide and the bar has 144 left for the name and the pin. The three new buttons need 124. The owner keeps all the buttons at every width, so there the name is cut to almost nothing. The owner decides again after some use.
Tests: Fit is on only in the mode Fit, each entry gives its scale, and at 442 the pin and the three buttons are whole and inside the bar.
Commit: `Adds the fit button and the zoom menu to the preview`

### Step 1.6. The names of the keys and the Keymap page. Complexity 3
Files: `ShortcutCommands.cs`, `ShortcutMap.cs`, `ShortcutKeyboard.cs`, the two files of texts, `ShortcutMapTests.cs`, `ShortcutKeyboardTests.cs`.

```csharp
// Before: Places = [ Project Tree, Curve Editor ]
// After
new ShortcutPlace("Preview", [ColumnOf(scopes, "Preview", ShortcutMap.PreviewScope), everywhere]),
```

`Tree.Focus` and `Tree.ClearSearch` also run while another panel is active. The conflict check does not know it, so the page would show no conflict with a key of the Preview. This also corrects the check for the Curve Editor.

```csharp
// Before
return scope == otherScope || IsGlobalScope(scope) || IsGlobalScope(otherScope) || AreTreeAndList(scope, otherScope);
// After: true for a global scope, Tree.Focus and Tree.ClearSearch
return scope == otherScope || RunsEverywhere(name) || RunsEverywhere(other) || AreTreeAndList(scope, otherScope);
```

Only the names that work after step 1.7. `Preview.OpenView` and `Preview.ShowGuides` come with steps 2.3 and 3.3.
Tests: `Tree.Focus` on F conflicts with `Preview.Fit`, no default conflicts, and a save then a load gives each default back. The load of a file with no Preview name gives the defaults.
Commit: `Adds the shortcuts of the preview to the keymap`

### Step 1.7. The keys work in the Preview. Complexity 3
Files: `Views/Preview/PreviewKeyInput.cs`, `PreviewKeyHints.cs` (new), `PanelFocusCycle.cs`, `MainWindow.axaml.cs`, `PreviewKeyInputTests.cs` (new), `docs/DEVELOPMENT.md`.

One handler on the window, after the key bindings: when `PanelFocus.Active` shows the Preview, no text box has the focus and no popup is open, it runs the action of the gesture and handles the key. `ShowOutput` writes only a used output, as the click does.
`PanelFocusCycle` has 361 lines of 375. The property adds 2.
Tests: each key with the pointer over the Preview, the same keys with the pointer over the tree, an output that is not used, a text box in edit, and two Preview panels: only the active one changes.
Commit: `Runs the keys of the preview in the active panel`

**The owner checks phase 1:** the wheel on a detail, then F. A hard edge at 800%: smooth, or square pixels. The middle drag. 100% on a sharp text. 1, 2, 0. The Keymap page with the area Preview.

## Phase 2. Channels

### Step 2.1. The copy writes one channel. Complexity 4
Files: `Preview/PreviewChannel.cs`, `Preview/ChannelPass.cs` (new), `SpoutTextureCopy.cs`, `SpoutTextureCopyTests.cs`.

```csharp
// Before
context.CopyResource(preview, source);
// After
if (channelPass is null)
    context.CopyResource(preview, source);
else
    channelPass.Draw(source, preview);
```

The pass copies the source into a texture in format 28, then draws one triangle. The copy first keeps the bytes of a sender in sRGB. The alpha of the result is 1, so the checkerboard does not show through.
`ReleaseTextures` frees the views of the pass, and `Dispose` frees the pass before the device. A shader that does not compile throws: `Tick` shows Failed, writes one line to the Log and tries again after 1 s.
Tests on the GPU: the four channels of one pixel in format 28 and 29, a new size of the sender, Close then a copy, a busy mutex, and a triangle that covers all four corners.
Two tests of the free: 50 times create, copy and dispose leave no reference to the device. A shader that does not compile, two times, gives Failed both times, one Log line and no device.
Commit: `Adds the copy of one channel to the preview`

### Step 2.2. A panel asks for a channel. Complexity 3
Files: `PreviewReceivers.cs`, `PreviewReceiver.cs`, `PreviewViewSettings.cs`, `PanelSide.axaml.cs`, `PreviewReceiversTests.cs`, `PanelSideTests.cs`.

```csharp
// Before
ShownPreviewReceiver = Context.PreviewReceivers.ReceiverOf(shownPreviewSource.SenderName);
// After
ShownPreviewReceiver = Context.PreviewReceivers.ChannelReceiverOf(shownPreviewSource.SenderName, previewViewSettings.Channel);
```

A receiver is known by its sender and its channel. Two panels on one sender and one channel share it, as today. When the last panel leaves a receiver, it frees its GPU objects, as today. All panels keep their own channel.
`PreviewReceiver` has 303 lines of 325.
Tests: two panels with two channels, the zoom stays after a change of the channel, and the receiver of the old channel has no panel.
Commit: `Gives each preview panel its own channel`

### Step 2.3. The View popup with the channels. Complexity 3
Files: `ToolbarPreview.axaml(.cs)`, `PreviewKeyInput.cs`, `ShortcutCommands.cs`, `ShortcutMap.cs`, `StudioIcons.cs`, the two files of texts, two test files.

Z opens the popup of the active panel. The letters work only in that popup.
Z opens it while the pointer is over the image, far from the button. A popup closes when the pointer moves 64 away from it, so this one switches that rule off. A click outside, Escape and a letter close it.

```xml
<ui:ToggleButtonPopup ui:PopupTip.Shows="True" ui:PopupClose.ClosesOnClick="False" ui:PopupClose.ClosesOnPointerAway="False" ...>
```

Tests: Z, a move of the pointer over the image, then A. Z then A two times, Z then Escape, a letter with the popup closed does nothing, and the popup of another panel is not touched.
Commit: `Adds the channels to the preview`

**The owner checks phase 2:** Z then A on a composition with transparency. Two Preview panels, one with Alpha and one with All. The short change of the image when the channel changes, and the frame time of the engine when Z then A is pressed several times.

## Phase 3. Guides

### Step 3.1. The lines of the guides. Complexity 3
Files: `Preview/PreviewGuide.cs`, `Preview/PreviewGuideLines.cs`, `PreviewGuideLinesTests.cs` (all new).

Center, Thirds, Golden Ratio (0.382 and 0.618), Inner Squares, Diagonals, Dynamic Symmetry, Grid (8, 16 or 32 cells, a gap of none, small or large), Radial (4, 5, 6, 8 or 12 parts). The formulas are in the script of the mockup.
Tests: the points of each guide for 1920 x 1080, 1080 x 1920 and a square. Inner Squares of a square image draws no line on the edge.
Commit: `Adds the lines of the composition guides`

### Step 3.2. The guides over the image. Complexity 3
Files: `Views/Preview/FrameGuides.cs` (new), `PanelPreview.axaml(.cs)`, `PreviewViewSettings.cs`, `FrameGuidesTests.cs` (new).

A white line on a wider dark line, so it shows on every image. The width stays the same at every zoom. The control draws again only when a guide, an option or the place of the image changes. It takes no pointer input.
Tests: a pixel on a line and a pixel beside it, and no draw while nothing changes.
Commit: `Draws the guides over the preview`

### Step 3.3. The guides in the View popup. Complexity 3
Files: `ToolbarPreview.axaml(.cs)`, `Icons.cs`, `StudioIcons.cs`, `PreviewKeyInput.cs`, `ShortcutCommands.cs`, `ShortcutMap.cs`, the two files of texts, one test file.

Two columns with an icon and a name. The options of Grid and of Radial show only while that guide is on. The eye is at the right of the title Guides. A pick while the guides are hidden shows them again.
At the start no guide is on.
Commit: `Adds the guides to the view popup of the preview`

### Step 3.4. The area keeps its guides. Complexity 3
Files: `PreviewViewSettings.cs`, `TreeViewSettings.cs`, `PanelSide.axaml.cs`, `docs/DEVELOPMENT.md`, two test files.

An area has one `PanelSettings` text, and it stays when the user changes Tree to Preview. Each side must keep the keys of the other side.

```csharp
// Before
private void OnTreeViewSettingChanged(object? sender, PropertyChangedEventArgs e) => PanelSettings = treeViewSettings.Write();
// After: replaces only its own keys in the text
private void OnTreeViewSettingChanged(object? sender, PropertyChangedEventArgs e) => PanelSettings = treeViewSettings.WriteInto(PanelSettings);
```

`ReadTreeViewSettings` compares the settings, not the text, so a toggle keeps its object. A text of an older version gives no guide.
The text of the Preview holds only the guides, never the zoom or the channel. `WriteInto` starts from an empty object when the text is not a JSON object. `Write` stays, because two test files call it.
Tests:
- The toggle of the tree, then a guide, then the toggle again: both stay, and the toggle keeps its object.
- The text of a panel with a zoom and a channel holds no zoom and no channel.
- `WriteInto` of null, `[]`, `3` and `{` gives a text with its own keys only. The read gives the defaults of both.
- The key names of the two classes do not intersect.
- A split of the area copies two guides and one option of Grid.
Commit: `Saves the guides of the preview with its area`

**The owner checks phase 3:** Golden Ratio with a zoom. Grid with a large gap. The eye, then Thirds. A restart of the Studio.

## End of the plan

The changed files are in CMiX.UI and in the Studio: run the suites UI and Studio one time. Then `build/structure-signs.ps1`.

## The texts

| English | Chinese | Turkish |
|---|---|---|
| Fit | 适应 | Sığdır |
| Fill | 填满 | Doldur |
| Zoom | 缩放 | Yakınlaştırma |
| View | 视图 | Görünüm |
| Channels | 通道 | Kanallar |
| All, Red, Green, Blue, Alpha | 全部, 红, 绿, 蓝, 透明度 | Tümü, Kırmızı, Yeşil, Mavi, Alfa |
| Guides | 参考线 | Kılavuzlar |
| Center, Thirds, Golden Ratio | 中心, 三分法, 黄金比例 | Merkez, Üçte Bir, Altın Oran |
| Inner Squares, Diagonals | 内方形, 对角线 | İç Kareler, Köşegenler |
| Dynamic Symmetry, Grid, Radial | 动态对称, 网格, 放射 | Dinamik Simetri, Izgara, Işınsal |

A word that a file of texts already has keeps its translation of today. The names of the keys and the options are translated in their step.

## The review gate

| # | Question | Answer | Proof |
|---|---|---|---|
| 1 | Presets | No | No model, no default and no preset file changes |
| 2 | Sync | No | The view state is in the settings of the Studio, not in the project |
| 3 | VL patches | No | No patch and no name of a patch changes. A bright edge can change this answer: then a new step gets its own review gate |
| 4 | The engine in a show | No | All the code runs in the Studio. The engine sends the same image. The Studio and the engine share one GPU: the channel adds 0.013 ms at 1920 x 1080 |
| 5 | A new shared part | Yes | The settings of an area get a second user (step 3.4), and the keymap gets a new scope (step 1.6) |

Review: one, on Fable, on question 5. Verdict: go with changes.

| Finding | Answer |
|---|---|
| A. The View popup closes at the first move of the pointer after Z | Done, step 2.3 |
| B. The saved text could hold the zoom and the channel, and a damaged text throws | Done, step 3.4 |
| C. No test for the free of the GPU objects of a channel | Done, step 2.1 |
| D1. The Keymap page shows no conflict with `Tree.Focus` and `Tree.ClearSearch` | Done, step 1.6 |
| D2. It shows no conflict between the two plus keys | Refused: only a user who gives the two plus keys to two commands meets it |
| Step 1.4 cannot move the bar with no change of its bindings | Done, step 1.4 |
| Step 3.4 breaks two test files when `Write` goes away | Done: `Write` stays |
| Not measured: a line between the image and the checkerboard at 150% | Done: whole pixels, row 8 of the zoom |

## Not now

- Move, rotate and scale an object in the Preview. G, R and S stay free for it.
- Zoom to a box (Shift+B in Blender).
- A key for a single guide.

## Answers of the owner, 2026-12-31

1. The zoom and the channel are not saved, only the guides.
2. The word guide is used in the code.
3. Go for the three phases, one after the other, with no stop between them. The owner looks at the result at the end. A session stops only for a problem.

## Status

| Phase | Status | Commits and tests |
|---|---|---|
| 1. Zoom, pan, checkerboard, keys | Done on 2026-12-31. The owner looks at it at the end of the plan | See "Phase 1, done". The last step: 497 tests passed, 0 failed, 0 skipped |
| 2. Channels | Done on 2026-12-31. The owner looks at it at the end of the plan | See "Phase 2, done". The last step: 407 tests passed, 1 failed, 0 skipped. The test fix after it corrects that failure |
| 3. Guides | Done on 2026-12-31. The owner looks at it at the end of the plan | See "Phase 3, done". The last step: 400 tests passed, 0 failed, 0 skipped |

### Phase 1, done

| Step | Commit | Tests passed, none failed, none skipped |
|---|---|---|
| 1.1 | `540d3640a` | 78 |
| 1.2 | `003673880` | 152 |
| Test fix | `87116a312` | With 1.3 |
| 1.3 | `1a003fa6a` | 133, and `PressRuleTests` 2 |
| 1.4 | `602c8e21f` | 240 |
| 1.5 | `4f52adbdd` | 298 |
| 1.6 | `8ca2bbc23` | 368, and 1 failed because of step 1.5 |
| Test fix | `54bb403cc` | 20: corrects that failure |
| 1.7 | `0eab0f3d3` | 497 |

Deviations, all with the behaviour of the plan:

- 1.3: `PreviewZoom.KeepView` is new. Escape and the right press need the exact view of the press.
- 1.3: a test of step 1.2 failed, because its loop blocked the UI thread and the timer of Avalonia did not run. The view is right. `AnimationFrames.RunUntil` now runs the loop in the tests.
- 1.5: the zoom button uses `TempoTapMinWidth`, the only token of 64. Its name speaks of the tempo. A neutral name is a question for the owner.
- 1.5: the chevron points left when the menu is closed, as in the combo boxes of CMiX. In the mockup it points down.
- 1.6: the defaults moved from `ShortcutMap` into `ShortcutDefaults`, because of the limit of 300 lines. The five keys of the numpad show in the list of the Keymap page only: the drawn keyboard has no numpad.
- 1.7: the zoom menu shows its shortcuts from this step on. The footer shows the keys fit, fill, zoom, preview and output 1. The keys do nothing during a drag.

For phase 2:

- `PreviewKeyInput.Run` stops while a popup is open. The letters of step 2.3 need their own path before that check. A new key is one line in its table `actions`.
- The View button goes last in the right `StackPanel` of `ToolbarPreview`, after `zoomButton`. The width test expects `zoomButton` at the right edge, so step 2.3 changes it. A `RadioButton` there joins the group of `fitToggle`.
- A default of a key goes into `ShortcutDefaults`, its label into `ShortcutCommands`, its name into the list of `ShortcutMapTests`.
- `build/select-tier1-tests.ps1` does not print `TextBindingTests` for a view. Name it in the brief of each step that changes one, with `PressReleaseTests` for a new popup.

### Phase 2, done

| Step | Commit | Tests passed, none skipped |
|---|---|---|
| 2.1 | `aa839cf7c` | 110, with the GPU tests |
| 2.2 | `29361cb95` | 251, with the GPU tests |
| 2.3 | `324a3ad73` | 407, and 1 failed because of step 2.1 |
| Test fix | `c27765566` | 44: corrects that failure |

Deviations, all with the behaviour of the plan:

- 2.1: the call is `channelPass.Draw(source)`. `Open` makes the views of the target before the copy takes the mutex, so a failure there never holds the mutex.
- 2.1: `PreviewReceiver` has a second constructor, internal, that takes the function which makes the copy. The test of a bad shader needs it, and step 2.2 uses it. The file has 310 lines of 325.
- 2.1: `TextInCodeTests` read the shader as a text for a person. The test now ignores a constant whose name ends with `Shader`.
- 2.3: the popup has the standard least width of 200. The mockup has 304, which needs a new token: a question for the owner.
- 2.3: the label of the row is right aligned in 40% of the row, as in each captioned row. The mockup has a column of 80.
- 2.3: the tooltips show "Red" and "View" with no key, as the Fit button does. The mockup shows "Red (R)" and "View (Z)".
- 2.3: Z gives the popup no focus, so `PreviewKeyInput` closes it on Escape. Z with the popup open does nothing.
- 2.3: Red, Green and Blue keep the Chinese words that the file had: 红色, 绿色, 蓝色.

Not proved by a test: a panel with a channel really shows that channel. The copy is tested on the GPU and the choice of the receiver is tested, but the headless tests have no GPU for the panel. The owner checks it with Z then A.

For phase 3:

- The content of the View popup is one `ListBoxCaptioned`. Step 3.3 puts it in a stack with the guides.
- `PreviewKeyInput.RunInView` takes each key while the popup is open and ignores a key with a modifier. A line in `actions` works only with the popup closed. For Shift+Alt+Z with the popup open, add it before that check.
- An enum whose names show in the popup goes into `ShownTexts`, else `StaleWordTests` fails. `ToolbarPreview.axaml` is already an exception in `CaptionBindingTests`.
- `PanelSide.OnPreviewViewSettingChanged` reacts only to `Channel`. Step 3.4 adds the guides there and keeps the channel out of the text.
- `TextInCodeTests` is not in the lines of `build/select-tier1-tests.ps1` for each file. Name it in the brief of each step that adds a string.

### Phase 3, done

| Step | Commit | Tests passed, none skipped |
|---|---|---|
| 3.1 | `ade5e0de6` | 105 |
| 3.2 | `4ce74c4a0` | 314, and 1 failed one time: see "A test that fails sometimes" |
| 3.3 | `907547a6e` | 673 |
| Correction | `be195abcd` | 189: the words of Radial Parts, and the Shift click on a guide |
| 3.4 | `71ddf58bc` | 400 |

Deviations, all with the behaviour of the plan:

- 3.1: `PreviewGridGap` and `PreviewGuideLine` are new names. The mockup knows only a landscape image: for a portrait image, Inner Squares and Dynamic Symmetry use the other axis.
- 3.2: `PreviewZoom.Image` is new, read only for the views. The light line is a whole number of pixels of the screen, so it is 2 pixels at 150% and 175%. The frame around the image of the mockup is not in the plan, so it is not drawn.
- 3.3: the popup is 284 wide in English, 246 in Turkish and 200 in Chinese. The mockup has 304. No new token.
- 3.3: Radial keeps the words that the files had: 径向 and Radyal. Radial Parts is 径向份数 and Radyal Parçalar.
- 3.3: the list of the guides takes no focus, so the letters work after a click. A right press or a Shift click on a guide does nothing: Avalonia clears the other guides there.
- 3.3: `Icons._geometries` moved to the list `Allowed` of `StaticStateTests`, because `Icons.Register(string key, string path)` of this plan adds to it. It is the same rule as for the Material icons.
- 3.4: the eye is saved with the guides and their options. The keys in the text start with `Preview`.
- 3.4: `docs/parts.md` has one more line in "Candidates": the JSON object of a text, 2 uses.

A test that fails sometimes: `PreviewPanTests.Cancel_TwoTimes_PutsTheViewOfThePressBack` failed one time in step 3.2, with `PlatformNotSupportedException` in `AnimationFrames.RunLoop`. `FrameGuidesTests.Change_OfAnyValueThatShows_DrawsOneTime` failed one time after step 3.4, at its call of `InkFrame.Capture` (346 passed, 1 failed). The text of that error was not kept, so it can be another cause. Each class passed in 14 more runs. The cause is not known. See the task that this phase proposed.

### The full suites at the end

On a clean copy of `71ddf58bc`, on 2026-12-31:

- `CMiX.UI.Tests`: 3512 passed, 0 failed, 0 skipped.
- `CMiX.Studio.Avalonia.Tests`: 6041 passed, 0 failed, 32 skipped.
