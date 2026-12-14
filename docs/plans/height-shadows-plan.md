# HeightShadows as a CMiX filter

## Purpose

The operator at Dataland puts HeightShadows on a layer to give a flat image a relief: the bright parts stand up and cast
soft shadows. During a show they move the light and the shadow length live, and the effect must look the same on every
peer of a tiled render. Today the Studio has no HeightShadows filter, and the engine patch of `Shadow` still builds the
old HeightShadows chain, so the Studio values of Shadow reach nothing.

## Findings

- Commit `6202ea24d` (2026-12-08) gave the Core class `Shadow` the pins of `CMiXDropShadow`. The engine class
  `Shadow (CMiX)` in `CMiX.Engine.Texturing.Filters` still holds NormalMap, `HeightShadows (Pass0 CMiX)` and
  `HeightShadows (Pass1 CMiX)`. No patch uses `CMiXDropShadow` yet.
- `HeightShadows_Pass0_CMiX_TextureFX.sdsl` and `HeightShadows_Pass1_CMiX_TextureFX.sdsl` inherit `FilterBase` and
  `AddonShaderUtils`, not `CMiXFilterBase`. The engine document references VL.Stride only, so an Addon shader can fail
  with "Unable to find shader" (memory note of 2026-12-05).
- Pass1 returns `float4(c.x, c.x, c.x, 1)`: a grey shadow mask. It does not composite the shadow on the input, and it
  drops the alpha.
- Pass0 reads a normal map on `Texture1`. The patch makes it with the VL.Stride NormalMap node. `CMiXEmboss` already
  computes the slope from the height in the shader (`HeightSlope`), so the normal map can come from the same read.
- The effect needs two passes. Pass1 reads the result of Pass0 at blurred places and on a mip level, so one pass cannot
  replace it.
- No CMiX shader asks for mips on a second texture yet: `WantsMips("Texture1")` is not used anywhere. Step 0.1 proves it.

## Design

Two shaders, one Studio filter.

| Node | Shader | Base | What it does |
|---|---|---|---|
| March | `CMiXHeightShadowsMarch_TextureFX` | `TextureFX`, `CMiXCompositionSpace`, `CMiXValueRead`, `CMiXNoiseHash` | Reads the height with `Read`, takes the slope from the height (no NormalMap node), marches the ray in composition UV. Writes a data texture: shadow, blur amount, height, depth. |
| Filter | `CMiXHeightShadows_TextureFX` | `CMiXFilterBase` | Texture0 is the input, Texture1 is the March result with mips. Core blurs the shadow as Pass1 does, then darkens the input: `src.rgb * lerp(1, Color.rgb, (1 - shadow) * Opacity)`. Keeps `src.a`. |

The March pass runs on the untransformed input. The Filter reads Texture0 and Texture1 at the same `cuv`, so the
Transform, the Blend card and Mix of the base work as on every CMiX filter.

```hlsl
// today, Pass1
return float4(c.x, c.x, c.x, 1);

// CMiXHeightShadows Core
float shade = (1 - blurredShadow) * saturate(Opacity.Compute());
return float4(src.rgb * lerp(1, Color.Compute().rgb, shade), src.a);
```

## Names

| Name | Keep, change or add | Reason |
|---|---|---|
| `Shadow` (Core class) | Keep | It is the DropShadow filter. Its engine patch gets `CMiXDropShadow`. |
| `HeightShadows` (Core class, model, view, presets) | Add | The name of the old shader. The engine patch class with the same name finds it (`EnginePatchCategoriesTests`). |
| `Read` | Add | The value that gives the height, as `CMiXNormalMap` and `CMiXEmboss`. |
| `Direction` | Change from `LightDirection` | The word of `CMiXEmboss` for the same light vector. |
| `Height`, `RayLength`, `RayJitter`, `DotTolerance` | Keep | The words of the old shader. |
| `Fade`, `Falloff` | Change from `ShadowFade`, `ShadowFalloffPow` | The filter name already says Shadow. |
| `Blur`, `BlurPower`, `Sharpness` | Change from `ShadowBlurAmount`, `ShadowBlurPow`, `SharpOffset` | The same reason. `Sharpness` is the word of `CMiXEmboss`. |
| `Opacity`, `Color` | Add | The same words as `Shadow`: how dark the shadow is and its tint. |

## Phase 0: proof

| Step | Complexity | Work | Done when |
|---|---|---|---|
| 0.1 | 1 (owner) | A probe shader with `[WantsMips("Texture1")]` that outputs `Texture1.SampleLevel(..., 4)`. | The owner sees a blurred Input 2 in vvvv. Else the Filter takes the March result as Texture0 and the design changes: stop and ask. |

## Phase 1: shaders

| Step | Complexity | Work | Done when |
|---|---|---|---|
| 1.1 | 3 | `CMiXHeightShadowsMarch_TextureFX.sdsl`: the Pass0 march, the slope from the height, the `CMiXNoiseHash` jitter on the composition texel. README row. | The owner compiles it in vvvv: no red node. |
| 1.2 | 3 | `CMiXHeightShadows_TextureFX.sdsl`: the Pass1 blur on Texture1, the composite, a fast path for Opacity 0. README row and section. | The owner compiles it: no red node. Opacity 0 gives the exact input. |

## Phase 2: Studio

| Step | Complexity | Work | Done when |
|---|---|---|---|
| 2.1 | 2 | `HeightShadows`, `HeightShadowsModel` and `HeightShadowsPresets` in `CMiX.Core/Texturing/Filters`, category Rendering. `Bindables` in the order of the pins. | `FactoryPresetsTests`, `PresetCoverageTests` and the filter tests pass. |
| 2.2 | 2 | `HeightShadows.axaml` with captions from the labels, as `Shadow.axaml`. | `SizeLiteralTests`, `CaptionBindingTests` pass. The owner sees HeightShadows in the add menu under Rendering, with its values. |

## Phase 3: patch (owner)

| Step | Work | Done when |
|---|---|---|
| 3.1 | Rename the engine class `Shadow` of the pasted patch to `HeightShadows`. Replace NormalMap and the two old nodes with March and Filter. Link the pins by label. | `EnginePatchCategoriesTests` passes. A bright text on a dark layer casts a soft shadow that moves with Direction. |
| 3.2 | Make a new engine class `Shadow` with one `DropShadow (CMiX)` node and the pins of the Core class. | A layer with alpha shows a soft copy under it when Opacity goes up. |
| 3.3 | Two peers with a tiled render show HeightShadows. | No seam at the tile edge for small RayLength and Blur. |

## Phase 4: cleanup

| Step | Complexity | Work | Done when |
|---|---|---|---|
| 4.1 | 1 | Remove `HeightShadows_Pass0/1_CMiX_TextureFX.sdsl` and their README rows (D5 of the studio filters plan). | No `.vl` file names them: `git grep HeightShadows_Pass` finds nothing. |
