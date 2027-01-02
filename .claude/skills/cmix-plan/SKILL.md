---
name: cmix-plan
description: The rules to write, to check and to execute a plan, an audit or a proposal for CMiX. Read it before the first line of a plan, before you ask the owner for the go, and at the start of each phase.
---
# A plan of CMiX

A plan is a report. No edit before the owner says go. A plan is a file in `.alta/plans`, with the front matter of CodeAlta: `title`, `status: draft`, `created`, `summary`.

## 1. Write
- A plan starts with its purpose, in one to three sentences: who uses the feature at Dataland, at which moment of a show, and why.
- Answer the research gate before the design (`gates.md`).
- The parts check comes before the design. One row for each new visible piece and each new large part (a model, a list, an editor, the commands), with the nearest part of `docs/parts.md` and one answer: use it, extend it, or new, with the reason. Read the part before you trust the row.
- A second use of the same code is a copy, and adds one line to "Candidates" of `docs/parts.md`. The third use makes the part shared (skill `cmix-rename`).
- A plan proves its claims before the owner reads it: a failure (an outage, an error, a cancel) with a test or a line of code, a claim about Avalonia or a pixel place with a probe test.
- A fix of a failure path says what the next tick or the next call does, and its test calls twice.
- Before a plan names a token, a brush, a type or a control, read its definition and one use. When no part fits the need, propose the new part as a question for the owner.
- A plan for a refactor lists each name it keeps, changes or adds, with the reason. A class with no test gets a few tests of what it does today first.
- A plan for a new control compares it, part by part, with the nearest control that exists, and names the parts that they share.
- A plan that merges copies says what each copy does alone, with a test. No shared part for two uses. The uses of an approved plan count.
- A plan has phases and steps. Each step has a complexity from 1 to 5, the files that it changes, the lines before and after, and one commit.
- A step changes eight files at most by hand, in one subject. A change of many files by one command (a move, a rename) is one step, and its brief holds the command.
- A step of complexity 5 is split. When it cannot be split, it is one session of its own on the tier Standard, at high effort.
- Nothing starts on the tier Complex without a yes of the owner, each time.
- Each step names what the owner checks in the Studio, else the test that proves it.
- A plan over the limit of `large-plan.md` has the form of a large plan.
- A plan ends with its questions for the owner, each with your advice.

## 2. Check, before the owner reads it
- Each member that a step changes or removes: `git grep -nw`. The plan names each caller and each test that breaks.
- A table of cases: walk each row through the rules, in writing. Each row names its test in full:
  `git grep` finds the one that exists, and the first step writes each other one.
- Answer the review gate (`gates.md`). It gives an advice. Ask the owner for a yes or a no to the review, and wait for the answer.

## 3. Execute
- One main session per plan: the owner talks only there. Each phase is one subsession of it, on the tier Standard. The main session reads no code of a phase.
- After a yes of the owner, the main session starts the phase: `alta session create --tier standard`, then the phase and the answers of the owner in its brief. Two phases never run at the same time.
- One "go, do all phases" of the owner counts for every phase that is left, also in a large plan. The main session starts the next phase by itself. It stops only for a question (the one of the review gate too), a failure, or a check in the Studio that the next phase depends on.
- The subsession of the phase starts the agents of the steps. It never asks the owner: with a question, it stops and reports the question to the main session, which asks the owner and sends the answer back.
- At the end of a phase, its subsession ticks the steps in the plan, writes the commit of each, sets the status, and reports in ten lines at most: what changed, the test counts, what the owner checks in the Studio, the questions of the next phase.
- When the plan is done, follow `cmix-close-session`.
- The state is in the plan file, never only in the context.
- One step, one `cmix-step-executor`, one commit. The brief names: the plan and the step, the branch, the complexity, the files, the lines before and after from the plan, the tests that the script cannot know.
- Start each agent with its tier: complexity 1 is Quick, 2 to 4 is Standard. `cmix-plan-reviewer` runs on Complex, `cmix-researcher` on Quick.
  A large search that only reads runs on Search. Never start an agent with no tier.
- Do not open the files of a step, and do not edit them while its agent runs. A subagent that finds a problem outside its step stops and asks.
- Check every commit before the next step: the message, no trailer, only the files of the step, no em or en dash, comments in STE.
- The first word of the report of a step is DONE or STOPPED. After STOPPED, correct the plan or split the step, and start a new agent. Do not send the same brief again.
- End of a plan: commit, then `build/run-suites.ps1 -Suites <suites>` with only the suites that the changed files can break.
  Before a push: the same, for all the files since the last push. This rule wins over an older plan.
  - Start it as a CodeAlta job, else as a background command, with a limit of two hours. Then end your turn: the result brings you back.
  - Sessions share one run. The script waits, and gives the result of a run that holds your commit. It tests no open change.
  - A red test is yours when the result names your commit. When it names another commit, report it to the owner.
    When it names a range or no commit, read the failure first.
  - `UNSTABLE` is a test that failed, then passed alone. The suite is green. Report the test, and propose a task if none exists.
  - `NOT COMPLETE`: report the reason.
  - A test that needs a `CMIX_` variable is not in the shared run: run its class alone.

  The suites that the changed files can break:
  - Only documents: the tests that read them, if the script names one.
  - Shader files: the three shader test classes (ShaderRuleTests, ShaderSwitchTests, PresetCoverageTests), no suite.
  - CMiX.UI or the Studio: UI and Studio.
  - CMiX.Core: Core and Studio.
  - CMiX.Foundation: Foundation, Core and Studio.
  - CMiX.Hap: Hap, Core and Studio.
- At the end of a plan, run `build/structure-signs.ps1` one time. Report each warning in one line. A warning stops nothing.
- Advise one `cmix-parts-reviewer` after a large plan, or when a sign passes its limit, and not more than one time in two weeks otherwise. It runs on Standard. The owner decides.
- After the last phase, say what went wrong only when it can happen again, with one change that prevents it: a test first, else a rule that replaces or shortens another rule. The owner approves it first. No file.
