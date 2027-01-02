# Plan 1: Measure the speed of the Studio

## Purpose

An operator at Dataland works in the Studio during a show: they drag a layer in the tree, add a filter, move a slider, open a menu.
Each action must feel immediate, also in a large project, while other things change, and after many hours. This plan finds the actions
that are slow. It fixes nothing: the fixes get a plan of their own, for the findings that the owner chooses.

Scope: the Studio only (CMiX.Studio.Avalonia, CMiX.UI, and CMiX.Core as the Studio uses it). Not the engine, not vvvv, no Redis
server. The sync code that runs on the UI thread of the Studio is in scope.

Status: phase 1 runs. Step 1 is done (`91764df01`), step 2 is done (`5b52c71a4`, `1e17b8e38`, `ae0c7eba4`),
step 3 is done (`45d86deac`, `7391d3e8e`, `9877547bb`, `8f1876967`), step 4 is done (`8fa004b8e`, `f0ff5641e`, `ec517a933`).
Step 4b is done (`9f3072c40`). Step 6 is done. Step 4c is done (`3eb0877e3`,
`fcdcf1452`, `ae621fdb9`). Step 4d is done (`9a7ada4b2`, `9ea0617c6`).
Step 5 is done: phase 1 is complete. The owner decides on the fixes (plan 2) and on phase 2.

## What was tried

Two trials ran on 2026-12-28 on commit `9c67f62dc`, in a scratch copy, in Release, with no window. Another audit ran at the same time,
so the numbers are a first look, not a result. The table has the medians of the second trial, after a warm up.

The fake project: one composition. Each layer has 2 entities (one with a texture), a Blur and a Wave.

| Action | 50 layers | 200 layers | Memory per action, 200 layers |
|---|---|---|---|
| Click an item of the same kind | 29 ms | 28 ms | 8 MB |
| Click an item of another kind | 117 ms | 117 to 128 ms | 26 MB |
| Change one value | 0.1 ms | 0.1 ms | not measured |
| Copy of the project on the UI thread (each autosave, and the sync) | 2 ms | 13 ms | 20 MB |
| Fingerprint of the project (close; the autosave makes it in the background) | 43 ms | 222 to 234 ms | 149 MB |

What it proves:

- **The method works.** In the first trial, the medians of two runs differ by 10 % or less for each action of 1 ms or more, except the
  copy of the project (22 %).
- **It finds a slow action.** A click on another kind of item is over the limit of 100 ms, at every size.
- **It finds growth.** 4 times more layers make the fingerprint about 5 times slower, with 4 times more memory.
- **The first calls of a run are cold.** The same click takes 93 ms at the start of the process and 29 ms later.
- **A slow call among fast calls is often a garbage collection.** So the memory per action matters.

What it does not prove: why a click on another kind costs 120 ms.

With no window, an animation frame does not run, and a timer does not tick at its real times: `Pump` can run one that is due. A measure
in phase 1 stops the timers and calls the step itself: `TreeAutoScroll.ScrollStep` and `BeatAnimations.Tick` are public.

## Decisions on the design

1. **No time limit in a test.** The two tests with a time limit were removed in November (`65d86534c`), because the time depends on
   the computer. A measure writes a table. A test that keeps a gain counts the work, as the test of the inspector does today: one
   click builds at most one view.
2. **Four numbers per action:** the median time, the slowest call, the number of garbage collections, and the memory that it takes.
   100 calls for an action under 10 ms, 30 calls for the others. An action that takes more than 1 second runs 5 times.
