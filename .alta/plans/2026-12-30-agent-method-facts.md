# Facts of the plan "The working method of CMiX with AI agents"

This file is not a plan. It holds what was measured, read or tried for the overview
(`2026-12-30-agent-method.md`) and for phase 1 (`2026-12-30-agent-method-phase-1.md`). Section 10 holds drafts
for the later phases: they are material, and no step is approved by them.

"The measure" is the count of the local transcripts since 2026-08 by the parent session. Its money is the API list
price of the tokens: a unit to compare, not a bill. I did not count it again.

## 1. The facts that the repository can answer

| Claim | Proof | Result |
|---|---|---|
| `.claude/CLAUDE.md` has 3140 words, and Names is its largest section with 745 | `wc -w`, and a count per heading | Right |
| CodeAlta has no tier | `alta model resolve --tier standard` answers "The standard tier has no model". `~/.alta/config.toml` holds only providers | Right |
| CodeAlta has no automation, snippet, script or prompt of the owner | `automations.json` has no run. The folders `prompts`, `scripts` and `snippets` of `~/.alta` do not exist | Right |
| The plans folder is the default | No `[work_items]` in a `config.toml`. `.alta/plans` did not exist before this plan. `docs/plans` holds 28 files. The history holds 31 more that the owner removed | Right |
| ARCHITECTURE.md line 3 names the refactorer agent | Lines 3, 12 and 16 point to the agent file. Line 12 says that the class rules are only there | Wrong in part: three lines, and a removal loses the class rules |
| An agent file works in two ways | CodeAlta guide, Agent prompts: "the `tools`, `model` and other fields of the file are for Claude Code and are not used". Claude Code documents, Subagents: `model`, `effort`, `tools`, `maxTurns` and `autoCompactWindow` are fields of the file | Right |
| A sub-agent of CodeAlta takes the model of its parent when the brief names none | CodeAlta guide, Code Mode, `agent()`: "It runs on the model and the reasoning effort of the session that runs the script, unless a `tier`, a `model` or a `reasoning` effort names another" | New. The likely cause of 86 executor steps on Fable |
| The past reviews ran with no agent file | Four reviews in CodeAlta: prompt `default`, Fable 5.2, effort high in three, 8 to 18 minutes, 34 to 93 tool calls. Each brief was written by hand | New |
| Tests already do the work of the four `view-reviewer` agents | A wrong name in a binding (compiled bindings, done 2026-12-28), a size (`SizeLiteralTests`), a copy of a style (`StyleCopyTests`), a namespace (`FolderTests`) | New |
| `docs/ui-library.md` has 6687 words | 6832 today. It orders the controls by the kind of data that they edit | Right, and it grew |
| The row for the block existed before the owner asked | `.claude/rules/ui.md`: "A place that shows the view of an item: `PanelSectionBody`". Its header loads it for `.axaml` files and view code only, so not for an HTML mockup | New. It is why the mockup did not find the part |
| The plans "status footer" and "curve" | Not in `docs/plans` and not in its history. `footer-key-hints-plan.md` holds no word of the sync | Not checked |
| Sonnet has half the price of Opus. The prices of Haiku 5.5 and Sonnet 5.6 | From the brief | Not checked |

## 2. Sources

The parent session opened the first seven. I opened only the two pages of Claude Code.

| Source | What it says | What it changes in the plan |
|---|---|---|
| https://arxiv.org/abs/2602.12670 | Curated skills raise success from 33.9% to 50.5%. Skills of two or three modules are best. Skills that the model writes alone give no gain | Three skills, three parts each, made from the rules that the owner wrote |
| https://arxiv.org/abs/2602.11988 | A context file does not raise success in general and adds over 20% cost. It helps for practices that are not standard | CLAUDE.md keeps what an agent cannot guess, with a size limit |
| https://martinfowler.com/articles/sensors-for-coding-agents.html | Agents skip a check unless reminded. An error message that says how to correct works. A repeated review of modularity gave the most | The hook, the test picker, the signs, the regular review of the parts |
| https://arxiv.org/abs/2605.02741 | The volume of code predicts structural decay | The signs of the structure, and one number in the measure |
| https://code.claude.com/docs/en/best-practices | A rule with no exception is a hook. A reviewer always finds something: tell it to skip style. One task per session | The hook, the brief of the reviewer, short sessions |
| https://code.claude.com/docs/en/model-config | Opus for most coding, Sonnet for well scoped tasks, Fable for the hardest. Medium is the default effort of Opus 5.5 and later, Sonnet 5.5 and later, and Fable 5.2. High is for work "where verification matters". Max "may show diminishing returns" | The tiers and the effort per agent |
| https://www.anthropic.com/engineering/multi-agent-research-system | Several agents fit research, less so code | Only research and review run beside the main session |
| https://code.claude.com/docs/en/sub-agents | The fields of an agent file, with `effort`, `maxTurns` and `autoCompactWindow` | The headers of the agent files |

