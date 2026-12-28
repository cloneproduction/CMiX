# UI spacing plan: fix the parts that touch, and keep new parts from touching

Written 2026-12-28. Changed the same day after a review by a Fable agent, and after the decision of the owner on the gaps. A report. No step starts before the owner says go for its phase.
Branch: `refactor/tree-structure`. Other sessions change files in the same checkout: each step edits only its lines.

## Purpose

The operator at Dataland changes values in the inspector between two cues, often in the dark and in a hurry. Rows that
touch the title bar, the sides or an expander are hard to tell apart. This plan gives every panel the right space now,
and makes the right space the default, so an agent that adds a filter or a panel cannot forget it without a red test.

## What is wrong, and why

All values are measured in the headless tests, on 2026-12-28.

| Place | Now | Rule | Cause |
|---|---|---|---|
| A filter or a texture in the inspector: title bar, left side, right side | 0 | 8 | The body around the item has no padding |
| Image, TouchBlob, TypeWriter, VideoIn: last row, then Filter | 0 | 8 | A plain `StackPanel` in `Texture.axaml` |
| Entity, section Texture: Filter, then Mask | 0 | 2 | A plain `StackPanel` in `SectionEntityTexture.axaml`, and the panel does not see a section inside a view |
| Mesh: the shape settings, then Geometry FX | 4 | 8 | The two sections are in a `StackPanel`, so the panel above sees a row |
| Mesh, inside Geometry FX and Displacement: two rows | 8 | 4 | A `StackPanel` with a `Spacing` of its own |
| A texture view and the rows above it, in the Texture and the Mask of an entity | 4 | 8 | The panel does not see a section inside a view |
| Every filter and every texture with its last expander open: the last row, then Add Modulator | 8 inside the lighter body, then 12 below it | 8 and 8 | The list adds its half gap of 4 |
| The mask with no texture: the rows, then the next section | 12 | 8 | An empty view takes no height, but it takes a gap |
| Above and below an add button (Add Modulator, Add Filter) | 12 next to an expander, 4 above Filter | 8 | The list adds its half gap of 4 to the gap of the panel |
| A texture in a stack: Output Mapping, then the first row of the texture | 16 with the fix of 1.1 | 8 | The box above and the body below each give 8 |

Why it was not found:

- `PanelSectionBody` has a padding of 0 when nobody sets it. Nothing warns.
- `SizeLiteralTests` finds a number that is written. It does not find a gap that is missing, or a token that is the wrong one.
- One test expected the 0: `Select_AFilterEntry_KeepsTheRowsOfTheFilterAtTheirPlace`.
- The rules in `ui.md` were right. An agent did not follow them, and every test passed.

## The rule in one table

The owner decided on 2026-12-28: 4 is the standard gap, 8 is the gap between groups, and nothing is bigger.
A gap starts and ends at the edge that the eye sees. The body of an open expander is a lighter surface, so its edge counts:
8 inside it and 8 below it is right. Two gaps of 8 with no visible edge between them are a mistake.

This table replaces the text about gaps in `.claude/rules/ui.md` (step 3.3).

| I add | I use | The space |
|---|---|---|
| Rows, expanders and lists of cards | `StackPanelSections`, with no `Spacing` | Two rows 4, a group and the part next to it 8, two expanders 2. An expander and a list of cards are groups |
| Fields that are one value or one group | `StackPanelPositioned`, `DockPanelPositioned` or `UniformGridPositioned` | They share one line |
| A place that shows the view of an item | `PanelSectionBody`, with no `Padding` | 8 on every side. An expander reaches the sides |
| A list of cards | `ListCard` | 8 between two cards, and 8 above and below the list with its add button |
| A view | No padding and no margin on its root | The body around it gives the space |
| A theme that binds `Padding` on a `PanelSectionBody` | A setter of `Padding` in the theme | The default of the body does not apply there |

Two parts touch only when they are one control, or a header and its content. A test that expects 0 gives the reason.

## What was tested before this plan

