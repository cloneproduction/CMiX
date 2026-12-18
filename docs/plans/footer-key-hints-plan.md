# Plan: key hints in the footer of the Studio

## Purpose

The operator at Dataland programs and runs a show in the Studio. During a show, the operator looks at one fixed place, the footer of the
main window, and reads the name of the control under the pointer and the gestures that it takes. No gesture must be learned from a
manual, and no wrong gesture changes a live value.

## References

- Bitwig, The Window Footer (chosen by the owner): the footer shows the hovered object, its name, then gesture and action pairs. During an
  action it shows the modifiers, and the one in use is brighter.
- Blender, Status Bar: the left side shows the mouse buttons and the keys of the active tool. The middle shows the reports.
- Pattern: Chain of Responsibility (GoF). The nearest visual ancestor of the hovered control that has hints answers. The class handler on
  `TopLevel` follows `PopupPressDrag`. The state per window is an instance on the window, as `PopupSessions.In`.

## Decisions of the owner

| Question | Decision |
|---|---|
| Source of the hints | The control under the pointer, as Bitwig. A running temporary mode wins. |
| Pointer over a control with no hints | The footer is empty. No fallback to the focused control. |
| Value and applied value | Not shown. |
| Name of the control | In capitals, before the hints. |
| Notice | At the right end of the footer. The hints take the free width from the left. |
| Look | As `docs/ui-kit/mockups/footer-key-hints.html`: name and keys `ForegroundBrush` in capitals, words `TextMutedBrush`, no key cap, `SpacingLG` between pairs, `SpacingSM` inside a pair. |
| Held modifier (phase 4) | `ActiveForegroundBrush`. Not the accent. |
| Preferences | The card Tree becomes Footer. The caption becomes "Show key hints". The JSON key `ShowKeyHints` stays. |
| Dialogs | No hints. A dialog has no footer. |
| Popups | A popup shows its hints in the footer of the main window. A popup with no hints gives the hints of its opener. |
| Double click on `DragValue` | None. Reset stays in the right click menu. |
| One mechanism | An attached property. No interface. |
| Proof | Phase 0 runs the probes as the first step (owner go). |

Held for the discussion after the last phase, with the default that the code uses until then:

| Question | Default in the code |
|---|---|
| Q2. `KeyHintContent.Caption` or `Title` (CMiX uses Title for the full name) | `Caption` |
| Q3. Hints of an integer DragValue and of a slider that cannot edit | One method `ValueKeyHints.For(isInteger, isEditable, state)` |
| Q4. Typing in a TextBox of a hinted card pins the footer to the card | Typing wins over the pointer |

## Design

### Types, all in `CMiX.UI/KeyHints`, namespace `CMiX.UI.KeyHints`, except `ValueKeyHints`

| Type | Job |
|---|---|
| `KeyHint` (kept) | One pair: the keys and the words. |
| `KeyHintContent` (new record) | What the strip shows: `Caption` and `Hints`. |
| `KeyHintSource` (new static class) | Attached property `Hints`: the hint list of a control or a view. `Nearest(Visual)` does the walk. |
| `KeyHintPointer` (new) | One instance per window. Finds the control that the footer shows and publishes its `KeyHintContent` on the window (attached property `Content`). `Of(TopLevel)` gives the instance of the window, also from a popup root. |
| `KeyHintStrip` (kept, new look) | Draws a `KeyHintContent`. |
| `ValueKeyHints` (new static class, `CMiX.UI/Values`) | The shared hint lists of `DragValue` and `SliderCMiX`. |

A control holds only its hint list. Controls of one kind share one static list. `KeyHintPointer` makes the `KeyHintContent`. The hints are
`KeyHintSource.GetHints(source)`. The caption is the first non empty `ControlTitle.Of(control)` on the way from the pointed control up to
the source, both included (CMiX.UI/Values/ControlTitle.cs). So a tree entry with a title and no hints shows its name with the hints of the
tree. A view with no title, such as the tree panel, gives an empty caption.

### Which control the footer shows

1. The last held owner of a running temporary mode, when the walk from that owner finds hints. Every mode starts in `PressEndsMode.Start`
   or `StartTakingClick` with its owner control. `PressEndsMode.Hook` finds the `KeyHintPointer` of the window once
   (`KeyHintPointer.Of(press.TopLevel)`, through `PopupSessions.WindowOf` for a popup root), keeps it in a field, and holds the owner.
   `Dispose` releases through that field, so a detached owner is released too. The held owners are a list: `Hold` adds, `Release` removes
   that owner, the last one counts.
