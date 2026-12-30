---
title: "Agent method, phase 2: the life of a part"
status: in-progress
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
Done: section "Sources". Its answer changes only step 2.6.

Review gate:

| # | Question | Answer | Proof |
|---|---|---|---|
| 1 | Presets | No | No model changes |
| 2 | Sync | No | No message changes |
| 3 | VL patches | No | No name of the code changes |
| 4 | The engine in a show | No | Documents, one test and one script |
| 5 | A new shared part | Yes | The test of the list and the script are guards |

Advice: a review is not worth its cost here, although row 5 is a yes. A hole in these guards gives a copy or a
wrong folder, never a fault in a show. The owner decided: no review.

## The names

| Name | Keep, change, add | Reason |
|---|---|---|
| `docs/parts.md` | Add | The word "part" of the rules. Decision 1 |
| `cmix-rename`, `cmix-mockup` | Add, two skills | The family of `cmix-plan` |
| `cmix-parts-reviewer` | Add | The facts say `parts-reviewer`. The family is `cmix-` |
| `build/structure-signs.ps1` | Add | Next to `build/check-patch.ps1`. Decision 1 |
| `ArchitectureNamesTests` | Keep | It takes a second document |
| `PartsListTests` | Add, in the root of `CMiX.UI.Tests` | A rule of the whole project |

## Decisions of the owner (2026-12-30)

1. The names are `docs/parts.md` and `build/structure-signs.ps1`.
2. No review of this phase.
3. Each public control of CMiX.UI is in the list, or in a list "not a part" with a reason.
4. Step 2.6 may download and run jscpd with `npx` for the test only. The owner sees the result before the agent gets jscpd.
5. Go for the six steps. The order is 2.1, 2.3, 2.4, 2.2, 2.5, 2.6.

## What the preparation found

| # | Found | What it changes |
|---|---|---|
| 1 | Facts 6.6 mixes dates. `PanelAreas` had 1007 lines on 12-03, not on 11-23. On 11-23 the largest file has 478 lines | The proof of step 2.5 has its own values, measured on `8c8007bc9` |
| 2 | The pair `ViewModels/Tree` and `Views/Tree` is at 42%, under the limit of one half. At 14 days the sign finds two other pairs | The limit stays. The sign does not find that pair |
| 3 | No step said when the script and the agent run | Steps 2.5 and 2.6 each add one line to the skill `cmix-plan` |
| 4 | `EditSync` serves the graph editors only (curve, ramp, steps). Facts 10.1 says "an edit of a view" | Its row says it |
| 5 | The views use the Modulatable editors of the Studio more than the controls of CMiX.UI (`DragValueModulatable` in 82 files) | The list starts with them |
| 6 | CMiX keeps the exceptions of a rule in its test | "Not a part" is in `PartsListTests`, not in the document |

## The steps

| Step | What | Files | Complexity | Who | Proof |
|---|---|---|---|---|---|
| 2.1 | The list of parts by use | `docs/parts.md`, `.claude/CLAUDE.md` | 3 | The main session: the text is below | The owner reads the rows |
| 2.2 | The tests that keep the list true | `ArchitectureNamesTests.cs`, `PartsListTests.cs` | 2 | Executor, Standard | A wrong name and a control that is not in the list each fail a test |
| 2.3 | The parts check, and the skill `cmix-mockup` | `cmix-plan/SKILL.md`, `cmix-mockup/SKILL.md`, `.claude/CLAUDE.md` | 2 | The main session: the text is below | The next mockup starts with its table of parts |
| 2.4 | The skill `cmix-rename`, with "Make a part shared" | `cmix-rename/SKILL.md`, `.claude/CLAUDE.md` | 2 | The main session: the text is below | The case `Timebase` of facts 6.2 gives the same name and place |
| 2.5 | The script with the six signs | `build/structure-signs.ps1`, `docs/DEVELOPMENT.md`, `cmix-plan/SKILL.md` | 3 | Executor, Standard | The table of values in the step |
| 2.6 | The agent | `cmix-parts-reviewer.md`, `cmix-plan/SKILL.md` | 1 | The main session: facts 10.3 | One run that finds the texture input of facts 6.1 on `0cfefa81e` |

