# The Threshold filter in CMiX: plan

The first filter of the CMiX side of the uber shaders (`docs/plans/texturefx-uber-plan.md`, section 2.8), so the owner
tests the card and the shader together. Decided on 2026-12-01: one effect, end to end, Threshold. Nothing is coded
until the owner says go.

## Summary

Three layers, as every filter of CMiX: the Core control and its model, the Studio view, the engine class. New in
this one: a Core value `Ramp` for the colors, and a Studio view model that bridges it to `EditorRamp`,
because CMiX.UI and Core do not reference each other. The new filter takes the name `Threshold`: it replaces the old
filter of the same name, whose shader was the VL.Addons node. The engine class is the owner's work and is not in this plan.
Four steps in two phases.

## 1. What the analysis found

| Fact | Where | What follows |
|---|---|---|
| CMiX.UI and Core reference nothing of each other; the Studio references both | the three `.csproj` files | the Core value is a Core record; a Studio view model bridges it to `EditorRamp` |
| A `GenericValue<T>` carries float, int, bool, string, Guid and enums today; no class, no list. The wire serializer takes plain types with no attribute; JSON too | `GenericValue.cs:49-92`, `SyncPeer.Send.cs:16`, `ValueWalker.cs:22-35` | `GenericValue<Ramp>` works when `Ramp` is an immutable record; a new instance per edit is a change; `ValueWalker` gets one case |
| A filter is a `TextureFilterBase` with `Bindables` for the floats and `GenericValue<T>` for the rest; its model carries the defaults; DI and the add menu find it by reflection | `Threshold.cs`, `ThresholdModel.cs`, `AddableTypes.cs:36-40`, `ControlFactory.cs:103-160` | the new filter needs no registration |
| The view has the exact name of the Core type, derives from `PanelFilter`, uses `DragValueModulatable` for a float and `.Value` with `.ResetCommand` for the rest | `Views/Texturing/Filter/Threshold.axaml`, `PanelFilter.axaml` | the view `Threshold.axaml`, changed |
| The engine maps the short name of the Core type to a VL class that implements the engine `ITextureFilter` | `CMiX_ENGINE.Definitions.vl:14919, 37299, 47219` | the VL class `Threshold` of the engine reads the new members; the owner patches it, outside this plan |
| The enums of the shader pins live in `CMiX.Shaders`; `Read` has 17 values | `CMiX.Engine/csharp/CMiX.Shaders/src/Read.cs` | Core references the package and uses `Read` as the T of a `GenericValue` |
| `ResetMenuTests` lists the editors that must have a Reset menu; `EditorRamp` is not in the list | `ResetMenuTests.cs:116` | the list gets `EditorRamp` |

## 2. The design

The Core value, in `CMiX.Core/Colors/`:

```csharp
public sealed record RampStop(float Position, string Color);          // the color as a hex text, as every color of CMiX
public sealed record Ramp(IReadOnlyList<RampStop> Stops)      // two at least, in the order of the position
{
    public static Ramp Default() => ...;                           // black to white
}
```

The control holds `GenericValue<Ramp> Ramp`, the model `GenericValueModel<Ramp>` with the default.
JSON writes the list of stops. The wire carries the record. The undo is one value change per edit.

The filter `Threshold`, the pins of `CMiXThreshold_TextureFX.sdsl` in the same order:

| Value | Type | Default |
|---|---|---|
| `Read` | `GenericValue<Read>` (the package enum) | Luma |
| `Low`, `High`, `Softness`, `Blur`, `Invert` | `ModulatableValue<float>` in `Bindables` | 0.5, 2, 0, 0, 0 |
| `Ramp` | `GenericValue<Ramp>` | black to white |
| `Cycles`, `Phase` | `ModulatableValue<float>` | 1, 0 |

The Blend card of `PanelFilter` stays as it is (IsEnabled, Opacity, Blend Mode). Channels, Mask, Transform and Sample
Mode come with the shared stage of the next filters, not now.

