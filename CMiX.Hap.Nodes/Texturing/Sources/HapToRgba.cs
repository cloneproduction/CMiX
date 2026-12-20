// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Codec;
using Microsoft.Extensions.Logging;
using Stride.Core.Mathematics;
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
internal sealed class HapToRgba : IDisposable
{
    private const string ShaderName = "HapToRgba";

    private readonly ILogger logger;
    private Pass? pass;
    private Texture? target;

    public HapToRgba(ILogger logger)
    {
        this.logger = logger;
    }

    public Texture Render(HapTexture planes, GraphicsDevice device, SchedulerSystem scheduler)
    {
        var layout = planes.Layout!;
        pass ??= Pass.Create(logger);
        var effect = pass.Effect;
        var output = Target(layout, device);
        effect.Parameters.Set(pass.ColorModeKey, (int)layout.ColorMode);
        effect.Parameters.Set(pass.CropScaleKey, new Vector2(layout.CropScaleX, layout.CropScaleY));
        effect.SetInput(0, planes.Plane(0));
        effect.SetInput(1, planes.Plane(1));
        effect.SetOutput(output);
        scheduler.Schedule(effect);
        return output;
    }

    public void Dispose()
    {
        pass?.Effect.Dispose();
        pass = null;
        target?.Dispose();
        target = null;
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

        public static Pass Create(ILogger logger)
        {
            var mixin = new ShaderMixinSource();
            mixin.Mixins.Add(new ShaderClassSource(ShaderName));
            var effect = new TextureFXEffect("TextureFXEffect", false, logger) { Name = ShaderName };
            effect.Parameters.Set(EffectNodeBaseKeys.EffectNodeBaseShader, mixin);
            var colorModeKey = ParameterKeys.NewValue(0, ShaderName + ".ColorMode");
            var cropScaleKey = ParameterKeys.NewValue(Vector2.One, ShaderName + ".CropScale");
            return new Pass(effect, colorModeKey, cropScaleKey);
        }
    }
}
