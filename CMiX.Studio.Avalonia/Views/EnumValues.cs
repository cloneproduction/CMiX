// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia.Media;

namespace CMiX.Studio.Avalonia.Views
{
    public static class EnumValues
    {
        public static CMiX.Core.Modulation.Modulators.WaveType[] WaveType { get; } =
            Enum.GetValues<CMiX.Core.Modulation.Modulators.WaveType>();

        public static CMiX.Core.Modulation.Modulators.CurvePlayMode[] CurvePlayMode { get; } =
            Enum.GetValues<CMiX.Core.Modulation.Modulators.CurvePlayMode>();

        public static CMiX.Core.Modulation.Modifiers.ResamplingMethod[] ResamplingMethod { get; } =
            Enum.GetValues<CMiX.Core.Modulation.Modifiers.ResamplingMethod>();

        public static CMiX.Core.Text.TextAnchor[] Anchor { get; } =
            Enum.GetValues<CMiX.Core.Text.TextAnchor>();

        public static CMiX.Core.Text.TextHorizontalAlignment[] TextHorizontalAlignment { get; } =
            Enum.GetValues<CMiX.Core.Text.TextHorizontalAlignment>();

        public static CMiX.Core.Modulation.Modifiers.SplitType[] SplitType { get; } =
            Enum.GetValues<CMiX.Core.Modulation.Modifiers.SplitType>();

        public static CMiX.Core.Assets.Mesh.Text3DHorizontalAlignment[] HorizontalAlignment { get; } =
            new[]
            {
                CMiX.Core.Assets.Mesh.Text3DHorizontalAlignment.Leading,
                CMiX.Core.Assets.Mesh.Text3DHorizontalAlignment.Center,
                CMiX.Core.Assets.Mesh.Text3DHorizontalAlignment.Trailing,
                CMiX.Core.Assets.Mesh.Text3DHorizontalAlignment.Justified,
            };

        public static CMiX.Core.Assets.Mesh.ParagraphAlignment[] ParagraphAlignment { get; } =
            new[]
            {
                CMiX.Core.Assets.Mesh.ParagraphAlignment.Leading,
                CMiX.Core.Assets.Mesh.ParagraphAlignment.Center,
                CMiX.Core.Assets.Mesh.ParagraphAlignment.Trailing,
                CMiX.Core.Assets.Mesh.ParagraphAlignment.Justified,
            };

        public static CMiX.Core.Modulation.Modifiers.EntityType[] EntityType { get; } =
            Enum.GetValues<CMiX.Core.Modulation.Modifiers.EntityType>();

        public static CMiX.Core.Rendering.Lights.LightType[] LightType { get; } =
            Enum.GetValues<CMiX.Core.Rendering.Lights.LightType>();

        public static CMiX.Core.MeshType[] MeshType { get; } =
            Enum.GetValues<CMiX.Core.MeshType>();

        public static VL.Lib.Mathematics.TweenerTransition[] TweenerTransition { get; } =
            Enum.GetValues<VL.Lib.Mathematics.TweenerTransition>();

        public static VL.Lib.Mathematics.TweenerMode[] TweenerMode { get; } =
            Enum.GetValues<VL.Lib.Mathematics.TweenerMode>();

        public static CMiX.Core.Modulation.Modifiers.ModifierMode[] ModifierMode { get; } =
            Enum.GetValues<CMiX.Core.Modulation.Modifiers.ModifierMode>();

        public static CMiX.Core.Colors.ColorMode[] ColorMode { get; } =
            Enum.GetValues<CMiX.Core.Colors.ColorMode>();

        public static CMiX.Core.Texturing.TextureAddressMode[] TextureAddressMode { get; } =
            Enum.GetValues<CMiX.Core.Texturing.TextureAddressMode>();

        public static CMiX.Core.Texturing.Filters.InvertChannel[] InvertChannel { get; } =
            Enum.GetValues<CMiX.Core.Texturing.Filters.InvertChannel>();

        public static CMiX.Core.Texturing.Filters.PulseChannel[] PulseChannel { get; } =
            Enum.GetValues<CMiX.Core.Texturing.Filters.PulseChannel>();

        public static CMiX.Core.Texturing.Filters.ColorCurvesChannel[] ColorCurvesChannel { get; } =
            Enum.GetValues<CMiX.Core.Texturing.Filters.ColorCurvesChannel>();

        public static CMiX.Core.Materials.PipelineType[] PipelineType { get; } =
            Enum.GetValues<CMiX.Core.Materials.PipelineType>();

        public static CMiX.Core.Materials.TransparencyType[] TransparencyType { get; } =
            Enum.GetValues<CMiX.Core.Materials.TransparencyType>();

        public static CMiX.Core.Materials.CullModeType[] CullModeType { get; } =
            Enum.GetValues<CMiX.Core.Materials.CullModeType>();

        public static CMiX.Shaders.BlendMode[] BlendMode { get; } =
            Enum.GetValues<CMiX.Shaders.BlendMode>();

