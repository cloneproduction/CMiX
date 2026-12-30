# Plan: The Network panel shows every engine

## Purpose

The operator at Dataland runs a show on 43 engines, one of them the primary. Before and during the show they must see in one look if every
engine runs, which one is late or lost, and which machine is near its limit. Today the panel shows a table with a wrong lag and five counters.

The design is approved (2026-12-29). The mockup is `docs/ui-kit/mockups/network-panel.html`. The owner said go for all phases on 2026-12-29.

Status: phase 1 is done (`23ba803a2`, `3ac03e1c1`, `967a030d3`, `bc480bee8`, `32318d65b`, `edf2ec0ab`). Phase 2 is done
(`065e650bf`, `c2564d9a8`, `c7b4331e7`, `7966d2d05`, `95d0bd579`). Phase 3 is done (`f66889ae2`, `a9a8f96bb`,
`7b1e7635a`, `4b39a5a95`, `d8eea3233`, `d852fa378`, `ed662565d`). Phase 4 is done
(`fed0a418a`, `9c9429f50`, `0936e46f0`, `31691b4cd`, `bc547830c`, `264fe912d`). Step 5.2 is done (`c26596d88`). Step 5.3 is done: the four suites ran.
Step 5.1, the patch, waits for the owner. A Fable agent reviewed the plan on 2026-12-29, and its valid findings are in this text.

## What the owner decided

1. One engine is one line. Nothing opens or closes, and no information is only in a tooltip.
2. The top row holds the sync state at the left, the problems in the middle and `Connection...` at the right. No line moves when a problem comes.
3. Three blocks: the facts with the traffic, `Primary`, and `Others`.
4. The block is one shared part, for Network and for Tempo.
5. The list has the handle of the CMiX list and no box around it. The Studio remembers its height.
6. A press on a column name sorts the other engines. The order is made again every 10 s, never under the pointer.

## What the owner sees

```
[Network ▾]  ● In sync          1 lost: DL-WALL-23          [Connection...]
┌ Engines 42 running  Redis 127.0.0.1:6379  Database 0  User default  Response 1 ms  Traffic 11 messages / s ┐
└ the traffic of the last 60 s, one bar for each second                                                      ┘
┌ Primary    GPU %   VRAM GB   CPU %   Slowest Frame   FPS ┐
└ ● DL-WALL-01  [73]  [5.7]  [11]  20 ms  60 fps           ┘
┌ Others ↓   GPU %   VRAM GB   CPU %   Slowest Frame   FPS ┐
└ ● DL-WALL-02 ...               scroll, handle at the end ┘
```

| Case | Top row | Second row | Engines |
|---|---|---|---|
| All is good | `● In sync`, the middle is empty | All the facts | Numbers |
| An engine is late | `1 late: DL-WALL-08`, orange | No change | Orange dot, `7 s late` in the last column |
| An engine is lost | `1 lost: DL-WALL-23`, red | One engine less | Red dot, `Lost 13 s` and × |
| No engine is primary | `No primary`, orange | No change | The block `Primary` stays, with `No primary` |
| Two engines say primary | `2 primaries`, orange | No change | The first by name is in the block, the second is in the list |
| The primary is lost | `1 lost: DL-WALL-01` | One engine less | The block `Primary` shows `Lost 13 s` and ×. After the ×: `No primary` |
| An engine has another build of the sync | `1 other version: DL-WALL-12`, orange | No change | `Other version` in its line |
| Redis does not answer | `Reconnecting` | `Engines Unknown`, `Response No answer`, `Traffic 38 messages waiting` | Every line says `Unknown` |
| The projects differ | `● Not in sync` is a button: `Send to engine`, `Load from engine` | No change | No change |
| The sync has an error | `Sync error`, red. A press opens the page Sync of Preferences, with the full text | No change | No change |

The middle shows all the kinds together, as the mockup, in this order: `Sync error`, lost, late, other version, primary. So a known lost engine
does not hide a new late one. One engine of a kind shows its name. More show only the number: `3 late`. A press goes to the first engine
of that kind.

Three rows of this table are not in the mockup: `2 primaries`, `Sync error` and `Other version`. They are in questions 1 and 2.

The first order is by name, as the mockup: `Others ↓`. An engine with no numbers is last, but first when the list is sorted by FPS.
When two lines have the same engine name, the name of the machine follows it: `DL-WALL-01 (PC-12)`. A machine with no number for a column shows
no bar there, so it never looks like 0 %.

The middle is the middle of the bar beside the panel picker. This is some pixels to the right of the middle of the panel.

## What was tried

Small test programs ran on 2026-12-29 outside the repository, and are removed.

