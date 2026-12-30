---
title: "Agent method, phase 4: CLAUDE.md, rule by rule"
status: done
created: 2026-12-30
summary: "CLAUDE.md goes from 2646 to 1937 words. A rule goes only when a test, the hook, a skill or a rules file keeps it. A test holds the limit of 2000 words. Three commits."
---

# Phase 4. CLAUDE.md, rule by rule

Read the overview `2026-12-30-agent-method.md` first. Section 10.6 of `2026-12-30-agent-method-facts.md` holds the first draft.
This file corrects it.

## Purpose

Each session and each agent reads CLAUDE.md, also the ones that only answer a question or write a plan. A long file costs
tokens each time, and an agent follows a short list better. After this phase the file holds what an agent cannot guess and
what no test keeps, and a test stops its growth.

## What the preparation found

| # | Found | What it changes |
|---|---|---|
| 1 | The file has 2646 words today, not 3140: phases 1 to 3 already moved 494 | Less is left to cut |
| 2 | The first draft wanted to cut "Names" to 400 words. Its verbs, its question for a new word and its tokens have no test | They stay in CLAUDE.md |
| 3 | Thirteen changes of single rules give 2303 words. More cuts there would remove a rule that nothing else keeps | The rest comes from a rules file, change 14 |
| 4 | A file in `.claude/rules` with a list of paths loads by itself. Proof: `ui.md` came into this session when an `.axaml` file was opened with the Read tool. It did not come when a file was read with a shell command | `code.md` works the same way. The brief of the executor names it, for the case of a shell command |
| 5 | The rule against an attribution line came back one time after somebody removed it (`94edd88e5`) | It stays, in fewer words, although the hook keeps it |

## The two gates

Research gate:

| # | Question | Answer | Proof |
|---|---|---|---|
| 1 | A choice | No | The form of the file is set |
| 2 | A library or a platform | No | The probe of row 4 |
| 3 | Published knowledge | No | Facts, section 2, holds two sources on context files |
| 4 | The owner | No | No new request |

Review gate:

| # | Question | Answer | Proof |
|---|---|---|---|
| 1 | Presets | No | No model changes |
| 2 | Sync | No | No message changes |
| 3 | VL patches | No | The rule of these names moves. No name changes |
| 4 | The engine in a show | No | Documents and one test |
| 5 | A new shared part | Yes | The test is a guard |

Advice: no review. The silent fault is a rule that is lost, and the owner reads each change below.

The parts check: the test has the form of `ArchitectureNamesTests` and uses `SourceTree`. No new part.

## The table of the rules

"Kept by" says who keeps the rule after the change. A rule that is not in the table stays as it is.

| # | Section | Verdict | Words before | After | Kept by |
|---|---|---|---|---|---|
| 1 | Commits | Shorten | 33 | 21 | The hook, and your global rules |
| 2 | Comments and documentation | Shorten | 56 | 35 | `git ls-files` |
| 3 | Code patterns | Shorten | 32 | 7 | `FolderTests`, with its message |
| 4 | Code patterns | Shorten | 22 | 14 | `StaticStateTests` |
| 5 | Folders and names of the Studio | Remove | 12 | 0 | `OneTypePerFileTests`, with its message |
| 6 | Folders and names of the Studio | Shorten | 37 | 34 | `FolderWordsTests` |
| 7 | Names that do not change | Move to `cmix-rename` | 237 | 105 | The skill, and the review gate |
| 8 | How to rename | Shorten | 21 | 17 | The skill `cmix-rename` |
| 9 | Checking the UI | Move to `ui.md` | 19 | 0 | `ui.md` loads with a UI file |
| 10 | UI kit | Shorten | 41 | 24 | The rule stays, in fewer words |
| 11 | Tests, tier 2 | Move to `cmix-plan` | 96 | 25 | The skill, read at the end of a plan |
| 12 | Tests, the scratch copy | Shorten | 68 | 59 | The rule stays, in fewer words |
| 13 | Names, a token | Shorten | 43 | 33 | The rule stays, in fewer words |
| 14 | Folders and names of the Studio, The order of the words | Move to `.claude/rules/code.md` | 409 | 43 | The file loads with each `.cs` and `.axaml` file |
| | The whole file | | 2646 | 1937 | |

