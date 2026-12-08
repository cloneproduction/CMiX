# Studio filters plan: every uber shader in the Studio, no mixers

Written 2026-12-07. A report. No code before the owner says go for a phase.

## Summary

The library has 61 uber filter files in `Filters/` and 16 old files. The Studio has 29 filters: 14 map to an uber
shader with all its pins (Mosaic, Wave, Lens, PolarToCartesian, CartesianToPolar, GradientMap, ColorGrading, Displace,
Kaleidoscope, Edge, Threshold, Blur, Kuwahara, TransformTexture), 3 are engine or layer nodes that no shader of the
library replaces (Blend, Echo, Feedback), 6 keep the pins of the old node (Ascii, Dither, SetAlpha, Shadow, ShiftRGB,
LEDPanel) and 6 are presets of an uber shader (HSCB, Invert, Pulse, TriColor, Pixelate, Halftone). 41 uber filters have
no Studio side. The owner needs one mixer, Blend: the 16 other Mixer files go.

The plan has eight phases. Phase 0 sorts the filters of the add menu into the six categories of VL.Addons. Phase 1 removes the mixers. Phase 2 adds the 13 enums that the new pins need. Phase 3 brings
the old Studio filters to their uber shader. Phase 4 adds the 41 filters, in three waves. Phase 5 is the Kaleidoscope map
and the component blend modes, held by the owner. Phase 6 lists what the owner decides later: the sources, the removal
of the old shader files. Phase 7 is the review: every old node of VL.Addons has a preset that reproduces it, checked in
code and live by the owner.

The recipe of a filter is the one of Lens, Blur and Kuwahara, three or four commits: an enum (when an int pin has none),
the model and the class (in place for an old filter, with ProjectFileCompatibilityTests on Pouet.cmix), the view, the
factory presets (the first preset equals the default model). The complexities: enum 2, model and class 2 (3 in place),
view 2, presets 2. The main agent checks every commit.

## 1. Decisions for the owner

| # | Question | Recommendation |
|---|---|---|
| D1 | `CMiXBlend` stays as the one mixer, with `CMiXMixerBase`. The other 16 mixers go. Decided by the owner on 2026-12-07. | Done. |
| D2 | HSCB, Invert, Pulse, TriColor, Pixelate and Halftone stay as they are until the owner has repatched the engine. Decided on 2026-12-07. The add menu groups the filters by category so the list stays short: phase 0. | Done. |
| D3 | Ascii and Dither have an uber shader with more pins (Glyph, Quantize). Rename the types, or keep the names? | Keep the names, give them the pins in place, as Blur. A rename needs LegacyTypeNames and gains nothing for the user. |
| D4 | The sources: 5 Studio sources (BubbleNoise, CheckerBoard, Gradient, GradientMesh, Liquish) and 17 source shaders with no Studio side. In this plan? | A plan of its own after this one. A source has no PanelFilter, no Blend and no Transform expander. |
| D5 | The 16 old files (`ASCII_CMiX`, `BlurPass1-3_CMiX` and `BlurPassBase_CMiX`, `Displace_CMiX`, `Dither_CMiX`, `Edge_CMiX`, `Halftone_CMiX`, `HeightShadows_Pass0/1_CMiX`, `Invert_CMiX`, `LEDPanel_CMiX`, `ShiftRGB_CMiX`, `TexArrayBlend_CMiX`, `Texturize_CMiX`, `Tiles_CMiX`) stay until the patch no longer uses them. When? | Phase 6, when the owner says that the patch is remapped. One commit removes them with their README rows. |

## 2. Phase 0: the filter categories and the Add Filter panel

DONE 2026-12-08: 613dfd124, b7a400af6, 46e8b9e21, 5648ffa60, fb9f6e0b3, d16556e29, 47388e9b2, plus two test fixes
(03dce9df5, ff3db03d7). `Blend` in CMiX.Core is the blend control of every filter, not a filter: the Blend category
holds Echo and Feedback until a filter with a second texture comes. `PanelAdd.Of(control)` gives the one panel of a
window. `TreeAdd` and `TreeAddGroup` serve the cards too: the rename stays a question for the owner.