2. Else the control that holds the pointer capture, else the control under the pointer: `e.Pointer.Captured ?? e.Source`.
3. Else an empty strip.

```csharp
var source = KeyHintSource.Nearest(LastHeld) ?? KeyHintSource.Nearest(pointed);
```

The walk (`KeyHintSource.Nearest`) goes up the visual parents. The first control with `KeyHintSource.Hints` wins. At the top of a popup the
walk continues at the opener of the popup: from the popup host (`PopupRoot`, or `OverlayPopupHost` in the headless tests), its `Parent`
is the `Popup`, and the opener is `popup.PlacementTarget ?? popup.Parent`. Probe P2 proves this form for a context menu, a flyout and a
`ToggleButtonPopup`. The logic of `ToolTipDefaults.ControlOf` (`FindLogicalAncestorOfType<Popup>()`) fails for a `ToggleButtonPopup`, whose
content is a logical child of the toggle.

On Win32 a move over a popup reaches the class handler with the `PopupRoot` as sender, and `KeyHintPointer.Of` gives the window. The
headless platform puts popups in the overlay layer, and a move over a context menu or a flyout does not reach the window there. So the
tests of popups call the walk and the pointer class directly. The move from a popup back to the window is checked live in the Studio.

`KeyHintPointer` follows `KeyHintSource.HintsProperty.Changed` with a class handler: a new list on the shown control shows at once.

A `PointerExited` of a TopLevel clears the pointed control only when that control is in the TopLevel that raised the exit. So a move from a
popup back to the window never empties the footer.

### Facts that shape the design

- `KeyHints` cannot be a type name in CMiX.UI: it is the namespace `CMiX.UI.KeyHints` (KeyHint.cs).
- Most temporary modes are private or internal objects. There is no list of active modes. `PressEndsMode` is the one place that knows the
  owner. Real members: `Start(Control owner, IModeTemporary mode)`, `StartTakingClick(Control owner, IModeTemporary mode)`, private
  `Hook(Control, IModeTemporary, LeftPress)`, fields `_owner`, `_mode`, `_press`, `_moves`, `_escapeKeys`. `Dispose` sets `_press` and
  `_moves` to null.
- Every focused TextBox is a mode (`CancelOnRightClick.TypingMode`). Rule 1 counts only an owner whose walk finds hints.
- `DragValue` gestures: drag changes, Shift+drag is fine (not for an integer), Ctrl+drag snaps, click types a value, Ctrl+wheel steps,
  Ctrl+Shift+wheel is a tenth (not for an integer), right click opens the menu. During a drag: right press or Escape cancels.
- `DragValue` and `SliderCMiX` states: a drag starts in `ValuePress.TryStart` and ends in `IDragTarget.DragEnded`. A click ends the
  gesture first, then edits: Dragging, Idle, Editing. `IsEditing` and `IsReadOnly` are properties. The modulated editors bind `IsReadOnly`.
  A local value set by the control wins over a style, so each control is the one writer of its hints.
- `ButtonModulatorAssign` is the `TrailingContent` of the DragValue, so its own hints win by `Nearest`.
- `EditorCurve` has gesture properties bound to the Keymap. `EditorRamp` has none.
- No overlay popups exist in the repository. Every popup is its own TopLevel.
- The strip binds its own `Height`, `Padding` and `Background` today.
- No static state: the class handlers are added in a static constructor, with an empty `Start()` that `GlobalInput.Install` calls.
  `PopupSessions` uses the same pattern.

## Tests

Tier 1 for every step: the named filters, plus `SizeLiteralTests`, `ColorLiteralTests`, `XmlnsPrefixTests` (CMiX.Studio.Avalonia.Tests)
and `TestNameTests` (CMiX.Core.Tests, linked). A step in CMiX.UI also runs `OneTypePerFileTests` and `FolderTests`
(CMiX.Studio.Avalonia.Tests). Test classes without a project name are in the project of the type they test.

## Phases and steps

### Phase 0: proof

| Step | cx | Work | Files | Tests | Owner checks |
|---|---|---|---|---|---|
| 0.1 | 3 | Probe tests on Avalonia, no product code: P1 to P5 of Risks. A failed probe stops the plan at the step it changes. | CMiX.UI.Tests/KeyHints/KeyHintPointerTests.cs (new) | `~KeyHintPointerTests` | Nothing visible. The probes pass. |

