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
internal sealed class HapToRgba : IDisposable
{
    private const string ShaderName = "HapToRgba";

    private readonly ILogger logger;
    private readonly ValueParameterKey<int> colorModeKey;
    private readonly ValueParameterKey<Vector2> cropScaleKey;
    private TextureFXEffect? effect;
    private Texture? target;

    public HapToRgba(ILogger logger)
    {
        this.logger = logger;
        colorModeKey = ParameterKeys.NewValue(0, ShaderName + ".ColorMode");
        cropScaleKey = ParameterKeys.NewValue(Vector2.One, ShaderName + ".CropScale");
    }

    public Texture Render(HapTexture planes, GraphicsDevice device, SchedulerSystem scheduler)
    {
        var layout = planes.Layout!;
        var pass = Effect();
        var output = Target(layout, device);
        pass.Parameters.Set(colorModeKey, (int)layout.ColorMode);
        pass.Parameters.Set(cropScaleKey, new Vector2(layout.CropScaleX, layout.CropScaleY));
        pass.SetInput(0, planes.Plane(0));
        pass.SetInput(1, planes.Plane(1));
        pass.SetOutput(output);
        scheduler.Schedule(pass);
        return output;
    }

    public void Dispose()
    {
        effect?.Dispose();
        effect = null;
        target?.Dispose();
        target = null;
    }

    private TextureFXEffect Effect()
    {
        if (effect != null)
            return effect;
        var mixin = new ShaderMixinSource();
        mixin.Mixins.Add(new ShaderClassSource(ShaderName));
        effect = new TextureFXEffect("TextureFXEffect", false, logger) { Name = ShaderName };
        effect.Parameters.Set(EffectNodeBaseKeys.EffectNodeBaseShader, mixin);
        return effect;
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
}