Today `AddableTypes.GroupsOf` gives the modulators one group per `ModulatorCategory` and every other type one flat group.
The filters take the same pattern. The categories are the `[Category("Filter.X")]` groups of the VL.Addons shaders, the
groups a vvvv user knows. The small groups of the Addons join their big neighbour. Decided by the owner on 2026-12-07.

| Category | Addons groups | Filters |
|---|---|---|
| Color | ColorManipulation, Keying, Utils | ColorGrading, HSCB, Invert, Threshold, Pulse, GradientMap, TriColor, SetAlpha, Keying, Dither (Quantize), ColorMatrix, ConvertColor, ConvertColorSpace, ToneMapping, ToneMappingChannel, ToneMappingDrago, ToneMappingFilmicU2, PhotoFilm, SiftHSV, ColorWaveShaper, Lomograph, MapColor2D, TransformColorChannel, Anaglyph |
| Blur | Blur, Spread, Morphology, Kuwahara | Blur, Motion, Spread, BlurGlow, BlurNoise, BarrelBlurChroma, Kuwahara, KuwaharaSquare, RemoveGrain |
| Distortion | Distortion, Transformation | TransformTexture, Displace, Lens, PolarToCartesian, CartesianToPolar, Wave, Mirror, Tunnels, Muffy, UndistortOpenCV |
| Stylize | Stylize, Pattern | Mosaic, Pixelate, Halftone, Ascii (Glyph), Kaleidoscope, Droste, LEDPanel, Lego, CRT, Scanline, Grain, Edge, Cartoon, ShiftRGB |
| Rendering | Rendering, Enhancement | Convolution, Emboss, NormalMap, Metallica, Shadow (DropShadow), Sharpen, Frost |
| Blend | Mixer, Feedback, the filters with a second texture | Echo, Feedback, ColorEncoderLUTZ, BackgroundSubtraction, HatchFromTexture |

- 0.1 `FilterCategory` enum and `FilterCategoryAttribute` in `CMiX.Core/Texturing/Filters`, the pattern of
  `ModulatorCategoryAttribute`; every filter class gets its attribute; a test pins that every `ITextureFilter` has one.
- 0.2 `AddableTypes.GroupsOf` groups the filters by `FilterCategoryAttribute.Of`, in the order of the enum, and
  `TreeAddCatalogue` gives the Filter group one subgroup per category. `AddableTypesTests` gets
  `GroupsOf_TheFilters_GivesOneGroupPerCategory`.
- 0.3 The categories in the Add panel, and Add Filter opens it. The Add panel (`PanelAdd`, the panel of Shift+A, of the
  Add entry of a menu and of the + of the tree) shows one row per group (Composable, Content, Texture, Filter, Modifier),
  and a row opens its entries in a card beside it. The list `ListGroupedSearch` has one level: a `PickerGroup` holds
  `PickerItem`s, never a group. Checked on 2026-12-07. Three changes, no new control:
  - `PickerItem` can hold a `PickerGroup`: such an item is a row that opens its group beside, one level more. The Filter
    row opens six category rows, and a category row opens its filters. A search shows the matching filters in one level,
    as today. `TreeAddGroup` holds `TreeAdd`s or groups the same way. `ListGroupedSearchTests` gets the nested case.
  - One `PanelAdd` serves the window, not one per tree: `TreeContext` takes it from the window. Add Filter in
    `SectionEntityModifiers` (Composition, TabLayerPostFX), `ListCardModifier` (PanelInspector) and Texture.axaml is a
    `Button` whose press opens it `UnderCursor` with the title Add Filter and the six category rows at the first level, as
    the + of the tree opens it `UnderButton` today (`ToolbarProjectTree`). The `Execute` of an entry calls `AddItemCommand`
    of the `PrefabManager` of the card. The `ToggleButtonPopup` with `PanelAddTypes` goes from these four views.
    `PanelAddTypes` stays for the sources, the modifiers and the modulators until the owner asks for them.
  - Names: `PanelAdd` keeps its name, it has no word of the tree. `TreeAdd` and `TreeAddGroup` serve the cards too after
    this step: a name without Tree is a question for the owner at the step (candidates `AddChoice` and `AddGroup`;
    `AddEntry` exists in `AddableTypes`).
  Tests: `PanelAddTests` gets `Open_FromAddFilter_ShowsOneRowPerCategoryUnderCursor` and
  `Open_FromShiftA_TheFilterRowOpensTheCategories`; `PopupWiringGuardTests` and `Scan_EveryToggleOfAnAddMenu_OpensUnderCursor`
  keep passing. Complexity 4, three commits: the nested group, the one panel per window, the four views.

