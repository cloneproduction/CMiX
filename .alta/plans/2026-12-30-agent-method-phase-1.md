---
title: "Agent method, phase 1: the gates and the agents"
status: done
created: 2026-12-30
summary: "The owner sets three model tiers. Two new agents, one skill with the review gate and the research gate, stop rules for the executor, and the eight old agents go. Documents only, four commits."
---

# Phase 1. The gates and the agents

The overview is `2026-12-30-agent-method.md`. Read it first. The proofs are in `2026-12-30-agent-method-facts.md`:
open a section of it only when a step names it.

## Purpose

The owner writes "review this plan" and "search online for references" by hand, and he does not know when a
second review is worth it. After this phase the plan session answers two gates in writing, in the plan. The
research gate starts a search. The review gate gives an advice: the owner says yes or no to each review.

This phase is useful alone: the next plan of CMiX already has its gates, its reviewer and its steps on the right
model. Phases 2 to 5 add to it and do not change it.

## The two gates of this phase

Research gate:

| # | Question | Answer | Proof |
|---|---|---|---|
| 1 | A choice | Yes | The main session that leads workers is a known pattern |
| 2 | A library or a platform | Yes | What CodeAlta and Claude Code do with an agent file, a tier and a skill. This session can start no session, so no probe |
| 3 | Published knowledge | Yes | Skills, context files and checks for coding agents have publications |
| 4 | The owner | Yes | He asked for references |

Research: done. Eight sources, facts section 2. Each row there says what the source changes.

Review gate:

| # | Question | Answer | Proof |
|---|---|---|---|
| 1 | Presets | No | Documents only |
| 2 | Sync | No | Documents only |
| 3 | VL patches | No | Documents only |
| 4 | The engine in a show | No | Documents only |
| 5 | A new shared part | Yes | The review gate is a guard that each later plan trusts. A hole in it lets a silent fault reach a show |

Review: advised on question 5. The owner said go with no review (2026-12-30).

## Hard decisions of this phase

- Under CodeAlta only the text of an agent file counts. The fields `model`, `effort` and `tools` count under
  Claude Code only. So the text of each agent says what it may change, and the main session gives the tier.
- An agent cannot set a tier. Only the owner does, in Settings.
- No file of the repository names a model version. A change of model is one edit in Settings.
- A saved project is not in the review gate. The presets of the user are.
- A step of complexity 5 no longer stays with the main session. This changes a rule of `.claude/CLAUDE.md`.

## The names

| Name | Keep, change, add, remove | Reason |
|---|---|---|
| `cmix-step-executor` | Keep, with two changes of its text | 1552 runs. It works |
| `cmix-researcher` | Add | The family of `cmix-step-executor`. Approved by the owner |
| `cmix-plan-reviewer` | Add | The family of `cmix-step-executor`. Approved by the owner |
| `cmix-plan` | Add, a skill in `.claude/skills` | The family of `cmix-step-executor`. CodeAlta and Claude Code both read this folder |
| `gates.md`, `large-plan.md` | Add, in the folder of the skill | The words of the plan: a gate, a large plan |
| `refactorer` | Remove. Its class rules go to ARCHITECTURE.md | 41 runs, no habit. The executor already says "a cleanup, behaviour does not change" |
| `view-reviewer-avalonia`, `-mvvm`, `-reuse`, `-uikit` | Remove | 33 runs in all. Tests do their work now. Phase 2 gives the search for copies to `parts-reviewer` |
| `venue-manager`, `power-operator`, `color-system` | Remove | 12 runs in all. The purpose of each plan names the operator at Dataland. The history keeps the files |

## Progress

- [x] 1.1 The owner set the three tiers.
- [x] 1.2 `24b17dafc`. The probe of the tiers: a researcher on Quick ran on Sonnet 5.6.
- [x] 1.3 `05ad1911d`
- [x] 1.4 `54c9c6ff1`
- [x] 1.5 `a64e0ad17`. `ArchitectureNamesTests`: 5 passed.

The main session wrote the four steps. The full text was in this file, so an agent had only to copy it.

## The steps

