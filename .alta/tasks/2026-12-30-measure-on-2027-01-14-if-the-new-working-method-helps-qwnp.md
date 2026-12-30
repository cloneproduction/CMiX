---
title: "Measure on 2027-01-14 if the new working method helps"
kind: improvement
status: pending
created: 2026-12-30
summary: "Count the eight numbers of the work of the agents again on 2027-01-14 or later, and compare them with the values before the method. A rule that did not help changes or goes."
---

## Why

The working method with AI agents changed on 2026-12-30: the skills `cmix-plan`, `cmix-mockup` and `cmix-rename`, the shorter `CLAUDE.md`, the tiers, the commit hook. Nothing shows yet that the work became better. Do not start this task before 2027-01-14.

The values before the method, from 2026-12-14 to 2026-12-27:

| # | Number | Before | Good |
|---|---|---|---|
| 1 | Main and phase sessions over 500k of context | 0 of 56 | One at most |
| 2 | USD per commit | 1.97 (2418 USD, 1229 commits) | Lower |
| 3 | Steps on Opus over 150k of context | 52 of 478 (10.9%) | Under 3% |
| 4 | Agents on Fable with no yes of the owner | 18, of 110 on Fable | 0 |
| 5 | Briefs of steps that name the complexity | 16 of 635 (2.5%) | All |
| 6 | New plans with the two gate tables | No plan in the period | All |
| 7 | Messages of the owner that ask for a shared part | 56, of 77 candidates | Lower |
| 8 | Steps that stop | 5 of 635 by the first word STOPPED, 26 by the text search | Not higher |

## What to do

1. Run `python build/measure-agent-work.py --from 2026-12-31 --to 2027-01-13`.
2. Number 4: the script lists the agents on Fable. For each one, read the last message of the owner before it that names Fable. No request of the owner counts as "no yes". A main session on Fable does not count: the transcript does not say who chose its model.
3. Number 7: the script lists the candidates. Read each one. It counts when the owner asks for a part, a token or a mechanism that is shared or used again, asks if one exists, or chooses the shared solution. Another meaning of the word does not count.
4. Number 6 counts only the plans that are still in `.alta/plans`. Look in `git log` for the plans that were deleted.
5. Report to the owner in ten lines: before, after, and one advice for each number that is not good. The kind of work also changes the cost of a commit: say so.
6. Look if the tier Search (Haiku, large searches that only read) was used, and if an answer was wrong.
7. A rule that did not help goes or changes, after a yes of the owner.

## Where

`build/measure-agent-work.py`, `.claude/skills/cmix-plan/SKILL.md`, `.claude/CLAUDE.md`