Everything here ran in the scratch copy `D:\scratch\CMiX\2af8ba-gaps`. It is a probe and not code to copy as it is.

| Claim | Proof |
|---|---|
| The fix of the inspector works for every filter and every texture | `PanelInspectorInsetTests` failed on them before the fix and passes after it |
| The fix does not change the cards of a layer | The first version doubled their padding. `PanelFilterTests.Layout_ASectionOfAFilterCard_ReachesTheEdgesOfTheCardBodyWithSquareCorners` found it. The cards now use the plain view |
| Filter and Mask get 8 and 2, with Filter closed and open | Measured on Image, TouchBlob, TypeWriter, VideoIn and CheckerBoard |
| The panel can look through every view, also a filter and a section control | Measured. The panel alone changes one kind of gap in the Studio: two rows with an empty part between them go from 8 to 4 |
| The stacks of expanders in 11 views can become `StackPanelSections` | Measured. Two expanders stay 2 apart everywhere. Only the places of the first table change. 129 tests of the Studio passed |
| A body can have its 8 by default | The inspector wrote no padding and kept its 8. Three tests of CMiX.UI.Tests failed, see step 2.1 |
| Every gap around an add button can be 8, also after a plain row | Measured on Displace, CheckerBoard, the Transform filter, a layer and an entity. 157 tests of the Studio passed. The inside of a modifier card was not measured: step 1.6 does it |
| The gap above a texture in a stack can be 8 | Measured on Image and CheckerBoard: 8 |
| A check of the gaps finds the mistakes of an agent | Six mistakes were planted, see below |
| The rule tests of today do not find them | `SizeLiteralTests`, `StyleCopyTests`, `CornerRuleTests` and `ColorLiteralTests` passed with the first planted mistakes in place |

The planted mistakes:

| Mistake | Found |
|---|---|
| A plain `StackPanel` for the rows of a texture | Yes |
| The expanders of an entity with no gap | Yes |
| A section with a padding of 0 | Yes |
| A gap of 2 between two rows | Yes |
| The color row with no padding | Yes |
| The space added two times | No. The check of the side space gave too many false alarms. Step 2.3 stops it in the `.axaml` file instead |

The check of a gap measures the box of a part. A trial with the drawn pixels gave about 90 false alarms, because a list of
modulators has a half gap of its own today. Only the check of parts that touch uses the drawn boxes.

### The blind spot, and the pilot

The first check compared two children of one panel. It could not see a gap that two panels make together, 8 + 8. The check
must measure what the eye sees: from the bottom of the last drawn part to the top of the next one, over all the panels.

The first pilot of 2026-12-28 took away the 8 below an open expander. The owner saw that Add Modulator touched the lighter
body. So the measure must also know the edges of the surfaces: an edge divides an empty space in two, and a part that starts
at the edge of another surface touches it. With the touch put back, the measure finds it. It does not yet know that a 4 next
to a group is too small: step 3.1 adds that.

The second pilot is committed. It holds steps 1.2 and 1.3, 1.4 without `FrameMeshShape`, 1.6 without a new token,
and 1.7. The owner said yes to the token `PaddingSectionBelow` (Q1).

Still to do from the same measure: 18 when an open Filter is the last part of an open Geometry FX, with no edge between them,
and 0 between the ramp and its toggles (`EditorRamp`). To look at again with data: `PanelSyncManagement`, `SettingsSync` and
`SettingsSyncConnection`. A list with its own dark box is not a mistake (`AssetManager`, the Settings tab).
Not measured: the parts of the last quarter of the views, because a view stops the test program when it opens alone.

## Questions for the owner

