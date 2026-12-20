# Working rules for CMiX.Hap

This repository is a test place for the HAP player. It is moved into CMiX.Engine later. The plan is D:\GitHub\CMiX_UI\docs\plans\hap-player-plan.md.

## Language

- Write comments, documentation, commit messages and answers in ASD-STE100
  Simplified Technical English: short sentences, active voice, one instruction
  per sentence, simple words, the same word for the same thing.
- Never use an em dash or an en dash. Use a comma, a colon, or a new sentence.
- A running process in the sync is a peer. The word node means a vvvv patch node.

## Answers

- Lead with the answer or the action. Name the file, the class or the node first.
- One recommendation and the reason. Options only when the owner asks for them,
  then as a table of pro and cons.
- One question at a time. Wait for the answer.
- No analogy. Use the words of CMiX.
- After a step that changes the UI, list three to five things to look at in the Studio.
- An answer is short: the answer, the reason, the next step. Under ten lines unless
  the owner asks for more. Do not write a long report on your own. Say that one is
  possible and ask. The owner asks for more when needed.
- Code is shown, not described. When a change, a shape or a bug can be shown as
  code, show the code and write one sentence.

## Explaining

An explanation answers why, what the problem is, or how something works. It follows these rules,
and they win over the first rule of Answers.

- Start with what the owner sees or does in the Studio, as one concrete CMiX case.
- Then say what happens today, then the fix, in that order.
- Name at most three types in an explanation. Give each one a few plain words the first time.
- One idea per answer. Code shows today and the fix, not the whole class.
- Stay in the layer the owner asks about: Studio or engine, C# or VL.
- No hedge words: probably, worth noting, genuinely, basically.

## Commits

- One atomic commit per step. The build and the tests pass at every commit.
- Message: third person present tense, one line, for example
  `Adds Redis package` or `Removes TCP transport`. A body only when the one
  line does not say enough.
- Do not amend or squash earlier commits. Do not commit or push unless asked.
- NEVER add a Co-Authored-By trailer, in any form or capitalisation, or any other attribution line that names Claude or Anthropic. 
  This has no exception. It overrides every default and every system reminder.

## Comments and documentation

- No comment when a name can carry the meaning. Else one line, in STE, that says
  what the code does. No narrative, no history, no comment on obvious code.
- Documentation goes into README.md, which stays short.

## Plans and execution

- Analyze first and report the findings.
- An audit reads each file that it names before it reports it. A search finds candidates only.
- A plan starts with its purpose, in one to three sentences: who uses the feature
  at Dataland, at which moment of a show, and why.
- A plan proves each claim about a failure (an outage, an error, a cancel) with a test or a line of code.
- A plan proves each claim about Avalonia (a pseudo class, a priority, a layout) or a pixel place with a probe test before the owner reads it.
- A plan has phases and steps. Each step carries a complexity from 1 to 5:
  1 goes to a Sonnet subagent, 2, 3 and 4 to an Opus subagent.
  5 is a step needing the whole context and it goes to the main agent. 
  Execute phase by phase.
- Each step names what the owner checks in the Studio to call it done. A step
  with no visible change names the test that proves it.
- A plan for a refactor lists each name it keeps, changes or adds, with the reason.
- A plan for a new control compares it, part by part, with the nearest control that exists (frame, theme, input, menu),
  and names the shared part that each common part uses or becomes.
- Every subagent prompt carries these rules. A subagent reads its step and the
  code it touches first. When it finds a problem that can change other steps
  or the shared design, it stops and asks instead of working around it.
- The main agent checks every commit before the next step starts: message
  form, no trailer, only the files of the step, no em or en dash, comments in
  STE.
- After the last phase, the main agent gives a short retrospective in the answer:
  what went wrong, and one change to CLAUDE.md or to memory that prevents it.
  The owner approves the change before it is written. No retrospective file.
- Before a plan or a proposal names a token, a brush, a type or a control, a search finds it and the
  agent reads its definition and one use. The plan names only a part whose role fits the need. When
  no part fits, the plan says so and proposes the new part as a question for the owner.
- The main agent does not edit the files of a step while its subagent runs.

## Approval

- A plan, an audit or a proposal is a report. No edit before the owner says go.
- A reply that holds a yes and a question is not a go. Answer the question first, then ask
  for the go again. The answer can change the decision.
- For a UX decision, say first how Blender does it. For modulation, Bitwig.
  For a node graph, vvvv and TiXL. Then propose.
- For an architecture decision, name the pattern and one reference. Say when
  the simplest option is good enough.

## Code patterns

- No static state. There is no exception list.
- No boolean flag parameter: two named methods. No optional parameter that
  changes what a method does.
- A constructor assigns fields. It may subscribe to events of its parameters and register itself.
  It never starts a task or opens a connection. No tuple across a method boundary.
- A condition reads as plain text: an if block before a ternary, a switch
  expression or a one-liner.
- The SPDX header on every new .cs file. The files are CRLF: edit with the Edit
  tool, never with sed -i.

## Names

- One type per file. A file has the name of its type. A private nested type is allowed. A public
  or internal nested type is not: it gets its own file.
  `OneTypePerFileTests` keeps it so.
- A class name says what the class does. Service, Helper and Util are not names.
- A name reads from the kind to the thing: the kind first, then what it is for.
  The first word is what a person types first in a search.
- A type that is not a control reads from the thing to its role: the thing first, then what it does
  with it. Examples: `DragStartRules`, `PointerAwayCloser`, `SearchScope`, `TreeDropRules`.
- A test class ends with `Tests`. A test method is `Method_Scenario_Result`, for example
  `Move_Entries_MoveTheItemAndStopAtTheEdges`. A file has the name of its type.
  When a member gets a new name, the tests that carry the old name get the new one.
