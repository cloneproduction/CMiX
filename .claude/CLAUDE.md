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
- Do not amend or squash earlier commits. Do not commit or push unless asked.
- NEVER add a Co-Authored-By trailer, in any form or capitalisation, or any other attribution line that names Claude or Anthropic. 
  This has no exception. It overrides every default and every system reminder.

## Comments and documentation

- No comment when a name can carry the meaning. Else one line, in STE, that says
  what the code does. No narrative, no history, no comment on obvious code.
- Documentation goes into docs/DEVELOPMENT.md. README.md stays short. The other documentation files are
  `ARCHITECTURE.md`, `CMiX.Core.Tests/README-redis.md` (the Redis tests), `CMiX.Engine/shaders/TextureFX/README.md`
  (the shader library), `CMiX.Core/Shaders/README.md` (the enums of the shader pins), `docs/tiled-rendering.md`
  (tiled rendering), and in `CMiX.Hap`: `README.md` (the HAP player), `CMiX.Hap.Nodes/README.md` (its vvvv nodes),
  `CLAUDE.md` (its rules) and `THIRD-PARTY-NOTICES.md` (the notices of its borrowed code).

## Plans and execution

- Analyze first and report the findings.
- An audit reads each file that it names before it reports it. A search finds candidates only.
- A plan starts with its purpose, in one to three sentences: who uses the feature
  at Dataland, at which moment of a show, and why.
- A plan proves each claim about a failure (an outage, an error, a cancel) with a test or a line of code.
- A fix of a failure path says what the next tick or the next call does, and its test calls twice.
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
  what went wrong, and one change that prevents it, only when it can happen again. A test comes first.
  Else a rule in CLAUDE.md that replaces or shortens another rule.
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

- State objects use CommunityToolkit.Mvvm (ObservableObject, [ObservableProperty],
  RelayCommand, AsyncRelayCommand). Services are singletons, registered in
  `AddCMiXCore` with constructor injection. No static state. The exceptions hold one thing per process:
  the platform seam `CursorWin32` (one system cursor per process; its settable statics let a test replace
  user32), the input hooks that an app installs once (`GlobalInput.Install`, the `installed` flags of
  `OutsideClick`, `PopupPressDrag` and `PopupMove`, and `CrashSave.Install`), `PopupMove.moveCursor`,
  `ValueDragSource.BeginDragHandler`, `ToolTipDefaults.applied`, and the icon keys (`Icons.Register`,
  `StudioIcons.Register`). Each host starts its peer
  with `SyncPeerStartup` (`StartAsStudio`, `StartAsEngineInline`, `StartAsEngineOnQueue`).
- A setting of the user or of the machine goes into Preferences (DialogPreferences), never into a panel of the main UI.
  Project data stays in the project.
- Wire data uses MessagePack through VL.Serialization.MessagePack. Project
  files and hashes use System.Text.Json with ProjectSerializer.Options.
- Namespaces follow the folder. The view of a Core class is in the folder that the class has in CMiX.Core
  (`ViewFolderTests`). The enums in `CMiX.Core/Shaders` keep the namespace `CMiX.Shaders`:
  the VL patches and the `EnumType` of the shader files name it. The views of CMiX.Studio.Avalonia keep the one namespace
  CMiX.Studio.Avalonia.Views for the view locator (see docs/DEVELOPMENT.md).
  Every other control has the namespace of its folder (`FolderTests`).
  CMiX.Core has nullable disabled; the Avalonia
  projects have it enabled.
- The UI never waits for Redis. Every store call runs on a background task.
- StackExchange.Redis stays on 2.8.31, the version the vvvv Redis package ships.
- No boolean flag parameter: two named methods. No optional parameter that
  changes what a method does.
- A constructor assigns fields. It may subscribe to events of its parameters and register itself.
  It never starts a task or opens a connection. No tuple across a method boundary.
- A condition reads as plain text: an if block before a ternary, a switch
  expression or a one-liner.
- A size, a color or a margin comes from a token. A new hardcoded value is a
  finding.
- The SPDX header on every new .cs file. The files are CRLF: edit with the Edit
  tool, never with sed -i.
- A control with a temporary mode (an edit, a rename, a recording, a grab, a drag)
  implements `IModeTemporary` and ends it with `PressEndsMode`: a left press outside
  commits, a right press cancels and opens no menu. `PressRuleTests` keeps it so.