| # | Question | Recommendation | Blocks |
|---|---|---|---|
| Q1 | One new space token. `PaddingSectionBelow` (8,0,8,8): a body with no space above, because the box above it gives 8. Is it accepted? | Yes. Without it a texture in a stack keeps its 16 | 1.7 |
| Q2 | Two expanders one under the other are 2 apart. Below the last row of an open expander its body keeps 8, so the next header is 8 + 2 further. After an expander in an expander it is 8 + 8 + 2. Keep it? | Keep it. The 8 is the inside of the body and the 2 is the gap, as the entries of the tree | Nothing |
| Q3 | The header of five expanders starts 4 further right than the others (`ExpanderIndent`): Filter, Mask, the Transform of the mask, Geometry FX and Displacement. Keep it? | Not in this plan. Decide when you see phase 1 in the Studio | Nothing |
| Q4 | Phase 4 lets a new agent make a panel that is thrown away. Is the cost of one agent run accepted? | Yes. It is the only proof that the rules work for an agent | 4.1 |

## Names

| Name | Keep, change or add | Reason |
|---|---|---|
| `StackPanelSections`, `PanelSectionBody`, `PaddingSection`, `SpacingItem`, `SpacingSM`, `SpacingMD` | Keep | They hold the rule already |
| `StackPanelSections.TakesPlace` | Add, private | True for a child that is visible and has a height |
| `StackPanelSections.ViewIn` | Add, private | The one part that a control shows, until a panel. Nothing for a control with a padding |
| `StackPanelSections.EdgeOf`, `StackPanelSections.IsGroup` | Add, private | They replace `StartsWithSection` and `EndsWithSection`. A group is an expander or a `ListCard` |
| `PaddingSectionBelow` | Add, a token, question Q1 | The gap of 8 above a texture in a stack |
| `Select_AFilterEntry_KeepsTheRowsOfTheFilterAtTheirPlace` | Change to `Select_AFilterEntry_AlignsItsRowsWithTheRowsOfItsSections` | It expected the mistake |
| `PanelInspectorInsetTests` | Add | The sides of the inspector |
| `StackGapTests` | Add, in the root of the Studio tests | Reads the `.axaml` files: a plain vertical stack in a view |
| `ViewPaddingTests` | Add, in the root of the Studio tests | Reads the `.axaml` files: a padding or a margin in a view |
| `GapRuleTests` | Add, in the root of the Studio tests | Opens the views and measures the gaps |

No name on the wire, in a preset or in a VL patch changes.

## The order of the work

The owner decided on 2026-12-28 that the check comes before the rest of the fixes. The check finds the problems, not the owner.
The numbers of the steps stay the same.

| Order | Steps | State |
|---|---|---|
| 1. The fixes of the trials | 1.1, 1.2, 1.3, 1.6, 1.7, and 1.4 without `FrameMeshShape` | Done, two commits |
| 2. The check for all the views | 3.1a, 3.1b. What is wrong today is in a list of the test, so the test passes and the list gets shorter with each fix | Done: `GapRuleTests` and `DrawnGaps`, 19 seconds |
| 3. The fixes of everything that the check lists | 1.4 (`FrameMeshShape`), 1.5, 2.1, then the list of the check until it is empty. The owner looks once, at the end | Done. Four entries stay in `Allowed`, each with a reason |
| 4. The rule for the agents | 2.2, 3.2, 3.3 | Done. 2.3 is not needed: `GapRuleTests` finds a space that is added two times, above and below. The sides are checked only in the inspector (`PanelInspectorInsetTests`) |
| 5. The proof with a new agent | 4.1, 4.2 | Done. The first run of the checks was green and the agent corrected nothing in its view. A separate measure of each gap, closed and open, found only 2, 4 and 8, and 8 at the two sides. It is one run on a filter, not on a new panel |
| 6. The problems that the check did not see | 5.1 to 5.6 | Done. The corrections were committed before their checks, so no mistake of today went into the lists of the tests. Each check found its mistakes before the correction |
| 7. One margin for the inspector | 6.1 to 6.4 | Done |

## Phase 1: fix CMiX now