        public static CMiX.Core.Texturing.MaskMode[] MaskMode { get; } =
            Enum.GetValues<CMiX.Core.Texturing.MaskMode>();

        public static CMiX.Core.Texturing.MaskChannel[] MaskChannel { get; } =
            Enum.GetValues<CMiX.Core.Texturing.MaskChannel>();

        public static CMiX.Shaders.Read[] Read { get; } =
            Enum.GetValues<CMiX.Shaders.Read>();

        public static CMiX.Shaders.SampleMode[] SampleMode { get; } =
            Enum.GetValues<CMiX.Shaders.SampleMode>();

        public static CMiX.Shaders.TextureSpace[] TextureSpace { get; } =
            Enum.GetValues<CMiX.Shaders.TextureSpace>();

        public static CMiX.Shaders.DisplaceMode[] DisplaceMode { get; } =
            Enum.GetValues<CMiX.Shaders.DisplaceMode>();

        public static CMiX.Shaders.EdgeMethod[] EdgeMethod { get; } =
            Enum.GetValues<CMiX.Shaders.EdgeMethod>();

        public static CMiX.Shaders.ReduceBy[] ReduceBy { get; } =
            Enum.GetValues<CMiX.Shaders.ReduceBy>();

        public static CMiX.Shaders.AlphaBlend[] AlphaBlend { get; } =
            Enum.GetValues<CMiX.Shaders.AlphaBlend>();

        public static CMiX.Shaders.KuwaharaWeight[] KuwaharaWeight { get; } =
            Enum.GetValues<CMiX.Shaders.KuwaharaWeight>();

        public static CMiX.Shaders.SharpenCombine[] SharpenCombine { get; } =
            Enum.GetValues<CMiX.Shaders.SharpenCombine>();

        public static CMiX.Shaders.ConvolutionKernel[] ConvolutionKernel { get; } =
            Enum.GetValues<CMiX.Shaders.ConvolutionKernel>();

        public static CMiX.Shaders.ColorSpace[] ColorSpace { get; } =
            Enum.GetValues<CMiX.Shaders.ColorSpace>();

        public static CMiX.Shaders.ConvertColorSpaceMode[] ConvertColorSpaceMode { get; } =
            Enum.GetValues<CMiX.Shaders.ConvertColorSpaceMode>();

        public static CMiX.Shaders.TransferCurve[] TransferCurve { get; } =
            Enum.GetValues<CMiX.Shaders.TransferCurve>();

        public static CMiX.Shaders.ToneMappingCurve[] ToneMappingCurve { get; } =
            Enum.GetValues<CMiX.Shaders.ToneMappingCurve>();

        public static CMiX.Shaders.MapColor2DMode[] MapColor2DMode { get; } =
            Enum.GetValues<CMiX.Shaders.MapColor2DMode>();

        public static CMiX.Shaders.LomographKind[] LomographKind { get; } =
            Enum.GetValues<CMiX.Shaders.LomographKind>();

        public static CMiX.Shaders.WaveShaperCurve[] WaveShaperCurve { get; } =
            Enum.GetValues<CMiX.Shaders.WaveShaperCurve>();

        public static CMiX.Shaders.ToneMappingChannelCurve[] ToneMappingChannelCurve { get; } =
            Enum.GetValues<CMiX.Shaders.ToneMappingChannelCurve>();

        public static CMiX.Shaders.TunnelKind[] TunnelKind { get; } =
            Enum.GetValues<CMiX.Shaders.TunnelKind>();

        public static CMiX.Shaders.PixelCenter[] PixelCenter { get; } =
            Enum.GetValues<CMiX.Shaders.PixelCenter>();

        public static CMiX.Shaders.GradientMeshInterpolation[] GradientMeshInterpolation { get; } =
            Enum.GetValues<CMiX.Shaders.GradientMeshInterpolation>();

        public static CMiX.Shaders.GradientKind[] GradientKind { get; } =
            Enum.GetValues<CMiX.Shaders.GradientKind>();

        public static CMiX.Shaders.Orientation[] Orientation { get; } =
            Enum.GetValues<CMiX.Shaders.Orientation>();

        public static CMiX.Shaders.NoiseKind[] NoiseKind { get; } =
            Enum.GetValues<CMiX.Shaders.NoiseKind>();

        public static CMiX.Shaders.VoronoiMetric[] VoronoiMetric { get; } =
            Enum.GetValues<CMiX.Shaders.VoronoiMetric>();

        public static CMiX.Shaders.VoronoiOutput[] VoronoiOutput { get; } =
            Enum.GetValues<CMiX.Shaders.VoronoiOutput>();

        public static CMiX.Shaders.GridShape[] GridShape { get; } =
            Enum.GetValues<CMiX.Shaders.GridShape>();

        public static FontFamily[] SortedFontsCollection { get; } =
            FontManager.Current.SystemFonts.OrderBy(f => f.Name).ToArray();
    }
}
