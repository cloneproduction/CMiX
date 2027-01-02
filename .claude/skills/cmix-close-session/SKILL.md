---
name: cmix-close-session
description: How to close a session of CMiX, with or without a plan. Commit, push, clean up, and say if the owner can archive it. Read it when the owner agrees to close, as "looks good, close it", "commit, push, remove the scratch" or "can I archive".
---

# Close a session

Only a main session closes. A subsession reports to its parent.

## 1. What the yes covers
- The yes of the owner covers the commit, the push and the cleanup that your offer named, and nothing else.
- No offer yet: make it first (the rule in `.claude/CLAUDE.md`), and wait for the yes.
- Something new since the offer (a file, a failed test, a commit of another session to push): stop and ask.

## 2. Clean up
- Check first that no job (`alta job list`), no reminder (`alta reminder list`) and no subsession of this session still runs.
- Complete the task of this session: `alta task complete <id>`.
- Remove what this session made and nobody needs now: its scratch copies, its mockups, its worktrees and its finished plan.
  A plan in `.alta/plans` is not in git: when it is removed, it is gone.
- Until the measure of the task `qwnp` (2027-01-14) is done, keep the finished plans. Remove them at the first closing after it.
- Look at each thing before you remove it. Never remove a thing of another session. When you are not sure who made it, ask.

## 3. Commit and push
- Commit only the files of this session, by the section "Commits" of `.claude/CLAUDE.md`. The task file, and a removed file that git knows, go in the commit.
- Tests: what "Tests" of `.claude/CLAUDE.md` and section 3 of the skill `cmix-plan` ask before a push. Nothing more.
- A push sends the whole branch. Read `git log @{u}..` before the offer, and name the commits of other sessions in it.
- When the push sends commits of other sessions, or needs a long test run, the offer says so and gives the choice "commit only, push later".

## 4. The last line
A session cannot archive itself while it runs: the owner archives it. End with one line:
- `DONE: you can archive.` Then the commit, and what you removed.
- `NOT DONE:` Then the reason, and one question.