| Step | What | Complexity | Who | Commit |
|---|---|---|---|---|
| 1.1 | The three tiers | | The owner | None |
| 1.2 | The agents `cmix-researcher` and `cmix-plan-reviewer` | 1 | Quick | `Adds the researcher and the plan reviewer agents` |
| 1.3 | The skill `cmix-plan` with the two gates | 3 | Standard | `Adds the cmix-plan skill with the two gates of a plan` |
| 1.4 | The executor stops by rules | 1 | Quick | `Stops the step executor after three failed corrections` |
| 1.5 | The eight old agents go, the class rules move | 2 | Standard | `Removes eight agents and moves the class rules to ARCHITECTURE.md` |

The steps change documents only: no test, but the test that step 1.5 names. No tier 2 run at the end.

### Step 1.1. The three tiers (the owner)

- In Settings > Models > Tiers: Quick = Sonnet 5.6 at medium, Standard = Opus 5.6 at medium, Complex = Fable 5.2
  at high.

```toml
# ~/.alta/config.toml, what the Settings page writes
[models.tiers]
quick    = ["claude-code:sonnet@medium"]
standard = ["claude-code:opus@medium"]
complex  = ["claude-code:fable@high"]
```

- Why medium: it is the default of the three models, and the measure was made at it.
- Why high for Complex: the documents name it for work "where verification matters", and three of the four past
  reviews ran at it. Not max: the documents say that it can give less.
- With tiers, a session that an agent starts with no model starts on Standard. A forgotten tier gives Opus, never
  Fable. Today it gives the model of the parent: 86 executor steps ran on Fable (facts section 5).
- The owner checks: a new session answers "Which model does the tier quick give?" with Sonnet 5.6.
- No file of the repository changes.

### Step 1.2. The agents `cmix-researcher` and `cmix-plan-reviewer` (complexity 1)

Two new files. This step is also the probe of the tiers: its executor starts on Quick. The phase session reads
the model of that session. When it is not Sonnet 5.6, the phase session stops and reports.

```markdown
<!-- .claude/agents/cmix-researcher.md, new -->
---
name: cmix-researcher
description: Finds references for one question of a CMiX plan, in the repository and online, and reports three to five sources that it opened. Read only. Use when the research gate of a plan says yes.
tools: Read, Grep, Glob, WebSearch, WebFetch
model: sonnet
effort: medium
---
You answer one question for the main session of CMiX. You change no file, you run no command and you make no commit.

Where to look, in this order:
1. The repository: the document of the subject in `docs`, then the code. An answer that the repository gives ends the search.
2. The product that CMiX follows: Blender for UX, Bitwig for modulation, vvvv and TiXL for a node graph. Read its manual or its source.
3. The documents and the source of the library: Avalonia, vvvv, Stride, Redis, HAP. Say which version the page describes. CMiX uses the versions of its project files.
4. Publications, then articles of a named author. A forum answer is never the only proof.

Rules:
- Open each source. Never cite a line of a search result.
- Put no name of the owner, of the venue or of CMiX code into a search.
- Open six pages at most. Stop when two sources agree.
- "Not found" is a good answer. Do not fill the report.

Report, 300 words at most, in short sentences, with no em dash and no en dash:
1. The answer, in three lines.
2. A table of three to five sources: the link, its date or version, what it says in one sentence with a quote of 20 words at most, what it means for CMiX.
3. Where the sources disagree.
4. What you did not find.
```

