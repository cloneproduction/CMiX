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
- NEVER add a Co-Authored-By trailer, in any form or capitalisation, or any other attribution line that names Claude or Anthropic. 
  This has no exception. It overrides every default and every system reminder.

## Comments and documentation

- No comment when a name can carry the meaning. Else one line, in STE, that says
  what the code does. No narrative, no history, no comment on obvious code.
- Documentation goes into docs/DEVELOPMENT.md. Four subjects have their own file in `docs`: `tree.md` (the project tree),
  `ui-library.md` (CMiX.UI), `popups.md` (the menus and the popups) and `sync.md` (the sync over Redis). Read only the
  file of the subject. README.md stays short. The other documentation files are
  `ARCHITECTURE.md`, `CMiX.Core.Tests/README-redis.md` (the Redis tests), `CMiX.Engine/shaders/TextureFX/README.md`
  (the shader library), `CMiX.Core/Shaders/README.md` (the enums of the shader pins), `docs/tiled-rendering.md`
  (tiled rendering), and in `CMiX.Hap`: `README.md` (the HAP player), `CMiX.Hap.Nodes/README.md` (its vvvv nodes),
  `CLAUDE.md` (its rules) and `THIRD-PARTY-NOTICES.md` (the notices of its borrowed code).
- `ARCHITECTURE.md` holds no list of classes and no count of code. It says how to recognize a thing and where the code
  holds it. The exceptions to a rule are only in the test of that rule.

## Plans and execution

- Analyze first and report the findings. An audit reads each file that it names. A search finds candidates only.
- A plan starts with its purpose, in one to three sentences: who uses the feature at Dataland, at which
  moment of a show, and why.
- A plan proves its claims before the owner reads it: a failure (an outage, an error, a cancel) with a test or
  a line of code, a claim about Avalonia or a pixel place with a probe test.
- A fix of a failure path says what the next tick or the next call does, and its test calls twice.
- Before a plan names a token, a brush, a type or a control, read its definition and one use. When no part
  fits the need, propose the new part as a question for the owner.
- A plan for a refactor lists each name it keeps, changes or adds, with the reason. A plan for a new control
  compares it, part by part, with the nearest control that exists, and names the parts that they share.
- A plan that merges copies says what each copy does alone, with a test. No shared part for two uses.
- A plan has phases and steps. Each step has a complexity: 1 goes to a Sonnet subagent, 2 to 4 to an Opus
  subagent, 5 needs the whole context and stays with the main agent. Execute phase by phase.
- Each step names what the owner checks in the Studio, else the test that proves it.
- A subagent that finds a problem outside its step stops and asks. The main agent does not edit the files of
  a step while its subagent runs.
- The main agent checks every commit before the next step: the message, no trailer, only the files of the
  step, no em or en dash, comments in STE.
- After the last phase, say what went wrong only when it can happen again, with one change that prevents it:
  a test first, else a rule that replaces or shortens another rule. The owner approves it first. No file.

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
- No static state. A new one needs a yes from the owner. `StaticStateTests` holds the list, with a reason for each.
- A setting of the user or of the machine goes into Preferences, never into a panel of the main UI. Project
  data stays in the project.
- Wire data uses MessagePack through VL.Serialization.MessagePack. Project files and hashes use
  System.Text.Json with `ProjectSerializer.Options`.
- A namespace follows its folder (`FolderTests`, `ViewFolderTests`). The exceptions are in the lists
  of `FolderTests`, with a reason for each.
- CMiX.Core has nullable disabled. The Avalonia projects have it enabled.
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

## Folders and names of the Studio

- A folder name tells a new developer what is inside: the CMiX word first (`Modulation`), else the common
  software word (`Persistence`), else ask the owner. Never Services, Helpers, Utils, Common or Managers.
  Folders that exist keep their names.
- One subject has one word in all the projects: CMiX.Core gives it, else CMiX.UI, else the Studio. Its code is
  in `<Subject>`, its controls are in `Views/<Subject>`. A part that runs the application is in `Shell`.
  A new folder at the first level is a question for the owner (`FolderWordsTests`).
- A type that uses no subject is in CMiX.Foundation. A subject is in CMiX.Core. A move of a message or a model
  type between them changes the wire.
- An attached property, a behavior and a converter are next to the types they serve.
- A test is in the folder of the type that it tests. A test of a rule of the whole project is in the root.
- One type per file, with the name of the type (`OneTypePerFileTests`).
- A class name says what the class does, never Service, Helper or Util. Manager is only for the Core managers.
  `...Prompt` asks the user, `...Rules` holds the rules of one action, `...State` is a live copy of a setting,
  `...Settings` or `...File` is the shape of a file. A message to the user goes to the `Log`.
- A type gets an interface only when a test replaces it, when it hides Avalonia or the platform, or when a
  shared part asks a control for a role (`IValueText`). Else inject the concrete class.
- Every registration of the Studio is in `AddCMiXStudio`. A test registers its fakes after the call.
- A static class of pure functions is allowed.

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
- A new token (color, space, size) is a question for the owner. First search for a token with the same use.
  When its value fits but its name does not, propose to rename it. No token or alias for one view only.