- `IPrefab.Hidden.Value` and `PrefabManager.Hidden.Value` are true when the item is hidden.
- A search box names the control it filters with `SearchScope.Of`. A press inside that control
  keeps the focus in the box, so the user can keep typing. `Press_OnAHeaderAndAnEntryWhileSearching_KeepsTheFocusInTheSearchField`
  in `ListGroupedSearchTests` keeps it so.

## Layout and spacing

A control never sets the space around itself. Its parent sets it.

- A control theme sets no outer `Margin` on the control. A part inside a box of 24 has no margin and no padding. The box
  pads its content with `PaddingContent`, and `DockPanelContent` spaces the parts with `SpacingContent`.
- The parent sets the gap between children: `Spacing` (StackPanel), `RowSpacing` and `ColumnSpacing`
  (Grid, UniformGrid), `HorizontalSpacing` (DockPanel), `ItemSpacing` (WrapPanel), or a spaced `ItemsPanel`.
  Good: `<StackPanel Spacing="{DynamicResource SpacingMD}"><A /><B /></StackPanel>`.
  Bad: `<StackPanel><A Margin="0,8" /><B Margin="0,8" /></StackPanel>`.
- The parent sets the space around its content with `Padding`, never with a margin on the first or the last child.
  Good: `<Border Padding="{DynamicResource PaddingSection}">`. Bad: `<Border><StackPanel Margin="8" /></Border>`.
- Gaps, small to large: `SpacingXS`, `SpacingSM`, `SpacingMD`, `SpacingLG` (values in `Geometry.axaml`).
  Insides: `PaddingPanel` (root of a panel), `PaddingSection` (content of a card), `PaddingContent` (content of a box
  of 24), `PaddingText` (a text part), `PaddingTight` (4 on every side), `PaddingRule` (around a line).
  All in `Geometry.axaml`.
- The panels that hold their gap: `StackPanelPositioned` and `DockPanelPositioned` are stitched: no gap, and the joined controls share one line (set no Spacing on them).
  The body of a card or a section is a `PanelSectionBody`, with `PaddingSection` around its content. A section in a
  body reaches the edges of the body, with square corners. Its rows are inset once, by its own body. A card of a list
  in a body stays inset as a row. A view never pads its own root. Two sections next to each other are `SpacingItem`
  apart. A control in a header is always at the right end, in `Toggles`. `ContentCaptioned` holds the gap of a
  label and its value. A row of icon buttons is a `DockPanelPositioned` with `HorizontalSpacing`.
  The root of the content of a view is a `StackPanelSections`: its style holds the gap `SpacingMD` between the sections.
- An entry of a menu, of a list to pick from or of a search list has the look of `Entry` (`Entry.axaml`): use
  `MenuItemContext`, `ButtonItem` or `ContentControlEntry`. A new entry theme is `BasedOn` `Entry`, or `EntryWithContent`
  when it shows content. `Entry` holds only the states. Each entry theme sets its own size, and it never targets a
  type that its template also holds: Avalonia gives the setters of a theme to the parts of its template.
- One gap between two items of every stack (entries of a list, a tree, a menu, a drop down): `SpacingItem` (2).
  The add button above a list of cards is one more item. Each card takes `PaddingCardGapHalf` above and below: the cards are `SpacingMD` apart.
- The icon buttons at the end of an entry are a `StackPanelIcons`, `SpacingIcons` apart (boxes of `ControlHeightXS`).
  The entry ends `SpacingIcons` after the last button. The triangle and the kind icon are parts of the content panel.
  Every popup has the inset `PaddingPopup`. The content of a popup sets no padding of its own.
- The text is `SpacingContent` after an icon, as every part.
- A part that hides takes its gap with it: a margin on that part, from `GapStartSM`, `GapStartMD`, `GapEndSM` or `GapEndMD`.
- An exception is a line in `Allowed` of `SizeLiteralTests`, with its reason. There is no other way to keep a number.
  The test checks numbers only. A margin from a token passes it, and it is still a finding on any other part.
- A view never repeats a value that a style or the default of Avalonia already gives: the `Foreground` and the
  `VerticalAlignment` of a `TextBlock`, `Stretch`, a root `StackPanel` with `SpacingMD`. `StyleCopyTests` fails on a copy.
