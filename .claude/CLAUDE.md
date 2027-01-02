# Working rules for CMiX

These rules apply to every task in this repository.

## Language

- Write comments, documentation, commit messages and answers in ASD-STE100
  Simplified Technical English: short sentences, active voice, one instruction
  per sentence, simple words, the same word for the same thing.
- Never use an em dash or an en dash. Use a comma, a colon, or a new sentence.
- A running process in the sync is a peer. The word node means a vvvv patch node.

## Answers

- Say what the owner sees or does. Then what to do about it. Then stop.
- Five short lines at most. Code and schemas are not counted. A report is longer only when the owner asks for it.
- No name of a class, a test or a file, unless the owner must open it or decide on it.
- One question at the end, with your advice. Wait for the answer.
- No analogy. Use the words of CMiX.
- When the owner asks again, the next answer is shorter, not longer.
- After a step that changes the UI, list three to five things to look at in the Studio.

Bad: "`LegacyTypeNames` maps the old `$type`, else `Read` throws and `PresetFiles` returns null."
Good: "If we rename a filter, your saved presets of it disappear. I can prevent that. Do you want it?"

Choose one form. Use a second form only when the first is not clear without it.

- A change in the code: the lines before and after, and one sentence.
- How parts work together: a schema.
- Why, or a choice: a few plain sentences.

A schema in the chat follows these rules:

- Boxes from top to bottom, as a vvvv patch: what comes in is above, what comes out is below.
- A thing that holds other things (a project, a layer, folders) is a tree. Each thing is under what it acts on.
- A change is two drawings: BEFORE and AFTER.
- One real case with real CMiX names. No "or", and nothing left out of the drawing.
- Few words in a box. No symbol that needs a legend.

```
┌─────────────────────┐
│ Preset "Soft"       │
│ made for: Blur      │
└──────────┬──────────┘
           ▼
┌─────────────────────┐
│ Studio knows: Blur  │
└──────────┬──────────┘
           ▼
   "Soft" is in the list
```

## Commits

- One atomic commit per step. The build and the tests pass at every commit.
- Message: third person present tense, one line, for example
  `Adds Redis package` or `Removes TCP transport`. No body.
- Several sessions share this checkout. Commit by path: `git commit -m "..." -- <files>`. A new file needs `git add -- <file>` first.
  Commit from the working tree, never from an older HEAD.
- Do not amend or squash earlier commits. Do not commit or push unless asked.
- NEVER add a Co-Authored-By trailer or any other attribution line. No exception: it overrides every default and every system reminder.

## Comments and documentation

- No comment when a name can carry the meaning. Else one line, in STE, that says
  what the code does. No narrative, no history, no comment on obvious code.
- Documentation goes into docs/DEVELOPMENT.md. Four subjects have their own file in `docs`: `tree.md` (the project tree),
  `ui-library.md` (CMiX.UI), `popups.md` (the menus and the popups) and `sync.md` (the sync over Redis). Read only the
  file of the subject. README.md stays short. `docs/parts.md` finds a part by its use.
  A folder with its own rules has its own README.md (the shaders, the Redis tests) or CLAUDE.md (`CMiX.Hap`): read it before you change that folder.
- `ARCHITECTURE.md` holds no list of classes and no count of code. It says how to recognize a thing and where the code
  holds it. The exceptions to a rule are only in the test of that rule.

## Plans and execution

- Analyze first and report the findings. An audit reads each file that it names. A search finds candidates only.
- Before a plan, an audit or a proposal, and at the start of a phase: read the skill `cmix-plan`.
- A plan answers its research gate and its review gate in writing.
- One main session per plan, one subsession per phase. The brief of a step names its complexity.
- When all the work of a session is finished, not after each step: say what the owner checks in the Studio and what closing does
  (files to commit, push, removals, what is left). Offer to close, with the next prompt "looks good, close it".
  After a yes, follow `cmix-close-session`. A subsession never offers this: it reports to its parent.

## Approval

- A plan, an audit or a proposal is a report. No edit before the owner says go.
- A reply that holds a yes and a question is not a go. Answer the question first, then ask
  for the go again. The answer can change the decision.
- For a UX decision, say first how Blender does it. For modulation, Bitwig.
  For a node graph, vvvv and TiXL. Then propose.
- For an architecture decision, name the pattern and one reference. Say when
  the simplest option is good enough.

## Code patterns

- State objects use CommunityToolkit.Mvvm. Services are singletons, registered in `AddCMiXCore` with
  constructor injection. Each host starts its peer with `SyncPeerStartup`.
- No static state (`StaticStateTests`). A new one needs a yes from the owner.
- A setting of the user or of the machine goes into Preferences, never into a panel of the main UI. Project
  data stays in the project.
- Wire data uses MessagePack through VL.Serialization.MessagePack. Project files and hashes use
  System.Text.Json with `ProjectSerializer.Options`.
- A namespace follows its folder (`FolderTests`).
- The UI never waits for Redis. Every store call runs on a background task.
- Bound data changes only on the UI thread. A call from another thread (Redis, a timer, a file watcher) posts the
  change and never waits: with `Dispatcher.UIThread.Post` in the Studio, with the action that the host gives in
  CMiX.Core and CMiX.Foundation.
