# Value labels plan

## Purpose

The owner patches the engine: every filter gives its values as lists (`Bindables`, `BindableIntegers`, `Integers`,
`Colors`, `Switches`) and links each item to a shader pin by its name. The operator at Dataland sees the same name on
the card, in the modulator popup and in the patch. Today the name of a value lives in two places (the model label and
the view caption) or in none (the plain values). After this plan, the name lives once, on the value, set by the
filter that owns it, and the Studio, the patch and the tests read it there. This follows JUCE, VST3, Unity ShaderLab,
TouchDesigner and vvvv: the name is on the parameter object, not in a UI file.

## Rules of the plan

* The stable key of a value stays its property name: the JSON key, the shader pin and the view binding do not change.
  CMiX has no second technical name: the property name is the name, the label is the display name. `Labeled(nameof(SizeBy))`
  gives "Size By": a space before each inner capital. A text with a space is kept as it is, for the few displays that
  differ from the name. The test allows a different text only for a listed exception.
* A label is set in the constructor of the owner, never saved in the project file. An old file opens as before.
  From step 1.1 on, `FromModel` ignores the label of a model and `ToModel` writes none: a model label is inert until
  phase 3 removes it. The round trip tests compare models with an empty label on both sides.
* A vector value labels its parts with the name of the vector: `CellSize.Labeled(nameof(CellSize))` gives
  "Cell Size X" and "Cell Size Y". The patch joins the two slices into the float2 pin.
* Phase 1 and 2 cover `CMiX.Core/Texturing/Filters` and `Views/Texturing/Filters` only. Phase 3 covers the rest.
* Token use: every mechanical edit over many files is one byte preserving Python script (CRLF, BOM kept), written by
  the executor and run once, never edits by hand file by file. One Opus executor per step with a narrow brief. The
  main agent reads only the commit diff of the base types and one filter, and the test counts. Tests per step by
  filter, the three suites once at the end.

## Phase 1: one name per value

| Step | What | Files | Complexity | Check |
|---|---|---|---|---|
| 1.1 | `Label` on `GenericValue<T>` with `Labeled(string)` that splits the capitals, sets the label and returns the value. `ModulatableValue<T>.Label` reads and writes `ValueSource.Label`, its own field goes; `FromModel` stops reading `m.Label` and `ToModel` stops writing it. `ModulatableVector2`, `Vector3`, `Vector4` and `Integer3` get `Labeled(name)` that labels their parts "Name X", "Name Y", ... `EnumPin<T>` reads `value.Label`, its label parameter goes. | `GenericValue.cs`, `ModulatableValue.cs`, the four vector types, `EnumPin.cs`, the filters that build an `EnumPin` (script), `GenericValueTests`, `EnumPinTests` | 3 | `Labeled_OnAValue_SplitsTheCapitals`; `Label_OfAModulatableValue_IsTheLabelOfItsValue`; `FromModel_WithALabel_KeepsTheLabelOfTheValue`; `ControlRoundTripTests` |
| 1.2 | The filters label their colors, switches and enums in the constructor: `Background = background.Labeled("Background")`. The label is the property name with spaces. | 45 filter files (script on the assignment lines) | 3 | `TextureFilterBaseTests`: the label assertions extend to `Colors` and `Switches` |
| 1.3 | The filters label their floats and ints in the constructor. `ModulatableValueModel<T>.Of(T value)` overload; the filter models and presets use it (329 places in 74 files, script). `ModulatableValueModel.Label` stays for phase 3. | the filter classes, models and presets, `FactoryPresetsTests` | 3 | `Bindables_OfEveryFilter_CarryTheShaderPinNames`; `ProjectFileCompatibilityTests` on Pouet.cmix |

Owner check after phase 1: in the patch, the five lists of Mosaic give the names Cell Size X and Y, Stagger, ...,
Size By, Background. A Pouet.cmix saved before the plan opens.

## Phase 2: the views read the name

| Step | What | Files | Complexity | Check |
|---|---|---|---|---|
| 2.1 | The captioned controls take the label of their value when no Caption is set: `DragValueModulatable`, `DragValueIntegerModulatable`, `Vector2Modulatable`, `SliderModulatable`, `SelectorColor`, `EditorRampValue`, `ToggleButtonCaptioned`. One shared way: the Caption falls back to `Label` of the DataContext, which is the value in these views. `ComboBoxCaptioned` binds `SelectedItem="{Binding SizeBy.Value}"` with no DataContext: it gets `Caption="{Binding SizeBy.Label}"` in step 2.3 in place of the text. `ContentCaptioned` (10 places) holds free content and keeps its Caption. | the control files in `CMiX.UI` and `Views/Modulation` | 4 | `CaptionTests`: a control with no Caption on a labeled value shows the label; a set Caption wins |
| 2.2 | A script lists every Caption in the filter views whose text differs from the label of its value, and every captioned control whose DataContext is not the value. The owner decides each one: the label changes, the caption stays, or the name goes on the exception list. | a report, no commit | 1 | the owner reads the list |
| 2.3 | A script removes every Caption that equals the label in the filter views (442 captions, 51 files). | `Views/Texturing/Filters/*.axaml`, `StyleCopyTests` or a new scan test | 2 | `Scan_EveryFilterView_WritesNoCaptionThatEqualsTheLabel`; `SizeLiteralTests`; `RepositoryBindingTests` |

Owner check after phase 2: a Mosaic card looks the same as before. A rename of a label in C# shows on the card, in the
patch and in the modulator popup at once.

## Phase 3: the other owners

| Step | What | Files | Complexity | Check |
|---|---|---|---|---|
| 3.1 | Sources, modifiers, layers, cameras, the mesh and the players label their values in the constructor and their models and presets use `Of(T value)` (79 places in 26 files, script). | `CMiX.Core` outside the filters | 3 | `ModifierTests.Bindables_OfAModifier_CarryTheLabelsInOrder` and the source tests |
| 3.2 | `Label` leaves `ModulatableValueModel<T>` and `Of(string, T)` goes. The upgrade converter ignores the old key. | `ModulatableValueModel.cs`, `ModulatableValueUpgradeJsonConverter.cs` and its tests | 2 | `Read_AnOldFileWithALabel_IgnoresIt`; `ProjectFileCompatibilityTests` |
| 3.3 | Phases 2.2 and 2.3 over the other views (287 captions). | `Views/**/*.axaml` | 2 | the scan test over every view |

## Out of scope

* A second short name or a unit on a value (VST3 shortTitle, JUCE label). None is needed today.
* Localisation of the labels.
* The VL patch: the owner reads `Label` from the five lists, nothing in the .vl files changes in this plan.