| Step | What | Complexity | Proof | The owner looks at |
|---|---|---|---|---|
| 1.1 | Commit the fix that is in the working tree: the padded body around a filter and a texture (`PanelInspector.axaml`), the plain view in a card (`ListCardModifier.axaml`), `PanelInspectorInsetTests`, the renamed test | 1 | `PanelInspectorInsetTests`, `PanelInspectorSelectionTests`, `PanelFilterTests` | Displace in the inspector. A filter card in a layer looks as before |
| 1.2 | `StackPanelSections` only. It sees a section inside a view (`ViewIn`), and an empty view takes no gap (`TakesPlace`). It still arranges the empty view, so the view can grow later | 4 | New tests in `StackPanelSectionsTests`: a section in a `UserControl`, in a subclass of `ContentControl` with a template and in a `Border`. A control with a padding is a row. An empty view that gets content and loses it, two times. A view replaced by one of the same height that ends with a section. The commit report lists every gap that changes in the Studio | Any filter: nothing changes |
| 1.3 | `Texture.axaml` and the inner stack of `SectionEntityTexture.axaml` become `StackPanelSections` | 2 | `TextureViewTests`, `SectionEntityTextureTests`: 8 and 2, with Filter closed and open | An Image texture: the line above Filter. An entity with a texture: Filter, then Mask |
| 1.4 | `Mesh.axaml`: its three stacks become `StackPanelSections`. `FrameMeshShape.axaml` too: its rows go from 8 to 4 | 2 | `MeshViewTests` and `FrameMeshShapeTests` measure 4, 8 and 2 | The section Geometry of an entity |
| 1.5 | The stacks that hold only expanders become `StackPanelSections`: `AssetManager`, `SectionsComposable`, `TabLayerPostFX`, `PanelEntity`, `SectionEntityTexture`, `TextEntity`, `Camera`, `LightEntity`, `TabSettings`, `DialogPreferences`, `PanelComposable`. The look does not change, but a row that an agent adds later gets 8 and not 2 | 2 | `EntityPanelSpacingTests`, and the gaps before and after are the same | The panels of a layer, a camera and a light, and the Preferences: nothing changes |
| 1.6 | A list of cards is a group in `StackPanelSections` (`IsGroup`), and the root stack of `ListCard` has the margin of `PaddingCardGapHalf` turned outward. The two changes are one commit, because one alone gives 4 or 12 | 3 | `StackPanelSectionsTests`: a list after a row, before a row and next to an expander is 8. A measure of the drawn gap in a filter, an entity and a modifier card. `ListCardTests`: a press in the half gap still goes to the nearest card | Displace: above Add Modulator. An entity: above and below Add Filter |
| 1.7 | `PanelInspector.axaml`: the body of a texture takes `PaddingSectionBelow` when the settings box is above it | 2 | `PanelInspectorInsetTests`: 8 above the first row, with the settings box and without it | An Image in a stack: Output Mapping, then Filename |

`ViewIn` goes down through a control that has one visible child, until it finds a section or a panel. It stops at a
control with a `Padding`, because that control has a space of its own. The first idea, only `UserControl` and
`ContentControl`, does not see `SectionEntityModifiers` or a filter.

Order: 1.2 is before 1.3 and 1.5, because without it two section controls get 8 and not 2.
1.6 is after 1.3, so the gap below Add Filter is right at once. One commit per step.

## Phase 2: the right space is the default

| Step | What | Complexity | Proof | The owner looks at |
|---|---|---|---|---|
| 2.1 | A style gives `PanelSectionBody` the padding `PaddingSection`. The inspector and `ListBoxRepository` stop writing it. A theme that binds `Padding` to its control keeps its value, because a template value wins over a style | 2 | A new test: a body with no `Padding` has 8. The two methods of `ExpanderIndentedTests` and `PanelSectionBodyTests` that make a body with no padding write `Padding = default`: `Show_ASectionInABodyWithNoPadding_HasSquareCorners` and `Bleed_SectionInABodyWithNoPaddingInACard_TouchesTheEdgesOfTheCardBody` | Nothing changes. Displace, a filter card and the Textures tab look the same |
| 2.2 | `StackGapTests`: a plain vertical `StackPanel` in `CMiX.Studio.Avalonia/Views` with two children or more fails, also when it has a `Spacing`. A `Spacing` on a `StackPanelSections` fails too. The message names the file and says: use `StackPanelSections`. The list `Allowed` holds the exceptions, each with a reason, and a second test fails on an entry that is gone | 3 | The test fails on the `Texture.axaml` and on the `Mesh.axaml` of before phase 1 | The list of exceptions |
| 2.3 | `ViewPaddingTests`: a `Padding` or a `Margin` in a view fails, unless it is in `Allowed` with a reason. Today there are 34 in 15 files. This stops the space that is added two times | 2 | The test fails on a view with a padded `Border` around its rows | The list of exceptions |