- [x] 2.1 `Adds the list of parts by use` (`5e483c8b2`)
- [x] 2.2 `Tests that the list of parts is true` (`be1732dd6`)
- [x] 2.3 `Adds the parts check and the cmix-mockup skill` (`6d890a204`)
- [x] 2.4 `Adds the cmix-rename skill` (`e0735ad7e`)
- [x] 2.5 `Adds the script of the structure signs` (`b0c6dc4a4`), `Finds a moved file by its name in the structure signs` (`782796ae0`). Open: the line in `docs/DEVELOPMENT.md`, when another session has committed its change of that file
- [ ] 2.6 `Adds the parts reviewer agent` (`db11f938e`). The proof run passes. Open: the decision about jscpd

### Step 2.1

`docs/parts.md`, new:

```markdown
# Find a part

Read this before you build something new. Each row says what you need, in the words of the use.
`PartsListTests` and `ArchitectureNamesTests` keep the names true.

## A value in a view

| I need | The part |
|---|---|
| A number that takes modulators: from 0 to 1, else any other | `SliderModulatable`, `DragValueModulatable`, `DragValueIntegerModulatable` |
| A vector that takes modulators | `VectorModulatable` |
| An on or off, or a press, that takes modulators | `ToggleButtonModulatable`, `ButtonMomentaryModulatable` |
| A number with no modulator | `SliderCMiX`, `DragValue`, `DragValueInteger` |
| Two numbers on one line, as a start and an end | `RangeValue` |
| Several numbers with no modulator | `EditorVector2`, `EditorVector3`, `EditorInteger2` |
| An on or off for each of X, Y and Z | `SelectorAxis3` |
| A toggle, alone or with a caption | `ToggleButtonCMiX`, `ToggleButtonCaptioned` |
| One item of a short list | `ComboBoxCaptioned`, `ListBoxCaptioned`, and `ComboBoxCMiX` with no caption |
| One item of a long list, with a search | `ListPickerSearch`, `ListGroupedSearch` for groups, `ListPicker` with no search |
| A color | `SelectorColor`, and `ColorPickerFull` for the open picker |
| A gradient, a curve, a step pattern | `EditorRamp`, `EditorCurve`, `EditorSteps` |
| A file or a folder | `ComboBoxAssetPath` for an asset, else `ComboBoxPath` |
| A texture as an input | `SelectorTexture` |
| A name that the user can edit | `TextBoxEditable` |
| A text of several lines, an IP address, a key gesture | `TextBoxResizable`, `TextBoxIP`, `TextBoxKeyGesture` |
| A search field | `TextBoxSearch` |

## A button, a text, an icon

| I need | The part |
|---|---|
| A button with a text, with an icon, or held down | `ButtonCaptioned`, `ButtonIcon`, `ButtonMomentary` |
| The name of a column that sorts | `ButtonSort` |
| A button that opens a dropdown | `ToggleButtonPopup` |
| An icon, the triangle that opens a thing | `AppIcon`, `Chevron` |
| An icon and a name, an icon and a centered content | `ContentIconName`, `ContentIconLead` |
| A name that can be too long | `TextBlockTrimmed` |
| A text that shows the letters of a search | `TextBlockHighlighted` |
| A text with an outline, over a picture | `TextOutlined` |

## The layout

| I need | The part |
|---|---|
| A line with a caption and a value | `ContentCaptioned` |
| A value with a slot at each end | `ContentControlSlots` |
| Rows, sections and lists of cards with the right gaps | `StackPanelSections` |
| Fields that are one value and share one line | `StackPanelPositioned`, `DockPanelPositioned`, `UniformGridPositioned` |
| A surface with the corners of its place | `BorderPositioned` |
| A body with a background behind rows: in a section, in a card, or alone | `PanelSectionBody`, alone with the class `block` |
| A section that opens and closes | `ExpanderIndented`, and `PanelCollapse` for the animation only |
| The parts of a box of 24 | `DockPanelContent` |
| The content of an entry or of a header | `EntryContent` |
| The icon buttons at the end of an entry | `StackPanelIcons` |
| The frame of a graph | `GraphFrame`, on `EditorGraphBase` |
| A graph of the last values, read only | `GraphHistory` |
| A card of text in a popup | `PopupCard` |
| A dialog in the middle of the window: an icon, lines of text, a row of buttons | `DialogFrame` |
| Areas that the user splits | `PanelAreas` |
| The title bar, the footer, the key hints of a window | `PanelTitleBar`, `PanelFooter`, `KeyHintStrip` |

## A list

| I need | The part |
|---|---|
| A list of cards that the user adds, removes and moves | `ListCard` with `Card`, and `ListCardModifier` in the Studio |
| A list with the detail of the selected item | `ListBoxRepository` with `EntryIcon`, and `ListRepository` in the Studio |
| A list of values of one type, with buttons on its right | `ListBoxEditable` |
| A plain list | `ListBoxCMiX` |
| A drag that moves an item in a list | `ListBoxReorder` |

## In the code

| I need | The part |
|---|---|
| A list with add, remove and move as undo steps | `PrefabManager` |
| A value that a modulator can move | `ModulatableValue` |
| The time of a thing that plays: beats or seconds | `Timing`, `Timebase` |
| The master beat | `MasterBeat` |
| The data of a graph editor and its Core value, kept the same | `EditSync` |
| The running value of one drag | `DragRun` |
| A temporary mode that a press outside ends | `IModeTemporary`, `PressEndsMode` |
| The presets of the user | `PresetFiles` |
| A message to the user | `Log` |

## Candidates

The same code in two places. The third use makes the part shared (skill `cmix-rename`).

| Since | The code | The places | Uses |
|---|---|---|---|

## Refused

| Date | The candidate | The reason of the owner |
|---|---|---|
```

