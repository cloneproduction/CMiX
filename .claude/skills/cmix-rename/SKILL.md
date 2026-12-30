---
name: cmix-rename
description: How to rename or move a type, a member or a file of CMiX, and how to make a part shared. Read it before a rename, a move, or the third use of the same code.
---

# Rename, move and share

## The names that do not change without a plan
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

## 1. Rename
1. Search the name in `.cs`, `.axaml`, `.md` and the VL patches: `git grep -nw OldName`,
   in this repository and in the parent repository.
2. Write or find the test that shows the name works, before the change.
3. Replace whole words only, with the Edit tool (`replace_all`) or the rename of the IDE. Never replace plain text. Never `sed -i`: it writes LF.
4. Build. Run the tests of the types that changed (tier 1). Search the old name again. One commit per rename.
5. For a bigger change or a new group of types, run the skill `naming-consistency` if you
   have it. It reports and does not rename. It is a personal skill and not part of this repository.

## 2. Make a part shared
A part becomes shared at its third use. The uses of an approved plan count. Answer in the plan:
1. Is it the same thing, or does it only look the same today? Two parts that change for different reasons stay two parts.
2. What is its name without its first use? Two or three candidates. The owner chooses.
3. Where does it belong now? No subject: CMiX.Foundation. A control with no Core type: CMiX.UI. A subject: CMiX.Core. In the Studio: the folder of its subject, else `Shell`.
4. What do the old copies become? Each copy goes in the commit that uses the part at its place.

The commits, each with green tests: the rename, the move, then one commit per place that uses the part and removes its copy.
The last commit adds the row of the part to `docs/parts.md` and removes its line from "Candidates".
Ask the owner first for a name that a VL patch, a preset or the wire holds. A move of a message or a model between CMiX.Core and CMiX.Foundation changes the wire.