## 3. The test of the review gate on past plans

The five questions are in phase 1, step 1.3. The correction of the owner is in this count: a broken saved project
is not a fault that makes a review worth it.

Thirteen plans have a review with a known result. I read seven results in CodeAlta (rows 7 to 13). Rows 1 to 6
come from the measure.

| # | Plan | Yes | Gate | What the review found | Was the gate right |
|---|---|---|---|---|---|
| 1 | Step modulator | 2, 3, 4 | Calls | The `LegacyTypeNames` line one commit late: a saved project, not counted | Not proven: no other silent fault is known |
| 2 | VL interfaces | 3 | Calls | VL systems deleted while nested in use | Yes |
| 3 | Preset list | 1 | Calls | Presets change because a default changed | Yes |
| 4 | Video player merge | 1, 3, 4 | Calls | A binding in XAML with no build error | Yes |
| 5 | Status footer | 2, from its finding | Calls | A failed open pushes an empty project to the peers | Yes. The plan file is not in the repository |
| 6 | HAP anchor sync | 2, 3, 4 | Calls | Two reviews. I did not read the findings | Called. A second one only by the rule of the gate |
| 7 | Network panel | 2 | Calls | A short outage shows many engines as Lost. Old numbers show as new. A crash line in an outage | Yes |
| 8 | Engine message | 2, 3, 4 | Calls | An LFO in Seconds plays two times too fast when one value uses it | Yes |
| 9 | Chinese UI | 5, and a text that is a key | Calls | The guard has holes: an English word ships and no test fails. A translated text loses the saved preview source | Yes |
| 10 | UI spacing | 5 | Calls | The check opens too few views in one state: "green proves nothing" | Yes |
| 11 | Studio speed (the measure) | 5 | Calls | Three rows measure another thing than their name. Timers do not run with no window | Yes |
| 12 | Add menu | None | No call | Eight faults: a test of its step 4.1 fails, a step does not build, the rules do not give the case table | Yes by the rule: all are loud. The cost is stops and a plan to correct |
| 13 | Shortcut keyboard | None | No call | No probe for the page height, three tests break with no name, a press does not pick as the table says | The same |

Five more plans have no known review. The gate answers only:

| # | Plan | Yes | Gate |
|---|---|---|---|
| 14 | Studio speed fixes | 4 (`ProjectSyncTarget` also runs in the engine), 5 (`ContentControlInTurn`) | Calls |
| 15 | Value labels | 1 (`Label` on a value of a model), 3 | Calls |
| 16 | Color Matrix transform | 1 (a preset gets a new name), 3 (five pins become one) | Calls |
| 17 | Panel keys | None | No call |
| 18 | Error net | None | No call |

What the test says:

- With a known review: the gate calls 11 of 13. Nine of the 11 reviews found a silent fault that counts. One is not
  proven (row 1), one is not read (row 6).
- The gate does not call 2 of 13. Both reviews found real faults, and no silent one.
- The first form of the gate said "no review for a look". Row 10 shows the risk: a look plan that adds a guard needs
  a review. So question 5 names the guard, and no question names a kind of plan.
- In all 18 rows the gate calls 14. The sample holds mostly plans with risk. Expect the reviewer for about two
  plans of three. That is right for CMiX: most of its plans touch the sync, a patch or the engine.
- A review costs little: 36 reviews cost 109 USD, about 1% of all the tokens, 2.79 USD at the median. The gate does
  not save money. It saves the time of the owner, it ends the second review by habit, and it tells the reviewer
  where to look.
- Rows 12 and 13 are plans with rules and a table of cases. Their faults are loud, and they still cost work. The
  remedy is the self check of `cmix-plan`: walk each row through the rules, and write one test per row first.

## 4. A check of the research gate on six past plans

| Plan | Yes | What the plan holds today |
|---|---|---|
| Step modulator | 1 | Bitwig, Elektron, Blender |
| Footer key hints | 1 | Bitwig, Blender, a pattern |
| Value labels | 1 | JUCE, VST3, Unity, TouchDesigner, vvvv |
| Studio speed fixes | None | Probe tests for every claim about Avalonia |
| Error net | None | Probe tests |
| Compiled bindings | None | Probe tests |

## 5. Where the tokens go

| Part | USD | Share |
|---|---|---|
| Main sessions | 6870 | 68% |
| Executor steps | 1900 | 19% |
| Other sub-agents | 1263 | 12% |
| Reviews of plans | 109 | 1% |

The rule "1 to Sonnet, 2 to 4 to Opus" is right, and it is not where the tokens go. The gains, largest first:

| Gain | Proof | How |
|---|---|---|
| Short main sessions | 27 of 269 sessions hold 62% of the cache reads. A turn at 500k of context reads 500k tokens again | One plan per session, one phase per session |
| Small steps | 124 Opus steps over 150k cost 529 USD: 10% of the Opus steps, a third of their cost | A size limit in the plan, and stop rules in the executor |
| No step on Fable by accident | 86 steps ran on Fable for 242 USD, at about two times the median of Opus. The rule sends no step to Fable | The tiers. The brief names the complexity |
| Small Opus steps to Sonnet | 197 steps cost 89 USD | Nothing. The gain is 45 USD at most |
| Fewer reviews | 109 USD in all | Nothing for money |

Where I differ from the first proposals:

1. "Fable for 5" does not stay with the main session. The main session is short and runs on Opus, so "the whole
   context" is the plan file. A step of complexity 5 is split first. When it cannot be split, it is one session of
   its own on Complex, with the plan as its brief.
2. The 86 Fable steps are a fault of the setup, not a choice. Not proven: the measure can read the 86 briefs.
3. A stop "at a context limit" is not possible as written: an agent does not see the size of its context. The
   stop rules use what it can count: failed test runs and files.
4. "No review for a look" was wrong (section 3, row 10).
5. The gate does not make reviews rare. It calls for about two plans of three.

The tiers: I agree with Quick = Sonnet 5.6, Standard = Opus 5.6, Complex = Fable 5.2, and I add the effort: medium,
medium, high. Medium is the default of the three models, and the measure was made at it. High for the reviewer: the
documents name it for work "where verification matters", and three of the four past reviews ran at it. With tiers,
a session that an agent starts with no model starts on Standard (guide, Model tiers): a forgotten tier gives Opus.

## 6. The life of a part

### 6.1 The test of the parts check on three past cases

| Case | What was built | The part that existed | The answer of the parts check | Would it have found the part |
|---|---|---|---|---|
| The block (`23ba803a2`, 2026-12-29) | The mockup of the Network panel drew a block with a background | `PanelSectionBody`, the body inside each expander and each card | Extend it: the class `block`, 7 lines of style | Yes, with a find-list by use. The row exists in `.claude/rules/ui.md`, which does not load for a mockup |
| The texture input of a filter view (`SelectorTexture`, `1cc2409b8`, 2026-12-08) | Each filter view with a texture wrote the same input | No part. The commit changed 15 files, 173 lines out and 133 in | Second view: new, a copy, one line in the candidates. Third view: make a part shared | Yes at the third view, because the list of candidates counts the uses. Nobody counted them |
| The frame of a graph (`GraphFrame`, `2e9e06b36`, 2026-12-18) | `EditorSteps` drew its frame as `EditorCurve`, then `GraphBands` did | No part | Second use: a candidate. Third use: shared | Yes at the third use. The Step modulator plan had a table of parts, with no row for the frame: the check must name each visible piece |

### 6.2 A real case of "a part becomes shared": `Timebase`

| Time | Commit | What |
|---|---|---|
| 12-17 16:39 | `44904a909` | The Curve modulator gets its time unit, with the name of its first use: `CurveTimebase` |
| 12-17 21:51 | `6b9f73aa2` | Renames `CurveTimebase` to `Timebase`, "the unit of time of a modulator" |
| 12-17 21:54 | `039f987b1` | Moves the Timebase and the Seconds of the Curve modulator into a `Timing` part |
| 12-17 22:18, 22:24 | `fdd133466`, `30475cb30` | The LFO and the Random use it: the second and the third use. `BeatLFO` and `BeatRandom` go |
| 12-18 10:45 | `0328f0ad2` | Moves `Timebase` to Tempo, next to `Timing` |
| 12-18 11:04 | `956e0bc92` | Renames `BeatTimedModulatorBase` to `TimedModulatorBase` |

The four questions of "Make a part shared", on this case:

1. The same thing? Yes: beats or seconds, for each modulator that plays in time.
2. Its name without its first use? `Timebase`.
3. Where? It is a subject, so CMiX.Core, in the folder of its word: Tempo.
4. The old copies? `BeatLFO` and `BeatRandom` merge into `LFO` and `Random`.

The history did rename, use, then move one day later. The method does rename, move, use: the callers change one
time less. The engine patch held the name, so the owner had to patch: question 3 of the review gate.

### 6.3 The imagined timeline, with the parts of today

A parts check for a timeline with cues. The plan session reads each named part before it trusts a row.