### Phase 1: CMiX.UI

| Step | cx | Work | Files | Tests | Owner checks |
|---|---|---|---|---|---|
| 1.1 | 2 | Adds `KeyHintContent`. The strip takes `Content` in place of `Hints`. `TreeHints` writes `Content`. | KeyHintContent.cs (new), KeyHintStrip.cs, TreeHints.cs, CMiX.UI.Gallery MainWindow.axaml.cs, KeyHintStripTests.cs, ShortcutBaselineTests.cs, TreeKeyHintStripTests.cs, the other tests that read `HintStrip.Hints` | `~KeyHintStripTests`, `~TreeKeyHintStripTests`, `~ShortcutBaselineTests`, `~ProjectTreeSearchExitTests`, `~TreeMenusTests` | No visible change. |
| 1.2 | 2 | New look: name and keys in capitals, words `TextMutedBrush`, no key cap. The strip drops its own padding, background and height; `PanelProjectTree` sets them for now. Removes `ContentControlKeyCap`, `KeyCapPadding`, `KeyCapBorderThickness`. | KeyHintStrip.cs, ContentControlKeyCap.axaml (removed), CMiXTheme.axaml, Geometry.axaml, TextBlock.axaml (comment), PanelProjectTree.axaml, Gallery (strip sample and `KeyCaps()`), ShortcutTextLookTests.cs, GeometryScaleTests.cs, ShortcutBaselineTests.cs, TreeKeyHintStripTests.cs | `~KeyHintStripTests` (`Show_AHint_ShowsTheKeyInCapitals`, `Show_ACaption_ShowsItInCapitalsBeforeTheHints`), `~ShortcutBaselineTests`, `~ShortcutTextLookTests`, `~GeometryScaleTests`, `~TreeKeyHintStripTests`, `~StyleCopyTests` | Under the tree: keys in capitals, words grey, no frame around a key, keys and words on one baseline. |
| 1.3 | 4 | Adds `KeyHintSource` (`Hints`, `Nearest` with the popup opener) and `KeyHintPointer` (instance per window, `Of`, pointer, capture, exit rule, caption walk, class handler on `HintsProperty.Changed`, publishes `Content`). `GlobalInput.Install` calls `KeyHintPointer.Start()`. The opener logic of `ToolTipDefaults.ControlOf` moves to one shared place. | KeyHintSource.cs, KeyHintPointer.cs (new), GlobalInput.cs, ToolTipDefaults.cs | `~KeyHintPointerTests`: `Move_OverAControlWithHints_GivesItsContentToTheWindow`, `Move_OverAChildOfTwoSources_GivesTheNearest`, `Move_OverAControlWithNoHints_GivesNoContent`, `Move_OverAnOpenMenu_GivesTheHintsOfItsOpener`, `Move_OverATitledChildOfASource_GivesTheTitleOfTheChildAndTheHintsOfTheSource`, `Leave_TheWindow_GivesNoContent`, `Leave_APopupIntoTheWindow_KeepsTheContentOfTheWindow`, `Drag_AValueOutOfItsControl_KeepsItsContent`, `SetHints_OnTheShownControl_ChangesTheContentOfTheWindow`; `~ToolTipTests` | No visible change. |
| 1.4 | 3 | `PressEndsMode` holds its owner in `KeyHintPointer` from `Hook` to `Dispose`, through a field. Held owners are a list. | PressEndsMode.cs, KeyHintPointer.cs | `~KeyHintPointerTests` (`Start_AMode_ShowsTheHintsOfItsOwnerWhileThePointerIsElsewhere`, `Dispose_TheMode_GivesTheHintsOfThePointerBack`, `Start_AModeOnAnOwnerWithNoHints_KeepsTheHintsOfThePointer`, `Start_AModeInAPopup_HoldsInTheWindowOfThePopup`, `Dispose_AfterTheOwnerLeftTheTree_ReleasesTheHold`, `Release_TheSecondOfTwoModes_ShowsTheFirstAgain`), `~PressEndsModeTests`, `~PressRuleTests` | No visible change. |

### Phase 2: Studio footer