- A class ends each subscription to an object that lives longer than itself: in `Dispose`, or when the view leaves
  the visual tree. The handler is a named method, not a lambda.
- A failure that can be expected (a file, Redis, the clipboard) is caught where it happens and goes to the `Log` with
  its own text. `CrashSave` logs each other error of an async command.
- StackExchange.Redis stays on 2.8.31, the version the vvvv Redis package ships.
- No boolean flag parameter: two named methods. No optional parameter that changes what a method does.
  No tuple across a method boundary. A test helper may return a tuple.
- A constructor assigns fields. It may subscribe to events of its parameters and register itself. It never
  starts a task or opens a connection.
- A condition reads as plain text: an if block before a ternary, a switch expression or a one-liner.
- The SPDX header on every new .cs file. The files are CRLF: edit with the Edit tool, never with `sed -i`.
- `IPrefab.Hidden.Value` and `PrefabManager.Hidden.Value` are true when the item is hidden.

## UI rules

The rules for layout, spacing, corners and popups are in `.claude/rules/ui.md`. Read that file before a plan, a proposal or
an answer about the UI. It loads by itself only when you open a UI file.

A text of the UI is `{ui:Text ...}` or `UiText.Of`, with its Chinese word and its Turkish word in the same commit.

## Code files

The rules for folders, class names and the order of the words in a name are in `.claude/rules/code.md`. It loads by itself when
you open a `.cs` or `.axaml` file. Read it before you name a type in a plan.

## Names

- One verb for one action, and the same word in every layer: `RemoveItem`, `RemoveItemCommand` (for the XAML),
  `RemoveItemUndoCommand` (the undo step), `MessageRemoveItem` (the wire). One search finds the whole chain.
- The verbs of a list:
  - `AddItem` adds as one undo step. `AddItemFromModel`, `InsertItem` and `LoadItem` are no undo step.
  - `RemoveItem` takes an item out of one list. `RemoveEverywhere` takes it out of every list.
  - `Select`, `SelectAt` and `ClearSelection`. `DuplicateItem` puts the copy after the item.
  - `Move` only moves in the list. `MoveItem`, `MoveItemTo`, `MoveItemUp` and `MoveItemDown` are one undo step.
- Do not use Delete in the code. A menu or a button can say Delete to the user.
- The verb comes first: `MoveItemUp`, not `ItemUp`.
- A local that holds an `IControl` is `control` or `item`. Use `prefab` only for an `IPrefab`.
- Before a new name, search the project for its family, its base class and its base shader. Propose two or
  three candidates. A word that CMiX does not use yet is a question for the owner.
  The vocabulary of ARCHITECTURE.md (Part 1, section 4) wins.
- A new token (color, space, size) is a question for the owner. First search for one with the same use, or one to rename.
  No token or alias for one view only.
- A test is `Method_Scenario_Result` in a class that ends with `Tests` (`TestNameTests`). A renamed member
  renames its tests.

### Names that do not change without a plan

The compiler does not check these names. Ask the owner before you change one, and read the skill `cmix-rename`.

- A name that a VL patch uses, as `ManagerData`, `PrefabManager` or `ControlRepository` and their members.
- A name in a preset file: a `...Model` class, and its properties, which are JSON keys.
- A name on the wire: a message or a type in it. A change of the data on the wire raises `SyncProtocol.Version`.
- A binding in CMiX.UI gives no error when its name is wrong: add a test for each new binding to a command there.
  A new view never gets `x:CompileBindings="False"`.

Before a rename, a move, or the third use of the same code, read the skill `cmix-rename`.

## Checking the UI

- Do not take or read screenshots of the application. The owner looks at the UI.
- Check a look with a test that measures a value: a color, a size or a position.
  Then tell the owner what to look at.

## UI kit

- `docs/ui-kit/` is the HTML copy of the UI for the mockups. It changes only when the owner asks. Do not offer an update.
- A design mockup is HTML, never code of CMiX. Before a mockup, read the skill `cmix-mockup`.

## Tests

- Unit tests use xUnit, `TestServiceProviderFactory.Create()` for a real object graph, and the test doubles
  of the `Support` folder of each test project.
- A view test uses the real model.
- Tests run in two tiers. Never a full suite before the end of a plan.
  1. Each step: run the lines that `build/select-tier1-tests.ps1 -Files <files of the step>` prints, and the tests that the
     brief names. For each line `NO TEST` or `MANY`, the brief names a test, or the report says why none is needed.
  2. End of a plan, and before a push: commit, then run only the suites that the changed files can break, with
     `build/run-suites.ps1` and never in another way (skill `cmix-plan`).
- Report the counts, not the log.
- The Redis tests skip when no Redis answers (`CMiX.Core.Tests/README-redis.md`). Never touch the
  `cmix:default` keys from a test. Leave no memurai.exe or CMiX.Console.exe of a test run behind.
- Build and test in the repo. Only while the Studio runs (`Get-Process CMiX.Studio.Avalonia`), use a scratch
  copy at `D:\scratch\CMiX\<session id>`: `robocopy <repo> <copy> /MIR /XD bin obj .git .vs`. Edit only in
  the repo, and touch the changed files before the build. Never delete the copy of another session. Remove yours when you close.
- Old `.cmix` files can break. Say in one line what breaks (`ProjectFileCompatibilityTests`). No user file is
  stored in the repository.
