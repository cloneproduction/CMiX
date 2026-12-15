// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Numerics;
using System.Text.Json;
using CMiX.Core.Factories;
using CMiX.Core.Persistence;
using CMiX.Core.Presets;
using CMiX.Core.Texturing;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests.Presets
{
    public class FactoryPresetsTests
    {
        [Fact]
        public void For_AFilterTypeWithNoList_GivesOneDefaultPresetNamedAfterTheFilter()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>();

            var preset = Assert.Single(presets.For(typeof(EchoModel)));

            Assert.Equal("Echo", preset.Name);
            Assert.Equal("Echo", ((EchoModel)preset.Model).PresetName);
            Assert.True(PresetComparer.AreSame(new EchoModel(), preset.Model));
        }

        public static TheoryData<Type> ModelTypesOfEveryShader()
        {
            return new TheoryData<Type>(ShaderModelTypes());
        }

        public static TheoryData<Type, string> PresetsOfEveryType()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>();
            var data = new TheoryData<Type, string>();
            foreach (var modelType in ShaderModelTypes())
                foreach (var preset in presets.For(modelType))
                    data.Add(modelType, preset.Name);
            return data;
        }

        // The models of the filters and of the shader sources.
        private static IEnumerable<Type> ShaderModelTypes() =>
            typeof(TextureShaderModel).Assembly.GetTypes()
                .Where(type => typeof(TextureShaderModel).IsAssignableFrom(type) && !type.IsAbstract);

        private static Preset PresetOf(Type modelType, string name)
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>();
            return presets.For(modelType).Single(p => p.Name == name);
        }

        [Theory]
        [MemberData(nameof(ModelTypesOfEveryShader))]
        public void For_EveryType_TheFirstPresetIsTheDefaultModel(Type modelType)
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>();
            var defaultModel = (IControlModel)Activator.CreateInstance(modelType)!;

            Assert.True(PresetComparer.AreSame(defaultModel, presets.For(modelType)[0].Model));
        }

        [Fact]
        public void For_ColorGradingAndTransformTexture_GiveOnePresetNamedDefault()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>();

            Assert.Equal("Default", Assert.Single(presets.For(typeof(ColorGradingModel))).Name);
            Assert.Equal("Default", Assert.Single(presets.For(typeof(TransformTextureModel))).Name);
        }

        [Theory]
        [MemberData(nameof(ModelTypesOfEveryShader))]
        public void For_EveryType_GivesDistinctNames(Type modelType)
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(modelType);

            Assert.Equal(presets.Count, presets.Select(p => p.Name).Distinct().Count());
        }

        [Theory]
        [InlineData(typeof(MosaicModel), 18)]
        [InlineData(typeof(WaveModel), 6)]
        [InlineData(typeof(LensModel), 3)]
        [InlineData(typeof(GradientMapModel), 13)]
        [InlineData(typeof(ColorCurvesModel), 6)]
        [InlineData(typeof(DisplaceModel), 13)]
        [InlineData(typeof(KaleidoscopeModel), 5)]
        [InlineData(typeof(EdgeModel), 5)]
        [InlineData(typeof(ThresholdModel), 8)]
        [InlineData(typeof(BlurModel), 7)]
        [InlineData(typeof(KuwaharaModel), 3)]
        [InlineData(typeof(SetAlphaModel), 3)]
        [InlineData(typeof(DitherModel), 5)]
        [InlineData(typeof(AsciiModel), 3)]
        [InlineData(typeof(KeyingModel), 3)]
        [InlineData(typeof(ConvertColorModel), 4)]
        [InlineData(typeof(ToneMappingModel), 4)]
        [InlineData(typeof(ToneMappingChannelModel), 2)]
        [InlineData(typeof(ColorMatrixModel), 18)]
        [InlineData(typeof(SpreadingModel), 3)]
        [InlineData(typeof(MotionModel), 5)]
        [InlineData(typeof(ConvolutionModel), 6)]
        [InlineData(typeof(SharpenModel), 2)]
        [InlineData(typeof(NormalMapModel), 2)]
        [InlineData(typeof(NoiseModel), 2)]
        [InlineData(typeof(FbmModel), 2)]
        [InlineData(typeof(VoronoiModel), 4)]
        [InlineData(typeof(WhiteNoiseModel), 1)]
        [InlineData(typeof(ElectricityModel), 1)]
        [InlineData(typeof(MandelbrotModel), 1)]
        [InlineData(typeof(SolidColorModel), 1)]
        [InlineData(typeof(RectangleModel), 1)]
        [InlineData(typeof(GradientModel), 3)]
        [InlineData(typeof(GridPatternModel), 2)]
        public void For_ATypeWithAList_GivesItsCountOfPresets(Type modelType, int count)
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>();

            Assert.Equal(count, presets.For(modelType).Count);
        }

        [Theory]
        [InlineData(typeof(DitherModel), "Dither")]
        [InlineData(typeof(AsciiModel), "ASCII")]
        [InlineData(typeof(KeyingModel), "Keying_Chroma")]
        [InlineData(typeof(ConvertColorModel), "HSVtoRGB")]
        [InlineData(typeof(ToneMappingModel), "Reinhard")]
        [InlineData(typeof(ToneMappingChannelModel), "Linear")]
        [InlineData(typeof(ColorMatrixModel), "ColorMatrix")]
        [InlineData(typeof(SpreadingModel), "CircleSpread")]
        [InlineData(typeof(MotionModel), "BlurDirectional")]
        [InlineData(typeof(ConvolutionModel), "Sharpen3x3")]
        [InlineData(typeof(SharpenModel), "UnsharpMask")]
        [InlineData(typeof(NormalMapModel), "NormalMap")]
        [InlineData(typeof(NoiseModel), "Noise")]
        [InlineData(typeof(FbmModel), "Fbm")]
        [InlineData(typeof(VoronoiModel), "Voronoi_Border")]
        [InlineData(typeof(WhiteNoiseModel), "MyNoise")]
        [InlineData(typeof(ElectricityModel), "AddonElectricity")]
        [InlineData(typeof(MandelbrotModel), "AddonMandelbrot")]
        [InlineData(typeof(SolidColorModel), "AddonColor")]
        [InlineData(typeof(RectangleModel), "Rectangle_Glow")]
        [InlineData(typeof(GradientModel), "Gradient")]
        [InlineData(typeof(GridPatternModel), "Square")]
        [InlineData(typeof(ColorCurvesModel), "Default")]
        public void For_ATypeWithAList_GivesTheFirstPresetName(Type modelType, string name)
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>();

            Assert.Equal(name, presets.For(modelType)[0].Name);
        }

        [Theory]
        [MemberData(nameof(PresetsOfEveryType))]
        public void For_EveryPreset_HoldsAModelOfTheKeyType(Type modelType, string name)
        {
            var preset = PresetOf(modelType, name);

            Assert.IsType(modelType, preset.Model);
        }

        [Theory]
        [MemberData(nameof(PresetsOfEveryType))]
        public void For_EveryPreset_HasItsNameAsPresetName(Type modelType, string name)
        {
            var preset = PresetOf(modelType, name);

            Assert.Equal(name, ((TextureShaderModel)preset.Model).PresetName);
        }

        [Theory]
        [MemberData(nameof(PresetsOfEveryType))]
        public void For_EveryPreset_RoundTripsThroughJson(Type modelType, string name)
        {
            var preset = PresetOf(modelType, name);

            var json = JsonSerializer.Serialize(preset.Model, typeof(IControlModel), ProjectSerializer.Options);
            var read = JsonSerializer.Deserialize<IControlModel>(json, ProjectSerializer.Options);
            var again = JsonSerializer.Serialize(read, typeof(IControlModel), ProjectSerializer.Options);

            Assert.Equal(json, again);
            Assert.True(PresetComparer.AreSame(preset.Model, read));
        }

        [Theory]
        [MemberData(nameof(PresetsOfEveryType))]
        public void For_EveryPreset_LoadsIntoAControl(Type modelType, string name)
        {
            var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
            var preset = PresetOf(modelType, name);
            var controlType = modelType.Assembly.GetType(modelType.FullName![..^"Model".Length])!;

            var control = factory.Create(preset.Model);

            Assert.IsType(controlType, control);
            Assert.Equal(name, ((TextureShaderModel)control.ToModel()).PresetName);
        }

        [Fact]
        public void All_TheMosaicRowsOfTheOldNodes_HoldTheCellSizesOfTheOldNodes()
        {
            var presets = MosaicPresets.All();
            MosaicModel Of(string name) => (MosaicModel)presets.Single(p => p.Name == name).Model;

            Assert.Equal(32f, Of("Dots").CellSize.X.Value.Value);
            Assert.Equal(8f, Of("Luma Dots").CellSize.X.Value.Value);
            Assert.Equal("#FFFFFFFF", Of("Luma Dots").Background.Value);
            Assert.Equal(10f, Of("Cross Stitch").CellSize.X.Value.Value);
            Assert.Equal(8f, Of("Crochet").CellSize.X.Value.Value);
            Assert.Equal(2f, Of("Crochet").Edge.Value.Value);
            Assert.Equal(4f, Of("Hatch Line").CellSize.X.Value.Value);
            Assert.Equal(0.36f, Of("Hatch Line").GridAngle.Value.Value);
            Assert.Equal(1.25f, Of("Hatch Line").ShapeSize.Value.Value);
            Assert.Equal(12f, Of("Hatch Dot").CellSize.X.Value.Value);
            Assert.Equal(0.08f, Of("Hatch Square").ShapeAngle.Value.Value);
            Assert.Equal(12f, Of("Hatch Cross").CellSize.X.Value.Value);
        }

        [Fact]
        public void All_DistortSin_HasOneOctaveAndACrossWave()
        {
            var model = (WaveModel)WavePresets.All().Single(p => p.Name == "Distort Sin").Model;

            Assert.Equal(1, model.Octaves.Value.Value);
            Assert.Equal(0.04f, model.Amplitude.Y.Value.Value);
            Assert.Equal(-0.06f, model.Phase.X.Value.Value);
        }

        [Fact]
        public void All_TheWaveWarpRows_HoldTheValuesOfTheOldNode()
        {
            var presets = WavePresets.All();
            var sine = (WaveModel)presets.Single(p => p.Name == "Wave Sine").Model;
            var square = (WaveModel)presets.Single(p => p.Name == "Wave Square").Model;
            var saw = (WaveModel)presets.Single(p => p.Name == "Wave Saw").Model;

            Assert.Equal(0.178f, sine.Amplitude.X.Value.Value);
            Assert.Equal(0.788f, sine.Frequency.X.Value.Value);
            Assert.Equal(-0.315f, sine.Phase.X.Value.Value);
            Assert.Equal(0.0889f, square.Amplitude.X.Value.Value);
            Assert.Equal(-0.25f, square.Angle.Value.Value);
            Assert.Equal(-0.25f, saw.Angle.Value.Value);
        }

        [Fact]
        public void For_PolarToCartesianModel_GivesOnePreset()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(PolarToCartesianModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Polar To Cartesian", preset.Name);
            var model = Assert.IsType<PolarToCartesianModel>(preset.Model);
            Assert.Equal(1f, model.Amount.Value.Value);
        }

        [Fact]
        public void For_CartesianToPolarModel_GivesOnePreset()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(CartesianToPolarModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Cartesian To Polar", preset.Name);
            var model = Assert.IsType<CartesianToPolarModel>(preset.Model);
            Assert.Equal(1f, model.Amount.Value.Value);
        }

        [Fact]
        public void All_Magnify_DoublesOnXAndY()
        {
            var model = (LensModel)LensPresets.All().Single(p => p.Name == "Magnify").Model;

            Assert.Equal(1f, model.Magnify.X.Value.Value);
            Assert.Equal(1f, model.Magnify.Y.Value.Value);
        }

        [Fact]
        public void All_Twirl_HoldsTheAngleAndRadiusOfTheOldNode()
        {
            var model = (LensModel)LensPresets.All().Single(p => p.Name == "Twirl").Model;

            Assert.Equal(0.159f, model.Twirl.Value.Value);
            Assert.Equal(1f, model.Radius.Value.Value);
        }

        [Fact]
        public void All_ColoramaAndMapHue_HaveSevenStopsAndReadHue()
        {
            var presets = GradientMapPresets.All();
            var colorama = (GradientMapModel)presets.Single(p => p.Name == "Colorama").Model;
            var mapHue = (GradientMapModel)presets.Single(p => p.Name == "Map Hue").Model;

            Assert.Equal(7, colorama.Ramp.Value.Stops.Count);
            Assert.Equal(CMiX.Shaders.Read.Hue, mapHue.Read.Value);
        }

        [Fact]
        public void All_WaveDisplayColorizeAndTriColor_HoldTheColorsOfTheOldNodes()
        {
            var presets = GradientMapPresets.All();
            var waveDisplay = (GradientMapModel)presets.Single(p => p.Name == "Wave Display").Model;
            var colorize = (GradientMapModel)presets.Single(p => p.Name == "Colorize").Model;
            var triColor = (GradientMapModel)presets.Single(p => p.Name == "Tri Color").Model;

            Assert.Equal("#FF000000", waveDisplay.Ramp.Value.Stops[0].Color);
            Assert.Equal("#FFFFFFFF", colorize.Ramp.Value.Stops[1].Color);
            Assert.Equal("#FFFFFFFF", triColor.Ramp.Value.Stops[1].Color);
        }

        [Fact]
        public void All_DistortFlowAndDisplaceHue_HaveHeightStepEightAndAnEnabledHueBlend()
        {
            var presets = DisplacePresets.All();
            var flow = (DisplaceModel)presets.Single(p => p.Name == "Distort Flow").Model;
            var hue = (DisplaceModel)presets.Single(p => p.Name == "Displace Hue").Model;
            var height = (DisplaceModel)presets.Single(p => p.Name == "Displace Height").Model;
            var warp = (DisplaceModel)presets.Single(p => p.Name == "Displace Warp").Model;

            Assert.Equal(CMiX.Shaders.DisplaceMode.Height, flow.Mode.Value);
            Assert.Equal(8f, flow.Step.Value.Value);
            Assert.Equal(0.5f, height.Amount.Value.Value);
            Assert.Equal(0.089f, warp.Amount.Value.Value);
            Assert.Equal(CMiX.Shaders.BlendMode.Hue, hue.Blend.BlendMode.Value);
        }

        [Fact]
        public void All_FoldsAndSpin_HaveFourIterationsAndCellScaleTwo()
        {
            var presets = KaleidoscopePresets.All();
            var folds = (KaleidoscopeModel)presets.Single(p => p.Name == "Folds").Model;
            var spin = (KaleidoscopeModel)presets.Single(p => p.Name == "Spin").Model;

            Assert.Equal(4f, folds.Iterations.Value.Value);
            Assert.Equal(2f, spin.CellScale.X.Value.Value);
        }

        [Fact]
        public void All_Kaleidoscope_HoldsTheValuesOfTheOldNodeAt16By9()
        {
            var model = (KaleidoscopeModel)KaleidoscopePresets.All().Single(p => p.Name == "Kaleidoscope").Model;

            Assert.Equal(5f, model.Iterations.Value.Value);
            Assert.Equal(0.889f, model.FoldRadius.Value.Value);
            Assert.Equal(-1.778f, model.CellOffset.X.Value.Value);
            Assert.Equal(1f, model.CellOffset.Y.Value.Value);
            Assert.Equal(-3f, model.MapFactors.X.Value.Value);
        }

        [Fact]
        public void All_Charcoal_HasMethodCharcoalAndThresholdPointTwo()
        {
            var charcoal = (EdgeModel)EdgePresets.All().Single(p => p.Name == "Charcoal").Model;

            Assert.Equal(CMiX.Shaders.EdgeMethod.Charcoal, charcoal.Method.Value);
            Assert.Equal(0.2f, charcoal.Threshold.Value.Value);
        }

        [Fact]
        public void All_Shadows_MultipliesAnEnabledBlend()
        {
            var shadows = (ThresholdModel)ThresholdPresets.All().Single(p => p.Name == "Shadows").Model;

            Assert.Equal(CMiX.Shaders.BlendMode.Multiply, shadows.Blend.BlendMode.Value);
        }

        [Fact]
        public void All_AddonBlur_UsesAmount()
        {
            var addon = (BlurModel)BlurPresets.All().Single(p => p.Name == "Addon Blur").Model;

            Assert.Equal(0.25f, addon.Amount.Value.Value);
            Assert.Equal(48, addon.Samples.Value.Value);
        }

        [Fact]
        public void All_TheBlurRows_HoldTheReachOfTheOldNodesAt1080p()
        {
            var presets = BlurPresets.All();
            var noMips = (BlurModel)presets.Single(p => p.Name == "Blur No Mips").Model;
            var mips = (BlurModel)presets.Single(p => p.Name == "Blur Mips").Model;
            var max = (BlurModel)presets.Single(p => p.Name == "Blur Max").Model;
            var dilate = (BlurModel)presets.Single(p => p.Name == "Dilate").Model;

            Assert.Equal(0f, noMips.Amount.Value.Value);
            Assert.Equal(136f, noMips.Radius.Value.Value);
            Assert.Equal(0f, mips.Amount.Value.Value);
            Assert.Equal(2.73f, mips.Mip.Value.Value);
            Assert.Equal(97f, max.Radius.Value.Value);
            Assert.Equal(3.45f, max.Mip.Value.Value);
            Assert.Equal(1f, dilate.Radius.Value.Value);
            Assert.Equal(9, dilate.Samples.Value.Value);
        }

        [Fact]
        public void All_Erode_TakesTheMinPixel()
        {
            var erode = (BlurModel)BlurPresets.All().Single(p => p.Name == "Erode").Model;

            Assert.Equal(-1f, erode.Reduce.Value.Value);
            Assert.Equal(CMiX.Shaders.ReduceBy.Pixel, erode.ReduceBy.Value);
        }

        [Fact]
        public void All_PolynomialWeighting_UsesThePolynomialWeight()
        {
            var polynomial = (KuwaharaModel)KuwaharaPresets.All().Single(p => p.Name == "Polynomial Weighting").Model;

            Assert.Equal(CMiX.Shaders.KuwaharaWeight.Polynomial, polynomial.Weight.Value);
            Assert.Equal(32, polynomial.Samples.Value.Value);
        }

        [Fact]
        public void For_ShiftRGBModel_GivesOnePreset()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(ShiftRGBModel));

            var preset = Assert.Single(presets);
            Assert.Equal("ShiftRGB", preset.Name);
            var model = Assert.IsType<ShiftRGBModel>(preset.Model);
            Assert.Equal(0.018f, model.Shift.Value.Value);
        }

        [Fact]
        public void For_LEDPanelModel_GivesOnePreset()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(LEDPanelModel));

            var preset = Assert.Single(presets);
            Assert.Equal("LEDPanel", preset.Name);
            var model = Assert.IsType<LEDPanelModel>(preset.Model);
            Assert.Equal(8.0f, model.Size.Value.Value);
            Assert.Equal(0.5f, model.Stagger.Value.Value);
        }

        [Fact]
        public void For_ShadowModel_GivesOnePreset()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(ShadowModel));

            var preset = Assert.Single(presets);
            Assert.Equal("DropShadow", preset.Name);
            var model = Assert.IsType<ShadowModel>(preset.Model);
            Assert.Equal(1.0f, model.Opacity.Value.Value);
            Assert.Equal(0.85f, model.Angle.Value.Value);
            Assert.Equal(32, model.Samples.Value.Value);
        }

        [Fact]
        public void For_HeightShadowsModel_GivesOnePreset()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(HeightShadowsModel));

            var preset = Assert.Single(presets);
            Assert.Equal("HeightShadows", preset.Name);
            var model = Assert.IsType<HeightShadowsModel>(preset.Model);
            Assert.Equal(CMiX.Shaders.Read.Red, model.Read.Value);
            Assert.Equal(0.85f, model.Height.Value.Value);
            Assert.Equal(1.0f, model.Opacity.Value.Value);
            Assert.Equal("#FF000000", model.Color.Value);
        }

        [Fact]
        public void All_NoiseDithering_HasLevels256AndDitherNoiseOne()
        {
            var noise = (DitherModel)DitherPresets.All().Single(p => p.Name == "NoiseDithering").Model;

            Assert.Equal(256f, noise.Levels.Value.Value);
            Assert.Equal(1f, noise.Dither.Value.Value);
            Assert.Equal(1f, noise.DitherNoise.Value.Value);
        }

        [Fact]
        public void All_QuantizeAndPosterize_HoldTheLevelsOfTheOldNodes()
        {
            var presets = DitherPresets.All();
            var quantize = (DitherModel)presets.Single(p => p.Name == "Quantize").Model;
            var posterize = (DitherModel)presets.Single(p => p.Name == "Posterize").Model;

            Assert.Equal(11f, quantize.Levels.Value.Value);
            Assert.Equal(5f, posterize.Levels.Value.Value);
            Assert.Equal(0.1f, posterize.Softness.Value.Value);
        }

        [Fact]
        public void All_HalftoneTextured_HasOneGlyphAndSize54()
        {
            var halftone = (AsciiModel)AsciiPresets.All().Single(p => p.Name == "Halftone_Textured").Model;

            Assert.Equal(1, halftone.GlyphCount.Value.Value);
            Assert.Equal(54f, halftone.Size.Value.Value);
            Assert.Equal(1f, halftone.Response.Value.Value);
        }

        [Fact]
        public void All_KeepColor_KeysGreenAndInvertsTheMatte()
        {
            var keepColor = (KeyingModel)KeyingPresets.All().Single(p => p.Name == "Keep_Color").Model;

            Assert.Equal("#FF00FF00", keepColor.KeyColor.Value);
            Assert.Equal(0.2f, keepColor.High.Value.Value);
            Assert.Equal(0.05f, keepColor.Softness.Value.Value);
            Assert.Equal(1f, keepColor.Invert.Value.Value);
        }

        [Fact]
        public void All_RGBtoHSL_ReadsRGBAndWritesHSL()
        {
            var rgbToHsl = (ConvertColorModel)ConvertColorPresets.All().Single(p => p.Name == "RGBtoHSL").Model;

            Assert.Equal(CMiX.Shaders.ColorSpace.RGB, rgbToHsl.From.Value);
            Assert.Equal(CMiX.Shaders.ColorSpace.HSL, rgbToHsl.To.Value);
        }

        [Fact]
        public void For_ConvertColorSpaceModel_GivesOnePreset()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(ConvertColorSpaceModel));

            var preset = Assert.Single(presets);
            Assert.Equal("ConvertColorSpace", preset.Name);
            var model = Assert.IsType<ConvertColorSpaceModel>(preset.Model);
            Assert.Equal(CMiX.Shaders.ConvertColorSpaceMode.Decode, model.Mode.Value);
            Assert.Equal(CMiX.Shaders.TransferCurve.Gamma, model.Curve.Value);
            Assert.Equal(2.2f, model.Gamma.Value.Value);
        }

        [Fact]
        public void All_ReinhardModified_MapsWithWhiteLevelFour()
        {
            var reinhardModified = (ToneMappingModel)ToneMappingPresets.All().Single(p => p.Name == "Reinhard_Modified").Model;

            Assert.Equal(CMiX.Shaders.ToneMappingCurve.ReinhardModified, reinhardModified.Curve.Value);
            Assert.Equal(4f, reinhardModified.WhiteLevel.Value.Value);
            Assert.Equal(1f, reinhardModified.Amount.Value.Value);
        }

        [Fact]
        public void All_FilmicALU_MapsEachChannelWithTheFilmicCurve()
        {
            var filmic = (ToneMappingChannelModel)ToneMappingChannelPresets.All().Single(p => p.Name == "Filmic_ALU").Model;

            Assert.Equal(CMiX.Shaders.ToneMappingChannelCurve.FilmicAlu, filmic.Curve.Value);
            Assert.Equal(1f, filmic.Amount.Value.Value);
        }

        [Fact]
        public void For_ToneMappingDragoModel_GivesOnePreset()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(ToneMappingDragoModel));

            var preset = Assert.Single(presets);
            Assert.Equal("ToneMapping_Logarithmic_Drago", preset.Name);
            var model = Assert.IsType<ToneMappingDragoModel>(preset.Model);
            Assert.Equal(1f, model.WhiteLevel.Value.Value);
            Assert.Equal(0.85f, model.Bias.Value.Value);
            Assert.Equal(1f, model.Amount.Value.Value);
        }

        [Fact]
        public void For_ToneMappingFilmicU2Model_GivesOnePresetWithTheCurveOfHable()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(ToneMappingFilmicU2Model));

            var preset = Assert.Single(presets);
            Assert.Equal("ToneMapping_Filmic_U2", preset.Name);
            var model = Assert.IsType<ToneMappingFilmicU2Model>(preset.Model);
            Assert.Equal(1f, model.Exposure.Value.Value);
            Assert.Equal(0.15f, model.ShoulderStrength.Value.Value);
            Assert.Equal(11.2f, model.LinearWhite.Value.Value);
            Assert.Equal(1f, model.Amount.Value.Value);
        }

        [Fact]
        public void For_PhotoFilmModel_GivesOnePresetWithTheValuesOfTheOldNode()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(PhotoFilmModel));

            var preset = Assert.Single(presets);
            Assert.Equal("PhotoFilm", preset.Name);
            var model = Assert.IsType<PhotoFilmModel>(preset.Model);
            Assert.Equal("#FFFFFFFF", model.ColorA.Value);
            Assert.Equal("#FFFFFFFF", model.ColorB.Value);
            Assert.Equal(0.1f, model.Brightness.Value.Value);
            Assert.Equal(1.414f, model.Chroma.Value.Value);
            Assert.Equal(1f, model.ChromaGamma.Value.Value);
            Assert.Equal(0.1f, model.Gamma.Value.Value);
        }

        [Fact]
        public void For_LomographModel_GivesOnePresetWithTheValuesOfTheOldNode()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(LomographModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Lomograph", preset.Name);
            var model = Assert.IsType<LomographModel>(preset.Model);
            Assert.Equal(CMiX.Shaders.LomographKind.Shape1, model.Kind.Value);
            Assert.Equal(1f, model.Effect.Value.Value);
            Assert.Equal(0.6f, model.Color.Value.Value);
            Assert.Equal(0.5f, model.Contrast.Value.Value);
            Assert.Equal(0.5f, model.Level.Value.Value);
            Assert.Equal(0.1f, model.VignetteStart.Value.Value);
            Assert.Equal(0.25f, model.VignetteAmount.Value.Value);
            Assert.Equal(0.1f, model.VignetteDodge.Value.Value);
            Assert.Equal(4, model.Iterations.Value.Value);
        }

        [Fact]
        public void For_ColorWaveShaperModel_GivesOnePresetWithTheValuesOfTheOldNode()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(ColorWaveShaperModel));

            var preset = Assert.Single(presets);
            Assert.Equal("ColorWaveShaper", preset.Name);
            var model = Assert.IsType<ColorWaveShaperModel>(preset.Model);
            Assert.Equal(CMiX.Shaders.WaveShaperCurve.Linear, model.Curve.Value);
            Assert.Equal(1f, model.Frequency.X.Value.Value);
            Assert.Equal(1f, model.Frequency.W.Value.Value);
            Assert.Equal(0f, model.Phase.X.Value.Value);
            Assert.Equal(0f, model.Grayscale.Value.Value);
            Assert.Equal(0f, model.ShapeAlpha.Value.Value);
        }

        [Fact]
        public void For_SiftHSVModel_GivesOnePresetWithTheValuesOfTheOldNode()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(SiftHSVModel));

            var preset = Assert.Single(presets);
            Assert.Equal("SiftHSV", preset.Name);
            var model = Assert.IsType<SiftHSVModel>(preset.Model);
            Assert.Equal("#FFFFFFFF", model.KeyColor.Value);
            Assert.Equal(1f, model.HueRange.Value.Value);
            Assert.Equal(1f, model.SaturationRange.Value.Value);
            Assert.Equal(1f, model.ValueRange.Value.Value);
            Assert.Equal("#FF000000", model.MatchColor.Value);
            Assert.Equal("#FF000000", model.OtherColor.Value);
            Assert.Equal(CMiX.Shaders.TextureSpace.Tile, model.MatchSpace.Value);
            Assert.Equal(CMiX.Shaders.TextureSpace.Tile, model.OtherSpace.Value);
            Assert.Equal(1f, model.MatchAmount.Value.Value);
            Assert.Equal(1f, model.OtherAmount.Value.Value);
        }

        [Fact]
        public void For_MapColor2DModel_GivesOnePresetWithTheValuesOfTheOldNode()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(MapColor2DModel));

            var preset = Assert.Single(presets);
            Assert.Equal("MapColor 2D", preset.Name);
            var model = Assert.IsType<MapColor2DModel>(preset.Model);
            Assert.Equal(CMiX.Shaders.MapColor2DMode.HueSaturation, model.Mode.Value);
            Assert.Equal(0f, model.Start.X.Value.Value);
            Assert.Equal(0f, model.Start.Y.Value.Value);
            Assert.Equal(1f, model.End.X.Value.Value);
            Assert.Equal(1f, model.End.Y.Value.Value);
            Assert.Equal(0f, model.Soften.Value.Value);
        }

        [Fact]
        public void For_ScanlineModel_GivesOnePresetWithTheValuesOfTheOldNode()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(ScanlineModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Scanline", preset.Name);
            var model = Assert.IsType<ScanlineModel>(preset.Model);
            Assert.Equal(1f, model.Amount.Value.Value);
            Assert.Equal(1f, model.Brightness.Value.Value);
            Assert.Equal(8.95f, model.Frequency.X.Value.Value);
            Assert.Equal(15.9f, model.Frequency.Y.Value.Value);
            Assert.Equal(-0.25f, model.RedShift.X.Value.Value);
            Assert.Equal(-0.25f, model.RedShift.Y.Value.Value);
            Assert.Equal(-0.25f, model.GreenShift.X.Value.Value);
            Assert.Equal(-0.25f, model.GreenShift.Y.Value.Value);
            Assert.Equal(-0.25f, model.BlueShift.X.Value.Value);
            Assert.Equal(-0.25f, model.BlueShift.Y.Value.Value);
        }

        [Fact]
        public void For_TransformColorChannelModel_GivesOnePresetWithTheIdentityTransforms()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(TransformColorChannelModel));

            var preset = Assert.Single(presets);
            Assert.Equal("TransformColorChannel", preset.Name);
            var model = Assert.IsType<TransformColorChannelModel>(preset.Model);
            Assert.Equal(CMiX.Shaders.ColorSpace.RGB, model.Space.Value);
            foreach (var transform in new[] { model.Transform0, model.Transform1, model.Transform2, model.Transform3 })
            {
                Assert.Equal(0f, transform.Translate.X.Value.Value);
                Assert.Equal(0f, transform.Translate.Y.Value.Value);
                Assert.Equal(1f, transform.Scale.X.Value.Value);
                Assert.Equal(1f, transform.Scale.Y.Value.Value);
                Assert.Equal(0f, transform.Rotate.Value.Value);
                Assert.Equal(1f, transform.UniformScale.Value.Value);
            }
        }

        [Fact]
        public void For_GrainModel_GivesOnePresetWithAFineGreyGrain()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(GrainModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Grain", preset.Name);
            var model = Assert.IsType<GrainModel>(preset.Model);
            Assert.Equal(0.1f, model.Amount.Value.Value);
            Assert.Equal(1f, model.Size.Value.Value);
            Assert.Equal(0f, model.Time.Value.Value);
            Assert.Equal(0f, model.Seed.Value.Value);
            Assert.Equal(1f, model.GreyScale.Value.Value);
        }

        [Fact]
        public void For_ColorEncoderLUTZModel_GivesOnePresetWithTheSizeOfTheOldNode()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(ColorEncoderLUTZModel));

            var preset = Assert.Single(presets);
            Assert.Equal("ColorEncoder_LUTZ", preset.Name);
            var model = Assert.IsType<ColorEncoderLUTZModel>(preset.Model);
            Assert.Equal(32f, model.Size.Value.Value);
        }

        [Fact]
        public void For_BackgroundSubtractionModel_GivesOnePresetWithTheValuesOfTheOldNode()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(BackgroundSubtractionModel));

            var preset = Assert.Single(presets);
            Assert.Equal("BackgroundSubtraction", preset.Name);
            var model = Assert.IsType<BackgroundSubtractionModel>(preset.Model);
            Assert.Equal(CMiX.Shaders.TextureSpace.Tile, model.BackgroundSpace.Value);
            Assert.Equal(0.05f, model.Threshold.Value.Value);
            Assert.Equal(0.05f, model.Softness.Value.Value);
            Assert.Equal(0f, model.Invert.Value.Value);
        }

        [Fact]
        public void For_HatchFromTextureModel_GivesOnePresetWithTheValuesOfTheOldNode()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(HatchFromTextureModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Hatch_FromTexture", preset.Name);
            var model = Assert.IsType<HatchFromTextureModel>(preset.Model);
            Assert.Equal("#FFBCBCBC", model.Color.Value);
            Assert.Equal(2.5f, model.Brightness.Value.Value);
            Assert.Equal(8f, model.Size.Value.Value);
            Assert.Equal(1f, model.Amount.Value.Value);
        }

        [Fact]
        public void For_MirrorModel_GivesOnePresetThatKeepsTheRightSideOfTheCenterLine()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(MirrorModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Mirror", preset.Name);
            var model = Assert.IsType<MirrorModel>(preset.Model);
            Assert.Equal(0f, model.Center.X.Value.Value);
            Assert.Equal(0f, model.Center.Y.Value.Value);
            Assert.Equal(0f, model.Angle.Value.Value);
            Assert.Equal(1f, model.Amount.Value.Value);
        }

        [Fact]
        public void For_TunnelsModel_GivesOnePresetWithTheSquareTunnelOfTheOldNode()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(TunnelsModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Tunnels", preset.Name);
            var model = Assert.IsType<TunnelsModel>(preset.Model);
            Assert.Equal(CMiX.Shaders.TunnelKind.Square, model.Kind.Value);
            Assert.Equal(1f, model.Amount.Value.Value);
            Assert.Equal(0.5f, model.Distance.Value.Value);
            Assert.Equal(0.5f, model.Phase.Value.Value);
            Assert.Equal(0.5f, model.FogDistance.Value.Value);
            Assert.Equal("#00000000", model.FogColor.Value);
        }

        [Fact]
        public void For_MuffyModel_GivesOnePresetWithTheRingsOfTheOldNodeOnA1080Composition()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(MuffyModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Muffy", preset.Name);
            var model = Assert.IsType<MuffyModel>(preset.Model);
            Assert.Equal(5f, model.Amount.Value.Value);
            Assert.Equal(1.79f, model.Frequency.X.Value.Value);
            Assert.Equal(3.18f, model.Frequency.Y.Value.Value);
            Assert.Equal(0f, model.Phase.X.Value.Value);
        }

        [Fact]
        public void For_UndistortOpenCVModel_GivesOnePresetWithA1080CalibrationAndNoDistortion()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(UndistortOpenCVModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Undistort_OpenCV", preset.Name);
            var model = Assert.IsType<UndistortOpenCVModel>(preset.Model);
            Assert.Equal(1920f, model.FocalLength.X.Value.Value);
            Assert.Equal(960f, model.OpticalCenter.X.Value.Value);
            Assert.Equal(540f, model.OpticalCenter.Y.Value.Value);
            Assert.Equal(0f, model.RadialCoefficients.X.Value.Value);
            Assert.Equal(0f, model.TangentialCoefficients.X.Value.Value);
            Assert.Equal(CMiX.Shaders.PixelCenter.Integer, model.PixelCenter.Value);
        }

        [Fact]
        public void For_DrosteModel_GivesOnePresetWithTheSpiralOnAndACubicRead()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(DrosteModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Droste", preset.Name);
            var model = Assert.IsType<DrosteModel>(preset.Model);
            Assert.Equal(1f, model.Amount.Value.Value);
            Assert.Equal(4f, model.Scale.Value.Value);
            Assert.Equal(1f, model.Strands.Value.Value);
            Assert.Equal(1f, model.Periodicity.Value.Value);
            Assert.Equal(0f, model.Center.X.Value.Value);
            Assert.Equal(0f, model.Phase.Y.Value.Value);
            Assert.Equal(CMiX.Shaders.SampleMode.CubicBSpline, model.SampleMode.Value);
        }

        [Fact]
        public void For_LegoModel_GivesOnePresetWithTheBricksOfTheOldNode()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(LegoModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Lego", preset.Name);
            var model = Assert.IsType<LegoModel>(preset.Model);
            Assert.Equal(24f, model.Size.Value.Value);
            Assert.Equal(16f, model.Levels.Value.Value);
            Assert.Equal(0f, model.Light.X.Value.Value);
            Assert.Equal(-0.8f, model.Light.Y.Value.Value);
            Assert.Equal(1.5f, model.MaskBorder.Value.Value);
            Assert.Equal(0.02f, model.HueJitter.Value.Value);
        }

        [Fact]
        public void For_CRTModel_GivesOnePresetWithTheScreenOfTheOldNodeOnA1080Composition()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(CRTModel));

            var preset = Assert.Single(presets);
            Assert.Equal("CRT", preset.Name);
            var model = Assert.IsType<CRTModel>(preset.Model);
            Assert.Equal(21.6f, model.Size.Value.Value);
            Assert.Equal(3f, model.PixelSharpness.Value.Value);
            Assert.Equal(8f, model.LineSharpness.Value.Value);
            Assert.Equal(0.5f, model.MaskDark.Value.Value);
            Assert.Equal(1.5f, model.MaskLight.Value.Value);
            Assert.Equal(0.1f, model.Warp.X.Value.Value);
            Assert.Equal(0.1f, model.Warp.Y.Value.Value);
        }

        [Fact]
        public void All_RandomSpread_PutsTheCopiesAtRandomPlaces()
        {
            var randomSpread = (SpreadingModel)SpreadingPresets.All().Single(p => p.Name == "RandomSpread").Model;

            Assert.Equal(1f, randomSpread.Jitter.Value.Value);
            Assert.Equal(0f, randomSpread.Curve.Value.Value);
            Assert.Equal(1, randomSpread.Count.Value.Value);
            Assert.Equal(CMiX.Shaders.BlendMode.Normal, randomSpread.TapBlend.Value);
        }

        [Fact]
        public void For_BlurGlowModel_GivesOnePresetWithTheMipOfTheOldNodeOnA1080Composition()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(BlurGlowModel));

            var preset = Assert.Single(presets);
            Assert.Equal("BlurGlow", preset.Name);
            var model = Assert.IsType<BlurGlowModel>(preset.Model);
            Assert.Equal(1f, model.Amount.Value.Value);
            Assert.Equal(6.45f, model.Mip.Value.Value);
            Assert.Equal(0.5f, model.Shape.Value.Value);
            Assert.Equal(2f, model.Brightness.Value.Value);
            Assert.Equal(0f, model.GlowAlpha.Value.Value);
        }

        [Fact]
        public void For_BlurNoiseModel_GivesOnePresetWithTheGainAndTheEmbossOfTheOldNode()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(BlurNoiseModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Blur_Noise", preset.Name);
            var model = Assert.IsType<BlurNoiseModel>(preset.Model);
            Assert.Equal(1f, model.Amount.Value.Value);
            Assert.Equal(32, model.Samples.Value.Value);
            Assert.Equal(0.256f, model.Length.Value.Value);
            Assert.Equal(1.36f, model.Gain.Value.Value);
            Assert.Equal(0.5f, model.Emboss.Value.Value);
            Assert.Equal("#FFCBDADA", model.TintA.Value);
            Assert.Equal("#FFFFF9F3", model.TintB.Value);
        }

        [Fact]
        public void For_BarrelBlurChromaModel_GivesOnePresetWithTheDistortOfTheOldFile()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(BarrelBlurChromaModel));

            var preset = Assert.Single(presets);
            Assert.Equal("BarrelBlurChroma", preset.Name);
            var model = Assert.IsType<BarrelBlurChromaModel>(preset.Model);
            Assert.Equal(0.15f, model.Distort.Value.Value);
            Assert.Equal(12, model.Samples.Value.Value);
        }

        [Fact]
        public void For_MotionModel_GivesTheTapsOfTheOldNodesOnA1080Composition()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(MotionModel));

            var directional = Assert.IsType<MotionModel>(presets[0].Model);
            Assert.Equal(0.21875f, directional.Spread.Value.Value);

            var radial = Assert.IsType<MotionModel>(presets[1].Model);
            Assert.Equal(0f, radial.Length.Value.Value);
            Assert.Equal(-0.69f, radial.Zoom.Value.Value);
            Assert.Equal(0.71875f, radial.Spread.Value.Value);

            var glow = Assert.IsType<MotionModel>(presets[4].Model);
            Assert.Equal(32, glow.Samples.Value.Value);
            Assert.Equal(0.35f, glow.Zoom.Value.Value);
            Assert.Equal(CMiX.Shaders.BlendMode.Add, glow.Blend.BlendMode.Value);
        }

        [Fact]
        public void For_KuwaharaSquareModel_GivesOnePresetWithTheKernelSizeOfTheOldNode()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(KuwaharaSquareModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Kuwahara", preset.Name);
            var model = Assert.IsType<KuwaharaSquareModel>(preset.Model);
            Assert.Equal(8f, model.Radius.Value.Value);
            Assert.Equal(9, model.Samples.Value.Value);
            Assert.Equal(0f, model.Mip.Value.Value);
        }

        [Fact]
        public void For_RemoveGrainModel_GivesOnePresetWithTheWidthOfTheOldNodeOnA1080Composition()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(RemoveGrainModel));

            var preset = Assert.Single(presets);
            Assert.Equal("RemoveGrain", preset.Name);
            var model = Assert.IsType<RemoveGrainModel>(preset.Model);
            Assert.Equal(2.636f, model.Mip.Value.Value);
            Assert.Equal(1f, model.EdgeMip.Value.Value);
            Assert.Equal(1f, model.Falloff.Value.Value);
            Assert.Equal(0.25f, model.SharpEdges.Value.Value);
            Assert.Equal(0f, model.Balance.Value.Value);
        }

        [Fact]
        public void For_ConvolutionModel_GivesTheKernelsOfTheOldNodes()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(ConvolutionModel));

            var sharpen = Assert.IsType<ConvolutionModel>(presets[0].Model);
            Assert.Equal("Sharpen3x3", presets[0].Name);
            Assert.Equal(CMiX.Shaders.ConvolutionKernel.Sharpen, sharpen.Kernel.Value);
            Assert.Equal(1f, sharpen.Amount.Value.Value);

            var convolution = Assert.IsType<ConvolutionModel>(presets[1].Model);
            Assert.Equal("Convolution", presets[1].Name);
            Assert.Equal(CMiX.Shaders.ConvolutionKernel.Custom, convolution.Kernel.Value);
            Assert.Equal(-3f, convolution.Row1.Y.Value.Value);
            Assert.Equal(1f, convolution.Normalize.Value.Value);

            var highPass = Assert.IsType<ConvolutionModel>(presets[2].Model);
            Assert.Equal("HighPass", presets[2].Name);
            Assert.Equal(CMiX.Shaders.ConvolutionKernel.HighPass, highPass.Kernel.Value);
            Assert.Equal(0.5f, highPass.Bias.Value.Value);
            Assert.Equal(CMiX.Shaders.BlendMode.Overlay, highPass.Blend.BlendMode.Value);

            var emboss = Assert.IsType<ConvolutionModel>(presets[3].Model);
            Assert.Equal("Emboss", presets[3].Name);
            Assert.Equal(CMiX.Shaders.ConvolutionKernel.Emboss, emboss.Kernel.Value);
            Assert.Equal(0.5f, emboss.Bias.Value.Value);

            var soften = Assert.IsType<ConvolutionModel>(presets[4].Model);
            Assert.Equal("Soften", presets[4].Name);
            Assert.Equal(CMiX.Shaders.ConvolutionKernel.Soften, soften.Kernel.Value);

            var edge = Assert.IsType<ConvolutionModel>(presets[5].Model);
            Assert.Equal("Edge", presets[5].Name);
            Assert.Equal(CMiX.Shaders.ConvolutionKernel.Edge, edge.Kernel.Value);
            Assert.Equal(0.5f, edge.Bias.Value.Value);
        }

        [Fact]
        public void For_SharpenModel_GivesTheAmountsOfTheOldNodes()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(SharpenModel));

            var unsharpMask = Assert.IsType<SharpenModel>(presets[0].Model);
            Assert.Equal(CMiX.Shaders.SharpenCombine.Add, unsharpMask.Combine.Value);
            Assert.Equal(7, unsharpMask.Levels.Value.Value);
            Assert.Equal(0.5f, unsharpMask.Shape.Value.Value);
            Assert.Equal(0.5f, unsharpMask.Amount.Value.Value);

            var sharpen = Assert.IsType<SharpenModel>(presets[1].Model);
            Assert.Equal("Sharpen", presets[1].Name);
            Assert.Equal(CMiX.Shaders.SharpenCombine.Multiply, sharpen.Combine.Value);
            Assert.Equal(1, sharpen.Levels.Value.Value);
            Assert.Equal(0f, sharpen.Shape.Value.Value);
            Assert.Equal(6f, sharpen.Amount.Value.Value);
        }

        [Fact]
        public void For_NormalMapModel_GivesTheDepthOfTheOldNodes()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(NormalMapModel));

            var normalMap = Assert.IsType<NormalMapModel>(presets[0].Model);
            Assert.Equal(CMiX.Shaders.Read.Luma, normalMap.Read.Value);
            Assert.Equal(2f, normalMap.Strength.Value.Value);
            Assert.Equal(1f, normalMap.Radius.Value.Value);
            Assert.Equal(0f, normalMap.Mip.Value.Value);
            Assert.Equal(1f, normalMap.FlipY.Value.Value);

            var normalGlow = Assert.IsType<NormalMapModel>(presets[1].Model);
            Assert.Equal("NormalGlow", presets[1].Name);
            Assert.Equal(CMiX.Shaders.Read.Max, normalGlow.Read.Value);
            Assert.Equal(1f, normalGlow.Strength.Value.Value);
            Assert.Equal(1f, normalGlow.Mip.Value.Value);
            Assert.Equal(1f, normalGlow.Shape.Value.Value);
            Assert.Equal(7, normalGlow.Levels.Value.Value);
            Assert.Equal(0f, normalGlow.FlipY.Value.Value);
        }

        [Fact]
        public void For_EmbossModel_GivesOnePresetWithTheLightOfTheOldNodeOnA1080Composition()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(EmbossModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Emboss", preset.Name);
            var model = Assert.IsType<EmbossModel>(preset.Model);
            Assert.Equal(CMiX.Shaders.Read.Length, model.HeightRead.Value);
            Assert.Equal(CMiX.Shaders.TextureSpace.Tile, model.HeightSpace.Value);
            Assert.Equal(1f, model.Amount.Value.Value);
            Assert.Equal(0f, model.Colored.Value.Value);
            Assert.Equal(-1f, model.Direction.Y.Value.Value);
            Assert.Equal(2.065f, model.Radius.Value.Value);
            Assert.Equal(2.09f, model.Mip.Value.Value);
            Assert.Equal(1f, model.Sharpness.Value.Value);
        }

        [Fact]
        public void For_MetallicaModel_GivesOnePresetWithTheColorsAndTheLevelsOfTheOldNodeOnA1080Composition()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(MetallicaModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Metallica", preset.Name);
            var model = Assert.IsType<MetallicaModel>(preset.Model);
            Assert.Equal(1f, model.Amount.Value.Value);
            Assert.Equal("#FFCBFEFA", model.ColorA.Value);
            Assert.Equal("#FFC7AC4B", model.ColorB.Value);
            Assert.Equal(0f, model.Angle.X.Value.Value);
            Assert.Equal(1f, model.BumpAmount.Y.Value.Value);
            Assert.Equal(0f, model.BumpGamma.X.Value.Value);
            Assert.Equal(0f, model.Brightness.Y.Value.Value);
            Assert.Equal(1f, model.Emboss.Value.Value);
            Assert.Equal(0f, model.Shape.Value.Value);
            Assert.Equal(10.9f, model.Mip.Value.Value);
        }

        [Fact]
        public void For_FrostModel_GivesOnePresetWithTheRadiusAndTheFrequencyOfTheOldNode()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(FrostModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Frost", preset.Name);
            var model = Assert.IsType<FrostModel>(preset.Model);
            Assert.Equal(10f, model.Radius.X.Value.Value);
            Assert.Equal(10f, model.Radius.Y.Value.Value);
            Assert.Equal(0, model.Seed.Value.Value);
            Assert.Equal(3f, model.Frequency.Value.Value);
        }

        [Fact]
        public void For_CartoonModel_GivesOnePresetWithTheEdgeAndTheShadeOfTheOldNode()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(CartoonModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Cartoon", preset.Name);
            var model = Assert.IsType<CartoonModel>(preset.Model);
            Assert.Equal(1f, model.Amount.Value.Value);
            Assert.Equal(1f, model.Radius.Value.Value);
            Assert.Equal(16, model.Samples.Value.Value);
            Assert.Equal(0.25f, model.EdgeBoost.Value.Value);
            Assert.Equal(0.25f, model.ColorBoost.Value.Value);
            Assert.Equal(0.5f, model.ShadeGamma.Value.Value);
        }

        [Fact]
        public void For_AnaglyphModel_GivesOnePresetWithTheRedDepthOfTheOldNodeOnA1080Composition()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(AnaglyphModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Anaglyph", preset.Name);
            var model = Assert.IsType<AnaglyphModel>(preset.Model);
            Assert.Equal(0.00694f, model.Shift.Value.Value);
            Assert.Equal(0.1f, model.Neutral.Value.Value);
            Assert.Equal(CMiX.Shaders.Read.Red, model.DepthRead.Value);
            Assert.Equal(2.09f, model.Mip.Value.Value);
        }

        [Fact]
        public void All_ColorMatrix_IsTheIdentityWithClip()
        {
            var colorMatrix = (ColorMatrixModel)ColorMatrixPresets.All().Single(p => p.Name == "ColorMatrix").Model;

            Assert.Equal(CMiX.Shaders.ColorSpace.RGB, colorMatrix.Space.Value);
            Assert.Equal(1f, colorMatrix.Scale.X.Value.Value);
            Assert.Equal(1f, colorMatrix.Scale.W.Value.Value);
            Assert.Equal(0f, colorMatrix.Rotation.X.Value.Value);
            Assert.Equal(0f, colorMatrix.Translate.X.Value.Value);
            Assert.Equal(1f, colorMatrix.Clip.Value.Value);
        }

        [Fact]
        public void All_InvertBlack_InvertsTheFourthComponentInCMYK()
        {
            var invertBlack = (ColorMatrixModel)ColorMatrixPresets.All().Single(p => p.Name == "Invert Black").Model;

            Assert.Equal(CMiX.Shaders.ColorSpace.CMYK, invertBlack.Space.Value);
            Assert.Equal(-1f, invertBlack.Scale.W.Value.Value);
            Assert.Equal(0f, invertBlack.Translate.W.Value.Value);
            Assert.Equal(1f, invertBlack.Scale.X.Value.Value);
            Assert.Equal(0f, invertBlack.Clip.Value.Value);
        }

        [Fact]
        public void All_InvertHue_AddsHalfACycleInHSV()
        {
            var invertHue = (ColorMatrixModel)ColorMatrixPresets.All().Single(p => p.Name == "Invert Hue").Model;

            Assert.Equal(CMiX.Shaders.ColorSpace.HSV, invertHue.Space.Value);
            Assert.Equal(0.5f, invertHue.Translate.X.Value.Value);
            Assert.Equal(1f, invertHue.Scale.X.Value.Value);
        }

        private const float Third = 1f / 3f;

        // The rows and the offset of each preset before the Transform: c' = rows * c + offset.
        private static readonly Dictionary<string, OldRows> OldColorMatrixRows = new()
        {
            ["ColorMatrix"] = new(Rows(1, 1, 1, 1), new[] { 0f, 0f, 0f, 0f }),
            ["TransformColor"] = new(Rows(1, 1, 1, 1), new[] { 0f, 0f, 0f, 0f }),
            ["Invert RGB"] = new(Rows(-1, -1, -1, 1), new[] { 1f, 1f, 1f, 0f }),
            ["Invert Red"] = new(Rows(-1, 1, 1, 1), new[] { 1f, 0f, 0f, 0f }),
            ["Invert Green"] = new(Rows(1, -1, 1, 1), new[] { 0f, 1f, 0f, 0f }),
            ["Invert Blue"] = new(Rows(1, 1, -1, 1), new[] { 0f, 0f, 1f, 0f }),
            ["Invert Red Green"] = new(Rows(-1, -1, 1, 1), new[] { 1f, 1f, 0f, 0f }),
            ["Invert Red Blue"] = new(Rows(-1, 1, -1, 1), new[] { 1f, 0f, 1f, 0f }),
            ["Invert Green Blue"] = new(Rows(1, -1, -1, 1), new[] { 0f, 1f, 1f, 0f }),
            ["Invert Value"] = new(Rows(1, 1, -1, 1), new[] { 0f, 0f, 1f, 0f }),
            ["Invert Lightness"] = new(Rows(1, 1, -1, 1), new[] { 0f, 0f, 1f, 0f }),
            ["Invert Saturation"] = new(Rows(1, -1, 1, 1), new[] { 0f, 1f, 0f, 0f }),
            ["Invert Hue"] = new(Rows(1, 1, 1, 1), new[] { 0.5f, 0f, 0f, 0f }),
            ["Invert Lightness RGB"] = new(new[]
            {
                Third, -2f * Third, -2f * Third, 0f,
                -2f * Third, Third, -2f * Third, 0f,
                -2f * Third, -2f * Third, Third, 0f,
                0f, 0f, 0f, 1f,
            }, new[] { 1f, 1f, 1f, 0f }),
            ["Invert Cyan"] = new(Rows(-1, 1, 1, 1), new[] { 1f, 0f, 0f, 0f }),
            ["Invert Magenta"] = new(Rows(1, -1, 1, 1), new[] { 0f, 1f, 0f, 0f }),
            ["Invert Yellow"] = new(Rows(1, 1, -1, 1), new[] { 0f, 0f, 1f, 0f }),
            ["Invert Black"] = new(Rows(1, 1, 1, -1), new[] { 0f, 0f, 0f, 1f }),
        };

        private sealed record OldRows(float[] Rows, float[] Offset);

        private static readonly Vector4[] Colors =
        {
            new(0.2f, 0.5f, 0.9f, 0.7f),
            new(1f, 0f, 0f, 1f),
            new(0.3f, 0.3f, 0.3f, 0.5f),
        };

        public static TheoryData<string> ColorMatrixPresetNames()
        {
            var names = new TheoryData<string>();
            foreach (var preset in ColorMatrixPresets.All())
                names.Add(preset.Name);
            return names;
        }

        [Theory]
        [MemberData(nameof(ColorMatrixPresetNames))]
        public void All_ColorMatrixPreset_GivesTheColorOfItsOldRows(string name)
        {
            var model = (ColorMatrixModel)ColorMatrixPresets.All().Single(p => p.Name == name).Model;
            var old = OldColorMatrixRows[name];

            foreach (var color in Colors)
            {
                var expected = OldTransform(old.Rows, old.Offset, color);
                var actual = NewTransform(model, color);
                Assert.Equal(expected.X, actual.X, 1e-5f);
                Assert.Equal(expected.Y, actual.Y, 1e-5f);
                Assert.Equal(expected.Z, actual.Z, 1e-5f);
                Assert.Equal(expected.W, actual.W, 1e-5f);
            }
        }

        private static float[] Rows(float x, float y, float z, float w) => new[]
        {
            x, 0f, 0f, 0f,
            0f, y, 0f, 0f,
            0f, 0f, z, 0f,
            0f, 0f, 0f, w,
        };

        private static Vector4 OldTransform(float[] rows, float[] offset, Vector4 color)
        {
            var c = new[] { color.X, color.Y, color.Z, color.W };
            var result = new float[4];
            for (var i = 0; i < 4; i++)
                result[i] = rows[i * 4] * c[0] + rows[i * 4 + 1] * c[1] + rows[i * 4 + 2] * c[2] + rows[i * 4 + 3] * c[3] + offset[i];
            return new Vector4(result[0], result[1], result[2], result[3]);
        }

        // The Transform of the shader: scale, rotation and translation around the centre of the space, row vectors.
        private static Vector4 NewTransform(ColorMatrixModel model, Vector4 color)
        {
            var centre = new Vector3(0.5f);
            if (model.Space.Value == CMiX.Shaders.ColorSpace.Oklab)
                centre = new Vector3(0.5f, 0f, 0f);

            const float cycle = 2f * MathF.PI;
            var matrix = Matrix4x4.CreateScale(model.Scale.X.Value.Value, model.Scale.Y.Value.Value, model.Scale.Z.Value.Value)
                * Matrix4x4.CreateFromYawPitchRoll(
                    model.Rotation.Y.Value.Value * cycle, model.Rotation.X.Value.Value * cycle, model.Rotation.Z.Value.Value * cycle)
                * Matrix4x4.CreateTranslation(model.Translate.X.Value.Value, model.Translate.Y.Value.Value, model.Translate.Z.Value.Value);

            var xyz = Vector3.Transform(new Vector3(color.X, color.Y, color.Z) - centre, matrix) + centre;
            var w = (color.W - 0.5f) * model.Scale.W.Value.Value + 0.5f + model.Translate.W.Value.Value;
            return new Vector4(xyz, w);
        }

        [Fact]
        public void All_UnPremultiply_DividesTheColorByTheSquareRootOfTheAlpha()
        {
            var unPremultiply = (SetAlphaModel)SetAlphaPresets.All().Single(p => p.Name == "UnPremultiply").Model;

            Assert.Equal(CMiX.Shaders.Read.Alpha, unPremultiply.Read.Value);
            Assert.Equal(-0.5f, unPremultiply.Premultiply.Value.Value);
        }

        [Fact]
        public void For_BubbleNoiseModel_GivesOnePresetWithTheLookOfTheOldNode()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(BubbleNoiseModel));

            var preset = Assert.Single(presets);
            Assert.Equal("BubbleNoise", preset.Name);
            var model = Assert.IsType<BubbleNoiseModel>(preset.Model);
            Assert.Equal(3.5f, model.Scale.Value.Value);
            Assert.Equal(3.33f, model.Contrast.Value.Value);
            Assert.Equal(1.24f, model.Bias.Value.Value);
            Assert.Equal("#FF000000", model.ColorA.Value);
            Assert.Equal("#FFFFFFFF", model.ColorB.Value);
        }

        [Fact]
        public void For_CheckerBoardModel_GivesOnePresetWithTheCellsOfTheOldNodeAt1080p()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(CheckerBoardModel));

            var preset = Assert.Single(presets);
            Assert.Equal("CheckerBoard", preset.Name);
            var model = Assert.IsType<CheckerBoardModel>(preset.Model);
            Assert.Equal(240f, model.Size.Value.Value);
            Assert.Equal(0.5625f, model.RowHeight.Value.Value);
            Assert.Equal(0f, model.Softness.Value.Value);
            Assert.Equal("#FF000000", model.ColorA.Value);
            Assert.Equal("#FFFFFFFF", model.ColorB.Value);
        }

        [Fact]
        public void For_GradientMeshModel_GivesOnePresetWithTheCornerColorsOfTheOldNode()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(GradientMeshModel));

            var preset = Assert.Single(presets);
            Assert.Equal("GradientMesh", preset.Name);
            var model = Assert.IsType<GradientMeshModel>(preset.Model);
            Assert.Equal(0.1f, model.TwistSpeed.Value.Value);
            Assert.Equal(CMiX.Shaders.GradientMeshInterpolation.Perceptual, model.Interpolation.Value);
            Assert.Equal(new[] { "#FF3162EE", "#FFF4CD9F", "#FF59B5F3", "#FFE882CC" },
                new[] { model.ColorA.Value, model.ColorB.Value, model.ColorC.Value, model.ColorD.Value });
        }

        [Fact]
        public void For_LiquishModel_GivesOnePresetWithTheScaleAndTheColorsOfTheOldNode()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(LiquishModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Liquish", preset.Name);
            var model = Assert.IsType<LiquishModel>(preset.Model);
            Assert.Equal(5f, model.Scale.Value.Value);
            Assert.Equal(new[] { "#FF000000", "#FFFFFFFF", "#FF800026" },
                new[] { model.ColorA.Value, model.ColorB.Value, model.ColorC.Value });
        }

        [Fact]
        public void For_NoiseModel_GivesTheNoiseAndTheGrainOfTheOldNodes()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(NoiseModel));
            NoiseModel Of(string name) => (NoiseModel)presets.Single(p => p.Name == name).Model;

            Assert.Equal(4f, Of("Noise").Scale.Value.Value);
            Assert.Equal(CMiX.Shaders.NoiseKind.Gradient, Of("Noise").Kind.Value);
            Assert.Equal("#00000000", Of("Noise").ColorA.Value);
            Assert.Equal(CMiX.Shaders.NoiseKind.White, Of("Grain_Source").Kind.Value);
            Assert.Equal("#FF000000", Of("Grain_Source").ColorA.Value);
            Assert.Equal("#FF00FF00", Of("Grain_Source").ColorB.Value);
        }

        [Fact]
        public void For_FbmModel_GivesThePlainSumAndTheRidgedSum()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(FbmModel));
            FbmModel Of(string name) => (FbmModel)presets.Single(p => p.Name == name).Model;

            Assert.Equal(0f, Of("Fbm").Ridged.Value.Value);
            Assert.Equal(4, Of("Fbm").Octaves.Value.Value);
            Assert.Equal(1f, Of("Ridged").Ridged.Value.Value);
        }

        [Fact]
        public void For_LavaModel_GivesOnePresetWithTheScaleAndTheOctavesOfTheShader()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(LavaModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Lava", preset.Name);
            var model = Assert.IsType<LavaModel>(preset.Model);
            Assert.Equal(4f, model.Scale.Value.Value);
            Assert.Equal(6, model.Octaves.Value.Value);
            Assert.Equal(0f, model.Phi.Value.Value);
        }

        [Fact]
        public void For_VoronoiModel_GivesTheOutputsOfTheOldNodesWithAVisibleBand()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(VoronoiModel));
            VoronoiModel Of(string name) => (VoronoiModel)presets.Single(p => p.Name == name).Model;

            Assert.Equal(CMiX.Shaders.VoronoiOutput.Border, Of("Voronoi_Border").Output.Value);
            Assert.Equal(50f, Of("Voronoi_Border").Contrast.Value.Value);
            Assert.Equal(23f, Of("Voronoi_Border").Bias.Value.Value);
            Assert.Equal("#FFFFFFFF", Of("Voronoi_Border").ColorA.Value);
            Assert.Equal("#00000000", Of("Voronoi_Border").ColorB.Value);
            Assert.Equal(CMiX.Shaders.VoronoiMetric.Chebyshev, Of("Voronoi_Chebyshev").Metric.Value);
            Assert.Equal(CMiX.Shaders.VoronoiOutput.Distance, Of("Voronoi_Dots").Output.Value);
            Assert.Equal(20f, Of("Voronoi_Dots").Contrast.Value.Value);
            Assert.Equal(6.5f, Of("Voronoi_Dots").Bias.Value.Value);
            Assert.Equal(CMiX.Shaders.VoronoiOutput.Inside, Of("Voronoi_Inside").Output.Value);
            Assert.Equal(4f, Of("Voronoi_Inside").Inside.Value.Value);
            Assert.Equal(1f, Of("Voronoi_Inside").InsideFade.Value.Value);
            Assert.Equal(1f, Of("Voronoi_Inside").Contrast.Value.Value);
        }

        [Fact]
        public void For_VoronoiseModel_GivesOnePresetWithTheSizeAndTheColorsOfTheOldNode()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(VoronoiseModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Voronoise", preset.Name);
            var model = Assert.IsType<VoronoiseModel>(preset.Model);
            Assert.Equal(24f, model.Scale.Value.Value);
            Assert.Equal(1f, model.Jitter.Value.Value);
            Assert.Equal(0.5f, model.Blur.Value.Value);
            Assert.Equal("#00000000", model.ColorA.Value);
        }

        [Fact]
        public void For_WhiteNoiseModel_GivesOnePresetNamedAfterTheOldNode()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(WhiteNoiseModel));

            var preset = Assert.Single(presets);
            Assert.Equal("MyNoise", preset.Name);
            var model = Assert.IsType<WhiteNoiseModel>(preset.Model);
            Assert.Equal(1f, model.Size.Value.Value);
            Assert.Equal(1f, model.Morph.Value.Value);
            Assert.Equal(1f, model.Contrast.Value.Value);
        }

        [Fact]
        public void For_PlasmaModel_GivesOnePresetWithTheTimeAndTheColorsOfTheOldNode()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(PlasmaModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Plasma", preset.Name);
            var model = Assert.IsType<PlasmaModel>(preset.Model);
            Assert.Equal(1f, model.Time.Value.Value);
            Assert.Equal(1f, model.Frequency.X.Value.Value);
            Assert.Equal(1f, model.Frequency.Y.Value.Value);
            Assert.Equal("#00000000", model.ColorA.Value);
        }

        [Fact]
        public void For_QuasiCrystalModel_GivesOnePresetWithTheWavesAndTheColorsOfTheOldNode()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(QuasiCrystalModel));

            var preset = Assert.Single(presets);
            Assert.Equal("QuasiCrystal", preset.Name);
            var model = Assert.IsType<QuasiCrystalModel>(preset.Model);
            Assert.Equal(56f, model.Scale.Value.Value);
            Assert.Equal(5, model.Waves.Value.Value);
            Assert.Equal("#FFFFFFFF", model.ColorA.Value);
            Assert.Equal("#FF000000", model.ColorB.Value);
        }

        [Fact]
        public void For_ElectricityModel_GivesOnePresetNamedAfterTheOldNode()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(ElectricityModel));

            var preset = Assert.Single(presets);
            Assert.Equal("AddonElectricity", preset.Name);
            var model = Assert.IsType<ElectricityModel>(preset.Model);
            Assert.Equal(128f, model.Scale.Value.Value);
            Assert.Equal(0.25f, model.Height.Value.Value);
            Assert.Equal(0.5f, model.GlowFalloff.Value.Value);
            Assert.Equal("#FF000000", model.ColorA.Value);
        }

        [Fact]
        public void For_MandelbrotModel_GivesOnePresetWithTheZoomOfTheOldNode()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(MandelbrotModel));

            var preset = Assert.Single(presets);
            Assert.Equal("AddonMandelbrot", preset.Name);
            var model = Assert.IsType<MandelbrotModel>(preset.Model);
            Assert.Equal(10f, model.Zoom.Value.Value);
            Assert.Equal(16, model.Iterations.Value.Value);
            Assert.Equal(0.35f, model.Control.X.Value.Value);
            Assert.Equal(1f, model.Morph.Value.Value);
        }

        [Fact]
        public void For_NeuronsModel_GivesOnePresetWithTheDefaultsOfTheShader()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(NeuronsModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Neurons", preset.Name);
            var model = Assert.IsType<NeuronsModel>(preset.Model);
            Assert.Equal(1f, model.Scale.X.Value.Value);
            Assert.Equal(1f, model.Length.Value.Value);
            Assert.Equal(64, model.Iterations.Value.Value);
        }

        [Fact]
        public void For_PillowModel_GivesOnePresetWithTheDefaultsOfTheOldNode()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(PillowModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Pillow", preset.Name);
            var model = Assert.IsType<PillowModel>(preset.Model);
            Assert.Equal(0f, model.Size.X.Value.Value);
            Assert.Equal(1f, model.Falloff.Y.Value.Value);
            Assert.Equal("#FFFFFFFF", model.ColorA.Value);
            Assert.Equal("#FF000000", model.ColorB.Value);
        }

        [Fact]
        public void For_SolidColorModel_GivesOnePresetNamedAfterTheOldNode()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(SolidColorModel));

            var preset = Assert.Single(presets);
            Assert.Equal("AddonColor", preset.Name);
            var model = Assert.IsType<SolidColorModel>(preset.Model);
            Assert.Equal("#FFFFFFFF", model.Color.Value);
        }

        [Fact]
        public void For_TexCoordModel_GivesOnePresetNamedAfterTheShader()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(TexCoordModel));

            var preset = Assert.Single(presets);
            Assert.Equal("TexCoord", preset.Name);
            Assert.IsType<TexCoordModel>(preset.Model);
        }

        [Fact]
        public void For_RectangleModel_GivesOnePresetWithTheValuesOfTheOldNodeOn16By9()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(RectangleModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Rectangle_Glow", preset.Name);
            var model = Assert.IsType<RectangleModel>(preset.Model);
            Assert.Equal(0.889f, model.Size.X.Value.Value);
            Assert.Equal(0.5f, model.Size.Y.Value.Value);
            Assert.Equal(4f, model.Sides.Value.Value);
            Assert.Equal(0.4f, model.Roundness.Value.Value);
            Assert.Equal(0.0625f, model.Softness.Value.Value);
            Assert.Equal(1f, model.Falloff.Value.Value);
            Assert.Equal("#FF000000", model.ColorA.Value);
            Assert.Equal("#FFFFFFFF", model.ColorB.Value);
        }
        [Fact]
        public void For_GradientModel_GivesTheOldNodesAsRampsInOrder()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(GradientModel));

            Assert.Equal(new[] { "Gradient", "AddonHalo", "AddonHalo_Gradient" }, presets.Select(preset => preset.Name));
            var gradient = Assert.IsType<GradientModel>(presets[0].Model);
            Assert.Equal(CMiX.Shaders.Orientation.Vertical, gradient.Orientation.Value);
            Assert.Equal(1f, gradient.Gamma.Value.Value);
            var halo = Assert.IsType<GradientModel>(presets[1].Model);
            Assert.Equal(CMiX.Shaders.GradientKind.Radial, halo.Kind.Value);
            Assert.Equal(0.5f, halo.Radius.Value.Value);
            Assert.Equal(2.2f, halo.Gamma.Value.Value);
            Assert.Equal(9, halo.Ramp.Value.Stops.Count);
            Assert.Equal("#FF808080", halo.Ramp.Value.Stops[4].Color);
            var haloGradient = Assert.IsType<GradientModel>(presets[2].Model);
            Assert.Equal("#00000000", haloGradient.Ramp.Value.Stops[^1].Color);
        }

        [Fact]
        public void For_GridPatternModel_GivesSquareAndHexOn1920By1080()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(GridPatternModel));

            Assert.Equal(new[] { "Square", "Hex" }, presets.Select(preset => preset.Name));
            var square = Assert.IsType<GridPatternModel>(presets[0].Model);
            Assert.Equal(1080f / 3.5f, square.Size.Value.Value);
            Assert.Equal(CMiX.Shaders.GridShape.Lines, square.Shape.Value);
            var hex = Assert.IsType<GridPatternModel>(presets[1].Model);
            Assert.Equal(0.5f, hex.Stagger.Value.Value);
            Assert.Equal(0.866f, hex.RowHeight.Value.Value);
            Assert.Equal(2f, hex.Line.Value.Value);
        }
    }
}
