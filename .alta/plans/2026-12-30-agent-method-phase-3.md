---
title: "Agent method, phase 3: the guards"
status: draft
created: 2026-12-30
summary: "A git hook refuses a commit message that breaks the rules. A script picks the tier 1 tests of a step from its changed files, and says which files have no test. Three commits."
---

# Phase 3. The guards

Read the overview `2026-12-30-agent-method.md` first. The first drafts are in `2026-12-30-agent-method-facts.md`, sections
10.4 and 10.5. This file corrects them.

## Purpose

The owner builds the shows of Dataland alone, and agents make the commits. A rule that a person or an agent must remember is
forgotten one day. After this phase, git keeps the rules of a commit message, and a script names the tests of each step. A
fault in a view or in the sync is then found at its step, not at the end of a plan or during a show.

## What the preparation found

| # | Found | Proof | What it changes |
|---|---|---|---|
| 1 | The commit check works: from Git Bash, from PowerShell, in a worktree, and with both line endings | A probe in a scratch repository, table in step 3.1 | No `.gitattributes` line is necessary |
| 2 | The rule is mostly kept today: 4 of the last 3000 messages have a body, none has a dash. 6 of 7814 have a trailer, the last on 2026-09-17 | `git log` | The hook is a safety, not a repair. It also lets phase 4 shorten the rules of CLAUDE.md |
| 3 | The list of tier 1 tests in CLAUDE.md has a hole: `TextLiteralTests` is not in it | `87b1d8058` changed a view. That test fails since then, and only the run of the full suite found it (task `2b2n`) | The script adds `TextLiteralTests` for each `.axaml` file |
| 4 | "`<Type>Tests` for each type that changed" finds nothing for half of the files | Of 719 changed files of the last 300 commits, 355 have a test of their name. 181 more have one to five tests that name the type, or the test of the type without `Model`. 100 have more than five. 83 have none | The script uses the tests that name the type, and says it when there is none |
| 5 | "Only documents: no test" is not true any more | `ArchitectureNamesTests` reads `ARCHITECTURE.md` and `docs/parts.md`, `PartsListTests` reads `docs/parts.md`, `PresetCoverageTests` reads `docs/plans/preset-coverage.md` | The script runs them for these documents |
| 6 | Several sessions share the checkout, so "the changed files" of git are not the files of one step | `git status` of today | The script gets the files of the step. It never takes all the changes |

## The two gates

Research gate:

| # | Question | Answer | Proof |
|---|---|---|---|
| 1 | A choice | No | One hook and one script. No product that CMiX follows has them |
| 2 | A library or a platform | No | The probe proves the hook of git on this PC |
| 3 | Published knowledge | No | The rules are those of CLAUDE.md. The facts, section 2, hold the source about checks for agents |
| 4 | The owner | No | No new request |

Review gate:

| # | Question | Answer | Proof |
|---|---|---|---|
| 1 | Presets | No | No model changes |
| 2 | Sync | No | No message changes |
| 3 | VL patches | No | No name of the code changes |
| 4 | The engine in a show | No | A hook, a script and documents |
| 5 | A new shared part | Yes | Later steps trust the script: a test that it does not name is not run |

Advice: no review. The silent fault is a file with no test and no warning. The script prints each file that it does not cover,
and the table of cases of step 3.2 is run line by line (decision 2 of the overview: rules with a table of cases need no review).

The parts check: no visible piece and no large part. `build` has two scripts of the same form, `check-patch.ps1` and
`structure-signs.ps1`. The new script takes their style.

## The names

| Name | Keep, change, add | Reason |
|---|---|---|
| `build/hooks/commit-msg` | Add | Git gives the file name. The folder is next to the scripts |
| `build/select-tier1-tests.ps1` | Add | "Tier 1" is the word of CLAUDE.md. Question 1 |
| `core.hooksPath` | Add, a setting of the clone | It holds for the checkout and for its worktrees. A branch without `build/hooks` has no check |

## The steps

| Step | What | Files | Complexity | Who | Proof |
|---|---|---|---|---|---|
| 3.1 | The check of the commit message | `build/hooks/commit-msg`, `docs/DEVELOPMENT.md` | 1 | The subsession of the phase: the text is below | The table of the step, run in a scratch repository |
| 3.2 | The script that picks the tests | `build/select-tier1-tests.ps1`, `docs/DEVELOPMENT.md` | 3 | Executor, Standard | The table of cases |
| 3.3 | The rules use the script | `.claude/CLAUDE.md`, `cmix-step-executor.md`, `cmix-plan/SKILL.md` | 1 | The subsession of the phase: the text is below | The next step of a plan runs the lines of the script |

- [ ] 3.1 `Adds the check of the commit message`
- [ ] 3.2 `Adds the script that picks the tests of a step`
- [ ] 3.3 `Uses the script for the tests of a step`

`docs/DEVELOPMENT.md` can have an open change of another session. Then the step leaves it out, and its line comes later.
The open line of step 2.5 (`structure-signs.ps1`) goes in the same place.

### Step 3.1

`build/hooks/commit-msg`, new: the text of facts 10.4, with no change. Then one command, one time per clone:

```sh
git config core.hooksPath build/hooks
```

```
# before
git commit -m "Adds the row" -m "It was missing."     the commit is made
# after
commit-msg: The message has more than one line.
Correct it: Keep the first line only. No body and no trailer.
```

The probe of 2026-12-30:

| Message | Result |
|---|---|
| One line | Accepted |
| A body, or a second line | Refused |
| A trailer, also in a revert | Refused |
| An em dash, an en dash | Refused |
| A merge, a revert with the text of git, an amend of one line | Accepted |
| From PowerShell in a worktree, with a body | Refused |