| Step | cx | Work | Files | Tests | Owner checks |
|---|---|---|---|---|---|
| 2.1 | 4 | The strip goes into the footer of `MainWindow` (a `DockPanel` with `HorizontalSpacing` `SpacingLG`), bound to the content of the window, the notice at the right end. `TreeHints` sets `KeyHintSource.Hints` on the tree panel. Removes the strip from `PanelProjectTree`, `TreeContext.HintStrip`, `PanelProjectTree.HintStrip` and the token `HintStripPadding`. `PanelNotices`: no centre, comment. Preferences: card Footer, caption "Show key hints". Docs and comments. | MainWindow.axaml, PanelNotices.axaml, PanelProjectTree.axaml and .cs, TreeContext.cs, TreeHints.cs, DialogPreferences.axaml, InterfaceSettings.cs, InterfaceState.cs (comments), Geometry.axaml, docs/DEVELOPMENT.md, tests | `~TreeKeyHintStripTests` (renamed `TreeKeyHintsTests`, reads `KeyHintSource.GetHints(view)`; the strip tests move), new `~MainWindowFooterTests` in CMiX.Studio.Avalonia.Tests/Views/Windows (`Move_OverTheTree_ShowsTheIdleHintsInTheFooter`, `Move_OffTheTree_EmptiesTheFooter`, `Move_OverTheAddPanelOfTheTree_ShowsTheMenuHints`, `Show_TheFooter_HasTheHintsAtTheLeftAndTheNoticeAtTheRight`, `ShowKeyHints_Off_HidesTheStripAndKeepsTheNotice`, `Show_ALongNotice_KeepsItsWidthAndCutsTheHints`, `Show_TheIdleHints_FitTheFooterOfTheDefaultWindow`, `Click_OnTheStrip_TakesNoFocusAndNoClick`), `~PanelNoticesTests` (`Show_TheFooter_StandsAtTheBottomUnderTheAreasWithTheNoticeAtTheRightEnd`), `~ProjectTreeSearchExitTests`, `~TreeMenusTests`, `~TreeGrabTests`, `~CornerPixelTests`, `~DialogPreferencesTests`, `~InterfaceStateTests`, `~StudioSettingsFileTests` | (1) No strip under the tree. (2) Pointer over the tree: the tree keys in the footer. (3) Pointer over the inspector: footer empty. (4) Ctrl+F, then pointer away: the Search hints stay. (5) G on an entry: the Grab hints. (6) Shift+A: ESC close. (7) A notice shows at the right end. (8) Preferences: card Footer, "Show key hints" hides the strip. |

### Phase 3: value controls

| Step | cx | Work | Files | Tests | Owner checks |
|---|---|---|---|---|---|
| 3.1 | 3 | `ValueKeyHints.For` (idle, dragging, editing, read only; integer and not editable cases). `ValuePress.IsPressed`. `DragValue` and `SliderCMiX` set `KeyHintSource.Hints` in one method, called in the constructor, after `TryStart`, in `DragEnded`, and on `IsEditing` and `IsReadOnly` changes. | ValueKeyHints.cs (new), ValuePress.cs, DragValue.cs, SliderCMiX.cs | `~ValueKeyHintsTests` (new, CMiX.UI.Tests/Values), `~KeyHintPointerTests` (`Drag_ADragValue_ShowsTheDragHints`), `~DragValueTests`, `~SliderCMiXTests`, `~CaptureLostTests` | Hover a DragValue: (1) full name in capitals, (2) DRAG, SHIFT+DRAG, CTRL+DRAG, CLICK, CTRL+WHEEL, RIGHT CLICK. (3) During a drag: SHIFT, CTRL, RIGHT CLICK cancel. (4) In the edit box: ENTER, ESC. (5) A modulated value shows no DRAG. |
| 3.2 | 3 | Hints of `ButtonModulatorAssign`. | ButtonModulatorAssign (axaml.cs) | new `~ButtonModulatorAssignTests` case or class in CMiX.Studio.Avalonia.Tests/Views/Modulation | Hover the dot of a value: its own hints. |
| 3.3 | 3 | `EditorCurve` builds its hints from its gesture properties and builds them again when one changes. `EditorRamp` gives a fixed list. | EditorCurve.cs, EditorRamp.cs | `~EditorCurveTests`, `~EditorRampTests` | Hover the curve: Remove, Nudge, Copy, Paste with the keys of the Keymap page. Change a key there: the footer follows. Hover the ramp: its fixed hints. |

### Phase 4: held modifier