`.claude/CLAUDE.md`, Comments and documentation:

```markdown
<!-- before -->
  file of the subject. README.md stays short. The other documentation files are
  `ARCHITECTURE.md`, `CMiX.Core.Tests/README-redis.md` (the Redis tests), ...
<!-- after -->
  file of the subject. README.md stays short. The other documentation files are
  `ARCHITECTURE.md`, `docs/parts.md` (find a part by its use), `CMiX.Core.Tests/README-redis.md` (the Redis tests), ...
```

### Step 2.2

`CMiX.Studio.Avalonia.Tests/ArchitectureNamesTests.cs`:

```csharp
// before
// Each name in backticks in ARCHITECTURE.md exists in the code. ...
[Fact]
public void Names_OfTheDocument_ExistInTheCode()
{
    var document = File.ReadAllText(Path.Combine(SourceTree.Root(), "ARCHITECTURE.md"));
    ...
    Assert.True(missing.Count == 0, "ARCHITECTURE.md names what the code does not have: " + string.Join(", ", missing));

// after
// Each name in backticks in ARCHITECTURE.md and in docs/parts.md exists in the code. ...
[Theory]
[InlineData("ARCHITECTURE.md")]
[InlineData("docs/parts.md")]
public void Names_OfTheDocument_ExistInTheCode(string path)
{
    var document = File.ReadAllText(Path.Combine(SourceTree.Root(), path));
    ...
    Assert.True(missing.Count == 0, path + " names what the code does not have: " + string.Join(", ", missing));
```

`CMiX.UI.Tests/PartsListTests.cs`, new. A control is a public class of CMiX.UI that is not abstract and derives from
`Control`. The test finds the root as `LibraryBoundaryTests` does. It reads the document up to "## Candidates".