A refused commit loses nothing: the files stay changed. The check does not read the first word: 5 of the last 3000
messages do not start with a verb in "s", and a rule for that also refuses "Never writes a caption back".

### Step 3.2

`build/select-tier1-tests.ps1` prints. It runs no test, no build, and it changes nothing.

Parameters, one of the two:
- `-Files`: the files of the step, before the commit. A file that git does not know is new.
- `-Commit`: the files of one commit. It serves the proof and a check after a step.

With none of them the script prints how to call it and stops: it never takes all the changes of the checkout.

| The step holds | The script adds |
|---|---|
| A changed test class | Itself |
| A type `X` (`X.cs`, `X.axaml`) | `XTests`. Else the test of the type without `Model`. Else each test class that names `X`, five at most |
| `X` with more than five of them | The line `MANY: X, <count> test classes name it. Choose in the brief.` |
| `X` with none | The line `NO TEST: X` |
| Any `.cs` or `.axaml` file | `SizeLiteralTests`, `ColorLiteralTests`, `CaptionBindingTests`, `TestNameTests`, `XmlnsPrefixTests`, `StaticStateTests` |
| A new or moved file | `FolderTests`, `OneTypePerFileTests` |
| An `.axaml` file, or a type whose name starts with `Panel` | `GapRuleTests`, `StackGapTests`, `StitchedSettingsTests`, `PanelInspectorInsetTests` |
| An `.axaml` file | `TextLiteralTests` |
| A new or removed line with `Expander` in an `.axaml` file | `SectionColorTests`, `ExpanderLookTests`, `ExpanderStateTests` |
| A `.resx` file, or a changed line with `UiText.Of` or `{ui:Text` | `TextInCodeTests`, `StaleWordTests`, `TextLiteralTests` |
| A new control in `CMiX.UI` | `PartsListTests` |
| `ARCHITECTURE.md`, `docs/parts.md`, `docs/plans/preset-coverage.md` | The test that reads it |
| Only shader files | Only `ShaderRuleTests`, `ShaderSwitchTests`, `PresetCoverageTests` |
| Only other documents | `NO TEST NEEDED: only documents` |

The script finds the project of a test class by its file, so a moved test needs no change here. It prints one line per test
project, with the options that stop a hung test:

```
dotnet test CMiX.UI.Tests --filter "FullyQualifiedName~CardTests|..." --blame-hang --blame-hang-timeout 3m --blame-hang-dump-type none
NO TEST: EngineState
```

A test class of the table that does not exist stops the script with its name: a renamed test never leaves the list in silence.

The table of cases. The executor writes the expected lines by hand from the rules before it runs the script:

| Case | Commit | What must be there |
|---|---|---|
| The miss of the past | `87b1d8058` | `TextLiteralTests`, `EntryEngineTests`, `NetworkStatusTests`, `StaleWordTests` |
| A shared control | `b2a2533f1` | `CardTests` in CMiX.UI.Tests, `ListCardModifierTests` in the Studio tests |
| A new Core type | `836a7dd6d` | `ModulatorOutputReaderTests`, `FolderTests` and `OneTypePerFileTests`, a line for `ModulatorPlayhead` |
| Only shaders | `e62292b90` | The three shader classes and nothing more |
| A text | `d256bd34f` | `TextInCodeTests`, `StaleWordTests`, `ExpanderStateTests` |
| The document of the parts | `docs/parts.md` with `-Files` | `ArchitectureNamesTests`, `PartsListTests` |
| Only documents | `README.md` with `-Files` | `NO TEST NEEDED: only documents` |
| No parameter | | The text of how to call it |

Brief: complexity 3. Windows PowerShell 5.1. The text of a past commit comes from git, the test classes from the checkout of
today. The executor also runs the lines of the case `b2a2533f1`, to prove that `dotnet test` accepts them.

### Step 3.3

`.claude/CLAUDE.md`, Tests:

```markdown
<!-- before -->
  1. Each step: `--filter FullyQualifiedName~<Type>Tests` for every type that changed, the tests that the brief
     names, SizeLiteralTests, ColorLiteralTests, ... (ten lines, the list of the classes)
<!-- after -->
  1. Each step: run the lines that `build/select-tier1-tests.ps1 -Files <files of the step>` prints, and the tests that the
     brief names. For each line `NO TEST` or `MANY`, the brief names a test, or the report says why none is needed.
```

```markdown
<!-- before -->
     - Only documents: no test.
<!-- after -->
     - Only documents: the tests that read them, if the script names one.
```

`cmix-step-executor.md`:

```markdown
<!-- before -->
Build and test, as the brief says: the build command, the test filter. Zero errors.
<!-- after -->
Build and test: the build command of the brief, the lines of `build/select-tier1-tests.ps1 -Files <files of the step>`, and the tests that the brief adds. Report each line `NO TEST` and `MANY`. Zero errors.
```

`cmix-plan/SKILL.md`, the line of the brief of a step:

```markdown
<!-- before -->
the lines before and after from the plan, the tests.
<!-- after -->
the lines before and after from the plan, the tests that the script cannot know.
```

## Not proven

- The time that the script saves. Phase 5 measures the steps.
- Five as the limit of "test classes that name the type". It is a choice: the numbers of row 4 show that it covers 75% of the files.

## Questions for the owner

1. The name `build/select-tier1-tests.ps1`? The others are `list-tier1-tests` and `tier1-tests`. Advice: `select-tier1-tests`,
   because it chooses.
2. Set the commit check for this clone in step 3.1? It then holds for each session and for your own commits, also from Visual
   Studio. Advice: yes.
3. A review of this phase? Advice: no.