| New piece | The nearest part | Answer | Reason |
|---|---|---|---|
| The track area: a time ruler, bands, a playhead line | `GraphFrame`, `EditorGraphBase`, the playhead line of `EditorCurve` | Use the frame. Extend the base | A track is a graph over time |
| A cue that the user drags in time | The drag of a point in `EditorCurve`, `DragRun`, `ValueKeyHints` | Use | The same gesture, the same keys |
| The list of tracks: add, remove, move | `ListCard`, `ListBoxReorder`, `PrefabManager` | Use | The list verbs and the undo steps exist |
| The time: beats or seconds, play, pause | `Timing`, `Timebase`, `MasterBeat`, and `ClockLFO` in the engine | Use | It is the same clock. `Timebase` says "of a modulator" in its comment only |
| The sync of an edit of a cue | `EditSync` | Use | The base of the curve, step and ramp sync |
| The playhead of a video | `Playhead` of CMiX.Hap | Not the same thing | It anchors a clip. It only looks the same |
| The models `Timeline`, `Track`, `Cue`, and their views | None | New | Named for their first use, not general in advance |

If the timeline then needs the base of the timed modulators, `TimedModulatorBase` has a name of its first use:
"Make a part shared" answers its four questions before the timeline uses it.

### 6.4 What a test can find, and what needs an agent

| What | A test or the script | An agent |
|---|---|---|
| A name of the find-list that the code does not have | A test, as `ArchitectureNamesTests` | |
| A new control of CMiX.UI that is not in the find-list | A test | |
| A type of CMiX.UI that uses CMiX.Core | `LibraryBoundaryTests`, it exists | |
| A type in the folder of one subject that two other subjects or more use | The script warns | Judges: shared, or only used |
| A shared part whose name starts with the word of its first use, as `CurveTimebase` used by the LFO | The script warns: users outside the family of that word | Judges |
| The same markup or the same code in three places | No cheap test. A tool is a question for the researcher | Finds it in the changed files |
| The same thing, or the same look today | | The agent proposes, the owner decides |

### 6.5 The past reorganizations

| Reorganization | When | The sign that the owner saw | What a script shows before it | Size |
|---|---|---|---|---|
| The `Services` folder of the Studio is split | Plan 11-24, done 11-29 | 20 files with four jobs | In 11-01 to 11-23: 65% of the changes of `Services` also change `ViewModels` (22 times) | 294 of 913 commits of that week start with Moves, Renames, Splits, Merges or Removes |
| The Studio folders and the Core folders. `ViewModels` goes | Audit 12-04, last move 12-11 | Five cases that the owner named: a type in the wrong folder, the root of Core | On 11-23: `ViewModels/Tree` and `Views/Tree` change together 52 times. 17 files at the root of CMiX.Core. The word `Modifiers` in 7 folders of Core | 260 of 1015 commits of that week |
| The split of the large view folders | By 12-18 | Too many files in one folder | On 11-23: `Views/Modulation` 51 files, `Views/Tree` 48, `ViewModels/Tree` 39 | Part of the rows above |
| `PanelAreas.cs` is split | After 12-04 | One class too long | On 12-03: 1007 lines. Today 369 | |
| CMiX.Foundation | 12-19 | A design decision: a type with no subject | No sign of this list | 107 commits on that day |

From week 47 to week 51 the history holds 361 commits that start with "Moves". Before, a week held 16 at most.
The signs were there three weeks before the first plan.

### 6.6 The signs, with the values of today

A sign warns. It does not fail the build: no limit below is clearly right.

| Sign | Did it warn in the past cases | Today | Warns at |
|---|---|---|---|
| Files directly in one folder that is not one family of types | Yes: 53, 48, 39 | 36 (`ControlThemes`), 32 (`Views/Tree`). The families `Filters` (172, 137) and `Sources` (62, 54) are not counted | 40 |
| Files at the root of a project | Yes: 17 in CMiX.Core | Core 0, CMiX.UI 2, Studio 3, Foundation 6 | 8 |
| One folder word in three places or more of one project | Yes: `Modifiers` in 7 | None | 3 |
| A file over 400 lines | Yes: 1007 | 8 files. The largest: `EditorCurve` 862, `RenderStepProcessor` 802, `PopupSession` 656, `ListGroupedSearch` 553 | A new file over 400, or 100 lines more since the last review |
| Two folders that change together, not a model folder and its view folder | Yes: the two pairs above | One pair: `Views/Assets/Mesh` and `Views/Entities`, 11 times in 14 days, 65% | Over half of the changes of the smaller folder, 10 times in 14 days |
| A type with no user in its own folder and most users in one other folder | In part. It named `BeatSteps`, `FloatRange` and `ColorSliderBehavior`, which moved later. It missed `IItemList` and `SortableObservableCollection`, which the owner named | 39. Most are the enums of `CMiX.Core/Shaders`, there by design | No limit: a list for the reviewer |

Left out: "a folder that mixes subjects". No script knows a subject. `FolderWordsTests` and the forbidden folder
words keep the first level. "A subject spread over several folders" is the third sign.

The values come from two small Python scripts in the scratchpad of this session
(`~/.alta/scratchpad/signs-805ebd`). They are not in the repository.