Phase 0 is three steps and five commits.

The sources get the same later, with the plan of D4.

## 3. Phase 1: the mixers go (complexity 2, one commit)

DONE 2026-12-08: cce69679b. 16 mixers and `CMiXWipeSweep` removed, `CMiXBlend` on `CMiXMixerBase` stays, README recounted (61 filters, 21 sources, 1 mixer).

- Delete the 16 files of `CMiX.Engine/shaders/TextureFX/Mixer/` other than `CMiXBlend_TextureFX.sdsl`, and
  `Common/CMiXWipeSweep.sdsl`. `CMiXBlend` and `Common/CMiXMixerBase.sdsl` stay (D1).
- README: the 16 rows of the Shaders table, the 16 preset sections (Wipe, WipeRadial, WipeChromatic, WipeDrip,
  ColorDistance, WaveWipe, CircleStretch, Slide, Morph, Blood, DispersionBlur, AngularFlow, VerticalFlow,
  DisplaceEcho, WaveScrawler, ThresholdDiscard), the mixin row of `CMiXWipeSweep`, the counts.
- `ShaderRuleTests`: `CMiXMixerBase` stays in `UberBases`; `MixerBase` out of `OldBases` when no old mixer file is left.
- docs/plans/texturefx-uber-plan.md: a line in the decisions table: 2026-12-07, the mixers are removed, the owner does
  not need them.
- Test: `ShaderRuleTests`.

## 4. Phase 2: the enums (complexity 2 each, one commit each)

DONE 2026-12-08: 15 enums in 15 commits (9e754b3fb to b6869d9a5). ToneMappingChannelCurve is its own enum (Linear,
FilmicAlu). The if chains of ConvertColorSpace Mode, Tunnels Kind and UndistortOpenCV PixelCenter are switches now, same
result; the owner opens Tunnels, Undistort OpenCV, Gradient Mesh and Convert Color Space once in vvvv to see them compile.

The recipe of `Adds the ReduceBy enum` (0e19154d2). Seed pins stay int.

| Step | Enum | Shader pin | Values from the shader switch |
|---|---|---|---|
| 2.1 | `WaveShaperCurve` | ColorWaveShaper Curve | read the switch |
| 2.2 | `ConvertColorSpaceMode` | ConvertColorSpace Mode | Decode, Encode |
| 2.3 | `TransferCurve` | ConvertColorSpace Curve | read the switch |
| 2.4 | `LomographKind` | Lomograph Kind | read the switch |
| 2.5 | `MapColor2DMode` | MapColor2D Mode | read the switch |
| 2.6 | `SharpenCombine` | Sharpen Combine | read the switch |
| 2.7 | `ToneMappingCurve` | ToneMapping Curve | read the switch |
| 2.8 | `ToneMappingChannelCurve` | ToneMappingChannel Curve | read the switch (one enum for both when the values are the same) |
| 2.9 | `TunnelKind` | Tunnels Kind | Square, Cylinder, Fly |
| 2.10 | `PixelCenter` | UndistortOpenCV PixelCenter | read the switch |
| 2.11 | `GradientMeshInterpolation` | GradientMesh Interpolation | read the switch (sources, D4) |
| 2.12 | `GradientKind` | Gradient Kind | Linear, Radial, Angular, Diamond (sources, D4) |
| 2.13 | `GridShape`, `VoronoiMetric`, `VoronoiOutput` | Grid Shape, Voronoi Metric, Output | (sources, D4) |

Every name is a proposal; the owner can change one before the step runs.

## 5. Phase 3: the old Studio filters (in place, the recipe of Blur)

