# Prompt: review the uber TextureFX work and propose a plan

Give this whole file to a new Claude session as its first message.

---

You review a design and you write a plan. You do not write code. You work in the repository `D:\GitHub\CMiX_UI` (branch `refactor/tree-structure`, Windows, PowerShell or Git Bash).

## 1. Your job

The owner of CMiX and an earlier Claude session prepared a new library of "uber" TextureFX shaders for CMiX. Nothing is coded yet. The preparation is a report, a set of HTML pages and SDSL sketches.

Do three things, in this order:

1. **Review** the preparation. Find errors, contradictions, gaps, unverified facts and risks. Check the SDSL sketches against the real VL.Stride and Stride sources.
2. **Plan** the build: phases and steps, from the first verification spike to the removal of the old CMiX shaders.
3. **Ask** the open questions that block the plan, ranked, so the owner can answer them one at a time.

Write the result to `docs/plans/texturefx-uber-plan.md`. This is the only file you create or change.

## 2. Hard rules

- Read `D:\GitHub\CMiX_UI\.claude\CLAUDE.md` first and follow it completely. It sets the language (ASD-STE100 Simplified Technical English, no em dash, no en dash), the plan format, the commit rules, the test tiers, the naming rules and the approval rules.
- Do not write or change any `.sdsl`, `.cs`, `.vl`, `.axaml`, `.html` or `.js` file. Do not change the report or the pages. Do not commit. Do not delete anything.
- Do not reopen a decision of section 5. When you find that a decision conflicts with a fact or with another decision, report the conflict with the evidence and one proposal. Then go on.
- When you are not sure of a fact, say so and name the file or the test that settles it. Do not guess.
- Show code as a short before and after sample when you propose a change (rule of the owner).
- Keep each answer to the owner short. The plan file can be long, but each section starts with its conclusion.

## 3. What the library is

VL.Addons (github.com/bj-rn/VL.Addons, by bjorn) has about 220 small TextureFX shaders for vvvv gamma. Many do the same work with other numbers. The new library joins them: one uber shader is one SDSL file and one vvvv node, and the old shaders become presets (sets of pin values). 35 uber shaders replace 126 old shaders. 50 old shaders keep their own file. 91 stay outside (multi pass, temporal, one of a kind, DrawFX, ShaderFX).

Every uber file has three layers:

1. A base that every file inherits: `CMiXFilterBase`, `CMiXSourceBase` (generators, with `ScreenTile`) or `CMiXMixerBase` (two inputs). It holds Transform, Sample Mode, Blend Mode, Mix and Compute Alpha.
2. Shared mixins that some files inherit: `ValueRead`, `BandSelect`, `GradientLookup`, `ColorSpaceMath`, `ShapeDistance`, `LatticeCells`, `KernelReduce`, `NoiseHash`, `PolarCoords`, `FaderTwoInputs`.
3. The own core of the file: `Core(float2 cuv, float4 src)`.

CMiX runs on one machine or on several machines in a tiled projection. Each machine renders one tile of a shared composition. `Tiled-Rendering-Documentation.md` holds the rules.

## 4. Read these files, in this order

| # | File | What it gives you |
|---|---|---|
| 1 | `.claude/CLAUDE.md` | the rules of the project |
| 2 | `docs/plans/texturefx-uber-shaders.md` | the report: every rule, every merge, every decision, every open point. Read all of it. |
| 3 | `docs/ui-kit/mockups/uber-data.js` | the 35 uber shaders: old shaders, shared parts, standard lists, what is new |
| 4 | `docs/ui-kit/mockups/uber-code.js` | the SDSL sketches: 3 bases, 10 mixins, 6 own cores (Threshold, GradientMap, SetAlpha, Keying, ColorGrading, Mosaic) |
| 5 | `Tiled-Rendering-Documentation.md` | the tiling rules, section 1.4 and section 3.4 above all |
| 6 | `CMiX.Engine/shaders/TextureFX/README.md` | the current tile aware CMiX shaders, their categories (G1 to G9), their pad reach, the verification tests |
| 7 | `CMiX.Engine/shaders/TextureFX/Common/TileParams.sdsl`, `ScreenTile.sdsl` | the tile mixins that the uber files inherit |
| 8 | `CMiX.Engine/shaders/TextureFX/**/*_CMiX_TextureFX.sdsl` | the 16 tile aware copies that the uber files replace later |
| 9 | `CMiX.Core/Texturing/Filters/*.cs` | how CMiX models a filter today (`ITextureFilter`, `ITextureFilterModel`, `HalftoneModel` and the others) |
| 10 | `CMiX.Engine/csharp/CMiX_ENGINEUtils/` | the C# project of the engine: a candidate home for the shader enums |
| 11 | `docs/ui-kit/mockups/uber-*.html` | the pages. Open `uber-index.html` through a local web server, for example `python -m http.server 8765` in `docs/ui-kit`, then `http://localhost:8765/mockups/uber-index.html`. Read them with text tools. Do not take screenshots. |