The stacks that stay after phase 1 and that 2.2 must replace or allow: `PanelComposable`, `FullscreenQuad` and `PanelEntity`
(a box with its own padding, then sections), `EditorCurveValue`, `EditorStepsValue`, `ListPrefabSlot` and `PanelTempo` (gap 4
already, so `StackPanelSections` gives the same look), `SectionEntityModifiers`, `SelectorPreset`, `PanelSide`, `DialogFrame`,
`PanelSync`, `SettingsShortcut` and `PanelProjectTree` (popups, lists, dialogs and the tree). The step gives the reason of
each one that stays.

## Phase 3: the check runs at each UI step

| Step | What | Complexity | Proof | The owner looks at |
|---|---|---|---|---|
| 3.1a | `GapRuleTests`, the rules below, on small views that the test makes itself | 4 | One planted mistake for each rule gives one message. The same view without the mistake gives none | Nothing |
| 3.1b | `GapRuleTests` opens the real views, each with data: a texture in each texture slot, one item in each list, each value of a selector that swaps a view. The expanders are measured closed and open. The inspector shows one of each item, and the main window shows each panel. New types are found by reflection. A coverage test fails when a view of the Studio is never opened, unless it is in a list with a reason | 4 | The check finds the mistakes of the first table when phase 1 is undone in the scratch copy | The two lists of exceptions |
| 3.2 | `.claude/CLAUDE.md`, tier 1 of the tests: a step that changes a `.axaml` file or a panel also runs `StackGapTests`, `ViewPaddingTests` and `GapRuleTests` | 1 | None, a document | The line |
| 3.3 | `.claude/rules/ui.md`: the table above replaces the bullets that it covers. The section gets shorter. Its bullet Check names the three new tests. `docs/ui-library.md` gets the default padding and the two new rules of `StackPanelSections` | 2 | None, a document. The step lists each bullet that goes away and where its fact is now | The table |

The rules of `GapRuleTests`:

| Rule | Measured on | Right | Skipped |
|---|---|---|---|
| The gap that the eye sees, over all the panels | From the bottom of the last drawn part to the top of the next one, with the expanders closed and open | 2, 4 or 8 between two visible edges. 8 + 2 after an open section with the color of the panel, question Q2 | A list with its own box, and an empty place with a reason in the list |
| The gap of two children of a vertical stack | The boxes of the two children, after `TakesPlace` | Section and section 2, a row and a section 8, two rows 4. Nothing is bigger than 8. A list of cards and the part next to it 8. The tolerance is 0.1 | The stitched panels, and the inside of one library control |
| Two parts that touch | The drawn boxes: a surface, an outline, a text or an icon | More than 1.5 apart | The same |
| The rows of a body and its edges | The first row, the last row and the sides of the rows, against the body | Not nearer than 8. A section may reach the edges | A body that writes `Padding="0"` with a reason in the list |

The exceptions that were measured: the color row of `FullscreenQuad` and `PanelEntity` and the settings box of
`PanelComposable` (each has its own padding), the button column of `ListBoxEditable` (2), the settings and the statistics of
`PanelSync` (2), the room for an error message in `SettingsSyncConnection` (48),
the color picker, the dialog and the detail of `ListBoxRepository` (8).

Time: the test sets the `Transitions` of each `PanelCollapse` to null, so an expander opens at once and the test does not
sleep. The probe then took 26 seconds for all parts, with the build. The step measures one filtered run before the test
goes into tier 1. The target is less than one minute.