| Claim | Result |
|---|---|
| The load of an NVIDIA card can be read with no package | Yes. `nvml.dll` comes with the driver. It gave GPU 17 to 29 % and VRAM 2.1 of 12.0 GB on this PC |
| The CPU load can be read with no package | Yes, with `GetSystemTimes` of Windows: 9 to 17 % |
| The cost of one read of the three numbers | 0.1 to 1.1 ms. The first start of `nvml.dll` takes 9 ms |
| A missing `nvml.dll` | `DllNotFoundException`, so the code can catch it and show no number |
| 126 real read-only sliders (42 engines, 3 bars) | **340 to 550 ms to open.** The limit for a click is 100 ms |
| 126 bars that the code draws | 19 to 33 ms to open, 2 ms for new values |
| 126 `ProgressBar` of Avalonia with a theme of the slider colours | 25 to 57 ms to open, 2 ms for new values. **The plan uses this one** |
| `ProgressBar` shows `5.7` with no new code | Yes, with `ProgressTextFormat="{}{0:0.0}"` |
| The inset of the list is known when its template comes | Yes: `4,4,4,4` inside `OnApplyTemplate` |
| A style can set the columns of a `Grid` | No. `Grid.ColumnDefinitions` is not an Avalonia property |
| The CMiX list makes only the visible lines | No. It made 42 lines for 8 visible ones |
| The CMiX list keeps the height of the user | No. A height of 318 went back to 232 when the least count changed. `OnApplyTemplate` does the same |
| `PanelSectionBody` alone can be a block | The padding and the gap of 8 come from the code that exists (`ListBoxRepository.axaml:33`). Step 1.1 tests the corners and the colour |

The view numbers come from the Debug build of CMiX.UI, with no real window. The large gap between the slider and the others decides. The exact times do not.

One earlier answer was wrong: DXGI gives the memory of one program only, not of the whole card. `nvml.dll` gives the whole card. An AMD card
gives no number.

Facts from the code:

- **The lag of today is wrong.** `PeerSyncStateConverter` subtracts two stream times. After a pause of one hour, the first edit shows one hour.
- **The patch drains once per frame.** `CMiX_ENGINE.Definitions.vl:41749` is the only `Drain`. So the engine can measure its frames with no change
  in the patch. The numbers are the rate of the main loop, not of the output window. Not proved: that nothing in the patch can stop this part.
- **`IsPrimary` is a start value of the engine patch, and its default is true** (`CMiX_ENGINE.vl:1061`). An engine that nobody set up
  says primary. So two primaries can happen, and the panel must show it.
- **The key of a peer lives 6 s, and is written every 2 s** (`SyncTimings.cs:30`). A lost engine shows 4 to 9 s after it stopped.
- **A write adds fields and never removes one.** An engine whose card driver fails would keep its last GPU number for ever.
- **The key is written with two commands** (`RedisSyncStore.cs:163`). When an engine stops between the two on its first write, the key stays
  for ever, and the engine never becomes lost. Step 2.1 corrects both.

## The design

```
┌──────────────────────────────────────┐
│ Engine: 60 frames, GPU, VRAM, CPU    │
└──────────────────┬───────────────────┘
                   ▼
┌──────────────────────────────────────┐
│ Redis: the key of the engine,        │
│ written every 2 s                    │
└──────────────────┬───────────────────┘
                   ▼
┌──────────────────────────────────────┐
│ Studio: reads all the keys every 2 s │
│ late, lost, primary, order           │
└──────────────────┬───────────────────┘
                   ▼
┌──────────────────────────────────────┐
│ Network panel                        │
└──────────────────────────────────────┘
```