Sources to check facts against:

- VL.Addons on disk: `D:\GitHub\VL.Addons\VL.Addons.Stride\shaders` (the old shaders).
- vvvv gamma on disk: `C:\Program Files\vvvv\vvvv_gamma_8.0-0123-gdc6ede5082-win-x64` (VL.Stride, its `FilterBase`, `MixerBase`, `TextureFX`, `BlendOperations`, `ShaderUtils`, the sample modes, the enum types).
- vvvv/VL.StandardLibs on GitHub when a file is not on disk.

## 5. Decisions of the owner (do not reopen)

All decisions are from 2026-11-30 or before.

| Topic | Decision |
|---|---|
| One file | An uber shader is one file and one node. An old shader becomes a preset. |
| Every pin works | No enum value turns a pin off. A pin can show no change while another pin is at its neutral value (Pivot at Contrast 1). The report lists these cases. |
| Numbers over lists | A choice that is a shape of one formula becomes a number (Sides, Star, Roundness, Stagger, Bias). |
| Merge rule | A merge keeps every result of the old shader, and it is not slower: no extra texture read, no extra pass, small extra math only, decided by a GPU timing. Else the old shader keeps its own file. |
| Gradient | A file that makes a gray value takes its colors from one Gradient texture pin. |
| Transform | Every file has Transform and Sample Mode, in the same pass. |
| Mix | One `compose ComputeFloat4 Mix` pin on every file: a weight per pixel and per channel, a value or a mask texture. The CMiX card shows it as Opacity, Channels (4 toggles R G B A, as in Nuke) and Mask. The engine builds the one value. |
| Read and Channels | Read is the input pin: one value from a pixel, from the Read list of 14 values. Channels is the output. |
| Band | Threshold and Keying: Low to High is fully selected, Softness grows outward, Low above High wraps. |
| Alpha Blend | A short list of 8 alpha modes, with the names of Blend Mode. |
| Color space | Linear in, linear out. A perceptual step encodes to sRGB and decodes back. One luma: Rec.709. |
| Names | An uber shader takes the best-known old name. No underscore. A name changes only when it is wrong. Section 3d of the report has the list. Warp_Radial, Warp_Wave, Blur_Path, Spread and the Mixers have no final name yet. |
| Mosaic | The old Cell is Mosaic. The old Mosaic merges into it with Repeat, Repeat Scale and Mirror. Mosaic reads the input once. |
| Tiling | Every uber file is tile aware: `TileParams`, positions in composition space, hashes from `CompositionTexelIndex`. A pin that cannot work on tiles stays, marked "single machine" (Transform rotation and scale on a filter, Mosaic Repeat). |
| Place | `CMiX.Engine/shaders/TextureFX`, shared mixins in `Common/`. |
| File names | The CMiX prefix with no underscore: `CMiXThreshold_TextureFX.sdsl`, the node "CMiXThreshold". |
| Old CMiX shaders | They do not change. The new files live next to them. The old files go only when the new ones work. |
| Status | Preparation only. Nothing is coded until the owner says go. |

## 6. Known open points

Plan how to close each one, or ask the owner.

- **Unverified facts in the sketches.** Check each one against the sources of section 4: `abstract` methods in SDSL; `SampleWithMode` (it may not exist); the signature of `Blend` in `BlendOperations`; `LinearToSRgbPrecise` and `ColorUtility`; the `EnumType` strings; a `compose ComputeFloat4` fed by a texture sampler; how VL.Stride names a pin for an extra `Texture2D` (for example `GradientTexture`); `CMiXMixerBase` built on `FilterBase` while VL.Stride mixers use `MixerBase` and `Mix(tex0, tex1, fader)`; `CMiXSourceBase` built on `FilterBase` with `ScreenTile` while the CMiX sources use `TextureFX` and `Shading()`.
- **Mixin names.** `ValueRead`, `BandSelect`, `ColorSpaceMath` and the others must not exist in VL.Stride or VL.Addons.Stride. Else they get the CMiX prefix.
- **Shader enums.** Read and Alpha Blend need a C# enum in a built DLL that vvvv loads. vvvv needs a restart after a change of that DLL.
- **The common read.** A warp or Mosaic reads the input twice: once for its effect, once for Mix and Blend. The proposed fix skips the second read when Mix is 1 and Blend Mode is Normal.
- **The chains.** A chain runs all its steps, also at neutral values. A GPU timing decides if the cost is small.
- **Approximate merges.** Shadows, Midtones, Highlights, Invert, ConvertColorSpace, Colorize, LumaDots, ThermalPrinter, OldGlass, Hexagonize, Crochet and MapColor lose a result today. Under the merge rule, each one is made exact or keeps its old file.
- **Pad reach.** Each uber file needs its category (G1 to G9) and its pad reach formula, for the README table.
- **Two Gamma pins** in ColorGrading run the same math twice.
- **Fader and Mix** do almost the same job on the Blend node.
- **Invert** is a toggle on Threshold and SetAlpha, a number on ColorGrading.
- **Names still open:** Warp_Radial, Warp_Wave, Blur_Path, Spread, the Mixers.
- **Mockups:** 6 of 35 uber shaders have a mockup page.
- **CMiX integration.** The plan must cover the Core models, the Studio cards, the presets, the wire messages and saved projects. Saved projects must keep opening (`ProjectFileCompatibilityTests`, see CLAUDE.md). Names that VL patches use must not change without a plan (CLAUDE.md, "Names that do not change without a plan").

