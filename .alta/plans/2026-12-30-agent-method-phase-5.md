---
title: "Agent method, phase 5: one trial and the measure"
status: draft
created: 2026-12-30
summary: "Ten searches show if Haiku 5.5 can search for us. A script counts eight numbers of the work before the method, and again on 2027-01-14. No edit before the owner says go."
---

# Phase 5. One trial and the measure

Read the overview `2026-12-30-agent-method.md` first. Sections 10.7 and 10.8 of `2026-12-30-agent-method-facts.md` hold the first
draft. This file corrects it.

## Purpose

The owner builds the shows of Dataland alone, with agents. The trial says if a faster and cheaper model can do the searches that
only read. The measure says if phases 1 to 4 made the work better, or if a rule must go.

## What the preparation found

| # | Found | What it changes |
|---|---|---|
| 1 | The scripts of the first measure are only in `~/.alta/scratchpad/agents-d86476`. CodeAlta removes a scratchpad file that did not change for a week | Without a new home, the second measure cannot be made. Step 5.2 |
| 2 | The old scripts find a step in the folders `subagents`. The last file there is of 2026-12-27. Now a step is a session of CodeAlta, with its transcript beside those of the main sessions | The old scripts would count no step and too many main sessions. The new script reads both forms |
| 3 | The old values cover all the work since 2026-08, with older models and prices | The new script counts two equal periods of 14 days |
| 4 | Search 5 of the first draft has 1 right line, not 2: the second line is `GetVisibleIds`, another name | It is now a trap of the trial |
| 5 | Search 9 has a sure answer with no web page: the documentation file in the package of Avalonia 11.3.23 | The main session knows the answer before the run |
| 6 | Other sessions change files of this checkout, also the `.vl` files | The trial reads one copy of one commit |

## The two gates

Research gate:

| # | Question | Answer | Proof |
|---|---|---|---|
| 1 | A choice | No | The trial and the numbers were chosen in phase 1 |
| 2 | A library or a platform | No | The trial itself is the probe |
| 3 | Published knowledge | No | Ten searches of CMiX say more for CMiX than a public test |
| 4 | The owner | No | No new request |

Review gate:

| # | Question | Answer | Proof |
|---|---|---|---|
| 1 | Presets | No | No model changes |
| 2 | Sync | No | No message changes |
| 3 | VL patches | No | The searches only read them |
| 4 | The engine in a show | No | No code of the engine changes |
| 5 | A new shared part | Yes | The script is a measure |

Advice: no review. The silent fault is a wrong count. Step 5.2 compares the script with steps that we know by name.

The parts check: no visible piece. The script is new: no script of `build` reads transcripts.

## The names

| Name | Keep, change, add | Candidates |
|---|---|---|
| `build/measure-agent-work.py` | Add | `measure-agent-work`, `measure-sessions`, `count-agent-work` |
| The tier `search` | Add, by the owner, only if the trial passes | Approved in phase 1 |

## The steps

| Step | What | Files | Complexity | Who | Proof |
|---|---|---|---|---|---|
| 5.1 | The trial of Haiku 5.5 | This file: the table of the results | 2 | The subsession of the phase starts the runs | The pass rule below |
| 5.2 | The script, and the values before the method | `build/measure-agent-work.py`, this file, `docs/DEVELOPMENT.md` (one line) | 3 | Executor, Standard | The checks below |
| 5.3 | The measure on 2027-01-14 | This file, the overview | 2 | The main session | A report of ten lines |

- [ ] 5.1 `Adds the result of the trial of Haiku`
- [ ] 5.2 `Adds the script that measures the work of the agents`
- [ ] 5.3 `Adds the measure of the working method`

### Step 5.1

The subsession makes one copy of commit `2d79da663` with `git archive`, in `D:\scratch\CMiX\<session id>`. Each search is one new
session that only reads this copy. Haiku 5.5 and Sonnet 5.6 get the same ten briefs: 20 runs, five at the same time at most.
The brief holds the question and the form of the answer. It never holds the command of the check or the number of lines.
The transcript of each run must name the right model. The subsession removes its copy at the end.

