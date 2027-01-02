---
title: "Make the patch check give a result again"
kind: problem
status: pending
created: 2027-01-01
summary: "build/check-patch.ps1 prints NOT CHECKED on an unchanged copy of the repository, so no plan can prove with it that the patch compiles."
---

## Why

On 2027-01-01 I ran `build/check-patch.ps1` in a copy of commit `dba78bf89` with no change (`git archive HEAD`). It printed
`NOT CHECKED: the log shows no result` and ended with code 2.

The compiler of vvvv (`vvvv_gamma_8.0-0497-g7911ce04b2`) reports no error of a patch. It generates the code, and the build of the entry point fails:

```
CMiX_ENGINE.vl.EntryPoint.cs(2,12): error CS0432: Alias 'e5' not found
CMiX_ENGINE.vl.EntryPoint.cs(3,12): error CS0432: Alias 'e178' not found
```

The script waits for a line `N errors in ...` with the 6 known nodes of the parent repository. That line does not come any more, so the script cannot say `OK`.
The logs are not kept: a run of the script on an unchanged copy gives them again. On 2027-01-02 the review of the plan of the Engine folder got the same two errors.

## What to do

1. Find why the entry point of `CMiX_ENGINE.vl` does not build: the two aliases, or the 6 nodes of the parent repository.
2. Make the script say `OK` when the definitions compile and only the known fault is left, and print the errors otherwise.
3. Correct the text about the script in `docs/DEVELOPMENT.md` (Repo layout) when its result changes.

## Where

`build/check-patch.ps1`, `CMiX.Engine/CMiX_ENGINE.vl`, `docs/DEVELOPMENT.md`