What the check does not find: parts that do not line up side by side, the colors, and a popup that
needs data. The eye of the owner is still needed there. A new kind of mistake becomes a new case of `GapRuleTests`.

## Phase 4: prove it with a new agent

| Step | What | Complexity | Proof | The owner looks at |
|---|---|---|---|---|
| 4.1 | A new Opus agent, in a git worktree of its own, makes a filter that is thrown away: its Core type and its view, with rows, a vector, two expanders and a texture input. Its brief says what the view shows and nothing about space. The agent reports the first run of the three tests before it corrects anything | 3 | The coverage test names the new view as opened | The view, if the owner wants |
| 4.2 | The main agent writes a small test for that one view only, which lists each pair of parts and its gap, and compares it with the table. The worktree goes away after it | 5 | The list of the gaps | The list, when a gap is wrong |

The result is one of these:

| First run of the three tests | The list of 4.2 | Meaning |
|---|---|---|
| Green | All gaps right | The rules work. The plan ends |
| Red, then the agent corrects the right parent | All gaps right | The check works. The table of 3.3 gets clearer on that point |
| Green | A gap is wrong | The check has a hole. It gets a new case, and 4.1 runs again with a new agent |

One run is one example and not a guarantee. The checks of phases 2 and 3 protect CMiX also when an agent does not follow
the rules.

## Phase 5: the problems that the check did not see

The owner found two mistakes on 2026-12-28 that the check calls right. A wider search followed: every filter, every texture,
every modulator on Blur, every modifier on each owner, each texture slot filled, all in the real inspector, and each side
panel. 62 popups were opened too. The search found the problems below, and no other wrong gap.

### Why the check missed them

- `GapRuleTests` puts each view in a body that `StartsSurface`. The real inspector does that only for a filter. So the sections
  have other colors in the test, and it sees an edge where the owner sees none.
- `DrawnGaps` measures from part to part. It does not measure the space below the last part of a section.
- `DrawnGaps` skips two rows that share a line. It does not ask if the two rows belong together.
- The rule knows an expander and a list of cards as groups. It does not know a texture slot.

### The problems

| # | Place | Now | Rule | Cause |
|---|---|---|---|---|
| A | Entity and Fullscreen Quad, Mask open: below the last row | 16, then 18 to the next header | 8 to the border | Mask and the section around it end at the same place, and each gives 8 |
| B | Entity, Geometry FX with an open Filter at its end: above Displacement | 18 | 8 to the border, then 2 | The same |
| C | Texture slot, then Mask Channel (Entity, Fullscreen Quad) | 4 | 8 | The slot counts as a row |
| D | Texture slot, then the Preset of the chosen texture (Texture, Geometry FX, Displacement), and Invert, then that Preset | 4 | 8 | The same |
| E | Color Palette modifier: the color slot, then Resample | 4 | 8 | The same |
| F | Material: Cull Mode and Transparency | Joined | 4 | `StackPanelPositioned` around two settings |
| G | 3D text: Text Alignment and Paragraph Alignment | Joined | 4 | The same |
| H | Blur: Reduce By and Read. Convert Color Space: Mode and Curve | Joined | 4, question Q5 | The same |

These drop-downs stay joined, because each pair is one choice: From and To, Address U and V, Function and Mode.
The joined number rows and color rows were listed by their kind only. Nobody judged if each of them is one group.
A check box is 16 high in a row of 24, so the eye sees 4 more above and below it. This is the same for every check box and stays.

### The rule for A and B

The owner decided on 2026-12-28: there is one 8 between the last part and the next border. An edge in the middle of 16 does not
help, because the eye still sees 16. So the first idea, a shade of its own for Mask, Geometry FX, Displacement and Filter, is
dropped, and no color changes.

An open section that is the last part of a body gives the 8, and the body around it gives none. The section reaches the bottom of the
body, as it reaches the sides. A closed section gives nothing below its header, so there the body gives its 8. While
the section opens, the body gives the part that the section does not give yet, so nothing jumps.
When the bottom corners of the body are round, the section at the bottom has the same round corners.

