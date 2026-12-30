---
paths:
  - "**/*.cs"
  - "**/*.axaml"
---

# Rules for the folders and the names of the code

## Folders and names of the Studio

- A folder name tells a new developer what is inside: the CMiX word first (`Modulation`), else the common
  software word (`Persistence`), else ask the owner. Never Services, Helpers, Utils, Common or Managers.
  Folders that exist keep their names.
- One subject has one word in all the projects, the word of CMiX.Core first. Its code is in `<Subject>`, its controls are
  in `Views/<Subject>`. A part that runs the application is in `Shell`.
  A new folder at the first level is a question for the owner (`FolderWordsTests`).
- A type that uses no subject is in CMiX.Foundation. A subject is in CMiX.Core. A move of a message or a model
  type between them changes the wire.
- An attached property, a behavior and a converter are next to the types they serve.
- A test is in the folder of the type that it tests. A test of a rule of the whole project is in the root.
- A class name says what the class does, never Service, Helper or Util. Manager is only for the Core managers.
  `...Prompt` asks the user, `...Rules` holds the rules of one action, `...State` is a live copy of a setting,
  `...Settings` or `...File` is the shape of a file. A message to the user goes to the `Log`.
- A type gets an interface only when a test replaces it, when it hides Avalonia or the platform, or when a
  shared part asks a control for a role (`IValueText`). Else inject the concrete class.
- Every registration of the Studio is in `AddCMiXStudio`. A test registers its fakes after the call.
- A static class of pure functions is allowed.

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