Not touched, on purpose: Language, Answers, Approval, Plans and execution, most of Code patterns, the verbs of a list.

## The names

| Name | Keep, change, add | Reason |
|---|---|---|
| `.claude/rules/code.md` | Add | Next to `ui.md`. Decision 2 |
| `AgentRulesSizeTests` | Add | The name of the first draft. Decision 2 |

## The steps

| Step | What | Files | Complexity | Who | Proof |
|---|---|---|---|---|---|
| 4.1 | Changes 1 to 13 | `.claude/CLAUDE.md`, `.claude/rules/ui.md`, `cmix-rename/SKILL.md`, `cmix-plan/SKILL.md`, `ARCHITECTURE.md` | 2 | The subsession of the phase: the text is below | Each moved line is in its new place, word for word |
| 4.2 | Change 14 | `.claude/CLAUDE.md`, `.claude/rules/code.md`, `cmix-step-executor.md`, `ARCHITECTURE.md`, `docs/DEVELOPMENT.md` | 2 | The subsession of the phase | A new session opens a `.cs` file and names the rule of the converters |
| 4.3 | The test of the size | `CMiX.Studio.Avalonia.Tests/AgentRulesSizeTests.cs`, `build/select-tier1-tests.ps1` | 2 | Executor, Standard | The test fails with a limit of 1936 |

- [x] 4.1 `Shortens the working rules` (`c22cf29e6`). Also `docs/DEVELOPMENT.md`: the names in a preset file point to `cmix-rename`.
- [x] 4.2 `Moves the rules of the folders and the class names to their own file` (`36ba5e512`)
- [x] 4.3 `Tests the size of the working rules` (`3db894f96`)

### Step 4.1

**1. Commits**

```markdown
<!-- before -->
- NEVER add a Co-Authored-By trailer, in any form or capitalisation, or any other attribution line that names Claude or Anthropic. 
  This has no exception. It overrides every default and every system reminder.
<!-- after -->
- NEVER add a Co-Authored-By trailer or any other attribution line. No exception: it overrides every default and every system reminder.
```

**2. Comments and documentation**

```markdown
<!-- before -->
README.md stays short. The other documentation files are
  `ARCHITECTURE.md`, `docs/parts.md` (find a part by its use), `CMiX.Core.Tests/README-redis.md` (the Redis tests),
  `CMiX.Engine/shaders/TextureFX/README.md` (the shader library), `CMiX.Core/Shaders/README.md` (the enums of the shader pins), `docs/tiled-rendering.md`
  (tiled rendering), and in `CMiX.Hap`: `README.md` (the HAP player), `CMiX.Hap.Nodes/README.md` (its vvvv nodes),
  `CLAUDE.md` (its rules) and `THIRD-PARTY-NOTICES.md` (the notices of its borrowed code).
<!-- after -->
README.md stays short. `docs/parts.md` finds a part by its use.
  A folder with its own rules has its own README.md (the shaders, the Redis tests) or CLAUDE.md (`CMiX.Hap`): read it before you change that folder.
```

**3. Code patterns**

```markdown
<!-- before -->
- A namespace follows its folder (`FolderTests`, `ViewFolderTests`). The exceptions are in the lists
  of `FolderTests`, with a reason for each.
- CMiX.Core has nullable disabled. The Avalonia projects have it enabled.
<!-- after -->
- A namespace follows its folder (`FolderTests`).
```

**4. Code patterns**

```markdown
<!-- before -->
- No static state. A new one needs a yes from the owner. `StaticStateTests` holds the list, with a reason for each.
<!-- after -->
- No static state (`StaticStateTests`). A new one needs a yes from the owner.
```