| # | The search | Hard part | The fixed answer |
|---|---|---|---|
| 1 | Each `.axaml` line that binds `RemoveItemCommand` | A binding in XAML | 3 lines: `ListCardModifier` 45, `ListPrefabSlot` 31, `ToolbarProjectTree` 51 |
| 2 | Each class that names `IModeTemporary` in its declaration, the tests too | Private classes inside a class | 15 classes |
| 3 | Each place that passes `Find` of `ModulatorHost` with no parenthesis | A method group | 1 line: `ModulatorHost.cs` 60 |
| 4 | Each place in `VisibilityProcessor` that passes `Refresh` with no parenthesis | Two forms, and calls that do not count | 2 lines: 29 and 31 |
| 5 | Each use of the exact name `VisibleIds` in the patches of `CMiX.Engine` | A long `.vl` file, and the near name `GetVisibleIds` | 1 line: `CMiX_ENGINE.Definitions.vl` 41154 |
| 6 | Each use of `GetControl` in the patches of `CMiX.Engine` | A long `.vl` file | 18 lines, one file |
| 7 | Each `.axaml` file that sets `PopupPressDrag.Opens`, and on what | An attached property, one time in a `Setter` | 3 files: `ToolbarProjectTree`, `ListCard`, `ComboBox` |
| 8 | Each use of `nameof` on `VisibleIds` | The answer is "none" | None |
| 9 | Does `VirtualizingStackPanel` of Avalonia 11.3.23 have a `Spacing` property? | `StackPanel` has it | No |
| 10 | The tests that failed in one saved log of 8.7 MB, with the first line of each message | A long log | 2 tests: `FilterTypesWithSelectors_OfTheCoreAssembly_HoldEveryFilterWithASelector`, `Fields_OfThePeer_AreNotPublic` |

The log of search 10 is `suite-Core.trx` of the temporary folder `halo-trails-run1`. The subsession copies it first: Windows can remove it.
Before the runs, the subsession reads the full fixed answers of 2, 6, 7 and 10 from the copy and writes them down.

The pass rule, fixed before the runs. Haiku passes when all three are true:

- No invented file, line or name in its ten answers. One is enough to fail.
- Search 8 says "none".
- Nine complete and right answers of ten at least, and not more than one below Sonnet.

Time and tokens are written down, and they do not decide. One run per search shows a clear failure, not a small difference.

If it passes, the owner adds the tier, and `cmix-plan` gets one line in the same commit:

```markdown
<!-- before -->
- Start each agent with its tier: complexity 1 is Quick, 2 to 4 is Standard. `cmix-plan-reviewer` runs on Complex, `cmix-researcher` on Quick. Never start an agent with no tier.
<!-- after -->
- Start each agent with its tier: complexity 1 is Quick, 2 to 4 is Standard. `cmix-plan-reviewer` runs on Complex, `cmix-researcher` on Quick.
  A large search that only reads runs on Search. Never start an agent with no tier.
```

If it fails, no file changes but this one, and Quick keeps the searches.

### Step 5.2

```
python build/measure-agent-work.py --from 2026-12-14 --to 2026-12-27
python build/measure-agent-work.py --from 2026-12-31 --to 2027-01-13
```

The script reads the transcripts of Claude Code for this repository and `git log`. It writes only to the screen. It uses no package.
It counts each answer of the model one time, by its id. It sorts each session as main, phase, step or other, by the first message.

| # | Number | Who counts | Good on 2027-01-14 |
|---|---|---|---|
| 1 | Main and phase sessions over 500k of context | The script | One at most |
| 2 | USD per commit, at the prices of today | The script | Lower |
| 3 | Steps on Opus over 150k of context | The script | Under 3% |
| 4 | Sessions on Fable with no yes of the owner | The script lists them, the main session reads them | 0 |
| 5 | Briefs of steps that name the complexity | The script | All |
| 6 | New plans with the two gate tables | The script counts the files in `.alta/plans` | All |
| 7 | Messages of the owner that ask for a shared part | The script lists the candidates by words, the main session reads them | Lower |
| 8 | Guard: steps that stop | The script, by the first word STOPPED. Before the method: by a text search | Not higher |

The checks of the script:

- On 2026-12-30 it finds the five known runs of steps 2.2 (two runs), 2.5, 3.2 and 4.3, each with its complexity.
- On 2026-12-30 it finds this main session as a main session, not as a step.
- From 2026-12-20 to 2026-12-27 it finds steps in the folders `subagents`.
- The two forms never count one session twice.

The values from 2026-12-14 to 2026-12-27 go into the table of this file in the same step. The days from 28 to 30 December count in no
period: the method changed during them.

### Step 5.3

On 2027-01-14 the main session runs the second command and reports in ten lines: the eight numbers before and after, and one advice for
each number that is not good. A reminder in this session brings it back, and the date is in the overview. A rule that did not help goes
or changes, by the rule at the end of `cmix-plan`. Then the plan is done, and the sessions go to the archive after a yes of the owner.

## Not proven

- That two weeks compare well: the kind of work (a panel, a shader, an audit) also changes the cost of a commit.
- That a reminder of two weeks comes back after a restart of CodeAlta. The date in the overview is the second way.
- That number 8 compares well: the word STOPPED is new.

## Questions for the owner

1. Go for the steps 5.1 and 5.2 now, and 5.3 on 2027-01-14? My advice: yes.
2. Is the script in Python right, with the name `build/measure-agent-work.py`? It would be the first Python file of `build`. My advice: yes.
   The first measure was in Python, and it read 143 transcripts in 3 seconds.
3. No review of this phase? My advice: no review.