- Check: `SizeLiteralTests` fails on a number in a `Margin`, a `Padding`, a `Spacing`, a size (`Width`, `Height`, `Min...`,
  `Max...`), an `Indentation`, an `Opacity` or a `StrokeThickness` in every `.axaml` file.
  A UI task is done only when this test passes:
  `dotnet test CMiX.Studio.Avalonia.Tests --filter FullyQualifiedName~SizeLiteralTests`.

## Corners

- A positioned control draws its surface and its outline with one `BorderPositioned`. Its corners come from its place.
- `CornerRadiusAll` is the one radius. Change it in `Geometry.axaml` only.
- A part inside a `BorderPositioned` paints no square fill at its edge. A round clip never makes the corner of a fill.
- A fill that covers a part of a shape is a `BorderPositioned` with the place of the shape and `Corners` Start or End.
- A shape made of parts gives each part its place: the header of a card is Top, its content is Bottom.
- An open toggle with an attached dropdown keeps only its top corners: the class `dropdown`. When the dropdown
  opens up, the toggle keeps only its bottom corners: the class `dropdown-up`.
- The parts of a stitched group overlap by one line: `SpacingStitched`.
- Check: `CornerPixelTests` and `CornerRuleTests`.

## Popups

- A popup, a flyout, a menu and a context menu open with `PopupAnchoring` at one `PopupPlace`:
  - `UnderButton`: a dropdown under its button, as a ComboBox list or the + of the tree. It opens up only when
    there is no room below. With `PopupTip.Shows` it is a popover, as the modulator dot: the tip points at the
    button and the popup never covers it.
  - `UnderCursor`: a menu at the pointer or on the pressed button, as a context menu, Shift+A or Resolve Sync.
    A context menu opens on the entry used last, else on its default entry, else on its first entry. An Add popup (`PanelAdd`,
    `PanelAddTypes`) always opens on its first item, the search field. An entry that replaces data
    (`MenuAnchor.ReplacesData`) is never under the pointer.
  - `BesideEntry`: beside the entry that opens it, as a submenu.
  - `CenterOfWindow`: a popup in the middle of the window, as the About screen. A press outside closes it and does nothing else.
- A new place is a question for the owner. The question also says where the popup opens again after a move.
- The options are set per use: the title (`PopupTitle.Text`), the width (`PopupWidth`), the tip (`PopupTip.Shows`)
  and the close rule (`PopupClose`). Never a `Placement` or an offset on a popup.
- A control that opens a popup on a press declares it with `PopupPressDrag.Opens`. A press opens, a release after a move
  picks, a click keeps the popup open. An entry of a popup uses `Entry` (it sets `PopupPressDrag.IsEntry`). A tooltip closes
  when the pointer enters it. `PressReleaseTests` keeps it so.
- A toggle that opens a dropdown is a `ToggleButtonPopup`. Its content is `PopupContent`; the width (`PopupWidth.MatchesButton`),
  the alignment (`PopupAnchoring.Alignment`), the place (`PopupAnchoring.Place`, `UnderButton` by default), the title
  (`PopupTitle.Text`) and the close rule (`PopupClose`) are set on the toggle. No view writes a `Popup` by hand:
  `PopupWiringGuardTests` keeps it so. An add menu opens `UnderCursor`, with the caption as its title. `Scan_EveryToggleOfAnAddMenu_OpensUnderCursor` keeps it so.
- A popup UnderCursor or CenterOfWindow with a title moves by a drag of its title, as a window does (`PopupMove`). A click on the title does nothing, and an open submenu closes. A move is not kept: the next open is at the place
  of its `PopupPlace` again. `PopupMoveTests` keeps it so.
- A popup does not move when its content changes. `PopupSession` owns one open popup, and `PopupSessions` keeps the open popups of a window.
- The rules and the design are in docs/DEVELOPMENT.md.

## Folders and names of the Studio

- A folder has the name that tells a new developer what is inside. Choose in this order:
  1. The CMiX word, when the folder holds a CMiX thing: `Modulation`, `Presets`, `Tempo`.
  2. Else the common software word: `Factories`, `Editors`, `Persistence`, `Networking`.
  3. Else ask the owner.

  A word that fits any class is not a name: Services, Helpers, Utils, Common, Managers.
  Folders that exist keep their names.
