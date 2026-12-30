---
title: "The working method of CMiX with AI agents"
status: in-progress
created: 2026-12-30
summary: "Overview. The main session leads and calls agents by two written gates: research and review. Five phases, each with its own card. Phase 1 (the gates and the agents) has its full steps. No edit before the owner says go."
---

# The working method of CMiX with AI agents: overview

## Purpose

The owner is the only developer of CMiX. He builds the shows of Dataland with it, and a fault that no test shows
reaches the wall during a show. This plan sets how the main session and its agents work: a review and a search
online come when they are worth it, a part is found before it is built again, and the tokens go to the work.

The files: this overview, `2026-12-30-agent-method-phase-1.md` (the full steps of phase 1), and
`2026-12-30-agent-method-facts.md` (the proofs, the tables, and drafts for the later phases).

## The method

One real case: the plan "The Network panel shows every engine" (2026-12-29).

```
BEFORE                                    AFTER
┌───────────────────────────────┐         ┌───────────────────────────────┐
│ One session, many days:       │         │ Plan session                  │
│ the plan, each phase, other   │         │ Reads the code, runs probes   │
│ work. It passes 500k          │         └───────────────┬───────────────┘
└───────────────┬───────────────┘                         ▼
                ▼                         ┌───────────────────────────────┐
┌───────────────────────────────┐         │ Parts check: "a block with a  │
│ The mockup draws a new block  │         │ background": PanelSectionBody │
│ The owner asks "is this not   │         └───────────────┬───────────────┘
│ a shared part?"               │                         ▼
└───────────────┬───────────────┘         ┌───────────────────────────────┐
                ▼                         │ Research gate: all no         │
┌───────────────────────────────┐         │ Review gate: "Sync" yes       │
│ The owner types "search       │         │ cmix-plan-reviewer: 3 blockers│
│ online" and "review this plan"│         └───────────────┬───────────────┘
└───────────────┬───────────────┘                         ▼
                ▼                         ┌───────────────────────────────┐
┌───────────────────────────────┐         │ The owner says go             │
│ Steps go to an agent on the   │         │ One subsession per phase      │
│ model of the session          │         │ Each step: the executor, on   │
└───────────────────────────────┘         │ the tier of its complexity    │
                                          └───────────────────────────────┘
```

| Who | Tier | Model and effort | When |
|---|---|---|---|
| Main session, subsession of a phase | Standard | Opus 5.6, medium | One plan. One phase |
| `cmix-researcher` | Quick | Sonnet 5.6, medium | The research gate says yes |
| An agent for a large search that only reads | Search | Haiku 5.5, medium | A search in the code or in a log, with no choice of sources and no edit |
| `cmix-plan-reviewer` | Complex | Fable 5.2, high | The review gate advises it and the owner says yes |
| `cmix-step-executor` | Quick for 1, Standard for 2 to 4 | Sonnet 5.6, Opus 5.6 | One step, one commit |
| `parts-reviewer` (phase 2) | Standard | Opus 5.6, medium | After a large plan, or a sign over its limit |

The pattern is orchestrator and workers (Anthropic, "How we built our multi-agent research system"). It fits
research better than code, so only research and review run beside the main session. For a plan with no yes in
a gate the simplest option is good enough: the main session and the executor.

## Hard decisions

- The reviewer comes for silent faults only: faults that no build, no test and no first try in the Studio shows.
  The gate asks what the plan touches, not what kind of plan it is.
- The review gate gives an advice. No review starts without a yes of the owner.
- A saved project is not protected. The presets of the user, the sync, the VL names and the engine in a show are.
- A name that a VL patch, a preset or the wire holds changes only with a yes of the owner. A move of a message or
  a model between CMiX.Core and CMiX.Foundation changes the wire.
- Only the owner sets a tier. No file of the repository names a model version.
- The rule "No shared part for two uses" stays. The second use is one line in a list of candidates.
- A sign of the structure warns and never fails the build. A reviewer proposes and edits nothing. A new folder at
  the first level stays a question for the owner.
- Three skills at most: `cmix-plan`, `cmix-mockup`, `cmix-rename`.

## The phases

| Phase | Goal | Status |
|---|---|---|
| 1. The gates and the agents | A plan answers two gates in writing. Two new agents, the skill `cmix-plan`, tiers, eight old agents go | Done |
| 2. The life of a part | A part is found before it is built again. A part becomes shared, gets a new name and a new place by one defined action. The structure follows the code | Done |
| 3. The guards | The hook keeps the rules of a commit message. A script picks the tier 1 tests | Done |
| 4. CLAUDE.md, rule by rule | CLAUDE.md goes from 3140 to 2000 words at most, with a test of its size | Done |
| 5. One trial and the measure | Haiku 5.5 for searches: adopt or not. Eight numbers after two weeks, on 2027-01-14 | In work |

Each later phase is written as a draft at the end of the phase before it, from the lines below and from facts
section 10. Its gates are answered again then.

**Phase 2. The life of a part** (research gate: yes on 3, tools that find copies of C# and XAML. Review gate: yes
on 5, the test of the list and the script are guards)

