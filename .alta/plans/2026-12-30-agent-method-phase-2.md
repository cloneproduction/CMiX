---
title: "Agent method, phase 2: the life of a part"
status: draft
created: 2026-12-30
summary: "A list of parts by use, a check of the parts in each plan and mockup, one defined action that makes a part shared, a script that warns when the structure no longer fits, and one agent that looks for copies. Six commits."
---

# Phase 2. The life of a part

Read the overview `2026-12-30-agent-method.md` first. The texts to start from are in
`2026-12-30-agent-method-facts.md`, sections 10.1 to 10.3. Open a section only when a step names it.

## Purpose

The owner adds large parts to CMiX, as a timeline with cues for the shows at Dataland. Today the owner must
notice that a part exists already, that a name is too narrow, or that a folder no longer fits. After this phase
the plan session finds the part before it builds, and a script warns about the structure.

## The two gates

Research gate:

| # | Question | Answer | Proof |
|---|---|---|---|
| 1 | A choice | No | The design is in the facts, sections 6 and 10 |
| 2 | A library or a platform | No | A script and a test over text files |
| 3 | Published knowledge | Yes | Tools that find copies of C# and XAML have publications |
| 4 | The owner | No | No new request |

Research: one `cmix-researcher`. "Which tool finds copies in C# and in XAML, free, from the command line?"
Not run yet. Its answer changes only step 2.6.

Review gate:

| # | Question | Answer | Proof |
|---|---|---|---|
| 1 | Presets | No | No model changes |
| 2 | Sync | No | No message changes |
| 3 | VL patches | No | No name of the code changes |
| 4 | The engine in a show | No | Documents, one test and one script |
| 5 | A new shared part | Yes | The test of the list and the script are guards |

Advice: a review is not worth its cost here, although row 5 is a yes. A hole in these guards gives a copy or a
wrong folder, never a fault in a show. The owner decides.

## The names

| Name | Keep, change, add | Reason |
|---|---|---|
| `docs/parts.md` | Add | The word "part" of the rules. Question 1 |
| `cmix-rename`, `cmix-mockup` | Add, two skills | The family of `cmix-plan` |
| `cmix-parts-reviewer` | Add | The facts say `parts-reviewer`. The family is `cmix-` |
| `build/structure-signs.ps1` | Add | Next to `build/check-patch.ps1`. Question 1 |
| `ArchitectureNamesTests` | Keep | It takes a second document |

## The steps

| Step | What | Files | Complexity | Proof |
|---|---|---|---|---|
| 2.1 | The list of parts by use, from facts 10.1. Each row is read in the code first | `docs/parts.md`, `CLAUDE.md` (the list of documents) | 3 | The owner reads the rows |
| 2.2 | The test that keeps the list true | `ArchitectureNamesTests`, one new test in `CMiX.UI.Tests` | 2 | A wrong name and a control that is not in the list each fail the test |
| 2.3 | The parts check in `cmix-plan`, and the skill `cmix-mockup` | `SKILL.md` of each, the mockup rules of `CLAUDE.md` | 2 | The next mockup starts with its table of parts |
| 2.4 | The skill `cmix-rename`, with "Make a part shared" from facts 10.2 | `SKILL.md`, "How to rename" of `CLAUDE.md` | 2 | The case `Timebase` of facts 6.2 gives the same name and place |
| 2.5 | The script with the six signs of facts 6.6 | `build/structure-signs.ps1`, `docs/DEVELOPMENT.md` | 3 | Its values on the commit of 2026-11-23 agree with the table |
| 2.6 | The agent, from facts 10.3 | `cmix-parts-reviewer.md` | 1 | One run that finds the texture input of facts 6.1 on the commit before it |

The heart of step 2.3, in the skill `cmix-plan`:

```markdown
<!-- before: no such rule -->
<!-- after -->
- The parts check comes before the design. One row for each new visible piece and each new large part, with the nearest part of `docs/parts.md` and one answer: use it, extend it, or new, with the reason.
- A second use of the same code adds one line to "Candidates" of `docs/parts.md`. The third use makes the part shared (skill `cmix-rename`).
```

The heart of step 2.2:

```csharp
// before
[Fact]
public void Names_OfTheDocument_ExistInTheCode()

// after
[Theory]
[InlineData("ARCHITECTURE.md")]
[InlineData("docs/parts.md")]
public void Names_OfTheDocument_ExistInTheCode(string path)
```

The session of this phase writes the other lines before and after, and asks the owner for the go on them.

## Questions for the owner

1. The names `docs/parts.md` and `build/structure-signs.ps1`? Advice: yes to both.
2. A review of this phase? Advice: no.
3. Must each public control of CMiX.UI be in the list, or in a list "not a part" with a reason? Advice: yes. Else the
   list is out of date in a month.
