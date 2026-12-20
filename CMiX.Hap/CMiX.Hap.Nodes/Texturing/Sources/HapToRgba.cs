// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Codec;
using Microsoft.Extensions.Logging;
using Stride.Core.Mathematics;
using Stride.Engine;
using Stride.Graphics;
using Stride.Rendering;
using Stride.Shaders;
using VL.Stride.Effects;
using VL.Stride.Engine;
using VL.Stride.Rendering;

namespace CMiX.Engine.Texturing.Sources;

// Runs the shader HapToRgba (shaders/HapToRgba.sdsl) on the planes into one RGBA texture of the real clip size.
// The pass is scheduled as a VL TextureFX node does it, and draws in the draw phase of the same frame.
// Hap HDR renders into RGBA16F. The other types render into RGBA8 sRGB: the shader writes linear values.
// The parameter keys and the effect are made at the first Render, not in the constructor: a parameter key starts the
// module initializers of Stride, and at the start of a patch Stride is not ready before the first update.
// The first Render compiles the shader. A failed compile or pass gives FailureMessage and no texture, never an exception,
// and the pass is not scheduled again until ClearFailure.
internal sealed class HapToRgba : IDisposable
{
    private const string ShaderName = "HapToRgba";

    private readonly ILogger logger;
    private Pass? pass;
    private Texture? target;

    public HapToRgba(ILogger logger)
    {
        this.logger = logger;
        FailureMessage = string.Empty;
    }

    // Empty when the pass works.
    public string FailureMessage { get; private set; }

    // Gives null when the pass failed, now or before.
    public Texture? Render(HapTexture planes, Game game, SchedulerSystem scheduler)
    {
        if (FailureMessage.Length > 0)
            return null;
        try
        {
            return Schedule(planes, game, scheduler);
        }
        catch (Exception exception)
        {
            FailureMessage = $"The shader {ShaderName} does not run: {exception.Message}";
            DisposePass();
            return null;
        }
    }

    // The next Render compiles the shader again.
    public void ClearFailure() => FailureMessage = string.Empty;

    public void Dispose()
    {
        DisposePass();
        target?.Dispose();
        target = null;
    }

    private Texture Schedule(HapTexture planes, Game game, SchedulerSystem scheduler)
    {
        var layout = planes.Layout!;
        pass ??= Pass.Create(logger, RenderContext.GetShared(game.Services));
        var effect = pass.Effect;
        var output = Target(layout, game.GraphicsDevice);
        effect.Parameters.Set(pass.ColorModeKey, (int)layout.ColorMode);
        effect.Parameters.Set(pass.CropScaleKey, new Vector2(layout.CropScaleX, layout.CropScaleY));
        effect.SetInput(0, planes.Plane(0));
        effect.SetInput(1, planes.Plane(1));
        effect.SetOutput(output);
        scheduler.Schedule(effect);
        return output;
    }

    private void DisposePass()
    {
        pass?.Effect.Dispose();
        pass = null;
    }

    private Texture Target(HapFrameLayout layout, GraphicsDevice device)
    {
        var format = TargetFormat(layout.ColorMode);
        if (target != null && target.Width == layout.Width && target.Height == layout.Height && target.Format == format)
            return target;
        target?.Dispose();
        target = Texture.New2D(device, layout.Width, layout.Height, format,
            TextureFlags.ShaderResource | TextureFlags.RenderTarget);
        return target;
    }

    private static PixelFormat TargetFormat(HapColorMode colorMode)
    {
        if (colorMode == HapColorMode.Linear)
            return PixelFormat.R16G16B16A16_Float;
        return PixelFormat.R8G8B8A8_UNorm_SRgb;
    }

    // The effect of the shader and the keys of its two parameters.
    private sealed class Pass
    {
        private Pass(TextureFXEffect effect, ValueParameterKey<int> colorModeKey, ValueParameterKey<Vector2> cropScaleKey)
        {
            Effect = effect;
            ColorModeKey = colorModeKey;
            CropScaleKey = cropScaleKey;
        }

        public TextureFXEffect Effect { get; }

        public ValueParameterKey<int> ColorModeKey { get; }

        public ValueParameterKey<Vector2> CropScaleKey { get; }

        // Initialize compiles the shader now, so a compile error throws here and not in the draw phase.
        public static Pass Create(ILogger logger, RenderContext context)
        {
            var mixin = new ShaderMixinSource();
            mixin.Mixins.Add(new ShaderClassSource(ShaderName));
            var effect = new TextureFXEffect("TextureFXEffect", false, logger) { Name = ShaderName };
            effect.Parameters.Set(EffectNodeBaseKeys.EffectNodeBaseShader, mixin);
            try
            {
                effect.Initialize(context);
            }
            catch
            {
                effect.Dispose();
                throw;
            }
            var colorModeKey = ParameterKeys.NewValue(0, ShaderName + ".ColorMode");
            var cropScaleKey = ParameterKeys.NewValue(Vector2.One, ShaderName + ".CropScale");
            return new Pass(effect, colorModeKey, cropScaleKey);
        }
    }
}