| Step | cx | Work | Files | Tests | Owner checks |
|---|---|---|---|---|---|
| 4.1 | 3 | `KeyHint.Modifiers`. `KeyHintPointer` publishes the held modifiers of the window. The strip draws the matching hints with `ActiveForegroundBrush`. | KeyHint.cs, KeyHintPointer.cs, KeyHintStrip.cs, ValueKeyHints.cs | `~KeyHintStripTests`, `~KeyHintPointerTests` | Drag a value and hold Shift: "SHIFT+DRAG fine" is brighter. Release: normal again. |

### Phase 5: other controls

| Step | cx | Work | Files | Tests | Owner checks |
|---|---|---|---|---|---|
| 5.1 | 2 | Tree entries: `ControlTitle.Text` is the name of the entry. No hints of their own. | EntryTree.axaml or .cs | `~KeyHintPointerTests` style case in `~TreeKeyHintsTests` (`Move_OverAnEntry_ShowsItsNameWithTheTreeHints`) | Pointer on an entry: its name in capitals before the tree keys. |
| 5.2 | 2 | Cards of a list (`ListBoxReorder`): drag moves. | ListBoxReorder | `~ListBoxReorderTests` | Pointer on a card: DRAG move. |
| 5.3 | 2 | Area edges (`AreaEdgeDrag`): drag resizes. | PanelAreas or AreaEdgeDrag | `~PanelAreasTests` | Pointer on the edge between two areas: its hints. |

Then the three suites once, and the retrospective.

### Phase 6: decisions of the discussion after phase 5

Decisions of the owner (2026-12-18), after the review of phase 6:

| Point | Decision |
|---|---|
| Name in the content | `KeyHintContent.Caption` becomes `Title`. |
| `ValueKeyHintKind` | Kept. |
| Typing | Typing still wins. A rename field gives ENTER confirm, RIGHT CLICK / ESC cancel. |
| Rule of the hints | (1) A control that reacts to a press has hints. (2) A part that acts on the same thing as its control shows the hints of the control: the + and - buttons, the text and the `LeadingContent` of a value get no hints of their own. A button with an action of its own gets its own hints: the eye and the cross of a card. (3) Where no control above the pointer has hints, the footer is empty. |
| Which gestures | Every gesture of a control shows, the common ones too (Blender and Bitwig show them). Related keys form one hint (Blender: "XYZ Axis"). A test checks that the line of each control fits the footer of the default window. |
| Card header | The hints say what the card does today. The card does not change. |
| Tree entries | No part hints. The name of the entry, then the keys of the tree. |
| State of a value control | `ValueKeyHints.Of(kind, IEditableValue value, ValuePress press)`. No boolean parameter. `IEditableValue` gets `IsReadOnly`. |
| Curve editor | Idle: the actions of a point. A drag: its modifiers and the cancel. The keys are the keys of the Keymap. The four nudge keys form one hint, "move point". Plain words, no "nudge". |
| Held modifier | Brightens every hint that uses it, the shortcuts too. Kept. |
| Open popup | An open popup holds the footer until it closes (`PopupSession` holds and releases), as a temporary mode does. Every menu gives its own hints. No scheduled clear. The leave rule of the main window stays as it is. |
| Modal scope | A held control (a mode or an open popup) is a scope. With no scope, or with the pointer inside the scope, the control under the pointer answers. Outside the scope, the scope answers. "Inside" is the check of `PressEndsMode` (owner, its visual children, its `SearchScope`), shared, not copied. Pattern: Blender draws the keys of the running modal operator, else of the tool under the cursor; VS Code scopes its context keys to a view. |
| `PopupOpener` | Kept. It uses the rule of Avalonia `Popup`: `PlacementTarget ?? FindLogicalAncestorOfType<Control>()`. A test keeps the tooltip on it. |
| Eye | Follows the state: CLICK hide when the item shows, CLICK show when it is hidden. |

Facts read for this phase (review of phase 6):
- A card header does not use `ClickOpensAndCloses` or `DoubleClickOpensAndCloses` (Card.cs uses `ClickSelects` and `DragMoves`). The header is the toggle of the Expander. One click on the kind icon opens and closes. One click on the empty area selects and opens and closes (`CardTests` `Click_TheEmptyArea_RaisesHeaderClickedAndOpensAndClosesTheCard`). One click on the name selects only.
- The parts of an entry are private parts of `EntryContent` (`_disclosure`, `_kindIcon`, `_name`). `EntryContent` is the one writer of the hints of its parts.
- The rename of a tree entry and of a card is `TextBoxEditable`. While it edits, the held owner is its inner box (`TextEdit`: `PressEndsMode.Start(_box, this)`).
- `EditorCurve`: Alt is read at the press on empty space and starts a bend. A bend drag takes Shift fine, not Ctrl snap.
- Avalonia 11.3 `ToolTipService` has no scheduled close. The class handler on the TopLevel is good enough; raw input is not public in 11.3.