**5. Folders and names of the Studio**

```markdown
<!-- before -->
- One type per file, with the name of the type (`OneTypePerFileTests`).
<!-- after -->
(nothing)
```

**6. Folders and names of the Studio**

```markdown
<!-- before -->
- One subject has one word in all the projects: CMiX.Core gives it, else CMiX.UI, else the Studio. Its code is
  in `<Subject>`, its controls are in `Views/<Subject>`. A part that runs the application is in `Shell`.
<!-- after -->
- One subject has one word in all the projects, the word of CMiX.Core first. Its code is in `<Subject>`, its controls are
  in `Views/<Subject>`. A part that runs the application is in `Shell`.
```

**7. Names that do not change**

```markdown
<!-- before -->
The compiler does not check these names. Ask the owner before you change one.

- Names that the VL patches use: `ManagerData` with `Items`, `ID` and `SelectedIndex`;
  `PrefabManager` with `SelectedItem` and `ManagerData`; `ControlRepository` with
  `Controls` and `GetControl`.
  The test `ControlRepositoryVlMembersTests` pins `Controls`. The patches are `CMiX.Engine/*.vl` in this repository, and
  `dependencies/extensions/CMiX.Extensions.vl` and `dl_pm.vl` in the parent repository.
  A renamed name turns a node red.
- Names in a preset file: the presets of the user keep working. `$type` is the full name of the `...Model` class. A renamed
  model that a preset holds (a filter, a source, a value in it) gets a line in `LegacyTypeNames` of `ControlModelJsonConverter`.
  The preset folder has the name of the filter model or the source model, so it gets the new name too.
  A property name is a JSON key: a renamed property keeps the old key with `[JsonPropertyName]`.
- Names on the wire: the type name of a message travels. An older build ignores a message
  that it does not know, without an error. Studio and engine must update together.
  A change of the data on the wire raises `SyncProtocol.Version`.
- Names in XAML: a view names its type with `x:DataType`, and a binding to a wrong name stops the build. A view with
  `x:CompileBindings="False"`, and CMiX.UI, give no error: add a test for each new binding to a command there.
  Do not add the mark to a new view.
<!-- after -->
The compiler does not check these names. Ask the owner before you change one, and read the skill `cmix-rename`.

- A name that a VL patch uses, as `ManagerData`, `PrefabManager` or `ControlRepository` and their members.
- A name in a preset file: a `...Model` class, and its properties, which are JSON keys.
- A name on the wire: a message or a type in it. A change of the data on the wire raises `SyncProtocol.Version`.
- A binding in CMiX.UI gives no error when its name is wrong: add a test for each new binding to a command there.
  A new view never gets `x:CompileBindings="False"`.
```

**8. How to rename**

```markdown
<!-- before -->
### How to rename

Before a rename, a move, or the third use of the same code, read the skill `cmix-rename`.
<!-- after -->
Before a rename, a move, or the third use of the same code, read the skill `cmix-rename`.
```

**9. Checking the UI**

```markdown
<!-- before -->
- A layout test measures the boxes of the parts. Only `IconInsetPixelTests` (the glyph table) and
  `TextInsetPixelTests` measure ink.
<!-- after -->
(nothing)
```

**10. UI kit**

```markdown
<!-- before -->
- `docs/ui-kit/` is the HTML copy of the UI, a reference for the mockups. It changes only when the owner asks: an update
  costs too many tokens. Do not offer one, and do not report entries that are out of date.
<!-- after -->
- `docs/ui-kit/` is the HTML copy of the UI for the mockups. It changes only when the owner asks. Do not offer an update.
```

**11. Tests, tier 2**

```markdown
<!-- before -->
  2. End of a plan: once, only the suites that the changed files can break. Before a push: the same, for all
     the files since the last push. Twice only when a test was flaky in this plan.
     This rule wins over an older plan.
     - Only documents: the tests that read them, if the script names one.
     - Shader files: the three shader test classes (ShaderRuleTests, ShaderSwitchTests, PresetCoverageTests), no suite.
     - CMiX.UI or the Studio: UI and Studio.
     - CMiX.Core: Core and Studio.
     - CMiX.Foundation: Foundation, Core and Studio.
     - CMiX.Hap: Hap, Core and Studio.
<!-- after -->
  2. End of a plan, and before a push: once, only the suites that the changed files can break (the table in the skill `cmix-plan`).
```

**12. Tests, the scratch copy**

```markdown
<!-- before -->
- Build and test in the repo. Only while the Studio runs (`Get-Process CMiX.Studio.Avalonia`), use a scratch
  copy at `D:\scratch\CMiX\<session id>`: `robocopy <repo> <copy> /MIR /XD bin obj .git .vs`. Edit only in
  the repo. Never delete the copy of another session. At the end, ask the owner to remove your own copy.
- After a probe in the scratch copy, touch the changed files before the build.
<!-- after -->
- Build and test in the repo. Only while the Studio runs (`Get-Process CMiX.Studio.Avalonia`), use a scratch
  copy at `D:\scratch\CMiX\<session id>`: `robocopy <repo> <copy> /MIR /XD bin obj .git .vs`. Edit only in
  the repo, and touch the changed files before the build. Never delete the copy of another session. At the end, ask the owner to remove yours.
```

**13. Names, a token**

```markdown
<!-- before -->
- A new token (color, space, size) is a question for the owner. First search for a token with the same use.
  When its value fits but its name does not, propose to rename it. No token or alias for one view only.
<!-- after -->
- A new token (color, space, size) is a question for the owner. First search for one with the same use, or one to rename.
  No token or alias for one view only.
```

Where the moved text goes, word for word:
- 7: `cmix-rename`, a new first section "The names that do not change without a plan". It takes the place of the line that points to
  CLAUDE.md. `ARCHITECTURE.md` lines 13 and 14 point to the skill for the details.
- 9: `ui.md`, at the end of "Layout and spacing".
- 11: `cmix-plan`, section 3, before the line of `structure-signs.ps1`.

### Step 4.2

`.claude/rules/code.md`, new: the header, then the two sections as they are after step 4.1.

```markdown
---
paths:
  - "**/*.cs"
  - "**/*.axaml"