- In CMiX.Studio.Avalonia, a subject of a show is at the first level: `Prefabs`, `Presets`, `Preview`, `Tempo`, `Tree`. A part that runs
  the application is in `Shell`: `Shell/Logs` holds the log of the session, `Shell/Settings` reads and writes the files of the
  user, `Shell/Persistence` holds the running project, `Shell/DependencyInjection` holds `AddCMiXStudio`. Its controls are in
  `Views/Shell`. `Views` holds the controls and the code that reads the visual tree. A new folder at the first level is a
  question for the owner (`FolderWordsTests`).
- A type that uses no subject is in CMiX.Foundation. A subject is in CMiX.Core. CMiX.Foundation.Tests references only
  CMiX.Foundation, so its build proves it. A move of a message or a model type between the projects changes the wire.
- One subject has one word in all the projects: CMiX.Core gives it, else CMiX.UI, else the Studio. The code of a
  subject is in `<Subject>`, its controls are in `Views/<Subject>` (`FolderWordsTests`).
- A test is in the folder of the type that it tests. A test of a rule of the whole project is in the root.
- A new type goes into the folder that fits it. When no folder fits, make one with a name
  from that order.
- The same holds for CMiX.Core and CMiX.UI. In CMiX.UI, an attached property, a behavior and a converter go into the
  folder of their job, next to the types they serve: `PopupClose` is in `Popups/Input`.
  There is no AttachedProperties, Behaviors or Resources folder. A converter that serves
  the views of many folders (`ColorToBrushConverter`) stays in `Converters`.
- One type per file. A file has the name of its type. A private nested type is allowed. A public
  or internal nested type is not: it gets its own file.
  `OneTypePerFileTests` keeps it so in CMiX.UI, CMiX.Studio.Avalonia and CMiX.Core.
- A class name says what the class does. Service, Helper and Util are not names. Manager
  stays the word of the Core managers. A type that tells the user something writes to the `Log`.
  A type that asks the user a question is a `...Prompt`. A type that holds the rules of one
  action is `...Rules`. A live observable copy of a setting is `...State`. The shape of a
  file is `...Settings` or `...File`.
- A type gets an interface only when a test replaces it, when it hides Avalonia or the
  platform, or when it is a role that a shared part asks a control for: `ValueMenu` asks for
  `IValueText` (Copy and Paste) and `IValuePresets` (the presets). Else inject the concrete class.
- Every registration of the Studio is in `AddCMiXStudio`. `App.axaml.cs` and the tests call
  it. A test registers its fakes after the call.
- A static class is allowed when it holds pure functions and no state, for example
  `MainWindowOwner.Find()` and `JsonSettingsFile`.

## Names

- One verb for one action, and the same word in every layer: the list
  (`ManagerData`), the manager (`PrefabManager`), the view command (`...Command`),
  the undo class (`...UndoCommand`), the wire message (`Message...`) and the sender
  (`CollectionSync.Send...`). One search for the verb finds the whole chain.
- The verbs of the list code:
  - `AddItem` adds an item as one undo step. `AddItemFromModel` adds from a model
    and is not an undo step. `InsertItem` and `LoadItem` are the low level forms.
  - `RemoveItem` takes an item out of one list. `RemoveEverywhere` takes it out of every list.
  - `Select` and `SelectAt` select. `ClearSelection` selects nothing.
  - `Move` moves in the list. `MoveItem(old, new)`, `MoveItemTo(item, index)`,
    `MoveItemUp` and `MoveItemDown` move as one undo step.
  - `DuplicateItem` copies an item and puts the copy after it.
- Do not use Delete in the code. A menu or a button can say Delete to the user.
- The verb comes first: `MoveItemUp`, not `ItemUp`.
- `...Command` is a command of a view for the XAML. `...UndoCommand` is an undo step.
  The two never share a name.
- A wire message has the name of its action: `MessageAddItem`, `MessageRemoveItem`,
  `MessageMoveItem`, `MessageSelectItem`, `MessageClearSelection`.
- A local that holds an `IControl` is `control` or `item`. Use `prefab` only for an `IPrefab`.
- Before a new name, search the project for the pattern of its family and follow it.
  Propose two or three candidates. A word that CMiX does not use yet is a question
  for the owner. The vocabulary of ARCHITECTURE.md (Part 1, section 4) wins.
- Before a new name on a subclass or a shader, search its base class and its base shader for the same name.
- A new space token is a question for the owner. First use `PaddingContent`, `SpacingContent` and `PaddingText`.
- A test class ends with `Tests`. A test method is `Method_Scenario_Result`, for example
  `Move_Entries_MoveTheItemAndStopAtTheEdges`.
  When a member gets a new name, the tests that carry the old name get the new one.