### 6.7 The rule "No shared part for two uses"

- The history holds 70 commits that start with "Shares" since 2026-08. The rule is in use.
- Its cost is not the rule. Nobody counts the uses: the texture input reached many views before a commit shared it.
  The list of candidates counts them.
- One real cost: `CurveTimebase` got the name of its first use at 16:39 and a new name at 21:51, because the second
  and the third use were already decided. See question 5 of the overview.

## 7. Large plans: the limit against docs/plans

The phases are counted from the headings. The steps are counted from the headings and the tables, so a plan with
another form shows fewer.

| Plan | KB | Phases | Steps counted |
|---|---|---|---|
| composable-tree | 145 | 11 | 63, from the brief |
| texturefx-uber | 104 | 9 | 46 |
| studio-speed-fixes | 49 | 2 | 8 |
| network-panel | 37 | 5 | 26 |
| ui-spacing | 32 | 6 | 26 |
| add-menu | 26 | 6 | |
| preset-list | 26 | 5 | 10 |
| engine-message | 25 | 4 | 16 |
| video-player-merge | 23 | 5 | |
| hap-anchor-sync | 22 | 5 | 9 |
| studio-filters | 21 | 8 | 24 |
| vl-categories | 18 | 7 | 27 |
| height-shadows | 5 | 5 | 9 |
| convolution-kernel | 5 | 4 | 4 |
| color-matrix-transform | 8 | 4 | 6 |
| The other ten plans | 6 to 24 | 2 to 5 | 0 to 12 |

- The first candidate, "more than 3 phases or more than 10 steps", makes 18 of 25 plans large. It also splits
  `height-shadows` and `convolution-kernel`: 5 KB each, in five and six files.
- My proposal: more than 5 phases, or more than 15 steps. It makes 8 of 25 large: composable-tree, texturefx-uber,
  network-panel, ui-spacing, add-menu, engine-message, studio-filters, vl-categories.
- A third rule for the size: a plan file over 30 KB puts its proofs into a facts file. `studio-speed-fixes` is the
  case: two phases, eight steps, 49 KB of proofs.
- From the brief: `composable-tree-plan.md` was opened about 490 times by 62 sessions and agents, about 7000
  characters each time, in all about 24 times its text.
- This plan has 5 phases and 19 steps: it is large, and it has the new form.

## 8. Each request of the owner, and where it is

| Request | Where |
|---|---|
| The old agents go | Phase 1, step 1.5 |
| The new agents, used in the right way | Phase 1, steps 1.2 and 1.3. Phase 2, step 2.6 |
| A reviewer only when it is worth it | Phase 1, step 1.3: the review gate. Section 3 |
| The model per complexity, well tuned | Phase 1, steps 1.1 and 1.4. Section 5 |
| A search online as a part of the method | Phase 1, steps 1.2 and 1.3: the research gate |
| The main session leads and calls agents | Phase 1, step 1.3 |
| Easy to read | The overview has two pages. Each phase has its own file |
| Saved projects are not protected | Phase 1, step 1.3: not in the gate. "Not now" of the overview |
| The reuse of parts without his question | Phase 2, steps 2.1 to 2.3 |
| The life of a part: shared, a new name, a new place | Phase 2, step 2.4 |
| The structure follows the code | Phase 2, steps 2.5 and 2.6 |
| Large plans | Phase 1, step 1.3. This plan has the form |
| The review of CLAUDE.md, with a size limit and a test | Phase 4 |
| Three skills | `cmix-plan` in phase 1. `cmix-mockup` and `cmix-rename` in phase 2 |
| A script for the tier 1 tests | Phase 3, step 3.2 |
| The hook for the commit message | Phase 3, step 3.1 |
| Short sessions, the plan card, the plans folder | Phase 1, step 1.3. Question 3 of the overview |
| The trial of Haiku 5.5 | Phase 5, step 5.1 |
| The measure after two weeks | Phase 5, step 5.2 |
| A script "run phase", a night test run, `patch-guide`, `look-checker` | "Not now" of the overview |

## 9. Not proven

- The hook: no probe ran. Phase 3 proves it first in a scratch clone.
- The start of an agent with a tier and an agent prompt: from the guide (`agent(brief, { agent, tier })`, and
  `--tier` of `alta session create`). This session cannot start a session, so it did not run.
- How the Work items tab lists this facts file, and if a phase that is done leaves the list.
- The cause of the 86 steps on Fable.
- That an agent reads a skill from its description alone. So CLAUDE.md keeps one line that names the skill.
- The limits (eight files, five files, three corrections, 2000 words, the limits of the signs) are start values.
- The signs in PowerShell: only the Python trial of section 6.6 ran.
- The rows of the timeline: I did not read each named part.

## 10. Drafts for the later phases

