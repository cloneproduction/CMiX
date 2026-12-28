# Plan: Errors that close the Studio, and two MVVM fixes

## Purpose

An operator at Dataland uses the Studio during a show. An error in a copy, a paste or a project command must not close it:
the error goes to the log, and the show goes on. The plan also corrects the drop of a video on an Image, and takes the
window buttons out of the main view model.

It comes from the MVVM audit of the commands, the properties and the views (findings 1, 2, 3 and 7), 2026-12-28.

Status: done on 2026-12-28. The five steps are committed.

## What was found

Each claim was run on 2026-12-28 in a scratch copy, as a probe. The probes are not in the repository. The steps add the real tests.

| Claim | Proof |
|---|---|
| A clipboard that fails in Copy of a value menu throws on the UI thread. | A probe test with a clipboard that throws. |
| Such an error closes a real Windows application. | A small Avalonia 11.3.23 program with no safety net: it ends with an error code. |
| With a handler on `Dispatcher.UIThread.UnhandledException`, the application stays open, also at the second error. | The same program with the handler: two errors, still open. |
| **The safety net has a limit.** An error thrown directly inside a Windows message is not caught, and the application closes. | The same program with an error in a message handler. |
| An error in the dialog of Open Project reaches the safety net two times out of two, and the command works again after it. | A probe test with a dialog that throws. |
| A video of the assets, dropped on the box of an Image, writes the video path, and the Image has no asset. | A probe test. |
| A drop of that video together with a good image also ignores the good image. | The same probe test. |

The safety net covers async commands, timers and posted work: all of the findings 1 and 2. It does not cover an error that a
click handler throws at once. For those, the Studio closes and writes a crash copy, as today.

## Decision on the design

Two layers, and each has one job:

1. The clipboard catches its own error. A busy clipboard is a normal event: it gives one line in the log and no crash copy.
2. The safety net catches the rest: New, Open, Recover, Save As, Pull, Browse and the close of the window.

The project commands get no catch of their own. The reads and the writes of the files already have one, with their own text. A
second catch around each command gives the same line as the safety net, in six places.

Pattern: a global exception handler at the edge of the application. Reference: `Dispatcher.UnhandledException` of WPF and Avalonia.

## Names

| Name | Change | Reason |
|---|---|---|
| `CrashSave` | Keeps its name | It already handles each error that no code catches. |
| `ClipboardText` | New, static, in `CMiX.UI/Values` next to `IValueClipboard` | Reads and writes the text of the clipboard. Other candidates: `ClipboardAccess`, `TextClipboard`. |
| `ClipboardText.FailedEvent` | New routed event | The same way as `NumericInput.EvaluationFailedEvent`: CMiX.UI does not know the log. |
| `ClipboardErrorWatcher` | New, in `Shell/Logs` | The family of `ExpressionErrorWatcher`. |
| `ValueMenu.ClipboardProperty` | Moves to `ClipboardText` | The curve, the log and the IP box use the same clipboard, so a test can replace it in each. |
| `WindowCommands` | Keeps its name, moves from `Main` to `MainWindow` | It acts on the window. `PanelFocus` is already held this way. |

## Phase 1: The errors

### Step 1. The safety net (complexity 3)

`CrashSave.Install` also listens to the UI thread. The footer shows the error. The Studio stays open.

```csharp
// before
AppDomain.CurrentDomain.UnhandledException += (_, e) => Handle(e.ExceptionObject);

// after: one more line, and one method
Dispatcher.UIThread.UnhandledException += (_, e) => e.Handled = HandleOnUiThread(e.Exception);
```

- The first error writes the crash line, the crash copy and one line in the log.
- **The next error:** within 10 seconds it only counts in the log and writes no crash copy. Else an error in a timer writes the
  project many times each second, and the UI stops.
- An error before the main window opens still ends the Studio. Else a Studio with no window keeps running.
- The text is `Unexpected error: {0}`, with its Chinese text in the same commit.

Tests, in `CrashSaveTests`: two errors give one copy and one log entry with the count 2. An error after 10 seconds gives a new
copy. An error of the dialog in Open Project leaves the command on, two times.

### Step 2. The clipboard (complexity 3)

One part reads and writes the clipboard for the value menu, the curve keys, the IP box and the Copy of the log.

```csharp
// before, in the log list
await clipboard.SetTextAsync(entry.Text);

// after
await ClipboardText.WriteAsync(this, entry.Text);
```

- A failure raises the event, and the log shows `The clipboard is busy: {0}`. The value does not change.
- **The next Copy or Paste** tries again: nothing is kept from the failure.
- When the menu opens and the clipboard cannot be read, Paste stays grey and nothing goes to the log.
- The IP box is also in the Preferences window. The watcher must get its event there too: the step proves it with a test.

Tests: a clipboard that throws, for each of the four users, two times each.

### Step 3. The working rule (complexity 1)

`CLAUDE.md`, before:

> An async command and an `async void` method catch their errors and write them to the `Log`.

After:

> A failure that can be expected (a file, Redis, the clipboard) is caught where it happens and goes to the `Log` with its own
> text. `CrashSave` logs each other error of an async command.

## Phase 2: The two fixes

### Step 4. The drop of a video on an Image (complexity 1)

```csharp
// before, AssetSelector
if (existing is not null)
    return existing;

// after
if (existing is not null)
    return Takes(existing) ? existing : null;
```

```csharp
// before, ComboBoxAssetPath
assetSelector.Asset = first;
assetSelector.FilePath.Value = first.FilePath;

// after: the setter of Asset already writes the path
assetSelector.Asset = first;
```

Tests: a known video on an Image keeps the path. A known video with a good image takes the image. An image on a Video still gives
its folder.

### Step 5. The window buttons (complexity 2)

```csharp
// before, Main
public Views.Shell.Windows.WindowCommands WindowCommands { get; }

// after, MainWindow
public WindowCommands WindowCommands { get; } = new();
```

```xml
<!-- before -->
<Windows:ToolbarWindow DataContext="{Binding WindowCommands}" />
<!-- after -->
<Windows:ToolbarWindow DataContext="{Binding #mainWindow.WindowCommands}" />
```

`Main` loses one constructor parameter, and the container loses one registration.

Test: `Show_TheWindowButtons_HoldTheWindowCommands` reads the commands of the window.

## What the owner checks in the Studio

1. Copy and Paste of a value, from the menu and in a curve.
2. Copy of a line in the Log window.
3. Paste of an address in the IP box of Preferences.
4. Drop a video of the assets on the box of an Image: nothing changes. Drop an image: the Image shows it.
5. Minimize, maximize and close with the buttons, and a double click on the title bar.

## Tests at the end

Each step runs its own tests (tier 1). The end of the plan runs the UI, Core and Studio suites once: the steps change CMiX.UI,
CMiX.Core and the Studio.

No saved file, no preset and no message changes. `SyncProtocol.Version` stays.