### The order of the words

- A name reads from the kind to the thing: the kind first, then what it is for.
  The first word is what a person types first in a search.
  A person looks for a Button, then for the right button.
- The kind is the Avalonia base control when there is one: Button, ToggleButton, ListBox,
  ComboBox, TextBox, Slider, ScrollViewer, TabItem, Expander, Menu, DragValue.
  Else the kind is one of the CMiX kinds: Panel, Card, Tab, List, Editor, Selector, Settings,
  Section, Entry, Frame, Dialog, Window, Toolbar, Badge, Notification.
- A Panel is an area of the window or a part of a view that holds other controls: `PanelInspector`,
  `PanelSide`, `PanelAddTypes`. A Card is one item of a list, on its own surface: a layer, a
  composition, a modulator, a filter.
  A view with several of one kind starts with the plural kind: `TogglesRow`, `BadgesKindCount`.
- Controls, Host, Indicator, Item (for an entry), View, and Manager (for a view) are not kinds.
- Examples: `ListBoxEditable`, `ToggleButtonBox`, `ButtonModulatorAssign`, `DragValueModulatable`,
  `PanelSync`, `TabLayerCamera`, `ListPrefabSlot`, `TextBoxSearch`.
- A domain view keeps the exact name of its model, for the view locator.
  Theme keys follow the same order.
  `x:Name` in XAML is camelCase.
- A type that is not a control reads from the thing to its role: the thing first, then what it does
  with it. Examples: `DragStartRules`, `PointerAwayCloser`, `SearchScope`, `TreeDropRules`.
- A subclass keeps the word of its base class: `MainWindowDialogManager : DialogManager`.
- A converter is `<Input>To<Output>Converter` when it changes one value of one type
  (`ColorToBrushConverter`, `NullToBoolConverter`). Else it is `<Thing>Converter`
  (`CategoryToneConverter`, `PeerSyncStateConverter`).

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
- Names in XAML: a binding to a wrong name gives no error. The tests
  `CommandBindingTests` and `RepositoryBindingTests` catch some of them. Add a test
  for each new binding to a command.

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

- Unit tests use xUnit, TestServiceProviderFactory.Create() for a real object
  graph, and the test doubles of the `Support` folder of each test project.
  CMiX.Studio.Avalonia.Tests links `TempFolder`, `FakeCredentialStore`, `FakeTimeProvider` and `InMemorySyncStore` of
  CMiX.Core.Tests and `PointerInput` of CMiX.UI.Tests as linked files. `SourceTree` is in
  CMiX.Studio.Avalonia.Tests only.
- Tests run in two tiers. Never a full suite before the end of a plan.
  1. Step and phase: `--filter FullyQualifiedName~<Type>Tests` for every type that changed,
     plus SizeLiteralTests, ColorLiteralTests, TestNameTests, XmlnsPrefixTests and the tests the brief names.
     A step that changes a shared control (ExpanderIndented, Card, EntryContent) also runs the tests that name it.
     A step that adds or removes an expander also runs SectionColorTests and ExpanderLookTests.
     Core: the Redis class the step touches.
  2. End of a plan, or before a push: the five suites once (Core, Foundation, UI, Studio, Hap). Twice only when a
     test was flaky in this plan.
- A mockup gets no tests (see UI kit). Tests come when it becomes a real feature.
- Report the counts, not the log.
- The Redis tests need a Memurai or Redis on 127.0.0.1:6379 and skip when it
  does not answer. The outage tests start their own Memurai on port 6380 and
  skip when the port is busy. Never touch the cmix:default keys from a test.
- Leave no memurai.exe or CMiX.Console.exe of a test run behind.
- First check if the Studio runs (`Get-Process CMiX.Studio.Avalonia`). Else build and test in the repo.
  Only while it runs, build and test in a scratch copy of the repo at
  `D:\scratch\CMiX\<session id>`, never on C:. Sync it with
  `robocopy <repo> <copy> /MIR /XD bin obj .git .vs`. Edit only in the repo.
  Never delete a folder outside your own scratch copy. At the end of the work, the session
  asks the owner to remove its own scratch copy, as it does for a finished plan.
- Old `.cmix` files can break. Say in one line what breaks. `ProjectFileCompatibilityTests` shows it when
  `CMIX_SAMPLE_PROJECTS` names a folder with `.cmix` files. No user file is stored in the repository.