The rule is in `PanelSectionBody`, so every section and every card has it.

### The trial

C, D and E were changed in the scratch copy and measured in the real inspector: they are right. A, B, F, G and H were not tried.

### Decisions of the owner

| # | Question | Decision |
|---|---|---|
| Q5 | Are the two drop-down pairs of H separate settings? | Yes, 4 apart |
| Q6 | A shade of its own for a section in a section? | No. One 8 to the next border, see above |
| Q7 | The name of the property that makes a part a group | `StackPanelSections.IsGroup` |

### The steps

One commit per step. In 5.1 and 5.2 the mistakes of today go into `Allowed` with the reason "Step 5.x corrects it", so each commit
passes. Each later step removes its entries.

| Step | What | Complexity | Proof | The owner looks at |
|---|---|---|---|---|
| 5.1 | `GapRuleTests` measures the items in the real inspector, with a texture in each slot, a modulator and every modifier. The views that the inspector does not show keep the old frame. `DrawnGaps` also measures the space below the last part of an open section, and it must be 8. The work runs in parts, and the target is one minute | 4 | It finds A and B before they are fixed. A planted mistake for each new rule | Nothing |
| 5.2 | A test that reads the `.axaml` files: a `StackPanelPositioned` with a `ListBoxCaptioned`, or with a `ComboBoxEnumValue`, fails, unless it is in `Allowed` as one choice | 2 | It finds F, G and H | The list of the pairs that stay joined |
| 5.3 | A and B: `PanelSectionBody` gives no space below an open section that is its last part | 5 | `PanelSectionBodyTests`: 8 below the last row with one, two and three sections that end together, with the last one closed, and closed and opened two times. The round corners. 5.1 with no entry for A and B. `SectionColorTests` does not change | Entity: Texture with Mask open. Geometry, Geometry FX with Filter open |
| 5.4 | C, D and E: the attached property `IsGroup` on `StackPanelSections`. Set it on the two texture slots, the color slot, the two texture selectors of the mesh, and the stack of Mask Channel and Invert | 3 | `StackPanelSectionsTests`: 8 around a marked part, 4 without the mark. `DrawnGaps` fails on a 4 next to a slot | Entity: Mask, the slot, then Mask Channel. Texture with a Checker Board: the slot, then Preset |
| 5.5 | F, G and H: take the rows out of `StackPanelPositioned` | 1 | 5.2 with no entry for them | Material: Cull Mode, then Transparency. Blur, Reduce open |
| 5.6 | `.claude/rules/ui.md` and `docs/ui-library.md`: a slot is a group, two settings are never joined, and one 8 between the last part and the next border | 1 | None, a document | The changed lines |

Before and after:

```xml
<!-- C, before --> <ViewsTexturing:TextureSlot />
<!-- C, after  --> <ViewsTexturing:TextureSlot ui:StackPanelSections.IsGroup="True" />

<!-- F, before --> <ui:StackPanelPositioned> Cull Mode, Transparency </ui:StackPanelPositioned>
<!-- F, after  --> Cull Mode, Transparency (directly in the StackPanelSections)
```

Still not measured after this phase: the dialogs with data, the popups in the test (they were opened only in the search), and
two parts side by side.

## Phase 6: the inspector has one margin

Written 2026-12-28. The owner agreed with the idea. No step starts before the owner says go.

### Purpose

The operator selects one item after the other in the tree during a show. Each item must start at the same place, so the eye does
not search. The owner also wants a design and no fix for each view: a new item gets its margin with no work.

### What is wrong, and why

The inspector has no margin of its own. Each kind of item brings one, and nothing warns when it brings none.

| Item | Now | Cause |
|---|---|---|
| All 23 kinds of modifier, measured on each owner that accepts them (32 items) | 0 on the left, the right and below the title bar | No template in `PanelInspector`, so the view stands there with no body |
| Text, Camera, Light | 0 below the title bar | The same |
| The headers Mask, Filter, Geometry FX, Displacement and the Transform of the mask | 4 to the right | `Indentation`, written on each of the five |
| Entity, Fullscreen Quad | 8, by hand | A `Border` with a padding around the Color row |
| Alpha and Blend of an item | 8, by hand | A box with its own padding, and a style in the inspector that removes the second 8 below it |