## 7. What the review must check

1. **Consistency.** The report, `uber-data.js`, `uber-code.js` and the pages tell the same story: names, counts (35, 126, 50, 91), pins, mixins, bases. List every mismatch.
2. **The pin rule.** For every uber shader with a sketch or a mockup, confirm that no enum value makes a pin dead. Check the new pins too: Repeat, Repeat Scale, Mirror, Pixelate, Checker.
3. **The merge rule.** For each row of section 2 of the report, check from the old source that the merge keeps every result and adds no texture read or pass. Mark each merge: holds, fails, or needs a timing.
4. **Tiling.** Check every sketch against section 3.4 of `Tiled-Rendering-Documentation.md`: `ViewSize`, tile centers, tile aspect, grids, hashes, gathers, samplers, mip levels. Give each uber shader its category and its pad reach.
5. **Color space.** Check that each sketch follows section 4 of the report: linear in, sRGB only inside a perceptual step, Rec.709 luma, color pins arriving linear.
6. **SDSL facts.** Check every unverified fact of section 6 against the real sources. Quote the file and the line.
7. **Performance.** List the per-pixel texture reads and the loops of each sketch next to the old shaders it replaces.
8. **Gaps.** What the preparation does not cover yet: for example the shader enum DLL, the test harness, the timing method, the Studio side, the migration of the 16 tile aware CMiX copies, the removal of the old files.

## 8. What the plan must contain

Follow "Plans and execution" in CLAUDE.md: phases, steps, a complexity from 1 to 5 per step (1 Sonnet subagent, 2 to 4 Opus subagent, 5 the main agent), one atomic commit per step, the build and the tests pass at every commit.

For each step give: the goal, the files, the complexity, the test that proves it, the check the owner does in vvvv, and the commit message (third person present tense, one line).

The plan should cover at least these phases. Change the order or split them when the review shows a reason.

1. **Verification spikes.** Small throwaway shaders in a scratch folder (never in the repository unless the owner says so) that settle the unverified SDSL facts: inheritance of the base and the mixins, `abstract`, the enum DLL, the texture pin names, `compose ComputeFloat4` with a texture, `ScreenTile` with the base, the GPU timing method.
2. **Foundation.** The shared mixins in `Common/`, the three bases, the enum DLL, and one test patch template in vvvv: the old shader and the uber preset side by side, a difference view, the frame time, and the tile tests of the README (identity, two overlapping tiles subtracted, the pad at zero, the mip alignment).
3. **Uber shaders in waves.** Order them by risk and by value. A good first wave: per-pixel files (G2) with no gather, such as Threshold, GradientMap, SetAlpha, Keying. Then position-dependent files (Mosaic, generators). Then neighbourhood and gather files (Kernel, warps). Then mixers. Each uber shader passes the comparison and the timing before the next wave.
4. **CMiX integration.** Core models, Studio cards, presets, wire messages, saved projects. Follow the patterns of CLAUDE.md.
5. **Documentation.** A README row per uber file: category, pad reach, single machine pins.
6. **Switch and removal.** Only when the new files work: move CMiX to the new nodes, then remove the old `_CMiX` copies, as the owner decides.

Name what the owner must test by hand in vvvv, and what a test can check alone (VL.TestFramework, a compile check, an image difference).

## 9. Format of `docs/plans/texturefx-uber-plan.md`

1. **Summary**: under 15 lines. The verdict of the review and the shape of the plan.
2. **Review findings**: one table per check of section 7. Columns: finding, evidence (file and line), severity (blocks the plan, changes a decision, minor), proposal.
3. **Conflicts with decisions**: each one with the evidence and one proposal. Empty when there is none.
4. **Plan**: phases and steps as section 8 says.
5. **Questions for the owner**: ranked, the one that blocks the most first. One question per line, each with your recommendation.
6. **Risks**: what can still fail after the plan, and how the plan finds it early.

When you finish, tell the owner in under ten lines: where the file is, the three most important findings, and the first question.