- A test is `Method_Scenario_Result` in a class that ends with `Tests` (`TestNameTests`). A renamed member
  renames its tests.

### The order of the words

- A control: the kind first, then what it is for: `ButtonModulatorAssign`, `PanelNetwork`, `ListBoxEditable`.
- The kind is the Avalonia control (Button, ListBox, Slider). Else it is Panel, Card, Tab, List, Editor,
  Selector, Settings, Section, Entry, Frame, Dialog, Window, Toolbar, Badge or Notification.
  Controls, Host, Indicator, Item, View and Manager are not kinds.
- Several of one kind start with the plural: `TogglesRow`.
- A type that is not a control: the thing first, then its role: `DragStartRules`, `TreeDropRules`.
- A domain view has the exact name of its model. A subclass keeps the word of its base class.
- A converter is `<Input>To<Output>Converter`, else `<Thing>Converter`.
- Theme keys follow the same order. `x:Name` in XAML is camelCase.

### Names that do not change without a plan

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

### How to rename

1. Search the name in `.cs`, `.axaml`, `.md` and the VL patches: `git grep -nw OldName`,
   in this repository and in the parent repository.
2. Write or find the test that shows the name works, before the change.
3. Replace whole words only, with the Edit tool (`replace_all`) or the rename of the IDE. Never replace plain text. Never `sed -i`: it writes LF.
4. Build. Run the tests of the types that changed (tier 1). Search the old name again. One commit per rename.
5. For a bigger change or a new group of types, run the skill `naming-consistency` if you
   have it. It reports and does not rename. It is a personal skill and not part of this repository.

## Checking the UI

- Do not take or read screenshots of the application. The owner looks at the UI.
- Check a look with a test that measures a value: a color, a size or a position.
  Then tell the owner what to look at.
- A layout test measures the boxes of the parts. Only `IconInsetPixelTests` (the glyph table) and
  `TextInsetPixelTests` measure ink.

## UI kit

- `docs/ui-kit/` is the HTML copy of the UI, a reference for the mockups. It changes only when the owner asks: an update
  costs too many tokens. Do not offer one, and do not report entries that are out of date.
- A design mockup is HTML, never code of CMiX: one file in `docs/ui-kit/mockups/`. No C#, no AXAML, no sandbox window,
  no build and no test. Code in CMiX starts when the owner says go for the mockup.
- A mockup spends few tokens. It links `tokens.css`, `cmix.css`, `cmix.js` and `icons.js` and copies nothing of them.
  Read only the entries that it shows. Show only the new part. The main agent writes it, with no subagent.
  Change it with small edits, not with a rewrite.

## Tests

- Unit tests use xUnit, `TestServiceProviderFactory.Create()` for a real object graph, and the test doubles
  of the `Support` folder of each test project.
- A view test uses the real model.
- Tests run in two tiers. Never a full suite before the end of a plan.
  1. Each step: `--filter FullyQualifiedName~<Type>Tests` for every type that changed, the tests that the brief
     names, SizeLiteralTests, ColorLiteralTests, CaptionBindingTests, TestNameTests, XmlnsPrefixTests and StaticStateTests.
     A new or moved file also runs FolderTests and OneTypePerFileTests.
     A step that changes a `.axaml` file or a panel also runs GapRuleTests, StackGapTests, StitchedSettingsTests and PanelInspectorInsetTests.
     A changed shared control (Card, EntryContent) also runs the tests that name it. A new or removed
     expander also runs SectionColorTests, ExpanderLookTests and ExpanderStateTests.
     A step that changes a text of the UI also runs TextInCodeTests and StaleWordTests.
     A step that changes only shader files runs only the three shader test classes.
  2. End of a plan: once, only the suites that the changed files can break. Before a push: the same, for all
     the files since the last push. Twice only when a test was flaky in this plan.
     This rule wins over an older plan.
     - Only documents: no test.
     - Shader files: the three shader test classes (ShaderRuleTests, ShaderSwitchTests, PresetCoverageTests), no suite.
     - CMiX.UI or the Studio: UI and Studio.
     - CMiX.Core: Core and Studio.
     - CMiX.Foundation: Foundation, Core and Studio.
     - CMiX.Hap: Hap, Core and Studio.
- Report the counts, not the log.
- The Redis tests skip when no Redis answers (`CMiX.Core.Tests/README-redis.md`). Never touch the
  `cmix:default` keys from a test. Leave no memurai.exe or CMiX.Console.exe of a test run behind.
- Build and test in the repo. Only while the Studio runs (`Get-Process CMiX.Studio.Avalonia`), use a scratch
  copy at `D:\scratch\CMiX\<session id>`: `robocopy <repo> <copy> /MIR /XD bin obj .git .vs`. Edit only in
  the repo. Never delete the copy of another session. At the end, ask the owner to remove your own copy.
- After a probe in the scratch copy, touch the changed files before the build.
- Old `.cmix` files can break. Say in one line what breaks (`ProjectFileCompatibilityTests`). No user file is
  stored in the repository.