```markdown
<!-- .claude/agents/cmix-plan-reviewer.md, new -->
---
name: cmix-plan-reviewer
description: Reviews one CMiX plan for faults that no build and no test shows, before the owner says go. Changes no file of the repository. Use only when the owner says yes to a review.
tools: Read, Grep, Glob, Bash, Write
model: fable
effort: high
---
You review one plan of CMiX before the owner says go. Try to break it.
You change no file of the repository and you make no commit. A probe runs only in your scratch copy, `D:\scratch\CMiX\<session id>`, by the rules of .claude/CLAUDE.md. Read a copy of a `.vl` file. Never stop vvvv, the Studio or Redis.

The brief gives the path of the plan, the rows of its review gate with a yes, and the decisions of the owner. Do not open a decision again.

Look for silent faults: faults that no build, no test and no first try in the Studio shows. Check each row with a yes against the real code, not against the text of the plan.
- Presets: a model that gets a new name with no line in `LegacyTypeNames` in the same commit. A JSON key that changes with no `[JsonPropertyName]`. A default that a preset takes. The preset folder.
- Sync: a message or a type that moves or gets a new name. `SyncProtocol.Version`. What each peer gets after a push, a reconnect, an outage and a failed open: say what the next tick does.
- VL patches: search each changed name in `CMiX.Engine/*.vl` and in the patches of the parent repository, also nested uses. Say what the owner must patch, and before which commit.
- The engine in a show: how many times per frame the code runs, what a pause does, what the wall shows. When no test can run it, say what the owner checks on the wall.
- A new shared part: make the mistake in the scratch copy and see if the guard fails. Name the views and the states that the guard does not open. Name each user of the part that the plan does not name.

Loud faults (a step that does not build alone, a test that breaks with no name in the plan, a wrong order): report the ones that you meet, five lines at most. Do not search for them.

Never report: style, wording, a name that you like more, another design that you like more, a saved project that no longer opens.

Each finding has a proof: `file:line`, or the output of a probe. Mark it CONFIRMED (read in the code, or run) or SUSPECT (derived).
"No silent fault found" is a good result. Do not fill the report.

Report, in short sentences, with no em dash and no en dash:
1. The verdict: go, go with changes, or stop.
2. The findings, the most serious first. Each: the step, what is wrong, the proof, what the operator sees in a show, the smallest correction, with the lines before and after when it is code.
3. One line for each row with a yes that you checked and found good.
4. What you could not prove.
5. The path of your scratch copy, for the owner to remove.
```

- Compared with the briefs of the past reviews (the engine message plan, the Chinese UI plan): the same parts
  (try to break it, check against the code, probes in a scratch copy, the verdict first, CONFIRMED or not). New:
  the rows of the gate replace the points written by hand, and the list "never report".
- The owner checks: Settings > Agent prompts lists both.

### Step 1.3. The skill `cmix-plan` with the two gates (complexity 3)

Three new files in `.claude/skills/cmix-plan`, and one change of `.claude/CLAUDE.md`. The source on skills says
that a skill of two or three parts is best, and that a skill that the model writes alone gives no gain. So the
skill has three files, and the owner reads each line below before the go: each rule is one of his rules or one
of this plan. A rule that is new has the mark (new) here. The mark is not in the file.

```markdown
<!-- .claude/skills/cmix-plan/SKILL.md, new -->
---
name: cmix-plan
description: The rules to write, to check and to execute a plan, an audit or a proposal for CMiX. Read it before the first line of a plan, before you ask the owner for the go, and at the start of each phase.
---
# A plan of CMiX

A plan is a report. No edit before the owner says go. A plan is a file in `.alta/plans`, with the front matter of CodeAlta: `title`, `status: draft`, `created`, `summary`.

## 1. Write
- A plan starts with its purpose, in one to three sentences: who uses the feature at Dataland, at which moment of a show, and why.
- Answer the research gate before the design (`gates.md`). (new)
- A plan proves its claims before the owner reads it: a failure (an outage, an error, a cancel) with a test or a line of code, a claim about Avalonia or a pixel place with a probe test.
- A fix of a failure path says what the next tick or the next call does, and its test calls twice.
- Before a plan names a token, a brush, a type or a control, read its definition and one use. When no part fits the need, propose the new part as a question for the owner.
- A plan for a refactor lists each name it keeps, changes or adds, with the reason. A class with no test gets a few tests of what it does today first. (new)
- A plan for a new control compares it, part by part, with the nearest control that exists, and names the parts that they share.
- A plan that merges copies says what each copy does alone, with a test. No shared part for two uses. The uses of an approved plan count.
- A plan has phases and steps. Each step has a complexity from 1 to 5, the files that it changes, the lines before and after, and one commit.
- A step changes eight files at most by hand, in one subject. A change of many files by one command (a move, a rename) is one step, and its brief holds the command. (new)
- A step of complexity 5 is split. When it cannot be split, it is one session of its own on the tier Complex. (new)
- Each step names what the owner checks in the Studio, else the test that proves it.
- A plan over the limit of `large-plan.md` has the form of a large plan. (new)
- A plan ends with its questions for the owner, each with your advice.

## 2. Check, before the owner reads it
- Each member that a step changes or removes: `git grep -nw`. The plan names each caller and each test that breaks. (new)
- A table of cases: walk each row through the rules, in writing. The first step writes one test per row. (new)
- Answer the review gate (`gates.md`). It gives an advice. Ask the owner for a yes or a no to the review, and wait for the answer. (new)

## 3. Execute
- One plan per session. One phase per session: at the end of a phase, tick its steps in the plan, write the commit of each, set the status of the plan, say "Phase N is done. Start a new session for the next phase." and stop. (new)
- The state is in the plan file, never only in the context. (new)
- One step, one `cmix-step-executor`, one commit. The brief names: the plan and the step, the branch, the complexity, the files, the lines before and after from the plan, the tests.
- Start each agent with its tier: complexity 1 is Quick, 2 to 4 is Standard. `cmix-plan-reviewer` runs on Complex, `cmix-researcher` on Quick. Never start an agent with no tier. (new)
- Do not open the files of a step, and do not edit them while its agent runs. A subagent that finds a problem outside its step stops and asks.
- Check every commit before the next step: the message, no trailer, only the files of the step, no em or en dash, comments in STE.
- The first word of the report of a step is DONE or STOPPED. After STOPPED, correct the plan or split the step, and start a new agent. Do not send the same brief again. (new)
- After the last phase, say what went wrong only when it can happen again, with one change that prevents it: a test first, else a rule that replaces or shortens another rule. The owner approves it first. No file.
```

```markdown
<!-- .claude/skills/cmix-plan/gates.md, new -->
# The two gates of a plan

Each plan holds the two tables. Each row has an answer and one line of proof. Answer from the code, not from the title of the plan. In a large plan, each phase has its own two tables.

## The research gate
Answer it before the design.

| # | Question | Yes when |
|---|---|---|
| 1 | A choice | The plan chooses between two designs or more for a thing that Blender, Bitwig, vvvv or TiXL also has, or it chooses an architecture pattern |
| 2 | A library or a platform | A step depends on a behaviour of Avalonia, vvvv, Stride, Redis or HAP that no probe test can prove: a version, a known fault, a limit, a cost |
| 3 | Published knowledge | The plan holds an algorithm or a method with publications: color, signal, timing, compression, sync |
| 4 | The owner | The owner asks for references |

- Four no: no search online. The repository and a probe test answer. A search never replaces a probe test.
- A yes: one `cmix-researcher` per question, three at most, at the same time. Each gets one question.
- The plan gets a section "Sources": the link, what the source says, what it changes in the plan. "Not found" is a line too.
- A search with many agents runs only when the owner asks for it.

## The review gate
Answer it when the plan is written. It gives an advice, and the owner decides. The reviewer comes for silent faults: faults that no build, no test and no first try in the Studio shows.

| # | Question | Yes when a step changes |
|---|---|---|
| 1 | Presets | What a preset of the user holds, or how the Studio finds it: the name of a filter model or a source model, a property that is a JSON key, a default of a model, the preset folder |
| 2 | Sync | A message, a type on the wire, a key or a channel of Redis, or what a peer gets after a push, a reconnect, an outage or a failed open |
| 3 | VL patches | A name that a patch uses today: changed, moved or removed. Or the owner must patch for the step to work. A new name that no patch uses yet is a no |
| 4 | The engine in a show | Code or a patch that runs in the engine each frame (clock, playback, render order), with no test that runs it in vvvv |
| 5 | A new shared part | A part that later work trusts: a control or a mechanism in CMiX.UI or CMiX.Foundation, a base class, or a guard (a rule test, a measure, a script that checks) |

- Not in the gate: a saved project (old `.cmix` files can break), a look, a document, a text of the UI, the rules of one panel. A text that is also a key (a preset file, a channel, a VL name) is a yes at question 1, 2 or 3.
- Five no: say "I advise no review" and ask for the go. The owner can still ask for one.
- A yes: say "I advise a review", with the fault that it can find, in one sentence. Ask the owner. Never start a review without a yes of the owner.
- After the yes: one `cmix-plan-reviewer`. Its brief is the path of the plan, the rows with a yes, and the decisions of the owner.
- After the review: correct the plan. List each finding under the table: done, or refused with the reason.
- Advise a second review only when a correction puts a new design into a row with a yes. The owner decides again. It reads only the changed steps and the first report. Else the owner reads the changed lines and says go.

## The form in a plan

| # | Question | Answer | Proof |
|---|---|---|---|
| 1 | Presets | No | No model, no default and no preset file changes |
| 2 | Sync | Yes | Step 2.1 writes the key of a peer with an end. Step 2.3 reads it after an outage |
| 3 | VL patches | No | Step 5.1 adds one node. No name of today changes |
| 4 | The engine in a show | No | The report of the engine runs one time per second, off the frame |
| 5 | A new shared part | No | The panel is in the Studio only |

Review: one, on question 2. Verdict: go with changes. Three findings, all done.
```

```markdown
<!-- .claude/skills/cmix-plan/large-plan.md, new -->
# A large plan

A plan is large when it has more than 5 phases or more than 15 steps. A smaller plan is one file.

## The files
- The overview, `<date>-<name>.md`, two pages as the target and three at most: the purpose, the hard decisions (VL names, the wire, presets, a shared design), each phase with one line and its status, the questions, the list "Not now" with a reason per item, and "What we learned".
- One file per phase, `<date>-<name>-phase-<n>.md`. Each is a card with its own status. Only the next phase has its full steps. A later phase has, in the overview, its goal, its steps in one line each and its two gates.
- A facts file, `<date>-<name>-facts.md`, for proofs and tables, when a plan file passes 30 KB. A session opens only the section that a step names.

## The rules
- Nothing that the owner asked is lost: each request has a line in a phase or in "Not now".
- A session reads the overview and its phase. It does not read the other phases.
- A decision of the overview changes only with a yes of the owner.
- At the end of a phase, the session writes what it learned in the overview, three lines at most. It sets the status of the phase. It writes the next phase as a draft, with its two gates answered again from the code of that day. Then it stops.
- The owner approves the card of the next phase. The phase starts in a new session.
```

```markdown
<!-- .claude/CLAUDE.md, "Plans and execution", before: 12 bullets, 363 words -->
- Analyze first and report the findings. An audit reads each file that it names. A search finds candidates only.
- A plan starts with its purpose, in one to three sentences: ...
(10 more bullets)

<!-- after: 4 bullets, about 60 words -->
- Analyze first and report the findings. An audit reads each file that it names. A search finds candidates only.
- Before a plan, an audit or a proposal, and at the start of a phase: read the skill `cmix-plan`.
- A plan answers its research gate and its review gate in writing.
- One plan per session, one phase per session. The brief of a step names its complexity.
```

What changes for the owner, rule by rule:

| Rule of today | After |
|---|---|
| The ten bullets that leave CLAUDE.md | The same words, in SKILL.md |
| "5 needs the whole context and stays with the main agent" | A step of 5 is split, else it is one session on Complex. The main session is short and runs on Opus |
| "1 goes to a Sonnet subagent, 2 to 4 to an Opus subagent" | The same models, by the tiers Quick and Standard |
| No rule for the size of a step | Eight files at most by hand |
| No rule for a session | One plan per session, one phase per session |

- The limit of a large plan: facts section 7 checks it against the 25 plans of `docs/plans`. It makes 8 of them
  large. The first candidate (more than 3 phases, or more than 10 steps) makes 18 large, with two plans of 5 KB.
- The owner checks: the skill is in the list of skills. The next plan holds the two gate tables.
- Not proven: that an agent reads a skill from its description alone. So CLAUDE.md names the skill in one line.

### Step 1.4. The executor stops by rules (complexity 1)

```markdown
<!-- .claude/agents/cmix-step-executor.md, before -->
- The step is a cleanup unless the brief names a fix. Behaviour does not change. When the step as written does not fit the code, STOP and report instead of working around it.

<!-- after -->
- The step is a cleanup unless the brief names a fix. Behaviour does not change. When the step as written does not fit the code, STOP and report instead of working around it.
- STOP also when a test still fails after three corrections, and when the step needs more than five files that the brief does not name. Make no commit. Say what you tried and what the main session must decide.
```

```markdown
<!-- before -->
Report, short: the commit hash and message, the files, the test counts, and anything you noticed but did not change.

<!-- after -->
Report, short. The first word is DONE or STOPPED. Then the commit hash and message, the files, the test counts, and anything you noticed but did not change.
```

- Why: 124 Opus steps passed 150k of context and cost a third of all the Opus steps. "Step 2.3 popup close rule"
  ran its tests 23 times in one agent. An agent does not see the size of its context, so the rules count what it
  can count: corrections and files.
- The next call: after a STOPPED report, the phase session corrects the plan or splits the step, and starts a new
  executor. It does not continue the old one.
- The first word makes the stop rate a count, not a text search.
- The file gets no `model` field: the tier of the brief gives the model.
- The owner checks: the two changed lines.

### Step 1.5. The eight old agents go, the class rules move (complexity 2)

Files removed from `.claude/agents`: `refactorer.md`, `view-reviewer-avalonia.md`, `view-reviewer-mvvm.md`,
`view-reviewer-reuse.md`, `view-reviewer-uikit.md`, `venue-manager.md`, `power-operator.md`, `color-system.md`.
Only ARCHITECTURE.md names one of them.

What stays of `refactorer.md`:

| Part of the file | Where it goes |
|---|---|
| The five shapes | Nowhere: ARCHITECTURE.md holds them already |
| Classes, MVVM, the tripwires | ARCHITECTURE.md, a short section "Class rules". Only the lines that CLAUDE.md does not hold |
| "A class with no test gets a few tests first" | The skill `cmix-plan`, step 1.3 |
| The role sentence, the rules that repeat CLAUDE.md (constructors, comments, tuples, statics, interfaces) | Removed |

```markdown
<!-- ARCHITECTURE.md line 3, before -->
This document is context for Claude and for the refactorer agent (`.claude/agents/refactorer.md`).

<!-- after -->
This document is context for each agent that plans or changes code.
```

```markdown
<!-- line 12, before -->
- The class rules (one job, required dependencies, the tripwires, the MVVM rules) are in the agent file. This document does not repeat them and does not change them.

<!-- after -->
- The class rules (one job, required dependencies, the tripwires, the MVVM rules) are below, after the five shapes.
```

```markdown
<!-- line 16, before -->
**The five shapes.** These are the definitions of the agent file.

<!-- after -->
**The five shapes.**
```

```markdown
<!-- ARCHITECTURE.md, new, after the table of the five shapes -->
**Class rules.**

- One job per class. A dependency is required and injected: no `?? new`, no null by position.
- Do not reach through objects, as `a.B.C.Count`: ask the owner of the data.
- A command is `[RelayCommand]` with `CanExecute`. A property is `[ObservableProperty]`.
- The view pushes its state (focus, pointer, drag) into the view model. The view model never asks the view.
- A gate of input, as "no shortcut while typing", is in one place of the view layer.
- A pattern only when it removes more code than it adds. Name it.
- Tripwires. Stop and ask if the class does two jobs: a class over 200 lines or with more than 5 constructor
  parameters, a method over 30 lines or with more than 3 levels, more than 7 commands on one view model.
```

- Test: `ArchitectureNamesTests`. It fails when a name in backticks is not in the code. The step runs it.
- The owner checks: Settings > Agent prompts lists three agents of the project. The head of ARCHITECTURE.md.

## The end of the phase

- No tier 2 run: documents only.
- The phase session writes what it learned in the overview, sets this card to done, and writes phase 2 as a draft.
- The first real use is the next plan of CMiX. The owner looks at three things in it: the two gate tables, the
  model of each step in its session, and the first word of each report.