DONE 2026-12-08: SetAlpha, ShiftRGB, LEDPanel, Shadow, Dither, Ascii, 18 commits (3f781c473 to defa6013a). Decisions
taken on the way, for the discussion: the class Dither names its Dither pin `DitherAmount` (a member cannot carry the
name of its type; the model key and the caption stay Dither); the presets Quantize, Posterize (Dither) and ASCII,
Halftone_Textured (Ascii) have chosen values, marked in the coverage table; Ascii holds a TextureSelector for the
glyph atlas and the engine binds charset_8x12.png when it is empty; SetAlpha and Ascii have no loop rule yet (5.1).

| Step | Filter | Uber shader | Pins today | Change |
|---|---|---|---|---|
| 3.1 | Ascii | CMiXGlyph | the old pins | Glyph pins: Glyphs on Input 2, Glyph Count, Size, Read, Colorize... (D3) |
| 3.2 | Dither | CMiXQuantize | the old pins | Quantize pins: Space, Levels, Dither, Bias, Smooth... (D3) |
| 3.3 | SetAlpha | CMiXSetAlpha | the old pins | SetAlpha pins: Alpha From Space, Read, Invert, Opacity, Alpha Blend, Premultiply |
| 3.4 | Shadow | CMiXDropShadow | the old pins | DropShadow pins |
| 3.5 | ShiftRGB | CMiXShiftRGB | the old pins | ShiftRGB pins |
| 3.6 | LEDPanel | CMiXLEDPanel | the old pins | LEDPanel pins |
| no step | HSCB, Invert, Pulse, TriColor, Pixelate, Halftone | presets of an uber | as today | D2: no change, the patch maps |
| no step | Blend, Echo, Feedback, TransformTexture | engine and layer nodes | as today | no shader of the library |

Each step: model and class (3), view (2), presets (2). The compatibility test runs on every model step.

## 6. Phase 4: the new filters (the recipe of Lens)

DONE 2026-12-08: 41 filters, 125 commits (557c0a174 to 3b58ab39f), plus `ModulatableVector4` and `Vector4Modulatable`
(e1d81b9d5, b87e7b8c9) for the float4 pins, and the rename `Motion` to `ThemeMotion` of the animation tokens (dc4bbb0fc):
the view `Motion` hid the token class. Decisions taken, for the discussion:
- A second or third texture input is a `PrefabManager` named `<Pin>Selector` (`MatchTextureSelector`, `LutSelector`,
  `FlowMapSelector`), with a `TextureSpace` pin only when the shader has one. SiftHSV has two.
- TransformColorChannel: the four float4x4 pins are four `Transform2D`, as the base transform.
- The model defaults are the first README row, so a new Grain (Amount 0.1), PhotoFilm and SiftHSV (black until a color or a
  texture is set) change the picture on add; the shader defaults give the exact input. ConvertColor adds as HSV to RGB.
- Values chosen where the old node had no fixed default: ToneMappingFilmicU2 Exposure 1, TransformColor identity,
  UndistortOpenCV 1080 calibration, Droste Scale 4, Grain, BarrelBlurChroma Distort 0.15, BlurFlow Flow 0.5, Blur_Radial_3D
  Center, Quantize 8, Posterize 4, ASCII Size 12, Halftone_Textured.
- Glow_Radial of Motion: the Mix of the README is not reproduced (the Studio Blend has no Mix).
- Mirror: one preset; the old Vertical and SwitchSides are values of Center and Angle.
- The shader categories of Droste, Lego (Pattern), Anaglyph (Distortion) and Frost (Stylize) differ from the Studio
  categories of this plan (Stylize, Stylize, Color, Rendering). One side should change.
- The Time pin of Grain and BlurNoise is a plain modulatable float; the patch may feed the engine clock.

Each filter: model and class (2), view (2), presets (2). A filter whose README section has one row gets one preset,
the default model. The rows of the README preset tables give the other presets, as fixed values for a 1080
composition. Each wave is one brief per filter, in this order.