The pattern is a heartbeat: each engine reports, and silence means lost. Reference: the key expiry of Redis
(https://redis.io/docs/latest/commands/expire/). The simplest option is good enough: the key exists already, so the engine adds fields to it.
There is no new channel, no new timer in the engine, and no more commands to Redis.

### The rules of the numbers

**Late.** The Studio keeps the time at which it first saw each position of the stream. An engine is late by the age of the first position above
its own. The count starts when the Studio first sees the engine. The Studio reads every 2 s, so this age moves in steps of about 2 s, and a good
engine can show one step. So an engine is late only after **two readings in a row** with an age above 4 s (two times `StoreCheckInterval`).
An engine at the end of the stream is never late, also after an hour with no edit.

**Other version.** An engine with another `SyncProtocol.Version` does not follow the project. It would be late for ever with no reason, so its
line says `Other version`.

**Lost.** The Studio remembers each engine that it saw. An engine that is not in the last reading is lost. A crash and a normal close look the
same. The × takes the line away, and the line comes back when the engine comes back.

**Restart.** A new engine with the same name and the same machine takes the line of the lost one. When it comes back before the old key ends,
two lines show for up to 8 s, then the old line goes away with no `Lost`.

**After an outage.** The keys can all be gone: a restart of Redis with no data removes them at once, and each engine connects again in its own time.
So an engine that is not in the reading says `Unknown`, not `Lost`, for 20 s. This time starts at the first reading after one of these:

- the connection was lost, also for one second,
- the pause between two readings was longer than 4 s (`PeerTimeToLive` minus `StoreCheckInterval`).

The 20 s are a sum of named values: the longest wait between two tries to connect, `ConnectTimeout`, one write and one reading. A test pins the sum.
No test waits for a real outage of this length.

**No reading.** When the last reading is older than 6 s, every line says `Unknown`, also when the connection still looks open.

**Frames.** `Slowest Frame` and `FPS` cover the time since the last key, about 2 s. An engine that hangs still writes its key from the
background, so it shows `0 fps` and is not lost.

**Response.** The time of one write of the key of the Studio, every 2 s: one trip to Redis and back, with the wait behind other writes. It comes
right after the write, so it stays true during a long push. It says `No answer` when the last write failed: 2 to 3 s after Redis hangs (measured in step 3.1).

**Traffic.** The edits that the Studio sends, for each second. Beats and modulators do not count. The graph has 60 values and fills all the time,
so it has its history when the panel opens. `waiting` shows only with no connection, or when edits wait for two seconds in a row.

### The shared parts in CMiX.UI

| Need | Part | Nearest part that exists | Shared | Different |
|---|---|---|---|---|
| The block | `PanelSectionBody` with the class `block` | The body of a card and of a section | The padding, the inset, Tab from value to value | The surface of a card and the round corners. No new control |
| The bar with a number | A CMiX theme for `ProgressBar` of Avalonia. No new class | `SliderCMiX` with `IsReadOnly` | The tokens: height, `SurfaceInputBrush`, `SliderFillBrush`, `OutlineInputBrush`, radius, text inset | It takes no input, it has a number format, and the class `warning` gives the warning colour. About 10 times faster to open |
| The list | `ListBoxCMiX` with a second theme | The theme of today | The handle, the resize, the whole lines, the scroll | No box, no dark fill, no inset |
| The height that stays | `ListBoxCMiX.ShownItemCount` (new) | `MinItemCount` | The same count of whole lines | The user changes it. `MinItemCount` stays the least |
| The column name that sorts | `ButtonSort` (new) | `ButtonIcon` | The states and colours of a flat button | A text, and the look of the sorted column |
| The traffic graph | `GraphHistory` (new) | `EditorSteps` | `GraphFrame`: the box and the background | Read only, no grid, the newest value at the right |

`SliderCMiX` does not change: its text has always three decimals, and 126 of them are too slow. `ProgressBar` is the control of Avalonia for a
value that the user cannot change. CMiX has no theme for it today.

The columns are one small panel of the Studio, `GridEngine`. The two lines of names and every engine use it, so a column has one width in
the whole panel. It hides columns by its own width. A `Grid` cannot do this: a style cannot set its columns, so each line would repeat them for
each width. The widths below are named constants of `GridEngine`, and the limit of 90 % is one constant of `EngineRow`. They are no tokens, because
only this panel uses them.

| Width of the panel | What goes away |
|---|---|
| 700 and less | `Database`, `User`, the units of the column names, the word `Slowest`, the names in the middle of the top row |
| 520 and less | `running`, `messages`, `Response`, `Engines Unknown` |
| 420 and less | `Slowest Frame` |
| 350 and less | `CPU` |

### Where the height is kept

In the `Interface` part of the settings file, beside the last added types. It is one number for the Studio. The text that each area keeps for its
panel is not good: the tree uses it already, so a resize of the engine list would erase the row filter of the tree in that area.

## Names

New. The search found no other use of these names. `Report`, `Lateness`, `Traffic`, `Sort`, `Graph` and `block` are words that CMiX does not use yet:
question 3.

| Name | Where | Why |
|---|---|---|
| `EngineReport` | Foundation, `Networking/Store` | The numbers of one engine. A record beside `PeerInfo` |
| `PeerInfo.Report` | Foundation | Empty for a Studio, for an old engine and for the Console |
| `PeersListed`, `PeersListedEventArgs` | Foundation, `Networking` | One event for the whole reading: the peers, the end of the stream, the response time |
| `SyncPeer.SetReport`, `SyncPeer.ResponseTime` | Foundation | As `SetDispatcher`: the host gives a function. The time of the last write |
| `RedisScripts.WritePeer` | Foundation | Beside `Append` and `Trim` |
| `FrameTimes` | Foundation, `Networking` | It counts the frames at `Drain`. Public, because `MainloopQueue` has a public constructor with it |
| `MachineLoad` | Core, `Engine` | GPU, VRAM and CPU of this machine |
| `EngineHost.IsPrimary` | Core | The patch sets it. It can change while the engine runs |
| `NetworkStatus` | Studio, `Shell/Networking` | The view model of the panel and of its bar |
| `EngineList`, `EngineRow`, `EngineState`, `EngineColumn` | Studio, `Shell/Networking` | The memory of the engines, one line, its state, the sorted column |
| `EngineLateness` | Studio, `Shell/Networking` | The rule of late. Pure, with no clock of its own |
| `TrafficHistory` | Studio, `Shell/Networking` | The 60 values |
| `PanelNetwork`, `ToolbarNetwork`, `EntryEngine`, `GridEngine` | Studio, `Views/Shell/Networking` | Panel, Toolbar and Entry are kinds that exist. `GridEngine` is a layout, so it is not a Panel |
| `ButtonSort`, `GraphHistory` | CMiX.UI, `Controls/Buttons`, `Controls/Graphs` | See the table above |
| `ResizeDrag.StartAndKeep` | CMiX.UI | The second named method, for a resize that the owner keeps |
| `ListBoxCMiXPlain` | CMiX.UI, the theme key | The kind first, then what differs |
| `InterfaceSettings.EngineListCount`, `InterfaceState.EngineListCount` | Studio | A key of the settings file |

Removed, because nothing uses them after phase 4: `PanelSync`, `PanelSyncManagement`, `SettingsSync`, `PeerSyncStateConverter`,
`PeerRoleToTextConverter`, `EllipseSyncState`, `SyncSetup.EndpointText`, the style `columnHeader`, the token `PanelSyncPeersMinHeight`, and their tests.

Kept: `SettingsSyncStatus` (the page Sync of Preferences), `BadgeSyncStatus` (the title bar), `SyncPeer.Peers` (the warning of a second Studio
uses it), `Main.SettingsSync` (the page Sync and the pull use it), and every counter of `SyncPeer` (the patch can use them).

## The wire

The key of an engine gets seven fields. A Studio writes none of them.

| Field | Value |
|---|---|
| `primary` | `1` or `0` |
| `fps` | Frames per second |
| `slowestFrame` | Milliseconds |
| `gpu` | Percent. No field without an NVIDIA card |
| `vramUsed`, `vramTotal` | Bytes. No field without an NVIDIA card |
| `cpu` | Percent |

Every number is written with the invariant culture. An older Studio skips a field that it does not know (`PeerInfoFields.cs`, the `switch`). An older
engine gives no fields, and its line shows a name, a state and empty bars. So both directions work, and nothing in the project or in the stream
changes.

The working rule says that a change of the wire raises `SyncProtocol.Version` (19 today). A raise stops the sync until every engine has the new
build. Question 4.

## The code

### 1. The block (CMiX.UI)

New style in `Themes/Styles/PanelSectionBody.axaml`:

```xml
<!-- A block is a body that stands alone: it has the surface and the corners of a card. -->
<Style Selector="ui|PanelSectionBody.block">
    <Setter Property="StartsSurface" Value="True" />
    <Setter Property="Background" Value="{DynamicResource SurfaceCardBrush}" />
    <Setter Property="CornerRadius" Value="{DynamicResource CornerRadiusAll}" />
</Style>
```

Tempo, before and after (`PanelSide.axaml`):

```xml
<ui:BorderPositioned Padding="{DynamicResource PaddingPanel}" VerticalAlignment="Top"
    Background="{DynamicResource SurfaceCardBrush}" BorderBrush="{DynamicResource OutlinePanelBrush}">
    <ViewsTempo:PanelTempo ... />
</ui:BorderPositioned>
```

```xml
<ui:PanelSectionBody Classes="block" VerticalAlignment="Top">
    <ViewsTempo:PanelTempo ... />
</ui:PanelSectionBody>
```

Tempo loses its thin outline, so its content moves by one pixel. The blocks of the mockup have no outline.

### 2. The list (CMiX.UI)

The inset comes from the theme that the list really has, so the second theme needs no switch:

```csharp
// Before
if (!ThemeResource.TryGet<Thickness>(this, "ListScrollMargin", out var thickness))
    return false;
```

```csharp
// After
if (ScrollViewer is null)
    return false;
var thickness = ScrollViewer.Padding;
```

The height keeps the count of the user:

```csharp
// Before
MinHeight = HeightOfEntries(MinItemCount, entryHeight, spacing, verticalMargin);
if (Bd is not null)
    Bd.Height = MinHeight;
```

```csharp
// After
MinHeight = HeightOfEntries(MinItemCount, entryHeight, spacing, verticalMargin);
var count = Math.Max(MinItemCount, ShownItemCount);
if (Bd is not null)
    Bd.Height = HeightOfEntries(count, entryHeight, spacing, verticalMargin);
```

`ResizeDrag` has two other callers (`TextBoxResizable`, `ResizeDragTests`), and they do not change. The list calls a second named method. Its action runs
once when the resize is kept, and not after a cancel:

```csharp
// Before
ResizeDrag.Start(this, Border, Bd, SnapHeight, e);
// After
ResizeDrag.StartAndKeep(this, Border, Bd, SnapHeight, KeepShownItemCount, e);
```

A list with `MinItemCount` 0 takes its height from `MinHeight`, as today. `OnApplyTemplate` keeps its line `Bd.Height = Bd.MinHeight` for that
case only.

### 3. The report of the engine (Foundation and Core)

```csharp
// Before (EngineHost.Start)
var queue = new MainloopQueue();
var peer = provider.GetRequiredService<SyncPeer>();
```

```csharp
// After
var frames = new FrameTimes(provider.GetRequiredService<TimeProvider>());
var queue = new MainloopQueue(frames);
var peer = provider.GetRequiredService<SyncPeer>();
peer.SetReport(ReadReport);
```

```csharp
// Before (MainloopQueue.Drain)
var count = _queue.Count;
// After
_frames?.CountFrame();
var count = _queue.Count;
```

The frame thread writes and the store check reads, so `FrameTimes` holds one short lock. It adds one time stamp per frame and allocates nothing.

Two protections keep the key alive when the card has a problem, because that is the moment when the operator needs the line:

- `SyncPeer` catches an error of the report and writes the key without the numbers. Without it, the engine would look lost: the fields are read
  before the write, in the same `try` (`StoreCheck.cs`).
- `MachineLoad` reads the card in a task of its own and gives the last finished numbers. A driver that blocks delays no key. Numbers older than 6 s
  are not given. One lock holds the read and the free of the card, because the loops of a stopped engine can run for some seconds more.

### 4. The key with its end (Foundation)

```csharp
// Before (RedisSyncStore.WritePeerAsync)
await database.HashSetAsync(key, entries).ConfigureAwait(false);
await database.KeyExpireAsync(key, ttl).ConfigureAwait(false);
```

```csharp
// After
var values = new List<RedisValue> { (long)ttl.TotalMilliseconds };
foreach (var entry in PeerInfoFields.Write(fields))
{
    values.Add(entry.Name);
    values.Add(entry.Value);
}

await RunAsync(RedisScripts.WritePeer, [key], values.ToArray()).ConfigureAwait(false);
```

```lua
redis.call('DEL', KEYS[1])
redis.call('HSET', KEYS[1], unpack(ARGV, 2))
redis.call('PEXPIRE', KEYS[1], ARGV[1])
return 1
```

It is the pattern of `WriteSnapshot` in the same file. Redis runs all or nothing, old fields go away, and the code has one task to wait for. An empty
list of fields writes nothing, as today.

A key with no end that an older build left stays until somebody removes it. `docs/sync.md` says how.

### 5. The reading in one event (Foundation)

`SyncState.ReplacePeers` clears the list and adds each peer: 44 events for one reading. The engine list needs one event with one whole reading.

```csharp
// After, in StoreCheck, on the dispatcher thread
if (peers is not null)
{
    _state.ReplacePeers(peers);
    // ... the checks of today ...
    _peersListed(new PeersListedEventArgs(peers, positions.Tail));
}
```

The event comes last in the action, in a catch that writes to `Debug`: an error of a handler must not stop the check of the store.

`Peers` null, or a reaction that still runs, gives no event. The rule "no reading" covers it. `ResponseTime` does not wait for the reaction.

`ISyncStore` gets no new member. `InMemorySyncStore` builds its `PeerInfo` by hand, so it changes to `PeerInfoFields.Read`, and its write replaces all
the fields. `Report` is an init property, so the callers of `new PeerInfo(` do not change.

A restart of the peer on another Redis gives new `Options`. `NetworkStatus` sees this at once and makes the list empty.

### 6. The bar of the panel (Studio)

```xml
<!-- PanelSide.axaml, in barTools, beside the templates of the tree and the preview -->
<DataTemplate DataType="{x:Type StudioAreas:NetworkPanelChoice}">
    <ViewsNetworking:ToolbarNetwork DataContext="{Binding Context.NetworkStatus, ElementName=panelSide}" />
</DataTemplate>
```

```xml
<!-- The content. Before: PanelSyncManagement with Context.SettingsSync. The scroll viewer around it stays -->
<ScrollViewer Theme="{StaticResource ScrollViewerOverlayKeepOffset}">
    <ViewsNetworking:PanelNetwork DataContext="{Binding Context.NetworkStatus, ElementName=panelSide}" />
</ScrollViewer>
```

The button of the sync state shows only when the user can act: connected, and `Not in sync` or `Older data in Redis`. In `Update needed` it is plain
text. Today the menu is there too, and `Send to engine` would replace the project of a newer Studio. The title bar and the page Sync do not change.

## Texts

The Studio has some of these words already. The step uses the word that exists, and adds only the missing ones. The owner checks the Chinese and the
Turkish words.

| English | Chinese | Turkish |
|---|---|---|
| Engines | 渲染引擎 | Motorlar |
| {0} running | {0} 运行中 | {0} çalışıyor |
| Primary | 主引擎 | Birincil |
| Others | 其他 | Diğerleri |
| No primary | 无主引擎 | Birincil yok |
| {0} primaries | {0} 个主引擎 | {0} birincil |
| {0} lost | {0} 个丢失 | {0} kayıp |
| {0} late | {0} 个延迟 | {0} gecikmeli |
| Lost {0} s | 丢失 {0} 秒 | {0} sn kayıp |
| {0} s late | 延迟 {0} 秒 | {0} sn gecikme |
| Slowest Frame | 最慢帧 | En Yavaş Kare |
| Response | 响应 | Yanıt |
| No answer | 无响应 | Yanıt yok |
| Traffic | 流量 | Trafik |
| {0} messages / s | {0} 条消息/秒 | {0} mesaj / sn |
| {0} messages waiting | {0} 条消息等待中 | {0} mesaj bekliyor |
| Unknown | 未知 | Bilinmiyor |
| Sync error | 同步错误 | Eşitleme hatası |
| Other version | 其他版本 | Farklı sürüm |
| {0} other version | {0} 个其他版本 | {0} farklı sürüm |
| Remove from the list | 从列表中移除 | Listeden kaldır |
| {0} is lost. | {0} 已丢失。 | {0} kayıp. |
| {0} is back. | {0} 已恢复。 | {0} geri geldi. |

`GPU %`, `VRAM GB`, `CPU %`, `FPS`, `ms` and `fps` stay the same in the three languages.

## Failure cases

Each case has a test. The test makes the failure two times in a row, then the good case.

| Failure | What the next reading does | Test |
|---|---|---|
| Redis stops | No reading comes. The panel says `Reconnecting`, `Unknown` and `No answer`. No engine becomes lost | `EngineListTests` |
| Redis restarts with no data in less than 4 s | The connection was lost, so the engines that are not there yet say `Unknown`. None says `Lost` | `EngineListTests` |
| Redis comes back, the engines come back one by one | An engine that is there gets its numbers. The others stay `Unknown` for 20 s | `EngineListTests` |
| Redis hangs with the connection open | The write fails after 2 to 3 s, and `Response` says `No answer`. After 6 s with no reading every line says `Unknown` | `NetworkStatusTests` |
| An engine crashes | Its key ends. The next reading says `Lost` | `EngineListTests` |
| An engine restarts faster than its key ends | Two lines, then one. Never `Lost` | `EngineListTests` |
| Two machines have the same engine name | Two lines: the machine is a part of the match | `EngineListTests` |
| The driver of the card fails or is missing | The next key has no GPU fields, and the old ones are gone. The engine tries again after 60 s, not at every key | `MachineLoadTests` |
| The driver blocks | The key is written with the last numbers, and after 6 s with none. No second read starts | `MachineLoadTests` |
| The engine stops during a read of the card | The free waits for the read. A read after the free gives no numbers | `MachineLoadTests` |
| One key of an engine comes 2 s late | One reading above the limit. The engine is not late | `EngineLatenessTests` |
| A handler of the reading throws | The checks of the store ran already. The next reading comes | `SyncPeerPeersListedTests` |
| The report throws | The key is written with no numbers. The next key tries again | `SyncPeerReportTests` |
| A field has a text that is no number | That number is empty. The line stays | `PeerInfoFieldsTests` |
| The store check wakes early, 10 ms after the last | `FrameTimes` gives the last numbers again, because less than 0.5 s passed | `FrameTimesTests` |
| The stream starts again at zero | The Studio drops its times of the old positions. No engine is late from them | `EngineLatenessTests` |
| The Studio connects to another Redis | The list becomes empty. No `Lost` from the old Redis | `EngineListTests` |
| The computer of the Studio sleeps | The pause is longer than 4 s, so it is the same as an outage | `EngineListTests` |

## Phases and steps

Every step is one commit. The build and the tests of the step pass. Each step runs the tier 1 tests of the working rules for the files it changes.

### Phase 1: The shared parts in CMiX.UI

| Step | Complexity | What | Test | The owner checks |
|---|---|---|---|---|
| 1.1 | 2 | The class `block`, and Tempo uses it | New `PanelSectionBodyBlockTests`: colour, corners, padding 8, gap 8. `CornerRuleTests` | Tempo: the same block without the thin outline |
| 1.2 | 3 | The list keeps its height (`ShownItemCount`), the inset comes from the theme | `ListBoxCMiXTests`: a resize, a detach and an attach, Escape, two times each. A list with `MinItemCount` 0. `ResizeDragTests` | The list of a color palette resizes as before |
| 1.3 | 2 | The theme `ListBoxCMiXPlain` | `ListBoxCMiXTests`: whole lines with no inset, the left edge of a line is the edge of the list | Nothing yet |
| 1.4 | 2 | The theme of `ProgressBar` | New `ProgressBarThemeTests`: the fill width at 0, 50 and 100 %, the number format, the warning colour, the same height, inset and corners as `SliderCMiX`, at most 8 visuals for each bar. `CornerPixelTests` | Nothing yet |
| 1.5 | 2 | `ButtonSort` | New tests: the states, the text at the right, no focus | Nothing yet |
| 1.6 | 3 | `GraphHistory` | New tests: the newest value at the right, all zero, one large value, fewer than 60 values | Nothing yet |

### Phase 2: The numbers of the engine

| Step | Complexity | What | Test |
|---|---|---|---|
| 2.1 | 2 | The key, its fields and its end in one script | `SyncStoreContractTests`: a field that is not written again goes away, on both stores. `RedisSyncStoreIntegrationTests`, `SyncPeerRedisOutageTests` with a real Redis |
| 2.2 | 3 | `EngineReport` and its fields, `PeerInfo.Report`, `SetReport` with its catch | `PeerInfoFieldsTests`: write and read, an older engine, bad text. `SyncPeerReportTests`. `SyncPeerSurfaceTests` gets the new members |
| 2.3 | 2 | `FrameTimes` and `MainloopQueue` | `FrameTimesTests` with a fake clock: 60 fps, one frame of 90 ms, no frame, an early read. `MainloopQueueTests` |
| 2.4 | 3 | `MachineLoad`: the card and the CPU | `MachineLoadTests`: the numbers are in their range, or empty. A missing file two times, with no second load before 60 s. A read that blocks, a stop during a read |
| 2.5 | 3 | `EngineHost` gives the report. `IsPrimary` | `EngineHostTests`: the key holds the numbers, a stop frees the card, a second start works |

After phase 2, the owner starts one engine. `redis-cli HGETALL` on its key shows the numbers. The patch does not change for this.

### Phase 3: The data in the Studio

| Step | Complexity | What | Test |
|---|---|---|---|
| 3.1 | 2 | The event `PeersListed` and `ResponseTime` | New `SyncPeerPeersListedTests`: one event for each reading, after the list is whole. The response time during a push. The event list of `SyncPeerSurfaceTests`. `OtherStudioWatcherTests` stays |
| 3.2 | 3 | `EngineLateness` | `EngineLatenessTests`, with a fake clock |
| 3.3 | 4 | `EngineList` and `EngineRow`: the memory, lost, restart, outage, other version, primary | The failure table above, with a fake clock. The sum of the 20 s |
| 3.4 | 2 | The order of `EngineList` | Each column two times, the lines with no numbers, two equal values |
| 3.5 | 3 | `TrafficHistory` and `NetworkStatus`: the facts, the middle text, one timer of 1 s | Each case of the table "What the owner sees". The constructor starts nothing. `Detach` stops the timer |
| 3.6 | 2 | The Log says when an engine is lost and when it is back | One line for each engine and each loss. An outage writes no line for an engine |
| 3.7 | 1 | `EngineListCount` in the settings | `InterfaceStateTests`: save, load, an old file with no key |

`NetworkStatus` starts beside the autosave timer in `StudioStartup.Start`, and stops with the window. Its timer posts to the UI thread and never waits.

### Phase 4: The panel

| Step | Complexity | What | Test |
|---|---|---|---|
| 4.1 | 3 | `GridEngine` and `EntryEngine` | The columns of the names and of a line are at the same place at 340, 360, 430, 530, 710 and 1000. No text is cut |
| 4.2 | 4 | `PanelNetwork`: the three blocks, the sort, the press on ×, the order that waits for the pointer | A press on each column name two times. The order does not change under the pointer. Inset 8, rows 4, blocks 8. The whole panel with 43 engines has at most 3,000 visuals |
| 4.3 | 4 | `ToolbarNetwork`: the state, the menu, the problems, `Connection...` | The tests of `SettingsSync` move here: the menu closes when the connection ends, no entry that replaces data is under the pointer. A press on `1 lost` shows and selects that engine. The middle text stays in the middle |
| 4.4 | 2 | `PanelSide` uses the two new views. The old views, converters, style and token go away with their tests | `git grep` of each old name gives nothing. The files that use the old names are in the list below |
| 4.5 | 3 | The list builds only the visible engines. Added after the measure of step 4.2: the panel opened in 213 ms | Opens in less than 100 ms. A press on a problem finds an engine that is out of view |

After step 4.2 the main agent measures with the tools of `CMiX.Studio.Avalonia.Tests/Performance`, on a quiet computer: the panel opens in less than
100 ms, a new reading and a new order take less than 16 ms. No normal test has a limit in ms, because other sessions build at the same time.
When a new order takes more than 16 ms, the lines stay and only their engines change places.

Files that name the old parts:

- Studio tests: `BadgeSyncStatusTests`, `CommandBindingTests`, `ExpanderStateTests`, `FlyoutPointerAwayTests`, `GapRuleTests`, `MainWindowLayoutTests`,
  `PanelSyncTests`, `PeerSyncStateConverterTests`, `PressReleaseTests`, `PseudoLanguageTests`, `SettingsSyncTests`, `StackGapTests`,
  `SyncPhaseToIsConnectingConverterTests`, `SyncSetupTests`, `TextBindingTests`, `TextInCodeTests`.
- UI tests: `GeometryScaleTests`, `TextBlockColumnHeaderTests`.
- Code: `Converters.axaml`, `EllipseSync.axaml`, `TextBlock.axaml`, `Geometry.axaml`, `PanelSide.axaml`.
- Documents: `docs/DEVELOPMENT.md`, `docs/sync.md`, and the example `PanelSync` in `.claude/CLAUDE.md`.

The owner checks in the Studio, with one engine and two `CMiX.Console` engines:

1. The three blocks, and the same space inside each.
2. Close one engine: after some seconds the middle says `1 lost`, and no line moves. Press it: the list shows that engine.
3. Start it again: the same line comes back.
4. Resize the list, close the Studio, open it: the height is the same.
5. Make the area narrow, then wide.

### Phase 5: The primary, the documents, the end

| Step | Complexity | What | Who |
|---|---|---|---|
| 5.1 | 2 | The patch gives `IsPrimary` to `EngineHost`: one node `SetIsPrimary` in `CoreService`, with the value of `Role`, so a change of the role reaches the Studio | The owner. The patch files have open changes, and `engine-message-plan.md` works in them |
| 5.2 | 1 | `docs/sync.md`: the fields, late, lost, the response, why the version stays, how to remove an old key. `docs/ui-library.md`: the block, the theme of `ProgressBar`, the two list themes, the sort name, the graph | A subagent |
| 5.3 | 5 | The review of the whole change, and the test suites | The main agent |

Until step 5.1, every engine is in `Others` and the top row says `No primary`. The rest of the panel works.

Tests at the end, once: Foundation, Core, UI and Studio. The Redis tests need the local Redis. They never touch the keys `cmix:default`.

## What can break

- **Old `.cmix` files:** nothing. The project does not change.
- **The patch:** the names that it uses stay (`MainloopQueue`, `Drain`, `Start`, `ServiceProvider`). `new MainloopQueue()` stays beside the new
  constructor.
- **The settings file:** an older Studio keeps the new key and does not use it.
- **`CMiX.Console`:** it has no frames and no report. Its line shows a name and a state.

## Not in this plan

- The history of each engine, its temperature, and the version of each engine.
- Several cards in one machine: the numbers are for the first card.
- The sorted column after a restart of the Studio: it starts with the names.
- A list of the expected engines. An engine that never started since the Studio started is not lost: only the number `42 running` shows it. A restart of
  the Studio forgets the lost engines. Question 6.
- A warning by sound or by mail.

## Questions for the owner

The owner said yes to every advice on 2026-12-29. All the machines at Dataland have one NVIDIA card. The first name of each line is the name.

1. An engine that nobody set up says primary, so two can say it. An engine can also have another build. May the middle show `2 primaries` and
   `1 other version`? Advice: yes.
2. The long error text of the sync has no place in the new panel. May the middle show `Sync error`, and a press opens Preferences with the full
   text? Advice: yes.
3. New words. Advice: the first of each line.
   - The numbers of an engine: `EngineReport`, `EngineNumbers`, `EngineHealth`.
   - The rule of late: `EngineLateness`, `EngineDelay`.
   - The 60 values: `TrafficHistory`, `SentHistory`.
   - The column name that sorts: `ButtonSort`, `ButtonColumn`.
   - The graph: `GraphHistory`, `GraphBars`. `Graph` becomes a kind of control name.
   - The block: the class `block`, `surface`.
4. May `SyncProtocol.Version` stay at 19? Advice: yes. The new fields are optional in both directions, as the messages of `engine-message-plan.md`.
5. Do all the machines at Dataland have one NVIDIA card? With another card, GPU and VRAM stay empty. With two cards, the numbers are of the first.
6. Must the panel also show an engine that never started? Then it needs the number of engines of the show, one field in Preferences, and it says
   `42 of 43 running`. Advice: yes, but as a small plan after this one.
7. May the Log say `DL-WALL-23 is lost.` and `DL-WALL-23 is back.`? The Log is the only sign when the panel is closed. Advice: yes (step 3.6).