`PanelInspectorInsetTests` did not find the modifiers: it measured every filter and every texture, and no modifier.

### The design

One `PanelSectionBody` in `PanelInspector` is around the item, of any kind. A view sets no outer margin. An expander reaches the
sides by itself, as today. The name of the pattern is the layout container: the parent owns the space, as in Blender, where the
panel gives the margin and each tool gives only its rows.

```xml
<!-- before -->
<ContentControl Name="editor" Content="{Binding InspectedNode.InspectorContent}">
<!-- after -->
<ui:PanelSectionBody>
    <ContentControl Name="editor" ui:PanelSectionBody.Depth="0" Content="{Binding InspectedNode.InspectorContent}">
```

`Depth` keeps the colors of today: 0 for an entity, a layer and a composition, 1 for a filter and a texture. The first trial gave all of them
0. Then an open expander of a filter had no edge, and `GapRuleTests` found 16 in place of 8. So the template of a filter and of a texture keeps
one line for its color. It has no margin.

### What was tested

In the scratch copy `D:\scratch\CMiX\2af8ba-repo`, with every modifier, filter and texture in the inspector.

| Claim | Proof |
|---|---|
| Every item with rows has 8 on the left, on the right and below the title bar | Measured on 168 items, before and after. Two kinds of modifier, Billboard and Char Writer, show nothing: they have no settings and are hidden in the menu |
| Every header of an expander reaches both sides, with no indent | The same measure |
| The gaps and the colors do not change | `GapRuleTests` and `SectionColorTests` pass |
| No other view breaks | 2956 of 2958 tests of the views and the rules passed. Two failed, as they must: one expects the indent of 4, one lists three plain stacks that are gone |

### Names

| Name | Change | Reason |
|---|---|---|
| `ExpanderIndented.Indentation`, `IndentationMargin`, the token `ExpanderIndent` | Removed | With them an agent can move a header again |
| The token `PaddingSectionBelow` | Removed | Its only use was the special rule of the inspector |
| `ExpanderIndented` | Kept | The name is no longer exact. A rename touches about 50 files: a separate question |

### The steps

One commit per step.

| Step | What | Complexity | Proof | The owner looks at |
|---|---|---|---|---|
| 6.1 | `PanelInspectorInsetTests` takes every kind of item that the tree can show from the code, and measures left, right and top. The items that are wrong today go into a list with the reason "Step 6.2 corrects it" | 3 | It names the 23 kinds of modifier, except Billboard and Char Writer, which have no settings, and Text, Camera and Light | Nothing |
| 6.2 | One body in `PanelInspector`. Out go the bodies of a filter and a texture, the special style, the token `PaddingSectionBelow`, and the padding by hand in `PanelEntity`, `FullscreenQuad` and `PanelComposable` | 4 | 6.1 with an empty list, `GapRuleTests`, `SectionColorTests` | Alpha Modifier, Camera, Entity, Blur, a texture in a stack |
| 6.3 | The indent goes: the property, the token and the five uses. `Show_FilterAndTransform_HaveTheSameIndentation` measures the place of the two headers in its place | 2 | 6.1 also measures that each header starts at 0 | Entity: Texture with Mask. Geometry with Geometry FX |
| 6.4 | A test fails when a view outside `Views/Shell` uses `PaddingSection` or `PaddingPanel`. Its message says: the inspector gives the margin. `ui.md` and `ui-library.md` say the same | 2 | The test finds the old Color row of Entity when it is put back | The changed lines of the rule |

What the owner sees change beside the margins: the expanders of Entity, Text, Camera and Light get square corners, as those of a filter.

## End of the plan

The suites of tier 2 run once: UI and Studio. The main agent then asks the owner to remove the scratch copy
`D:\scratch\CMiX\2af8ba-gaps`.