These texts were written before the plan got its phases. The session that writes a phase starts from them and
checks them against the code of that day.

### 10.1 Phase 2: the find-list `docs/parts.md`

One short file, by use and not by class name. It is not generated: a use is a sentence that no code holds.

```markdown
# Find a part

Read this before you build something new. Each row says what you need, in the words of the use.

## In the UI
| I need | The part |
|---|---|
| A body with a background behind rows: in an expander, in a card, or alone | `PanelSectionBody`, alone with the class `block` |
| A line with a caption and a value | `ContentCaptioned` |
| Rows, sections and lists of cards with the right gaps | `StackPanelSections` |
| A list of cards that the user adds, removes and moves | `ListCard` with `Card` |
| The frame of a graph | `GraphFrame`, on `EditorGraphBase` |

## In the code
| I need | The part |
|---|---|
| A list with add, remove and move as undo steps | `PrefabManager` |
| The time of a thing that plays: beats or seconds | `Timing`, `Timebase` |
| An edit of a view that goes to the model and to the peers | `EditSync` |
| The rules of one action | A `...Rules` class next to the action |

## Candidates
| Since | The code | The places | Uses |
|---|---|---|---|

## Refused
| Date | The candidate | The reason of the owner |
|---|---|---|
```

- A test keeps it true: each name in backticks is in the code (the test of ARCHITECTURE.md takes a second
  document), and each public control of CMiX.UI is in the list or in a list "not a part" with a reason.
- The parts check, in `cmix-plan` and `cmix-mockup`: one row for each new visible piece and each new large part
  (a model, a list, an editor, the commands), with the nearest part and one answer: use it as it is, extend it,
  or new, with the reason. A second use of the same code is a copy, and it adds one line to "Candidates".

### 10.2 Phase 2: "Make a part shared", in the skill `cmix-rename`

```markdown
## 3. Make a part shared
A part becomes shared at its third use. Answer in the plan:
1. Is it the same thing, or does it only look the same today? Two parts that change for different reasons stay two parts.
2. What is its name without its first use? Two or three candidates. The owner chooses.
3. Where does it belong now? No subject: CMiX.Foundation. A control with no Core type: CMiX.UI. A subject: CMiX.Core. In the Studio: the folder of its subject, else `Shell`.
4. What do the old copies become? Each copy goes in the commit that uses the part at its place.
The commits, each with green tests: the rename, the move, then one commit per place that uses the part and removes its copy.
Ask the owner first for a name that a VL patch, a preset or the wire holds. A move of a message or a model between CMiX.Core and CMiX.Foundation changes the wire.
```

### 10.3 Phase 2: the agent `parts-reviewer`

```markdown
---
name: parts-reviewer
description: Looks for parts written several times, for shared parts with the name or the folder of their first use, and for folders that no longer fit the code. Reports candidates with a sample before and after. Changes no file. Use after a large plan, or when a sign of build/structure-signs.ps1 passes its limit.
tools: Read, Grep, Glob, Bash
model: opus
effort: medium
---
You look at how CMiX grew since the last review. You change no file and you make no commit.

The brief gives the commit of the last review. Read first `docs/parts.md` and the output of `build/structure-signs.ps1`. Then read only the files that changed since that commit, and the places that the script names. Do not read the whole code.

Report three kinds of candidate:
1. A copy: the same markup or the same code in three places or more. For two places, only a line for "Candidates".
2. A shared part with a wrong name or place: its name still tells its first use, or it is in the folder of one subject and other subjects use it.
3. A folder: a sign over its limit. Propose the smallest move that lowers it, with the tree BEFORE and AFTER.

Rules:
- The same thing, or the same look today? Two parts that change for different reasons are not a copy. Say why they are one thing.
- Never report a candidate of "Refused", unless it has a new use since the no. Then name the use.
- Three candidates at most per kind, the largest gain first. "Nothing to report" is a good result.
- Each candidate: the files and the lines, a sample before and after, what a developer gains, the tests that keep it.
- Say what needs the owner: a name that a VL patch, a preset or the wire holds, a new word, a new folder at the first level, a move between CMiX.Core and CMiX.Foundation.
- Name each file of a candidate with an open change in `git status`. That move waits: other sessions work in this checkout.
- A candidate with no gain that you can name is not in the report.

Report in short sentences, with no em dash and no en dash. End with the lines for "Candidates" of docs/parts.md.
```

- When: the script runs at the end of each plan and costs no token. The agent runs when a sign passes its limit,
  after a large plan, and not more than one time in two weeks otherwise.
- Cost: one Opus run that reads the changed files and the named places. An Opus step over 150k of context cost
  3.71 USD at the median. The late way cost about 550 commits of moves in two weeks.

### 10.4 Phase 3: the hook