| Step | cx | Work | Files | Tests | Owner checks |
|---|---|---|---|---|---|
| 6.1 | 2 | Renames `KeyHintContent.Caption` to `Title`, `CaptionOf` to `TitleOf`, and the tests and comments that mean this name. | KeyHintContent.cs, KeyHintPointer.cs, KeyHintStrip.cs, EntryTree.axaml (comment), KeyHintStripTests.cs, KeyHintPointerTests.cs, MainWindowFooterTests.cs | `~KeyHintStripTests`, `~KeyHintPointerTests`, `~MainWindowFooterTests` | No visible change. |
| 6.2 | 2 | `IEditableValue.IsReadOnly`. `ValueKeyHints.Of(kind, value, press)` picks the state; `For` becomes private. `DragValue` and `SliderCMiX` call it in one line. The idle lists group the modifiers: SHIFT fine (drag and wheel), CTRL snap. | IEditableValue.cs, ValueKeyHints.cs, DragValue.cs, SliderCMiX.cs | `~ValueKeyHintsTests` (`Of_EachStateOfAControl_GivesItsList`), `~DragValueTests`, `~SliderCMiXTests`, `~KeyHintPointerTests` | Hover a value: DRAG change, SHIFT fine, CTRL snap, CLICK type, CTRL+WHEEL step, RIGHT CLICK menu. |
| 6.3 | 3 | `PopupSession` holds the content of its popup in the `KeyHintPointer` of the window when it opens, and releases it when it closes. A menu gives its own hints: CLICK pick, ESC close. `PopupOpener` uses `FindLogicalAncestorOfType<Control>()`. A test keeps the tooltip on `PopupOpener`. | PopupSession.cs, PopupOpener.cs, the menu theme or `MenuItemContext`, ToolTipTests.cs | `~PopupSessionTests`, `~KeyHintPointerTests` (`Open_APopup_HoldsItsHintsWhileThePointerIsElsewhere`, `Close_ThePopup_GivesTheHintsOfThePointerBack`), `~ToolTipTests` (`Show_ATooltip_FindsItsButtonThroughThePopupOpener`), `~MainWindowFooterTests`, `~PopupSessionsTests` | Open a context menu of the tree: CLICK pick, ESC close, wherever the pointer is. Move back to the tree and stop: no blink. Close the menu: the tree hints. |
| 6.4 | 3 | `EntryContent` writes the hints of its parts from named sources (`EntryKeyHints.OfCard`, `EntryKeyHints.OfEntry`), cached. Card: kind icon CLICK open; empty area CLICK select and open, DRAG move; name CLICK select, DRAG move. RIGHT CLICK menu when the item has a menu. Only DRAG move depends on the list (`ListBoxReorder.CanMove(item)`). The eye (CLICK hide or CLICK show, from the state) and the cross (CLICK remove) give their own hints. Tree entries get no part hints. | EntryKeyHints.cs (new, CMiX.UI/Entries), EntryContent.cs, Card.cs, Card.axaml, EntryComposable.axaml.cs, TogglesComposable.axaml, ListBoxReorder.cs, the eye and the cross | `~EntryKeyHintsTests`, `~CardTests` (the hint tests of 5.2 change), `~EntryComposableTests`, `~EntryContentTests`, `~ListCardTests`, `~ListBoxReorderTests`, `~EntryIconTests` | On a card header: the title CLICK select, DRAG move; the icon CLICK open; the eye CLICK hide, then CLICK show after the click; the cross CLICK remove. |
| 6.5 | 2 | The rename field: the inner box of `TextBoxEditable` gets ENTER confirm, RIGHT CLICK / ESC cancel, once, in the constructor. | TextBoxEditable.axaml.cs | `~TextBoxEditableTests`, `~TreeKeyHintsTests` (`Rename_AnEntry_ShowsTheConfirmAndCancelHints`), `~CardTests` (`Rename_TheTitleOfACard_ShowsTheConfirmAndCancelHints`) | F2 on a tree entry, then pointer away: ENTER confirm, ESC cancel. The same in the rename of a card. |
| 6.6 | 3 | `EditorCurve`. Idle: CLICK add, DRAG move, ALT+DRAG bend (when the axis bends), the remove key, the four nudge keys as one hint "move point", the copy and paste keys as one hint, RIGHT CLICK menu. Drag of a point: SHIFT fine, CTRL snap, RIGHT CLICK / ESC cancel. Drag of a bend: SHIFT fine, RIGHT CLICK / ESC cancel. The keys come from the gesture properties. | EditorCurve.cs | `~EditorCurveTests` (`Move_OverTheCurve_ShowsTheIdleHints`, `Drag_APoint_ShowsTheDragHintsUntilTheRelease`, `Drag_ABend_ShowsNoSnap`, `Hints_AChangedNudgeKey_ShowsTheNewKey`), `~MainWindowFooterTests` (`Show_TheIdleHintsOfTheCurve_FitTheFooterOfTheDefaultWindow`) | Hover the curve: one line that fits. Drag a point: SHIFT fine, CTRL snap, cancel. Change a nudge key in the Keymap: the footer shows it. |
| 6.7 | 2 | The plan file: the Names table and the samples match the built code. | docs/plans/footer-key-hints-plan.md | none | No visible change. |
| 6.8 | 1 | CLAUDE.md, Tests, after the line on expanders: "A step that renames the header of an expander also runs SectionColorTests." Written only after the owner says yes to this line. | .claude/CLAUDE.md | none | No visible change. |