The Studio bridge, `RampViewModel` in `CMiX.Studio.Avalonia/ViewModels/Texturing/`: it takes the Core
`GenericValue<Ramp>`, exposes a CMiX.UI `Ramp` for `EditorRamp`, writes a new Core record into the
value on every `Changed` of the editor, and rebuilds the editor stops when the Core value changes from the wire or the
undo. It gives `ResetCommand` through. The view binds `<ui:EditorRamp Stops="{Binding Editor}" ResetCommand=...>`.
The names clash across the two namespaces; the bridge uses two aliases.

## 3. Plan

Complexity: 1 Sonnet subagent, 2 to 4 Opus subagent, 5 the main agent. One commit per step; tier 1 at every commit;
builds and tests in the scratch copy. The break of a saved Threshold is accepted (question 1); step 1.2 says in its report what
`ProjectFileCompatibilityTests` shows on the sample projects.

### Phase 1: Core

| Step | Goal | Files | Complexity | Test | Commit |
|---|---|---|---|---|---|
| 1.1 | `RampStop` and `Ramp` records, `Default()`, a JSON round trip, the `ValueWalker` case (a changed copy with one more stop) | `CMiX.Core/Colors/RampStop.cs`, `Ramp.cs`, `CMiX.Core.Tests/ValueWalker.cs`, `RampJsonTests.cs` | 3 | `RampJsonTests`, `OneTypePerFileTests` | `Adds the ramp value` |
| 1.2 | Core references `CMiX.Shaders`; `Threshold` and `ThresholdModel` get the values of section 2 in place of the old ones; `Read` in `EnumFileValuesTests`; the old values go | `CMiX.Core/CMiX.Core.csproj`, `Texturing/Filters/Threshold.cs`, `ThresholdModel.cs`, `CMiX.Core.Tests/EnumFileValuesTests.cs` | 3 | `ControlRoundTripTests`, `EnumFileValuesTests` | `Replaces the Threshold filter with the uber one` |

### Phase 2: Studio

| Step | Goal | Files | Complexity | Test | Owner checks | Commit |
|---|---|---|---|---|---|---|
| 2.1 | `RampViewModel`: the bridge of section 2, with tests of both directions and of the undo as one step | `ViewModels/Texturing/RampViewModel.cs`, `CMiX.Studio.Avalonia.Tests/RampViewModelTests.cs` | 3 | `RampViewModelTests` | nothing | `Adds the ramp view model` |
| 2.2 | The view `Threshold.axaml` on `PanelFilter`, the old rows replaced: Read as `ComboBoxCaptioned`, the floats as `DragValueModulatable`, the gradient as `EditorRamp` through the bridge; `EditorRamp` in the list of `ResetMenuTests` | `Views/Texturing/Filter/Threshold.axaml`, `ViewModels/EnumProviders.cs`, `ResetMenuTests.cs` | 3 | `ResetMenuTests`, `ModulatedReadOnlyTests`, `ValueBindingTests`, `SizeLiteralTests`, `StyleCopyTests` | the card in the inspector: Add, Threshold; the gradient editor on it; a modulator on Low | `Replaces the Threshold card` |

### Out of scope: the engine

The VL class `Threshold` of the engine reads the new members and drives `CMiXThreshold` with the strip on Input 2. The
owner patches it. The strip from the stops is patch work too.

## 4. Questions for the owner

1. Answered 2026-12-01: the new `Threshold` replaces the old one, no converter, the break of a saved Threshold is accepted.
2. Answered 2026-12-01: the value is `Ramp`, with `RampStop`, in `CMiX.Core.Colors`; the CMiX.UI class and the control carry the same word (`Ramp`, `EditorRamp`). The Studio bridge uses aliases for the two `Ramp` types.
3. Answered 2026-12-01: Core references the package `CMiX.Shaders` for the enum `Read`. Everything the shaders need lives in that package from now on: no new shader enum in Core. The old enums of Core (`BlendMode`, `HalftoneMode`, `KuwaharaType`, `InvertChannel`, `PulseChannel`, `AlphaChannel`, `MaskChannel`) belong to the old filters and leave with them at the switch; they are not moved now, because the engine patch names them by their full name and a move turns a node red. `BlendMode` has its copy in the package, kept in step by `ShaderEnumTests`.