- 2.1 `docs/parts.md`: a find-list by use ("I need", "The part"), with "Candidates" and "Refused" (complexity 3)
- 2.2 The test that keeps the list true: each name is in the code, each public control of CMiX.UI is in the list (2)
- 2.3 The parts check in `cmix-plan` and in the new skill `cmix-mockup`: use it, extend it, or new, per piece (2)
- 2.4 The skill `cmix-rename`, with "Make a part shared": four questions, then rename, move, use (2)
- 2.5 `build/structure-signs.ps1`: six signs with their limits, no token (3)
- 2.6 The agent `parts-reviewer`: copies, shared parts with a first use name, folders. It replaces `view-reviewer-reuse` (1)

**Phase 3. The guards** (research gate: all no, a probe in a scratch clone proves the hook. Review gate: yes on 5,
the script replaces a list that a person reads)

- 3.1 The hook `build/hooks/commit-msg`: one line, no trailer, no dash (2)
- 3.2 `build/select-tier1-tests.ps1`: from the changed files to the `dotnet test` lines (3)
- 3.3 The executor and CLAUDE.md use the script (1)

**Phase 4. CLAUDE.md, rule by rule** (research gate: all no, two sources of the facts file answer. Review gate:
yes on 5, a rule that leaves CLAUDE.md must have a test or a place in a skill)

- 4.1 The table for the owner: each rule is keep, shorten, move or remove (5, one session on Standard, at high effort)
- 4.2 CLAUDE.md after the table (3)
- 4.3 `AgentRulesSizeTests`, with a message that says how to correct (2)

**Phase 5. One trial and the measure** (research gate: all no. Review gate: yes on 5, the script is a measure)

- 5.1 The trial of Haiku 5.5 on ten searches with fixed answers. The pass rule is named before the run (2)
- 5.2 The script of the measure, with the values before the method (3)
- 5.3 The measure on 2027-01-14: eight numbers, before and after, in a report of ten lines (2)

## Decisions of the owner (2026-12-30)

1. The five questions of the review gate stay. The gate advises, and the owner decides each time.
2. A plan with rules and a table of cases: no review. The session walks each row, and the first step writes one test per row.
3. New plans go to `.alta/plans`. The plans of `docs/plans` stay where they are.
4. The names are `cmix-researcher` and `cmix-plan-reviewer`.
5. "No shared part for two uses": the uses of an approved plan count.
6. The main session runs on Opus. A step of 5 that cannot be split runs on Opus at high effort. Nothing starts on Fable without a yes of the owner, each time.
7. Phase 1 has no review.
8. A plan is large with more than 5 phases or more than 15 steps.
9. The three persona agents go.
10. The owner talks in one main session per plan. Each phase is a subsession. The sessions go to the archive together when the plan is done.
11. The parts reviewer works without jscpd: its proof run found more by reading.
12. Haiku does the large searches that only read, on the tier Search. It never edits. Sonnet keeps the research online.

## Not now

| Item | Reason |
|---|---|
| A script "run phase" | The method must work by hand first. A script cannot run commands in the Auto mode of Claude Code |
| A night test run | It needs a scratch copy that the Studio does not hold. A plan of its own, after the measure |
| `patch-guide` | VL.MCP.HDE is experimental. Try it first for question 3 of the review gate |
| `look-checker` | CLAUDE.md asks a plan to compare a new control with the nearest one, and `GapRuleTests` measures each view |
| A second review by default | The rule of the gate: only when a correction puts a new design into a row with a yes |
| Small Opus steps to Sonnet | 45 USD at most |
| Adaptive, or a reviewer of another model family | Only Claude Code is enabled. A new context gives the value of a review |
| Hooks of Claude Code for `sed -i`, amend and push | Not measured. The git hook works for each tool |
| A check or a rule for saved projects | The owner: old `.cmix` files can break for now |
| A generated list of parts | A use is a sentence that no code holds. A test keeps the list true |
| A sign that fails the build | No limit is clearly right |
| The skill `improve-codebase-health` at a regular time | `parts-reviewer` reads only the changed files and knows the refused candidates |
| A move of the plans of `docs/plans` | They are done or they end where they are |
| An update of `docs/ui-kit` | The rule of CLAUDE.md |

## What we learned

Phase 1:
- A step whose full text is in the plan needs no agent: the main session copies it. An agent is for a step that reads code.
- The tiers must be set before the first agent starts with `--tier`.

Phase 2:
- A proof on old code shows more than a new sample: the parts reviewer found what the owner corrected later by hand.
- A list of values in a plan names the commit and the date of each value. Facts 6.6 mixed two dates.

Phase 3:
- The table of cases did not find a wrong row of the rules: a case is needed for each document that the script names.
- A list of names in CLAUDE.md goes out of date in silence. The script stops when a test of its list does not exist.

Phase 4:
- A moved rule leaves references behind. `git grep` found two that the plan did not name: `docs/DEVELOPMENT.md` (presets) and `ARCHITECTURE.md` (naming rules).
- A rules file with a list of paths loads with the Read tool, also on the tier Quick. The proof session quoted the rule of the converters.