```sh
# build/hooks/commit-msg, new
#!/bin/sh
# Refuses a commit message that breaks the commit rules of .claude/CLAUDE.md.
subject=$(sed -n 1p "$1")
body=$(sed 1d "$1" | grep -v '^#' | grep -v '^[[:space:]]*$')

refuse() {
    echo "commit-msg: $1" >&2
    echo "Correct it: $2" >&2
    exit 1
}

if grep -q -e "$(printf '\342\200\223')" -e "$(printf '\342\200\224')" "$1"; then
    refuse "The message holds an em dash or an en dash." "Use a comma, a colon or a new sentence."
fi

case "$subject" in
    Merge*|Revert*) ;;
    *) [ -z "$body" ] || refuse "The message has more than one line." "Keep the first line only. No body and no trailer." ;;
esac

if echo "$body" | grep -qi -- '-by:'; then
    refuse "The message holds a trailer." "Remove the line. CMiX has no attribution line."
fi
```

One command sets it, one time per clone: `git config core.hooksPath build/hooks`. A merge and a revert keep the
body that Git writes. A branch that does not hold `build/hooks` has no hook.

### 10.5 Phase 3: the script that picks the tier 1 tests

`build/select-tier1-tests.ps1` reads the changed files and prints one `dotnet test` line per test project. It runs
no test.

| The change holds | The script adds |
|---|---|
| Each changed `X.cs` or `X.axaml` | `XTests`, when a test file of that name exists. A changed test file adds itself |
| Each change | `SizeLiteralTests`, `ColorLiteralTests`, `CaptionBindingTests`, `TestNameTests`, `XmlnsPrefixTests`, `StaticStateTests` |
| A new or moved file | `FolderTests`, `OneTypePerFileTests` |
| A `.axaml` file or a panel | `GapRuleTests`, `StackGapTests`, `StitchedSettingsTests`, `PanelInspectorInsetTests` |
| A file of `CMiX.UI/Controls` | Each test class whose file names the type |
| A line with `Expander` | `SectionColorTests`, `ExpanderLookTests`, `ExpanderStateTests` |
| A text of the UI | `TextInCodeTests`, `StaleWordTests` |
| Only shader files | Only `ShaderRuleTests`, `ShaderSwitchTests`, `PresetCoverageTests` |
| Only documents | "No test" |

The rule tests are in three projects today: `TestNameTests` in CMiX.Core.Tests, `FolderTests` in three, the others
in the Studio tests. The script finds the project of a test class by its file.

### 10.6 Phase 4: the map of CLAUDE.md, and the test of its size

Four questions per rule: does an agent do the wrong thing without it; does a test or the hook keep it; does it
serve one kind of task; did it change the work in the last month. The verdict is keep, shorten, move or remove.

| Section | Words | After | Where the rest goes |
|---|---|---|---|
| Language | 69 | 69 | |
| Answers | 310 | 310 | |
| Commits | 118 | 70 | The hook |
| Comments and documentation | 159 | 110 | |
| Plans and execution | 363 | 60 | `cmix-plan`, in phase 1 |
| Approval | 92 | 92 | |
| Code patterns | 364 | 330 | |
| UI rules | 61 | 61 | |
| Folders and names of the Studio | 300 | 180 | Tests keep three of its rules |
| Names | 745 | 400 | `cmix-rename` |
| Checking the UI | 65 | 65 | |
| UI kit | 129 | 35 | `cmix-mockup` |
| Tests | 363 | 110 | The script |
| Total | 3140 | about 1890 | |

```csharp
// CMiX.Studio.Avalonia.Tests/AgentRulesSizeTests.cs, new, beside ArchitectureNamesTests
// .claude/CLAUDE.md stays short: an agent reads it in every session.
public class AgentRulesSizeTests
{
    private const int Limit = 2000;

    [Fact]
    public void Words_OfTheWorkingRules_StayUnderTheLimit()
    {
        var text = File.ReadAllText(Path.Combine(SourceTree.Root(), ".claude", "CLAUDE.md"));
        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

        Assert.True(words <= Limit,
            $".claude/CLAUDE.md has {words} words and the limit is {Limit}. Before a new rule, move a rule of one kind of task to its skill, or replace a rule by the test that keeps it.");
    }
}
```

CLAUDE.md grew from 2748 to 3140 words in six days, by 16 small additions.

### 10.7 Phase 5: the trial of Haiku 5.5 for searches

Purpose: learn if Haiku can do the searches that read only. It never edits and never commits.

The money is small: Haiku 5.5 costs 0.10 and 0.50 USD per million tokens in and out up to 100,000 tokens of prompt
(0.50 and 2.50 above), Sonnet 5.6 costs 2 and 10. All the Sonnet executor steps cost about 48 USD in all, and 88
past runs read web pages. The gain is speed, and a main session that stays small.