Wave 1, per pixel (G2): SetAlpha and Quantize (Dither) are in phase 3. Keying, ColorMatrix, ConvertColor,
ConvertColorSpace, ToneMapping, ToneMappingChannel, ToneMappingDrago, ToneMappingFilmicU2, PhotoFilm, SiftHSV,
ColorWaveShaper, Lomograph, MapColor2D, TransformColorChannel, ColorEncoderLUTZ (Input 2), BackgroundSubtraction
(Input 2), Scanline, HatchFromTexture (Input 2), Grain. 19 filters.

Wave 2, position (G4, G5): Glyph (Ascii) is in phase 3, Transform is TransformTexture. Mirror, Droste, Tunnels,
UndistortOpenCV, Anaglyph, Muffy, Lego, CRT. 8 filters.

Wave 3, kernels (G3): Motion, Spread, Convolution, Sharpen, NormalMap, BlurGlow, Cartoon, Emboss, Metallica,
RemoveGrain, Frost, KuwaharaSquare, BarrelBlurChroma, BlurNoise. 14 filters.

Texturize, Tiles, TexArrayBlend, BlurPass1 to 3 and HeightShadows_Pass0 and 1 are old files, not uber shaders: D5, no
Studio side.

Every presets step adds its rows to the coverage table of phase 7 in the same commit: the old node, the preset and the
accepted difference from the column "What the preset corrects" of the README.

A filter with a second input (ColorEncoderLUTZ, BackgroundSubtraction, HatchFromTexture, Glyph, SetAlpha) takes the
`TextureSelector` of Displace for Input 2, with `TextureSpace`.

## 7. Phase 5: held by the owner

5.1 DONE 2026-12-08: 32afbabc6 (`TextureLoopRules`, `TextureFilterBase.TextureSelectors`, `RefuseLoops()`, every filter
with a selector), 99fbde890 and 9b3cd54cd (Kaleidoscope `MapSelector`, `MapSpace`, `MapFactors` and the Map expander).
5.2 DONE 2026-12-08 (14e4edbbe, 7aeee6a6f): the owner chose the four ink modes Cyan, Magenta, Yellow and Black in both
blend shaders (`CMiXBlendModes` and the layer composite `CMiXBlendOperations`, which now inherits `CMiXColorSpaceMath`);
Alpha and OklabL were dropped. The Displace presets of the inks follow. The owner confirms in vvvv that
`CMiXBlendOperations` compiles.

- 5.1 Kaleidoscope map pins (Map on Input 2, MapFactors): share the loop rule of Displace (`WouldLoop`, `Reaches`) into
  a type that both use, then the pins. Complexity 3, two commits.
- 5.2 The component blend modes Alpha, Cyan, Magenta, Yellow, Black, OklabL: eight cases in `CMiXBlendModes` and the
  `BlendMode` enum, after the owner checks the existing ones in the Studio. Complexity 3, one commit.

## 8. Phase 6: later, the owner decides

- The sources (D4).
- The removal of the old shader files (D5).
- The patch: every new filter needs its mapping in `CMiX_ENGINE.vl`, the owner does it per wave. The enum package
  is rebuilt after phase 2.

## 9. Phase 7: the review, every old node has its preset

The owner must be sure that the presets reproduce the old nodes of VL.Addons. The anchor is the 221 `_TextureFX` files
of `D:/GitHub/VL.Addons`. Section 6.2 of docs/plans/texturefx-uber-plan.md maps each one to an uber shader, to its
own file or to "outside the package" (the fluid, optical flow, glow and multi pass files). The README tables give each
preset its row and its known differences. The Studio gives each preset a `Factory(...)` entry: today 86 presets of 13
filters, against about 190 README rows of 61 filters.