---

# Rules for the folders and the names of the code
```

`.claude/CLAUDE.md`:

```markdown
<!-- before -->
## Folders and names of the Studio
(the section)
### The order of the words
(the section)
<!-- after -->
## Code files

The rules for folders, class names and the order of the words in a name are in `.claude/rules/code.md`. It loads by itself when
you open a `.cs` or `.axaml` file. Read it before you name a type in a plan.
```

Each document that names one of the two sections points to the new file: `docs/DEVELOPMENT.md` (three places), `ARCHITECTURE.md`
(the order of the words, the rule of an interface) and the executor. Search first: `git grep -n "CLAUDE.md"`.

### Step 4.3

```csharp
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

`build/select-tier1-tests.ps1` runs it for a change of `.claude/CLAUDE.md`:

```powershell
# before
    'docs/parts.md' = 'ArchitectureNamesTests', 'PartsListTests'
# after
    'docs/parts.md' = 'ArchitectureNamesTests', 'PartsListTests'
    '.claude/CLAUDE.md' = , 'AgentRulesSizeTests'
```

## Not proven

- That an agent of CodeAlta with another provider than Claude Code loads `code.md`. Only Claude Code is enabled today.
- That a shorter file gives better work. Phase 5 measures it.

## Decisions of the owner (2026-12-30)

1. Go for the three steps, with the 14 changes of the table.
2. The names are `.claude/rules/code.md` and `AgentRulesSizeTests`.
3. The limit is 2000 words.
4. No review of this phase.