Then the three suites once, and the retrospective.

## Names

| Name | State | Reason |
|---|---|---|
| `KeyHint`, `KeyHint.Of`, `KeyHintStrip`, `KeyHintStrip.KeySeparator`, `TreeKeyHints`, `TreeHints`, `TreeHintMode`, `PanelProjectTree.HintMode` | kept | They say what they are. |
| `InterfaceSettings.ShowKeyHints`, `InterfaceState.ShowKeyHints`, `showKeyHintsToggle` | kept | A saved settings file keeps its key. |
| `KeyHintStrip.Hints` | changed to `Content` | The strip shows a caption and hints. |
| `treeCard` | changed to `footerCard` | The card holds the footer option. |
| `PanelProjectTree.HintStrip`, `TreeContext.HintStrip` | removed | The tree has no strip. |
| `TreeKeyHintStripTests` | changed to `TreeKeyHintsTests` | It tests `TreeKeyHints` and `TreeHints`. |
| `HintStripPadding`, `KeyCapPadding`, `KeyCapBorderThickness`, `ContentControlKeyCap` | removed | The key caps go. |
| `KeyHintContent` | added (owner) | What the footer shows. |
| `KeyHintSource` with `Hints` and `Nearest` | added (owner) | Thing then role, as `SearchScope`. |
| `KeyHintPointer` with `Content`, `Of`, `Start`, `Hold`, `Release` | added (owner) | It finds the hints under the pointer. `Of` follows `PopupSessions.In`. |
| `ValueKeyHints` with `For` | added (owner) | As `TreeKeyHints`: the hints of one kind of control. |
| `ValuePress.IsPressed` | added | The state of a press, read by the hints. |
| `ValueKeyHintState` (Idle, Dragging, Editing, ReadOnly) | added | The state that picks the hints of a value control. |
| `KeyHint.Modifiers` | added, phase 4 | The modifiers of a hint, to draw it brighter. |
| `MainWindowFooterTests`, `ValueKeyHintsTests`, `KeyHintPointerTests` | added | Tests in the folder of their type. |

## Before and after

`KeyHintSource.Nearest`:
```csharp
public static Control? Nearest(Visual? from)
{
    for (var at = from; at != null; at = at.GetVisualParent())
    {
        if (at is Control control && GetHints(control) != null)
            return control;
    }

    // The opener: the host of the popup has the Popup as Parent; the opener is its PlacementTarget, else its Parent.
    return PopupOpener.Of(from) is { } opener ? Nearest(opener) : null;
}
```

`PressEndsMode`:
```csharp
// Hook, before
ends._moves.AddHandler(InputElement.PointerMovedEvent, ends.OnMoved, RoutingStrategies.Tunnel, handledEventsToo: true);
return ends;
// Hook, after
ends._moves.AddHandler(InputElement.PointerMovedEvent, ends.OnMoved, RoutingStrategies.Tunnel, handledEventsToo: true);
ends._hints = KeyHintPointer.Of(press.TopLevel);
ends._hints?.Hold(owner);
return ends;
// Dispose, after: first lines
_hints?.Release(_owner);
_hints = null;
```