| Step | What | Complexity |
|---|---|---|
| 7.1 | `docs/plans/preset-coverage.md`: one row per VL.Addons file. Columns: old node, where it went (uber shader and preset, own file, outside), README row, factory preset, Studio filter, accepted difference, live check. Built from section 6.2, the README and `FactoryPresets`. A row with no preset is a finding. | 5, main agent |
| 7.2 | `PresetCoverageTests` in CMiX.Core.Tests: a table in code of (old node, model type, preset name), one line per row of 7.1 that has a preset; the test pins that `FactoryPresets.For(type)` holds the name. A second test reads the `### ` sections of the README and pins that every preset row of a filter with a Studio side is a factory preset of the same name. | 3 |
| 7.3 | The values: for every row of 7.1, the README cells against the `Factory(...)` values, pin by pin. A mismatch is a fix commit on the presets file. | 5, main agent |
| 7.4 | The live check by the owner, one filter at a time: the old node and the preset side by side on the same input in vvvv, with `CMiXBlend` in Difference under them. Black is the same. The accepted differences are the ones of the README column; the owner marks each row same, accepted or wrong. A wrong row is a fix step before the plan ends. | owner |
| 7.5 | The known differences of section 6.2 get a row each, so the owner decides them with the picture: Shadows, Midtones and Highlights (the curve), Invert HSV, HSL and CMYK (ColorMatrix), ConvertColorSpace custom gamma, MapColor 2D lookups (MapColor2D), Colorize, LumaDots, ThermalPrinter, OldGlass, Hexagonize and Crochet (close, not identical). | 5, main agent |

The plan is done when 7.1 has no empty row, 7.2 passes, and 7.4 has no wrong row.

7.1 DONE 2026-12-08 (0e412ce7a): 250 rows for the 221 old nodes, findings F1 to F7 at the end of the table.
7.5 DONE 2026-12-08 (eaed14b7e). 7.2 DONE (a1dd8710c): `PresetCoverageTests`, 26 expected misses, all in F1 to F5.
Discussion of 2026-12-08: F1 and F4 DONE, every filter has a factory preset; ColorGrading and TransformTexture have the one preset Default. F2: Mix is the Blend Opacity, one value or four is the patch decision of the owner. F5 waits: the owner checks the presets filter by filter after the live check, with the rule in docs/plans/preset-coverage.md. No change to CLAUDE.md (owner). The plan is complete on the Studio side.
7.3 DONE 2026-12-08: three read-only reviews of the 238 presets against the README rows, then one fix commit per presets
file. The new filters of phase 4 matched, except ConvertColorSpace Gamma (2.2, the old default) and the colors of
Metallica and BlurNoise (the Studio hex is the sRGB encode of the old raw value, the rule of the SiftHSV and
Hatch_FromTexture rows; Keying and Hatch followed it). The presets of the old Studio filters, made in the uber plan, had
28 mismatches (GradientMap 3, ColorGrading 2, Dither 2, Mosaic 9, Displace 2, Lens 1, Wave 4, Blur 5, Kaleidoscope 1):
the fix sets the README values. Open points for the owner, not mismatches:
- HSCB (Contrast 0, Saturation 1), Levels (0 to 1, no clip), BlurNoMips and BlurMips (Amount 0) now give the exact input
  at their old defaults, as the old nodes did. A visible preset is a second row.
- Lomograph: the six values come from the old VL node; the old file holds them under a misspelled `[Defaul]`. The owner
  reads them off the node.
- ConvertColorSpace: one preset for the old type 0 (GammaToLinear); the five other types have no preset.
- Tunnels, Muffy, Droste: the Tile Sampler default is Mirror; the old Tunnels node wrapped.
- Mix and Compute Alpha have no Studio pin (F2): Keying Channel, the Displace Hue family, Glow_Radial.
- The Kuwahara preset of the Kuwahara filter has no README row; the README row Kuwahara is KuwaharaSquare.
7.4: the owner.
End of plan 2026-12-08: the three suites ran once on the final state (Core 2205, UI 2012, Studio 2556 tests). Open
failures: the five known Studio failures of the toggles (TogglesComposableTests 3, PanelTreeEntriesTests 2, since before
2026-12-07) and one SyncPeerRecoveryTests timeout of the known flaky family. Two test fixes were commits of this plan:
the ModulatorOutputChoice view tests point at the Amount pin of Blur, and one test name of ModulatableVector4.

## 10. Counts

| What | Count |
|---|---|
| Mixer files removed | 16 + 1 mixin (`CMiXBlend` and `CMiXMixerBase` stay) |
| Enums | 13 (10 for filters, 3 for sources) |
| Old filters reworked in place | 6 |
| New filters | 41 (19 + 8 + 14), 62 filters with 238 presets in all |
| Commits | about 5 + 1 + 13 + 18 + 123 + 3 + 2 = 165 |
