// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Presets;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of Displace.
    public static class DisplacePresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Preset.Named("Displace", new DisplaceModel()),
            Preset.Named("Displace Normal", new DisplaceModel
            {
                Mode = new(DisplaceMode.Normal), Amount = Of("Amount", 0.025f),
            }),
            Preset.Named("Displace Height", new DisplaceModel
            {
                Mode = new(DisplaceMode.Radial), MapRead = new(Read.Luma),
                Neutral = Of("Neutral", 0f), Amount = Of("Amount", 0.5f),
            }),
            Preset.Named("Distort Flow", new DisplaceModel
            {
                Mode = new(DisplaceMode.Height), MapRead = new(Read.Max),
                Angle = Of("Angle", -0.25f), Step = Of("Step", 8f), Amount = Of("Amount", 0.1f),
            }),
            Preset.Named("Displace Warp", new DisplaceModel
            {
                Mode = new(DisplaceMode.Direction), MapRead = new(Read.Red),
                Neutral = Of("Neutral", 0.5f), Angle = Of("Angle", -0.125f), Amount = Of("Amount", 0.089f),
            }),
            Preset.Named("Displace Hue", new DisplaceModel { Amount = Of("Amount", 0.1f), Blend = BlendOf(BlendMode.Hue) }),
            Preset.Named("Displace Saturation", new DisplaceModel { Amount = Of("Amount", 0.1f), Blend = BlendOf(BlendMode.Saturation) }),
            Preset.Named("Displace Value", new DisplaceModel { Amount = Of("Amount", 0.1f), Blend = BlendOf(BlendMode.Value) }),
            Preset.Named("Displace Lightness", new DisplaceModel { Amount = Of("Amount", 0.1f), Blend = BlendOf(BlendMode.Lightness) }),
            Preset.Named("Displace Cyan", new DisplaceModel { Amount = Of("Amount", 0.1f), Blend = BlendOf(BlendMode.Cyan) }),
            Preset.Named("Displace Magenta", new DisplaceModel { Amount = Of("Amount", 0.1f), Blend = BlendOf(BlendMode.Magenta) }),
            Preset.Named("Displace Yellow", new DisplaceModel { Amount = Of("Amount", 0.1f), Blend = BlendOf(BlendMode.Yellow) }),
            Preset.Named("Displace Black", new DisplaceModel { Amount = Of("Amount", 0.1f), Blend = BlendOf(BlendMode.Black) }),
        };

        private static ModulatableValueModel<float> Of(string label, float value) =>
            ModulatableValueModel<float>.Of(label, value);

        private static BlendModel BlendOf(BlendMode mode) => new()
        {
            IsEnabled = new GenericValueModel<bool>(true),
            BlendMode = new GenericValueModel<BlendMode>(mode),
        };
    }
}
