// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia.Media;

namespace CMiX.Studio.Avalonia.ViewModels
{
    public static class EnumProviders
    {
        public static CMiX.Core.Modulation.Modulators.WaveType[] WaveType { get; } =
            Enum.GetValues<CMiX.Core.Modulation.Modulators.WaveType>();

        public static CMiX.Core.Rendering.TexcoordSemantic[] TexcoordSemantic { get; } =
            Enum.GetValues<CMiX.Core.Rendering.TexcoordSemantic>();

        public static CMiX.Core.Texturing.Filters.KuwaharaType[] KuwaharaType { get; } =
            Enum.GetValues<CMiX.Core.Texturing.Filters.KuwaharaType>();

        public static CMiX.Core.Compositing.ResamplingMethod[] ResamplingMethod { get; } =
            Enum.GetValues<CMiX.Core.Compositing.ResamplingMethod>();

        public static CMiX.Core.Text.TextAnchor[] Anchor { get; } =
            Enum.GetValues<CMiX.Core.Text.TextAnchor>();

        public static CMiX.Core.Text.TextHorizontalAlignment[] TextHorizontalAlignment { get; } =
            Enum.GetValues<CMiX.Core.Text.TextHorizontalAlignment>();

        public static CMiX.Core.Text.Modifiers.SplitType[] SplitType { get; } =
            Enum.GetValues<CMiX.Core.Text.Modifiers.SplitType>();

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

        public static CMiX.Core.Layering.Modifiers.EntityType[] EntityType { get; } =
            Enum.GetValues<CMiX.Core.Layering.Modifiers.EntityType>();

        public static CMiX.Core.Rendering.Lights.LightType[] LightType { get; } =
            Enum.GetValues<CMiX.Core.Rendering.Lights.LightType>();

        public static CMiX.Core.Rendering.Cameras.CameraAxis[] CameraAxis { get; } =
            Enum.GetValues<CMiX.Core.Rendering.Cameras.CameraAxis>();

        public static CMiX.Core.MeshType[] MeshType { get; } =
            Enum.GetValues<CMiX.Core.MeshType>();

        public static VL.Lib.Mathematics.TweenerTransition[] TweenerTransition { get; } =
            Enum.GetValues<VL.Lib.Mathematics.TweenerTransition>();

        public static VL.Lib.Mathematics.TweenerMode[] TweenerMode { get; } =
            Enum.GetValues<VL.Lib.Mathematics.TweenerMode>();

        public static CMiX.Core.Modifiers.ModifierMode[] ModifierMode { get; } =
            Enum.GetValues<CMiX.Core.Modifiers.ModifierMode>();

        public static CMiX.Core.Colors.ColorMode[] ColorMode { get; } =
            Enum.GetValues<CMiX.Core.Colors.ColorMode>();

        public static CMiX.Core.Texturing.TextureAddressMode[] TextureAddressMode { get; } =
            Enum.GetValues<CMiX.Core.Texturing.TextureAddressMode>();

        public static CMiX.Core.Texturing.Filters.InvertChannel[] InvertChannel { get; } =
            Enum.GetValues<CMiX.Core.Texturing.Filters.InvertChannel>();

        public static CMiX.Core.Texturing.Filters.PulseChannel[] PulseChannel { get; } =
            Enum.GetValues<CMiX.Core.Texturing.Filters.PulseChannel>();

        public static CMiX.Core.Texturing.Sources.TextStyle[] FontStyle { get; } =
            Enum.GetValues<CMiX.Core.Texturing.Sources.TextStyle>();

        public static CMiX.Core.Materials.PipelineType[] PipelineType { get; } =
            Enum.GetValues<CMiX.Core.Materials.PipelineType>();

        public static CMiX.Core.Materials.TransparencyType[] TransparencyType { get; } =
            Enum.GetValues<CMiX.Core.Materials.TransparencyType>();

        public static CMiX.Core.Materials.CullModeType[] CullModeType { get; } =
            Enum.GetValues<CMiX.Core.Materials.CullModeType>();

        public static CMiX.Core.Texturing.BlendMode[] BlendMode { get; } =
            Enum.GetValues<CMiX.Core.Texturing.BlendMode>();

        public static CMiX.Core.Texturing.MaskMode[] MaskMode { get; } =
            Enum.GetValues<CMiX.Core.Texturing.MaskMode>();

        public static CMiX.Core.Texturing.MaskChannel[] MaskChannel { get; } =
            Enum.GetValues<CMiX.Core.Texturing.MaskChannel>();

        public static CMiX.Core.Texturing.Filters.AlphaChannel[] AlphaChannel { get; } =
            Enum.GetValues<CMiX.Core.Texturing.Filters.AlphaChannel>();

        public static CMiX.Shaders.Read[] Read { get; } =
            Enum.GetValues<CMiX.Shaders.Read>();

        public static CMiX.Core.Texturing.Filters.HalftoneMode[] HalftoneMode { get; } =
            Enum.GetValues<CMiX.Core.Texturing.Filters.HalftoneMode>();

        public static CMiX.Core.Texturing.Sources.GradientMeshType[] GradientMeshType { get; } =
            Enum.GetValues<CMiX.Core.Texturing.Sources.GradientMeshType>();

        public static FontFamily[] SortedFontsCollection { get; } =
            FontManager.Current.SystemFonts.OrderBy(f => f.Name).ToArray();
    }
}
