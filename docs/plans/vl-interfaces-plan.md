# VL interfaces plan

Purpose: the owner repatches the engine (`CMiX_ENGINE.Definitions.vl`) between shows. Fewer interfaces and
one filter shell make a new filter or entity a small patch, and a change to the common filter pins one edit.

## How to use

- Work in `D:\GitHub\CMiX_UI-vl`, branch `refactor/vl-interfaces`. Open the patch from that folder.
- Do one line, save, tick it. After each step: no red node, then run
  `python tools/vl-interfaces-check.py`. It lists what is left.
- When all is ticked: merge `refactor/vl-interfaces` into `refactor/tree-structure`.

## Phase 1: Cleanup (no change of behaviour)

### 1.1 Remove the double entries in Interfaces (complexity 1)
Remove `IEnginePrefab` from the Interfaces of these classes. Their other interface already has it.
- [ ] Modifiers: AlphaModifier, BillboardModifier, CircularSpreadModifier, ColorModifier, ColorPaletteModifier,
  ComposableVisibilityModifier, FlipModifier, GridModifier, LinearModifier, RenderRandomEntityModifier,
  RotationModifier, ScaleModifier, TransformSRTModifier, TranslateModifier, VisibilityModifier
- [ ] Modifiers, also remove `IEngineControl`: OrbitModifier, SplitModifier, TargetModifier, TexCoordModifier, ZoomModifier
- [ ] Filters: Displace, Echo, Feedback, Keying, Kuwahara, KuwaharaSquare
- [ ] Filters, also remove `IEngineControl`: Dither, Droste, Shadow, ShiftRGB
- [ ] Sources: BubbleNoise, CheckerBoard, Gradient, GradientMesh, Image, Liquish, SequencePlayer, TouchBlob,
  TypeWriter, VideoIn, VideoPlayer
- [ ] Modulators: FFTModulator, RandomModulator, RedisBoolModulator, RedisFloatModulator, RedisIntModulator, TrackingModulator
- [ ] Others: Camera, Color, Composition, Entity, FullscreenQuad, Layer, LightEntity, TextEntity
- [ ] Remove `IEntityData` from EntityData, LightData, TextData

Check: no red node. The script shows 0 double entries.

### 1.2 Declare each operation once (complexity 1)
- [ ] Remove `ViewModel` from `IEngineComposable` and `IFXModifier` (it is in `IEnginePrefab`)
- [ ] Remove `ID` from `ITextureSource` (keep `Dispose`: `IEnginePrefab` does not declare it)

Check: no red node. Studio: a layer with a video source and a filter still shows.

### 1.3 Remove IEngineControl (complexity 2)
- [ ] Move the operation `ID` from `IEngineControl` to `IEnginePrefab`
- [ ] Remove `IEnginePrefab : IEngineControl`, then remove `IEngineControl`

`ISignal` stays: the owner keeps it for the work on dl_pm.vl.

Check: no red node. Studio: add, select and remove a layer; the engine follows.

## Phase 2: One render system per entity kind (ECS)

The entity classes hold data. The render nodes are the systems. Each system asks for its own entities.

Today, in `RenderLayer`:
```
ForEach entity (Z from the index)
  -> RenderAllEntities: Dictionary<Type, stateful delegate> (4 entries)
     -> GetType -> TryGetValue -> Invoke -> CastAs <kind> -> Render<kind>
```
Target, in `RenderLayer`:
```
entities -> OfType<TextEntity>     -> ForEach -> RenderTextEntity
         -> OfType<LightEntity>    -> ForEach -> RenderLights
         -> OfType<FullscreenQuad> -> ForEach -> RenderFullscreenQuad (Z, EngineControlLookup)
         -> OfType<Entity>         -> ForEach -> RenderEntities       (Z, EngineControlLookup)
         -> concatenate the outputs -> the children of the layer
```
`Z` stays the index of the entity in the full list of the layer: `IndexOf(entity)` in that list, then the same
math as today. A layer holds few entities, so the cost of `IndexOf` is small.

A kind that has moved to its own system has no entry in the dictionary any more. `TryGetValue` then fails and
`RenderAllEntities` draws nothing for it. So each kind moves on its own, and the old and new paths can run together.

### 2.0 Remove the Render work (complexity 1)
- [ ] Remove the operation `Render` from `IEngineEntity`
- [ ] Remove the operation `Render` from `TextEntity`, and `IEngineEntity` from its Interfaces if it is there

Check: no red node. The script shows phase 2 as not started.