`KeyHintStrip`, one key:
```csharp
// before
var cap = new ContentControl { Focusable = false, Content = hint.Keys[i] };
cap.Bind(ThemeProperty, cap.GetResourceObservable("ContentControlKeyCap"));
item.Children.Add(cap);
// after
item.Children.Add(new TextBlock { Text = hint.Keys[i].ToUpperInvariant() });
```

`TreeHints.Show`:
```csharp
// before
Context.HintStrip.Hints = TreeKeyHints.For(mode, shown.Shortcuts);
// after
KeyHintSource.SetHints(Context.Owner, TreeKeyHints.For(mode, shown.Shortcuts));
```

`MainWindow.axaml`, the footer:
```xml
<!-- before -->
<Border Padding="{DynamicResource PaddingContent}" DockPanel.Dock="Bottom">
    <ViewsNotices:PanelNotices DataContext="{Binding Notices}" />
</Border>
<!-- after -->
<Border Padding="{DynamicResource PaddingContent}" DockPanel.Dock="Bottom">
    <DockPanel HorizontalSpacing="{DynamicResource SpacingLG}">
        <ViewsNotices:PanelNotices DataContext="{Binding Notices}" DockPanel.Dock="Right" />
        <ui:KeyHintStrip
            x:Name="hintStrip"
            Content="{Binding (ui:KeyHintPointer.Content), ElementName=mainWindow}"
            IsVisible="{Binding Interface.ShowKeyHints}" />
    </DockPanel>
</Border>
```

`DialogPreferences.axaml`:
```xml
<!-- before -->
<ui:ExpanderIndented x:Name="treeCard" Header="Tree" ...>
    ... Caption="Show key hints under the tree"
<!-- after -->
<ui:ExpanderIndented x:Name="footerCard" Header="Footer" ...>
    ... Caption="Show key hints"
```

`DragValue` (phase 3.1):
```csharp
private void ShowKeyHints()
{
    var state = ValueKeyHintState.Idle;
    if (IsReadOnly)
        state = ValueKeyHintState.ReadOnly;
    if (_press.IsPressed)
        state = ValueKeyHintState.Dragging;
    if (IsEditing)
        state = ValueKeyHintState.Editing;
    KeyHintSource.SetHints(this, ValueKeyHints.For(state, IsInteger, isEditable: true));
}
```

## Risks and proofs

| # | Claim | Proof | Step it changes when it fails |
|---|---|---|---|
| P1 | A class handler on `TopLevel` gets the moves of a `DragValue` drag with capture, and `e.Pointer.Captured` is inside the `DragValue`. | Probe `Move_DuringADragValueDrag_ReachesTheTopLevelWithTheCapturedPart`. | 1.3 |
| P2 | From a part of a context menu, a flyout and a `ToggleButtonPopup`, the walk finds the opener. | Probe `Move_OverAnOpenMenu_FindsItsOpener`: true with `popup.PlacementTarget ?? popup.Parent` from the host, false with `FindLogicalAncestorOfType<Popup>()` for a `ToggleButtonPopup`. | 1.3 (done: the design uses the form that holds) |
| P3 | Content that scrolls under a still pointer changes the hovered control with no move. | Probe `Scroll_UnderAStillPointer_ChangesThePointerOverElement`. Fallback: the footer changes at the next move. | 1.3 |
| P4 | `PointerExited` reaches the `TopLevel` when the pointer leaves the window, and from a popup to its window. | Probe `Leave_TheWindow_RaisesPointerExitedOnTheTopLevel`. Fallback: `WindowBase.Deactivated`. | 1.3 |
| P5 | KeyDown of Ctrl or Shift alone reaches the TopLevel that has the keys. | Probe `KeyDown_AModifierAlone_ReachesTheTopLevel`. | 4.1 |
| R1 | A mode that is not disposed keeps its hold. | Tests of 1.4. | |
| R2 | The binding `(ui:KeyHintPointer.Content)` gives no error when it is wrong. | Test `Move_OverTheTree_ShowsTheIdleHintsInTheFooter` on the real `MainWindow`. | |
| R3 | A long notice takes the width of the hints. | Test `Show_ALongNotice_KeepsItsWidthAndCutsTheHints`. | |