3. **Growth before milliseconds.** An action that grows with the project is a finding, also when it is still fast.
4. **The simple option for the tool:** a stopwatch in a test class, with the helpers that exist. BenchmarkDotNet is the known tool
   (https://benchmarkdotnet.org), but it starts its own processes and does not know the UI thread of Avalonia. It is for one small
   function, not for a click.
5. **The profiler comes after the table.** It says where the time goes, only for the slow actions.

## What counts as slow

| Kind of action | Limit | Reason |
|---|---|---|
| One step of a drag, a scroll or an animation | 16 ms | One frame at 60 Hz. |
| A click, a key, a drop, an add, a menu that opens | 100 ms | Below it, an action feels immediate (https://www.nngroup.com/articles/response-times-3-important-limits/). |
| Open or save a project | 1 s, else a sign of progress | The same source. |
| Work that nobody asked for (autosave, the copy for the sync) | 16 ms on the UI thread | It must not stop a drag. |

The limits are for the median, on the large project. The slowest call is in the table. In the mixed load the limit is for the longest
stop, because the operator feels each one. Phase 1 covers only the work of the UI thread, so an action under its limit there can still
be slow in the real window. The trial computer has 24 threads: a slower computer gives higher numbers.

## The fake projects

| | Small | Medium | Large | Very large, only to open and save |
|---|---|---|---|---|
| Compositions | 1 | 2 | 4 | 4 |
| Layers in all | 5 | 50 | 200 | 500 |
| Per layer | 2 entities, 1 texture, 1 camera, 1 light, 3 filters, 2 modulators that drive a value, 1 filter with a changed preset | the same | the same | the same |

One script builds them, always the same. It saves each one as a `.cmix` file in a temp folder, so Open and Save are measured too.

A real project file of the owner tells whether the sizes are right. The measures read a copy, outside the repository.

## The actions

### Drag and drop in the tree: the first group

The tree tests already drive a drag with a mouse (`TreeDragMouse`). The measure uses the same helper.

| Part | Cases |
|---|---|
| What is dragged | A layer, an entity, a filter, 20 selected items |
| The start | The press and the first move, until the drag shows |
| The move | Slowly over the whole visible tree, one measure for each mouse move |
| The edge | The pointer stays at the bottom edge: one measure for each step of the automatic scroll, from the top of the tree to its end |
| The drop | In the same layer, in another layer, in another composition |
| After the drop | Undo, then redo |
| The tree | All entries closed, all entries open |

### Add an object to the tree

| Part | Cases |
|---|---|
| What is added | A layer, an entity, a filter, a modulator |
| Where | At the top, in the middle, at the end |
| The tree | All entries closed, all entries open |
| Many | 50 adds one after the other: does the last one cost more than the first one? |
| Back | Remove the item, undo the removal |

### Open a large project

| Part | Cases |
|---|---|
| The size | 5, 50, 200 and 500 layers |
| The parts of the time | Read the file, build the objects, build the tree, show the window |
| A second project | Open another large project on top, 10 times: does the time or the memory grow? |
| Save | The same sizes |

### The other actions of a show

| Group | Actions |
|---|---|
| Tree | Open all entries, scroll from top to bottom, select one, select 50, search |
| Inspector | Click an item of the same kind, click an item of another kind, open a section |
| Values | Drag a slider for 100 steps, with 0 and with 50 filters that hold a preset. The same with the sync on, on a store in memory |
| Popups | Open the Add menu, type in it, open the preset list, open a context menu |
| Rest | One tick of the beat animations |

### Everything at the same time: the mixed load

The measure plays the frames of about one minute, one after the other, on the large project with 100 modulators. In each frame it does
one step of each action that runs:

| At the same time | |
|---|---|
| Scroll the tree | while layers and filters are added and removed |
| Drag a slider | while another Studio adds and removes, over a store in memory |
| Drag an item in the tree | while another Studio removes items, also the dragged item |
| Open and close panels, menus and sections | while the tree changes |

It gives three answers:

- **The longest stop:** the slowest frame, and the action that made it. The limit is 16 ms.
- **The growth:** the last 10 % of the frames against the first 10 %, in time and in memory.
- **The errors:** an exception, a panel or a drag that still shows a removed item.

An error is a finding at once, not a number for the table.

### Later

Files: a drop of many files, a project with many files, the log with many entries.

## Names

| Name | Change | Reason |
|---|---|---|
| Folder `Performance` in CMiX.Studio.Avalonia.Tests | New, a question for the owner | The common software word. It gets a line in `TestFolders` of `FolderWordsTests`. |
| `MeasureFactAttribute` | New, in `Support` | Skips the measures in a normal test run, as `GpuFactAttribute` skips without a GPU. |
| `MeasuredProject` | New, in `Performance` | Builds the fake projects. Other candidates: `ProjectOfSize`, `LargeProject`. `ProjectFixtures` exists and stays: it saves small projects for the integration tests, and has no size. |
| `ActionMeasure` | New, in `Performance` | Warms up, repeats, gives the four numbers and writes the line. |
| `TreeDragMeasureTests`, `TreeAddMeasureTests`, `ProjectMeasureTests`, `TreeMeasureTests`, `InspectorMeasureTests`, `ValueMeasureTests`, `PopupMeasureTests`, `MixedLoadMeasureTests` | New, in `Performance` | One class per group, so one group can run alone. |
| `TreeDragMouse` | Kept | The measure of the drag uses it. |

## Phase 1: No window

### Step 1. The tool and the fake projects (complexity 3)

`ActionMeasure`, `MeasuredProject` and `MeasureFactAttribute`. The measures run only when the variable `CMIX_MEASURE` is set. A measure
runs on the UI thread through `HeadlessUnitTestSession`, as the `GpuFact` tests do.

Test: the projects have the numbers of the table. The medium project, saved and opened, gives the same fingerprint. With no variable,
the measures are skipped.

### Step 2. Drag and drop, add, open (complexity 4)

`TreeDragMeasureTests`, `TreeAddMeasureTests` and `ProjectMeasureTests`, one commit for each.

### Step 3. The other actions of a show (complexity 3)

`TreeMeasureTests`, `InspectorMeasureTests`, `ValueMeasureTests` and `PopupMeasureTests`, one commit for each. The slider with the sync
on needs a probe first: the Studio must be the peer that writes the snapshot. When the probe fails, the step stops and says so.

### Step 4. The mixed load (complexity 4)

`MixedLoadMeasureTests`. The other Studio is a second peer on the same store in memory.

### Step 4b. Every view of the inspector (complexity 3)

The owner noticed that the inspector is slow sometimes. The step adds three cases that step 3 does not measure, in
`InspectorViewMeasureTests`:

- **The first time:** the first show of each kind of item after the start of the process, with no warm up.
- **Every kind:** each kind of item that the inspector can show, also each filter and each texture source. The later shows.
- **The parts that appear by situation:** an option that shows other settings, a modulator that is assigned to a value, a slot that
  gets a source, an item that shows a list or a note.

### Step 4c. The actions that had no measure (complexity 3)

A check of the Studio found 22 actions with no measure. The owner chose these 12. Three commits, one after the other. Projects: small,
medium and large, unless the line says another size. Each action has a check of its result, so a measure of nothing fails.

**4c-1, the tree**
1. Click the eye of one layer, then its S. Undo each.
2. Hide 100 layers, then Show All. Solo 20, then Clear Solo. Drag over 20 eyes, one time per mouse move.
3. Duplicate a layer, then a composition of 50 layers. Undo each.
4. Add, remove and rename an item with a search text, and with no search text.
5. Group 20 selected layers, undo. Move an item down 10 times, then to the top, with all entries open.

**4c-2, the values**
6. Step 20 presets with Ctrl and the wheel, with 1 and with 50 filters shown.
7. Open the color popup, the first time and later. Drag on the disc: 100 moves, then the release.
8. Drag a point of a curve, a stop of a ramp and a bar of a step pattern: 100 moves each, then the release.
9. Open the texture list of a Displace with 5, 50 and 200 textures, then pick one.

**4c-3, the rest**
10. The other Studio drags a slider that the inspector shows, for a series of frames.
11. Load from the engine, with the store in memory: medium and large. The longest stop of the UI thread counts.
12. Drag the edge between the tree and the inspector: 100 moves, with 50 filters shown. Then maximize an area and restore it.

The rules of steps 2 to 4 hold. The proof is one short pass of each new class.

### Step 4d. The places that open many controls (complexity 3)

The owner asked for these four after step 4c. The rules of steps 2 to 4 hold.

1. Show each other panel in an area, then the first one again.
2. Open the tab Entities and the tab Textures, with 400 entities and 200 textures.
3. Open the font list of a text, then type 3 letters.
4. Open Preferences, and each of its pages. The first time and later.

The result file also gets the 95th percentile of each action, beside the median and the slowest call.

### What the research of 2026-12-29 adds

| Source | What it says | What we do |
|---|---|---|
| https://docs.avaloniaui.net/docs/app-development/performance | Add controls that cannot be virtualized in small groups, with a pause on the priority Background | It confirms the cure of the inspector |
| The same page, and https://docs.avaloniaui.net/troubleshooting/app-performance-issues | Virtualize lists, keep the tree of controls flat, compile the bindings, avoid FindAncestor in templates | Lists: the texture list and the Add menu build every entry. 79 views still have bindings that are not compiled |
| https://web.dev/articles/rail | An answer in 100 ms leaves 50 ms for the work, and a frame of 16 ms leaves 10 ms: the rest is for the drawing and the wait | Phase 1 has no drawing. So the table marks "close to the limit" from 50 ms for a click and from 10 ms for a move |
| https://web.dev/articles/inp | Look at the slow calls too, not only at the middle one | The 95th percentile |
| https://docs.avaloniaui.net/tools/developer-tools/profiler-tool | Count the tests of each style | Done: when a layer shows, Avalonia tests 72 styles of the application on each of 4803 controls, about 344000 tests. Nearly all of them fail. The cost is not known yet: the counter itself takes time. Step 6 tries it with fewer styles |
| https://docs.avaloniaui.net/xpf/configuration/performance | A blurred shadow is expensive to draw | Every text and every icon has a shadow (`EffectTextShadow`), so a layer view has some hundreds. It has no blur, so it can be cheap: not known yet. Phase 2 measures the drawing with and without it |
| https://learn.microsoft.com/dotnet/core/deploying/ready-to-run | Code that is compiled before the start makes the first use faster | Phase 2 tries it: the first click on a layer takes up to 638 ms |

Avalonia 12 draws faster by the numbers of its makers (https://avaloniaui.net/blog/avalonia-12). An upgrade is a decision of its own, not a part of this plan.

### The rules of steps 2 to 4

- One fact runs the sizes in a fixed order, after a full pass of the same actions on the small project. No theory with rows.
- The classes run one after the other, never at the same time. Each class ends in about one minute, without the 500 layers.
- Each action checks that it did its work, for example that the item is in the other layer after the drop. Else a fast number can mean
  that nothing happened. An undo checks what it took back.

### Step 5. The first table (complexity 2)

About 35 minutes for one run, so about 1 hour and 45 minutes. Three runs, in Release, with no other audit and no other test run on the computer. The table goes into a report, with the computer and
the commit. An action whose median differs by more than 15 % between the runs is marked "not sure".

### The result of step 5

2026-12-29, commit `9c9429f50`, Release, three passes, i7-13700KF with 32 GB. No build and no other test ran, and the load before each
part was 1 to 5 % (noted in passes 2 and 3 only). Times are medians in ms. "Not sure" means that the passes differ by more than 15 %.
Medium has 50 layers, 100 entities and 50 textures, large has 200 layers, 400 entities and 200 textures.

| Action | Medium | Large | |
|---|---|---|---|
| Undo the drop of 20 layers | | 1823 | |
| Load from the engine, the whole time | 221 | 1175 | medium not sure |
| Show the panel Tabs in an area | 209 | 956 | medium not sure |
| Undo the group of 20 layers | | 701 | |
| Open a project: replace the objects and the tree | 87 | 588 | 2589 with the very large project |
| Show the tab Textures the first time | 164 | 460 | medium not sure |
| Undo the duplicate of a layer | 347 | 382 | large not sure |
| Click a layer | | 348 | |
| Duplicate a layer | 365 | 309 | |
| Show the panel Inspector in an area | 275 | 277 | not sure |
| Remove a layer | | 276 | |
| Show the panel Tree in an area | 330 | 264 | not sure |
| Group 20 layers | | 249 | |
| Duplicate a composition | 129 | 246 | 25 and 50 layers |
| Show the tab Entities again | 51 | 188 | |
| Click an entity after a layer | | 181 | |
| Add an entity under another one | | 158 | |
| Add a filter, with a search | 84 | 126 | |
| Drop 20 layers | | 106 | |
| Page Keymap of Preferences | | 97 | near the limit |
| Open the Add menu | 92 | 98 | near the limit |
| Drag the edge beside the inspector, one move (limit 16) | 38 | 38 | |

An empty cell was not measured or is below 50 ms. All 727 actions are in `all.tsv` of the results.

The first show of a kind in the inspector costs more: a layer 609, an entity 314.

The mixed load fails in each pass, with the same errors: an entity is lost when another Studio removes the layer of the drop, the two
Studios keep another order of the layers, and the tree and the drag keep a removed item. In it, a filter with 100 modulators stops the
UI for 2.7 to 3.8 s when it shows. The memory does not grow over its cycles (938 MB at the start, 959 MB at the end).

The part "Load from the engine" ran again in pass 3. Its check expects that the replacement is always the longest stop, and one time the
click was longer (135 ms). The check must accept that.

### Step 6. The causes (complexity 5)

For each action above its limit, and for each action that grows faster than the project: the profiler, then the code. The report says
what the operator feels, the numbers, the cause with its line, and the size of the fix.

The owner decides per finding. Then comes plan 2, the fixes.

### The result of step 6

The tries ran in a scratch copy, on a computer that was not quiet. No file of the Studio changed. The times are medians in ms.

| Action | Now | With the cure | Cause | Cure |
|---|---|---|---|---|
| Undo the drop of 20 layers | 2256 | 238 | Each change of the selection posts its own scroll to the entry, so the tree scrolls 20 times | Only the last selected entry scrolls into view |
| Open 500 layers on top of 500 | 2728 | 1022, and 638 with the memory setting | The list of visible items is made again for each item that enters or leaves | Make it one time, after the load |
| Click a layer, until it shows | 360 | 58, and 42 with the memory setting | The inspector builds all the filter cards, also the ones that are not on screen | Show the layer first, then fill the cards one after the other (256 ms in all) |
| Click items in a large project | 182 | 119 | The memory cleaning stops the Studio for a part of each click | The setting `ServerGarbageCollection`. It takes more memory: 3.4 GB in place of 2.0 GB in the test |
| Open the Add menu | 93 | not tried | The menu builds all its entries at each open | Build only the entries in view |
| Group 20 layers | 258 | 96 | The same scroll to each entry as the undo of the drop | The same cure |
| Undo the group of 20 layers | 792 | 550 | The same scroll. Then the inspector builds a layer again: about 370 of the 550 | The same cure, then the cure of the click on a layer |
| Duplicate a layer, or undo it | 351 | not tried | The inspector builds a layer again: the time and the memory are the ones of a click on a layer | The cure of the click on a layer |
| Drag the edge beside the inspector, one move | 38 (limit 16) | not tried | Probably the layout of all the cards of the inspector, also off screen: with 50 filters shown, a change of the size of the inspector is the slow part | Lay out only the cards on screen |
| Load from the engine, large, the longest stop | 702 | 541 | The replacement of the project | The visibility one time. The rest is the build of the objects |
| Load from the engine, large, the click | 287 | not tried | Probably the check for changes that are not saved, which copies the whole project and makes its hash | Do the hash in the background |
| Copy the project for the sync | 31 (large), 62 (500 layers) | not tried | It copies the whole project | None that is simple |

The places of step 4d, large project, with the causes that were tried:

| Action | Now | With the cure | Cause | Cure |
|---|---|---|---|---|
| Show the tab Textures the first time, 200 textures | 721 | 89 | The list builds an entry for each item, also the ones that are not on screen | A list that builds only the entries in view |
| Show the tab Entities again, 400 entities | 284 | 21 | The same | The same |
| Show the tab Textures again, 200 textures | 120 | 8 | The same | The same |
| Show the panel Tabs in an area | 1625 | not tried | Probably the same: it holds the same lists | The same |
| Show the panel Tree in an area | 534 | not tried | Not known | |
| Show the panel Inspector in an area | 484 | not tried | Probably the build of the filter cards | The cure of the click on a layer |
| Open the page Keymap of Preferences | 182 | not tried | The page is built again at each visit | Not known |

The trial changed the panel of the list boxes in the theme. The fix must first check each list that uses it: the drag of an entry, the
scroll to the selected entry, the keys, and entries that do not have the same height.

The number of styles is not a cause that we can remove: 13 styles fewer gave 538 ms against 533 ms for a layer.

A layer after another layer is as slow as a layer after a camera: the cards are built again. To keep the view of an item helps only when
the operator goes back to the same item (2 ms). The binding messages are optional values with no content, and they cost almost nothing.

## Phase 2: A real window

Phase 1 does not measure the drawing on the graphics card, the timers and the frame rate. Phase 2 does. It is a phase of its own,
because it is not proven yet.

### Step 7. The trial (complexity 4)

A small program in the test project of a scratch copy shows the main window on the real platform. It uses `SetupWithoutStarting`, shows
the window and runs the main loop, with its own settings folder and no Redis. It never uses `StudioStartup.Start`, which connects to
Redis. It attaches the beat animations and the autosave itself, and it feeds fake outputs of the modulators.

It counts the frames and their time with a `MeterListener` on the meter `Avalonia.Diagnostic.Meter` of Avalonia.

The step proves that it can count the frames of a scroll. When it cannot, it stops and says so.

#### The result of step 7

Done on 2026-12-30: two runs in a real window, 42 s each, on a screen of 120 Hz with a scale of 175 %. The program is only in the scratch
copy `D:\scratch\CMiX\732fc9`, the numbers are in `732fc9-results`. No file of the repository changed.

| Scene, large project | Frames per second, run 1 / 2 | Middle gap, ms | Longest gap, ms | Middle time of a drawing, ms |
|---|---|---|---|---|
| Nothing moves, beats held | 0 / 0 | | | |
| Nothing moves, beats run | 38 / 35 | 26 / 33 | 51 / 51 | 0.8 / 0.8 |
| Scroll of the tree | 56 / 56 | 18.5 / 19.1 | 42 / 34 | 11.0 / 10.5 |
| The same, 40 ms added in each UI frame | 23 / 23 | 42 / 42 | 67 / 71 | 11.8 / 11.0 |
| The same, one stop of 300 ms | 52 / 52 | 20 / 19 | 306 / 313 | 11.0 / 10.6 |
| The same, 20 ms added in each drawing | 25 / 25 | 42 / 42 | 56 / 55 | 31.9 / 31.9 |
| Scroll of the inspector | 49 / 54 | 18 / 17 | 34 / 31 | 13.0 / 12.5 |

The measure can be used: the second count agrees in a scroll, the runs agree (the inspector within 10 %), and each added delay shows.
Not seen: the work of the graphics card itself.

What the raw numbers show:

- The drawing thread sets the limit, not the UI thread: 2 ms for the update and 11 ms for the drawing. One refresh is 8.3 ms, so most
  frames take two.
- In 6 of 10 frames of a tree scroll the inspector is drawn too: 11 ms, against 7.5 ms for the tree alone. An inspector scroll draws the
  tree in nearly each frame. The cause is a guess: the modulators that move, and Avalonia that joins the changed areas.
- 60 single steps gave 119 frames, and 63 with no window. With the pointer over the tree and no window, they gave 111: the hover look of
  the entry under the pointer changes. That the pointer was over the tree in the real runs is a guess.

Step 8 runs in this order:

1. Run 1, about 1 minute: scroll the tree and the inspector with the shadow of the text, without, without, with. The owner decides after it.
2. Run 2, about 1.5 minutes: drag, slider, clicks, and rest with 0, 20 and 100 modulators.
3. The mixed load, the preview (28 MB and 256 MB), the start of the window. All with run 1 and 2 done twice: about 15 minutes.
4. The leaks: about 11 minutes, alone.

### Step 8. The measures of the drawing (complexity 3)

- Drag an item over the tree, with the automatic scroll at the edge.
- Scroll the tree and the inspector.
- Drag a slider.
- 10 seconds with no action, with 0, 20 and 100 modulators that move.
- The preview.
- The mixed load of step 4.
- The start of the window with the large project, and with an empty one. With and without `ReadyToRun`.
- The inspector and the tree with and without the shadow of the text.
- The time from the click to the frame that shows the result, not only the work of the UI thread.
- The preview with the memory for the graphics card at its default (about 28 MB) and at 256 MB.
- The counters of Avalonia for controls, event handlers and timers, before and after 10 minutes of use: a number that grows is a leak.

The owner leaves the computer alone while it runs.

#### The result of run 1, the shadow of the text

Done on 2026-12-30: two runs, large project, 120 Hz. Files `shadow-real-window-*` in `732fc9-results`. The two scenes of each kind are in the ranges.

| Scroll | With the shadow, run 1 / 2 | Without the shadow, run 1 / 2 |
|---|---|---|
| Tree, frames per second | 58 to 59 / 54 to 56 | 118 to 119 / 118 to 119 |
| Tree, middle time of a drawing, ms | 10.1 to 10.2 / 11.6 to 11.8 | 1.5 / 1.6 |
| Inspector, frames per second | 59 / 41 to 46 | 118 to 119 / 119 |
| Inspector, middle time of a drawing, ms | 11.6 to 11.7 / 13.4 to 14.3 | 1.3 / 1.4 |

- The shadow is about 85 to 90 % of the drawing time. Without it, a scroll shows nearly each refresh of the screen.
- An inspector scroll draws the tree in nearly each frame with the shadow (206 of 207), and never without it.
- A tree scroll draws the inspector in 6 of 10 frames, with or without the shadow on the first, and never when the modulators are held.
  Without the shadow this costs about 1 ms.
- No hover change and no event of the pointer in any scene.

#### The new shadow

The owner keeps the shadow. In the scratch copy each text and icon draws its own dark copy, with no effect. Two runs on 2026-12-30 at 18:42,
two scenes of each kind in a run. The table has the range of the four scenes.

| Scroll, large project | Old shadow | New shadow | No shadow |
|---|---|---|---|
| Tree, frames per second | 53 to 58 | 117 to 118 | 118 to 119 |
| Tree, middle time of a drawing, ms | 10.6 to 11.8 | 2.4 to 2.5 | 2.1 to 2.2 |
| Inspector, frames per second | 45 to 56 | 119 | 119 to 120 |
| Inspector, middle time of a drawing, ms | 12.1 to 13.1 | 1.5 | 1.4 |

At the start of each new scene 605 of 608 parts drew the copy and 3 kept the effect. No hover change in any scene.

The new shadow is in CMiX since 2026-12-31 (`13e451300` to `52808720e`). Next: run 2 of step 8.

#### The result of run 2, all the other measures

On 2026-12-31, 10:52 to 11:17, large project, real window, 120 Hz, each group two times. Raw files:
`D:\scratch\CMiX\732fc9-results\run8\real-window`. The added delays of the controls show in the numbers.

How fast it shows, middle value of five calls in each of the two runs, ms:

| Action | First frame | All in |
|---|---|---|
| Click a filter with 100 modulators | 605 to 641 | 3568 to 3593 |
| Click a layer | 88 to 101 | 315 to 408 (first call about 700) |
| Panel Inspector in an area | 74 to 80 | 306 to 311 |
| Panel Tree in an area | 287 to 293 | the same |
| Add menu | 140 to 141 | the same |
| Section Transform, section Material | 18 to 20 | 135 to 139 |
| Tab Textures in a new panel | 57 to 71 | the same |
| A tab again | 16 to 33 | the same |

How smooth it is, frames per second:

| Scene | Alone | With the other Studio and the modulators |
|---|---|---|
| Scroll the tree | 116 to 117 | 30 |
| Drag an item over the tree | 114 | 37 to 39 |
| Hold the drag at the edge | 111 to 112 | not measured |

- The other Studio runs in the same process, so the second column can be a little too slow. The cause is below.
- The scenes of the slider are not valid: the program saw one value only. Runs A and C ended with an error for that check only.
- The preview costs nothing that shows: 118 to 120 frames per second. 256 MB of graphics memory change nothing.
- Start to the project, large: 2.7 to 3.0 s. With ReadyToRun 2.3 to 2.5 s. Start to the window: 1.2 s, with ReadyToRun 0.7 s.
- Leak: the memory in use grows from 429 to 2883 MB in 32 rounds (10 minutes), about 8000 controls in each round. A new panel Tabs, a tab
  that opens again and the Add menu keep their controls. The layers, the filters and the panels Tree and Inspector keep none.
  CMiX holds them. Two causes, fixed on 2026-12-31 (`d62acd52f`, `596969b24`): the editor of a panel Tabs was no logical child of its owner, and a
  style of the Add menu watched every control of an entry. In a scratch copy with the fixes, with no window, four rounds stay at 270 MB. Without them: 689 MB.
- The slow mixed load, tree scroll with no window: 58 frames per second alone, 30 with 100 modulators, 52 with the edits only, 25 with all.
  The modulators cost most (update 9.6 ms against 1.4). The edits cost most of the garbage collection.
- The slider needs a new run in the real window. Its error was in the test program and is corrected there.

#### The cost of the modulators

Measured on 2026-12-31 in a scratch copy, with no window, vvvv and the Studio closed. All numbers:
`D:\scratch\CMiX\732fc9-results\modulators\numbers.md`. These opens are about 10 % shorter than the earlier ones, because the test program
drew on the UI thread before.

The cost comes from the controls that exist, not from the movement. One modulator with an open body is 435 controls. With 100 modulators the
window has 48,422 parts, 2 of the 100 rows are in view, and Avalonia goes through all parts in each frame.

| Filter with modulators | All in: 100 / 20 / 5, ms | Tree scroll: 100 / 20 / 5, frames per second |
|---|---|---|
| Today | 3380 / 868 / 330 | 35 / 52 / 57 |
| 1. Make only the rows near the view | 324 / 331 / 230 | 57 / 58 / 59 |
| 2. Make only the bodies near the view | 715 / 375 / 251 | 53 / not measured |
| 3. No Easing and no Quantize in the body | 2575 / 625 / 282 | not measured |
| 4. Move only what is in view | no gain | 36 / 52 / 57 |

- Risk of 1: the scroll bar can jump, and dragging a row and the focus need work. 14 tests fail in the trial. Risk of 2: a fast scroll can show
  an empty body for a moment. 10 tests fail in the trial.
- The opens with 5 and 20 modulators vary by more than 10 %. The direction is clear, the size is not.

#### The result of run 3, the cards near the view

Measured on 2027-01-02 in the real window, vvvv, the Studio and all builds closed, 17 minutes, 0 failures. BEFORE is the commit before
`2e9e9051d`. NOW is the Studio after `5e0ae2228`. All numbers: `table.md` in
`D:\scratch\CMiX\01a2d130-d672-77bd-92d7-9ed3e8f97cb2-results\real-window-0102-130824-8820`.

| Click a filter, the first modulator shows | Before, ms | Now, ms |
|---|---|---|
| 100 modulators | 933 | 164 |
| 100 modulators that move | 1174 | 145 |
| 20 modulators | 275 | 147 |
| 5 modulators | 135 | 188 |

| Scene | Frames per second, before / now | Longest frame, ms, before / now | Longest time with only empty places, ms, now |
|---|---|---|---|
| Scroll bar, 100 modulators, first time down | 59 / 92 | 24 / 65 | 68 |
| Scroll bar, 100 modulators that move, first time down | 59 / 74 | 29 / 135 | 178 |
| Scroll bar, 100 modulators, second time down | 59 / 105 | 24 / 27 | 0 |
| Scroll bar, layer with 20 filters, first time down | 59 / 20 | 26 / 159 | 1010 |
| Scroll bar, layer with 20 filters, second time down | 59 / 32 | 22 / 186 | 563 |
| Mouse wheel, 100 modulators | 27 / 27 | 71 / 79 | 0 |
| Scroll the tree | 58 / 90 | 43 / 48 | not measured |
| Drag a slider | 59 / 116 | 63 / 25 | not measured |

| Memory, 15 clicks between two filters with 100 modulators | Before, MB | Now, MB |
|---|---|---|
| New memory of one click | 668 | 40 |
| The process, highest | 1706 | 379 |
| More in use after the clicks | 341 | 2 |

- Good enough: yes for the open with 100 modulators and for the memory.
- The lines "Scroll bar" are no movement of a user. The inspector had no scroll bar on the day of this run, and the test program moved the scroll
  itself. The bar is back since `c62b82a62`. Since `0a03b5385` a fast drag of it shows the names of the cards. This form has no measure in the real
  window. The wheel, 20 steps per second, shows no empty place.
- The wheel in a layer with 20 filters, measured later with no window: 24 frames per second, longest frame 170 ms the first time and 77 after, no empty
  place. There is no number from before the plans.
- 5 minutes of work: the memory in use ends 50 MB lower than it starts. The process ends 109 MB higher.
- Mixed load with the second Studio in a program of its own, frames per second: tree 47, slider 102, drag in the tree 98, popups and clicks 58.
  Both projects are the same at the end.
- The slider scene is valid now: 457 of 458 moves changed the value.
- A drag in the tree gives an error that CMiX catches (`InvalidCastException` from `TreeNewScene` to `TreeNode`).

## What the owner gives

1. A yes or no for the folder `Performance` in the tests. The other option is to keep the measures out of the repository: then we
   write them again for each later check.
2. One real `.cmix` file, or the usual number of layers in a show.
3. The time for step 8, when nobody uses the computer.

## Tests at the end

The new classes, `FolderWordsTests`, `TestNameTests`, `FolderTests` and `OneTypePerFileTests`. No suite. One existing test file changes:
`FolderWordsTests`. No file of the Studio changes, no saved file, no preset, no message.