### 2.1 Pilot: the text system (complexity 3)
- [ ] In `RenderLayer`, add `OfType<TextEntity>` -> ForEach -> `RenderTextEntity`, next to the ForEach of today
- [ ] Concatenate its outputs with the outputs of the ForEach of today
- [ ] In `RenderAllEntities`, remove the `TextEntity` entry of the dictionary (its `TypeOf`, `Delegate` and `Add`)

Check: Studio: a text shows as before: font, size, colour, transform, visibility. Two texts that overlap
keep their order. A text over a mesh keeps its order.

### 2.2 The light system (complexity 2)
- [ ] Same as 2.1 for `LightEntity` and `RenderLights`

Check: Studio: a light lights a mesh as before. Its helper shows when it is on.

### 2.3 The fullscreen quad system (complexity 3)
- [ ] Same as 2.1 for `FullscreenQuad` and `RenderFullscreenQuad`, with `Z` from `IndexOf` and `EngineControlLookup`

Check: Studio: a fullscreen quad shows with its colour and its texture, at its place in the order.

### 2.4 The mesh system (complexity 3)
- [ ] Same as 2.1 for `Entity` and `RenderEntities`, with `Z` from `IndexOf` and `EngineControlLookup`

Check: Studio: a mesh shows with its texture, its displacement and its geometry FX.

### 2.5 Remove the dispatch table (complexity 2)
- [ ] Remove the ForEach of today and `RenderAllEntities`

Check: no red node. Studio: a layer with a mesh, a light, a text and a fullscreen quad looks as before.
Reorder the entities of the layer: the order of drawing follows.

`IEngineEntity` has no operation and no node uses it. Remove it, or keep it as a tag: the owner decides.

## Phase 3: Filter shell (complexity 4)

The `Factory` finds the engine class by the name of the Core model (`TypeRegistry`, `InstanceCreation`).
So the small class of a filter keeps the name of the filter.

### 3.1 Make the shell (complexity 4)
- [ ] Add the interface `IFilterShader` with one operation:
  `Render(Common, ModulatableFloats, ModulatableIntegers, ViewModel) -> Texture`
- [ ] Add the class `ShaderFilter : ITextureFilter`. It holds one `IFilterShader`. It does `Create`, `Dispose`,
  `ViewModel` and the Common pins once, then calls `Render`.
- [ ] In `TypeRegistry`, also register the types that implement `IFilterShader`
- [ ] In `Factory`: when the type is an `IFilterShader`, create it and wrap it in a `ShaderFilter`

Check: no red node. Nothing changes in the Studio yet.

### 3.2 Pilot: Sharpen (complexity 3)
- [ ] Change `Sharpen : ITextureFilter` into `Sharpen : IFilterShader`. Keep only Decons, Combine and `CMiXSharpen`.

Check: Studio: add Sharpen to a layer, move Amount and change Combine. The image changes as before.
Save, reopen the project: Sharpen is still there.

### 3.3 The other 49 plain filters (complexity 2, in batches)
Same change as Sharpen. Tick one line per batch, check one filter of the batch in the Studio.
- [ ] BackgroundSubtraction, BarrelBlurChroma, BlurGlow, BlurNoise, CartesianToPolar, ColorEncoderLUTZ, ColorGrading,
  ColorMatrix, ColorWaveShaper, Convolution
- [ ] Dither, Droste, Edge, Emboss, Frost, GradientMap, Grain, Kaleidoscope, Keying, Kuwahara
- [ ] KuwaharaSquare, LEDPanel, Lego, Lens, Lomograph, MapColor2D, Metallica, Mirror, Mosaic, Motion
- [ ] Muffy, NormalMap, PhotoFilm, PolarToCartesian, RemoveGrain, Scanline, SetAlpha, SiftHSV, SpreadPP, Threshold
- [ ] ToneMapping, ToneMappingChannel, ToneMappingDrago, ToneMappingFilmicU2, TransformColorChannel,
  TransformTexture, Tunnels, UndistortOpenCV, Wave

Stay `ITextureFilter`, no change: Ascii, Blur, Displace, Echo, Feedback, Shadow, ShiftRGB.

Check: the script shows 0 plain filters left as `ITextureFilter`.

## Phase 4: Transform modifier shell (held: the owner decides)

Scale, Rotation and Translate have one shape: `ModifierMode`, a ForEach that makes one transform per entity,
then `TransformEntities`. A `TransformModifier : IFXModifier` with a small `ITransformSpread` could hold that shape.
It is 3 to 8 classes, not 50. The other modifiers each do a different job and stay as they are.
