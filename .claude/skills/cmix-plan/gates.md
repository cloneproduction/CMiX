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