```csharp
// Each public control of CMiX.UI is in docs/parts.md, or here with the reason why it is not a part.
public class PartsListTests
{
    private static readonly Dictionary<string, string> NotAPart = new()
    {
        ["AreaSplitPreview"] = "PanelAreas shows it",
        ["GridSplitterEdge"] = "PanelAreas shows it",
        ["CheckMark"] = "The toggles show it",
        ["ColorPickerBase"] = "A base class",
        ["ColorPickerSliders"] = "ColorPickerFull shows it",
        ["ColorPickerWheel"] = "ColorPickerFull shows it",
        ["ContentControlInTurn"] = "Only ListCardModifier uses it, for the body of a card",
        ["DropdownFrame"] = "The popups draw it",
        ["ListPickerBase"] = "A base class",
        ["NumericInput"] = "The number editors show it",
        ["PopupFrame"] = "The popups and DialogFrame draw it",
        ["PopupSurface"] = "The popups draw it",
        ["PopupTip"] = "The popups draw it",
        ["ToolTipCard"] = "The theme of the tooltip draws it",
        ["UserControlCaptioned"] = "A base class",
    };

    [Fact]
    public void Controls_OfTheLibrary_AreInTheListOrNotAPart()

    [Fact]
    public void NotAPart_EachEntry_IsAControlThatTheListDoesNotName()
}
```

The message of a failure says: add a row to `docs/parts.md`, or a line to `NotAPart` with its reason.

This step also adds the row of `DialogFrame` to `docs/parts.md`: the first agent stopped, because `DialogFrame` uses `PopupFrame`.

Brief: complexity 2. The executor reads the use of each entry of `NotAPart` first and corrects a wrong reason. It makes
each mistake one time (a wrong name in the document, a row removed) and reports the message.
Tests: ArchitectureNamesTests, PartsListTests, TestNameTests, StaticStateTests, FolderTests, OneTypePerFileTests.

### Step 2.3

`cmix-plan/SKILL.md`, section 1, after the line of the research gate:

```markdown
<!-- before: no such rule -->
<!-- after -->
- The parts check comes before the design. One row for each new visible piece and each new large part (a model, a list, an editor, the commands), with the nearest part of `docs/parts.md` and one answer: use it, extend it, or new, with the reason. Read the part before you trust the row.
- A second use of the same code is a copy, and adds one line to "Candidates" of `docs/parts.md`. The third use makes the part shared (skill `cmix-rename`).
```

`cmix-mockup/SKILL.md`, new:

```markdown
---
name: cmix-mockup
description: The rules to draw a design mockup of the CMiX UI in HTML. Read it before the first line of a mockup and before you change one.
---

# A mockup of CMiX

## 1. The parts check
- Read `docs/parts.md` and `.claude/rules/ui.md` first.
- Start with a table in the answer: one row for each visible piece, with the nearest part and one answer: use it, extend it, or new, with the reason.
- A piece with the answer "use it" has the look of the part. A piece with the answer "new" is a question for the owner.

## 2. Draw
- A mockup is HTML, never code of CMiX: one file in `docs/ui-kit/mockups/`. No C#, no AXAML, no sandbox window, no build and no test.
- It links `tokens.css`, `cmix.css`, `cmix.js` and `icons.js` and copies nothing of them.
- Read only the entries that it shows. Show only the new part.
- The main agent writes it, with no subagent. Change it with small edits, not with a rewrite.

## 3. After
- Code in CMiX starts when the owner says go for the mockup.
```

`.claude/CLAUDE.md`, UI kit. The first rule stays. The two others move to the skill:

```markdown
<!-- before -->
- A design mockup is HTML, never code of CMiX: one file in `docs/ui-kit/mockups/`. No C#, ...
- A mockup spends few tokens. It links `tokens.css`, ...
<!-- after -->
- A design mockup is HTML, never code of CMiX. Before a mockup, read the skill `cmix-mockup`.
```

### Step 2.4

`cmix-rename/SKILL.md`, new. Section 1 is "How to rename" of `CLAUDE.md`, moved word for word:

```markdown
---
name: cmix-rename
description: How to rename or move a type, a member or a file of CMiX, and how to make a part shared. Read it before a rename, a move, or the third use of the same code.
---

# Rename, move and share

The names that do not change without a plan are in `.claude/CLAUDE.md`.

## 1. Rename
1. Search the name in `.cs`, `.axaml`, `.md` and the VL patches: ... (the five points of today)

## 2. Make a part shared
A part becomes shared at its third use. The uses of an approved plan count. Answer in the plan:
1. Is it the same thing, or does it only look the same today? Two parts that change for different reasons stay two parts.
2. What is its name without its first use? Two or three candidates. The owner chooses.
3. Where does it belong now? No subject: CMiX.Foundation. A control with no Core type: CMiX.UI. A subject: CMiX.Core. In the Studio: the folder of its subject, else `Shell`.
4. What do the old copies become? Each copy goes in the commit that uses the part at its place.

The commits, each with green tests: the rename, the move, then one commit per place that uses the part and removes its copy.
The last commit adds the row of the part to `docs/parts.md` and removes its line from "Candidates".
Ask the owner first for a name that a VL patch, a preset or the wire holds. A move of a message or a model between CMiX.Core and CMiX.Foundation changes the wire.
```

`.claude/CLAUDE.md`, Names:

```markdown
<!-- before -->
### How to rename

1. Search the name in `.cs`, ... (five points)
<!-- after -->
### How to rename

Before a rename, a move, or the third use of the same code, read the skill `cmix-rename`.
```

### Step 2.5

`build/structure-signs.ps1`: Windows PowerShell 5.1, the SPDX header, one comment line as `check-patch.ps1` has. It reads the
`.cs` and `.axaml` files of CMiX.Core, CMiX.Foundation, CMiX.UI and CMiX.Studio.Avalonia, with no `bin` and no `obj`.
It always ends with the exit code 0: a sign warns only.

Parameters, both with the value of today as default: `-Root` (the folder of the files) and `-Until` (the end of the
14 days). The history always comes from the repository of the script. Each date for git has a time, else git adds the
time of the clock.

| Sign | Warns at | Left out |
|---|---|---|
| 1. Files directly in one folder | 40 or more | Folders with the name `Filters` or `Sources`: one family of types |
| 2. `.cs` files at the root of a project | 8 or more | |
| 3. One folder word in several places of one project | 3 or more | |
| 4. A `.cs` file over 400 lines | It is new in the 14 days, or it grew by 100 lines in them | |
| 5. Two folders that change together | 10 times or more, and over half of the changes of the smaller folder | A commit of more than 12 files. A folder inside the other. A model folder and its view folder: the same path after the project and `Views/` |
| 6. A type with no user in its folder, and 80% of its users in one other folder | No limit | |

The output is one line per warning: the number of the sign, the folder or the file, the value, the limit. Sign 6 prints
its count only, and writes its list to `%TEMP%\cmix-structure-signs\types.txt`. With no warning the script prints `OK`.

The method of signs 4, 5 and 6 is in `C:\Users\CloneProduction\.alta\scratchpad\signs-805ebd` (`signs.py`, `cochange.py`).
CodeAlta removes that folder after a week. The executor reads it and does not add Python to the repository.

The proof, measured on 2026-12-30 with the two Python scripts and git:

| Sign | On `8c8007bc9` (2026-11-23), `-Until 2026-11-24` | Today |
|---|---|---|
| 1 | `Views/Modulation` 51, `Views/Tree` 48, `Views/Texturing/Filter` 44, `ViewModels/ListTree` 41, `ViewModels/Tree` 40, `CMiX.Core/Modulation/Modulators` 40 | No warning. The largest is `ControlThemes`, 36 |
| 2 | CMiX.Core 14 | No warning |
| 3 | `Modifiers` 7, `ListTree` 3 | No warning |
| 4 | The files over 400 lines are `RedisSyncStore` 478 and `TreeNode` 436 | Eight files over 400 |
| 5 | `Services` and `ViewModels` (18 times, 62%), `Behaviors/ListTree` and `Views/ListTree` (23 times, 57%) | `Views/Assets/Mesh` and `Views/Entities` (11 times, 65%) |
| 6 | 16 | 39 |

The numbers of sign 5 can differ by a few: the Python run had no time in its dates. The pairs must be the same.