Method: the main session fixes the right answer of each search at one commit, before the runs. Haiku 5.5 and
Sonnet 5.6 get the same ten briefs, one search per run. The counts below are from commit `5f22aff9d`. They show
that the searches are real. They are not the fixed answers.

| # | The search | Hard part | The check | Today |
|---|---|---|---|---|
| 1 | Each `.axaml` line that binds `RemoveItemCommand` | A binding in XAML | `git grep -n RemoveItemCommand -- '*.axaml'` | 3 lines |
| 2 | Each class that implements `IModeTemporary` | | `git grep -nE ':.*\bIModeTemporary\b' -- '*.cs'` | 15 lines |
| 3 | Each place that passes `Find` of `ModulatorHost` with no parenthesis | A method group | Read `CMiX.Core/Modulation/ModulatorHost.cs` | `bindable.ModulatorLookup = Find;` |
| 4 | Each event and each call that gets `Refresh` of `VisibilityProcessor` with no parenthesis | A method group, two forms | Read `CMiX.Core/Engine/VisibilityProcessor.cs` | Lines 29 and 31 |
| 5 | Each use of `VisibleIds` in the patches of `CMiX.Engine` | A name in a `.vl` file | `git grep -n VisibleIds -- 'CMiX.Engine/*.vl'` | 2 lines |
| 6 | Each use of `GetControl` in the patches of `CMiX.Engine`, with the file | A `.vl` file is long | `git grep -n GetControl -- 'CMiX.Engine/*.vl'` | 18 lines |
| 7 | Each view that sets `PopupPressDrag.Opens`, and the control that holds it | An attached property | `git grep -n 'PopupPressDrag.Opens' -- '*.axaml'` | 3 lines |
| 8 | Each use of `nameof` on `VisibleIds` | The right answer is "none" | `git grep -n 'nameof(.*VisibleIds)' -- '*.cs'` | 0 lines |
| 9 | Does `VirtualizingStackPanel` of Avalonia 11.3 have a `Spacing` property? | A web page, and a version | The main session reads the page of the API first | |
| 10 | The tests that failed in one saved log of a test run, with the first line of each message | A long log | `grep` for the failed lines | |

The result that makes us adopt Haiku, named before the run:

- No invented item in any of the ten answers. One invented file, line or name ends the trial with "no".
- Search 8 gets "none".
- Complete and right answers: nine of ten at least, and not more than one below Sonnet.

Tokens and time are written down, and they do not decide. If it passes, the owner adds a tier `search` with Haiku
5.5 and the description "Find and read only. Never edit." Sonnet 5.6 stays in Quick. The `researcher` stays on
Quick: it chooses sources, and the trial does not test a choice.

### 10.8 Phase 5: the measure after two weeks

| # | Number | Today | Good after two weeks |
|---|---|---|---|
| 1 | Sessions over 500k of context | 27 of 269 (10%), with 62% of the cache reads | One at most |
| 2 | USD per commit | 1.63 (10,142 USD, 6230 commits since 2026-08) | Lower |
| 3 | Opus steps over 150k of context | 124 of 1184 (10%), a third of their cost | Under 3% |
| 4 | Steps on Fable with no "complexity 5" in the brief | 86 | 0 |
| 5 | Briefs that name the complexity | 111 of about 1550 (7%) | All |
| 6 | Plans with the two gate tables. Reviews with a yes behind them | 0 plans. 36 reviews | Each plan. Each review |
| 7 | Messages of the owner that ask for a shared part | About 250 in 79 sessions, about 12 a week | Lower |
| 8 | Guard: steps that stop | Opus 5.5 10%, Opus 5.6 4%, by a text search | Not higher |

Two more numbers come with no work: the words of CLAUDE.md (3140) and the lines of C# in the four main projects
(79,415 in 1623 files, 54 over 200 lines). The rate of work is high enough for two weeks: 1274 commits in the last
14 days.

### 10.9 The names of the later phases

| Name | Phase | Candidates |
|---|---|---|
| `docs/parts.md` | 2 | One file, or a list at the top of `docs/ui-library.md` and one in ARCHITECTURE.md |
| `parts-reviewer` | 2 | `parts-reviewer`, `structure-reviewer`, `growth-reviewer` |
| `build/structure-signs.ps1` | 2 | `structure-signs`, `growth-signs` |
| `cmix-mockup`, `cmix-rename` | 2 | The family of `cmix-step-executor` |
| `build/hooks/commit-msg` | 3 | The folder: `build/hooks`, `.githooks` |
| `build/select-tier1-tests.ps1` | 3 | `select-tier1-tests`, `list-tier1-tests`, `tier1-tests` |
| `AgentRulesSizeTests` | 4 | `AgentRulesSizeTests`, `WorkingRulesSizeTests`, `ClaudeRulesSizeTests` |
| The tier `search` | 5 | Approved by the owner |
