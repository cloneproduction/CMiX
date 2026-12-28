---
title: "Keep the old settings file when a write fails"
kind: problem
status: pending
created: 2026-12-28
summary: "A settings or shortcut file is emptied before the new text is written. A full disk or a lost drive can leave it cut, and the Studio then starts with the default settings."
---

## Why

`JsonSettingsFile.Save` uses `File.WriteAllText`, which empties the file before it writes. When the write then fails, the old settings are gone, and `Load` gives the defaults for a broken file. This was read in the code, not run.

`StudioSettingsFile.Save` also sets `lastText` before the write. After a failed write, `SaveCurrent` sees no change and does not try again.

## What to do

- Write to a temp file next to it, then move it over the old file, as `ProjectSerializer` does for a project.
- Set `lastText` after the write.
- Test: a write that fails keeps the old file, and the next `SaveCurrent` writes. The test calls twice.

## Where

- `CMiX.Studio.Avalonia/Shell/Settings/JsonSettingsFile.cs`, `Save`
- `CMiX.Studio.Avalonia/Shell/Settings/StudioSettingsFile.cs`, `Save`
- `CMiX.Core/Persistence/ProjectSerializer.cs:35`, the example