Brief: complexity 3. The past files come from `git archive 8c8007bc9` into `D:\scratch\CMiX\<session id>\signs`. No checkout.
A value that differs is explained in the report, not adjusted. No test runs: only a script and documents change.

`docs/DEVELOPMENT.md`, one line next to the other scripts of `build`. `cmix-plan/SKILL.md`, section 3, before "After the last phase":

```markdown
<!-- before: no such rule -->
<!-- after -->
- At the end of a plan, run `build/structure-signs.ps1` one time. Report each warning in one line. A warning stops nothing.
```

### Step 2.6

`.claude/agents/cmix-parts-reviewer.md`: the text of facts 10.3, with the name `cmix-parts-reviewer`. When the probe
below passes and the owner then says yes, it gets one more line:

```markdown
- Find the copies first with the command of jscpd in the brief. It gives candidates only: read each place before you report it.
```

`cmix-plan/SKILL.md`, section 3, after the line of step 2.5:

```markdown
<!-- before: no such rule -->
<!-- after -->
- Advise one `cmix-parts-reviewer` after a large plan, or when a sign passes its limit, and not more than one time in two weeks otherwise. It runs on Standard. The owner decides.
```

The proof: one run on Standard over an export of `0cfefa81e`, the commit before `SelectorTexture`. The brief gives the commit
of 14 days before as the last review, and the paths of `docs/parts.md` and of the script of today, with the row
`SelectorTexture` removed from the copy of the list. The brief does not name the texture input.

The probe of jscpd, before that run: the command below in the same export. It passes when it reads the `.axaml` files and
its report names the texture input of the filter views in three places or more. When it fails, the agent stays without it.

```powershell
npx --yes jscpd@5.5.0 . --format "csharp,markup" --formats-exts "markup:axaml" --pattern "**/*.{cs,axaml}" --ignore "**/bin/**,**/obj/**" --min-tokens 50 --min-lines 5 --reporters console --exit-code 0
```

The result of the probe (2026-12-30): it passes.
- It reads 318 `.axaml` files and 938 C# files in 0.6 seconds. With the download the run takes 14 seconds.
- It finds the texture input in 11 of the 12 filter views that `1cc2409b8` changed. It misses `SetAlpha`.
- Noise: 94 of its 141 copies in `.axaml` are only the first lines of a view (the `xmlns` lines). The agent leaves out a
  copy that starts in the first 8 lines of both files.
- The PC has no Node on its path. The run used the `npx.cmd` of Visual Studio, in
  `C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Microsoft\VisualStudio\NodeJs`. Nothing was installed.

The result of the proof run (2026-12-30), with no jscpd: it passes.
- The first finding is the texture input, 15 times in 13 files. It holds `SetAlpha`, which jscpd missed, and two places in `Mesh.axaml`.
- Checked against the code of today: the base record of the filter models (`TextureFilterModel`), the shared Filters section
  (`SectionsComposable`), the move of `ListCardModifier` and the end of `TextBoxTypeWriter` all came after that day.
- So the agent finds more by reading and `git grep` than jscpd does. Advice: the agent stays without jscpd.

## Sources

The question: "Which tool finds copies in C# and in XAML, free, from the command line?" The researcher opened the pages and
ran no tool.

| Source | What it says | What it changes |
|---|---|---|
| [jscpd](https://github.com/kucherenko/jscpd/blob/master/README.md), 5.5.0, and its [formats](https://raw.githubusercontent.com/kucherenko/jscpd/master/FORMATS.md) | Reads C# and XML, and maps an extension to a format. MIT | The candidate of step 2.6. The probe proved the mapping of `.axaml` |
| [PMD CPD](https://docs.pmd-code.org/latest/pmd_userdocs_cpd.html), 7.31.0 | Reads C#. Needs Java | Not chosen. Its support of `.axaml` was not found |
| [dupFinder](https://jetbrains.com/help/rider/2021.2/dupFinder.html), page of 2021.2 | C# and Visual Basic only | Not chosen: no XAML. If it still exists was not found |
