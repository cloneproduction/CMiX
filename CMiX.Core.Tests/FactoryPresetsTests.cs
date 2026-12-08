// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using CMiX.Core.Persistence;
using CMiX.Core.Prefabs;
using CMiX.Core.Presets;
using CMiX.Core.Texturing.Filters;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests
{
    public class FactoryPresetsTests
    {
        [Fact]
        public void For_MosaicModel_Gives18Presets()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>();

            Assert.Equal(18, presets.For(typeof(MosaicModel)).Count);
        }

        [Fact]
        public void For_ATypeWithNoPreset_GivesAnEmptyList()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>();

            Assert.Empty(presets.For(typeof(TransformTextureModel)));
        }

        public static TheoryData<Type> ModelTypesWithPresets()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>();
            return new TheoryData<Type>(presets.ModelTypes);
        }

        [Fact]
        public void ModelTypes_Always_HoldsMosaicLensAndPolarToCartesian()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>();

            Assert.Contains(typeof(MosaicModel), presets.ModelTypes);
            Assert.Contains(typeof(LensModel), presets.ModelTypes);
            Assert.Contains(typeof(PolarToCartesianModel), presets.ModelTypes);
        }

        [Theory]
        [MemberData(nameof(ModelTypesWithPresets))]
        public void For_EveryType_TheFirstPresetIsTheDefaultModel(Type modelType)
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>();
            var defaultModel = (IControlModel)Activator.CreateInstance(modelType)!;

            Assert.Equal(PresetFingerprint.Of(defaultModel), PresetFingerprint.Of(presets.For(modelType)[0].Model));
        }

        [Fact]
        public void All_EveryPreset_HasItsNameAsPresetName()
        {
            foreach (var preset in MosaicPresets.All())
                Assert.Equal(preset.Name, ((MosaicModel)preset.Model).PresetName);
        }

        [Fact]
        public void All_EveryPreset_RoundTripsThroughJson()
        {
            foreach (var preset in MosaicPresets.All())
            {
                var json = JsonSerializer.Serialize(preset.Model, typeof(IControlModel), ProjectSerializer.Options);
                var read = JsonSerializer.Deserialize<IControlModel>(json, ProjectSerializer.Options);
                var again = JsonSerializer.Serialize(read, typeof(IControlModel), ProjectSerializer.Options);

                Assert.Equal(json, again);
            }
        }

        [Fact]
        public void All_EveryPreset_LoadsIntoAControl()
        {
            var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();

            foreach (var preset in MosaicPresets.All())
            {
                var control = Assert.IsType<Mosaic>(factory.Create(preset.Model));

                Assert.Equal(preset.Name, ((MosaicModel)control.ToModel()).PresetName);
            }
        }

        [Fact]
        public void All_TheMosaicRowsOfTheOldNodes_HoldTheCellSizesOfTheOldNodes()
        {
            var presets = MosaicPresets.All();
            MosaicModel Of(string name) => (MosaicModel)presets.Single(p => p.Name == name).Model;

            Assert.Equal(32f, Of("Dots").CellWidth.Value.Value);
            Assert.Equal(8f, Of("Luma Dots").CellWidth.Value.Value);
            Assert.Equal("#FFFFFFFF", Of("Luma Dots").Background.Value);
            Assert.Equal(10f, Of("Cross Stitch").CellWidth.Value.Value);
            Assert.Equal(8f, Of("Crochet").CellWidth.Value.Value);
            Assert.Equal(2f, Of("Crochet").Edge.Value.Value);
            Assert.Equal(4f, Of("Hatch Line").CellWidth.Value.Value);
            Assert.Equal(0.36f, Of("Hatch Line").GridAngle.Value.Value);
            Assert.Equal(1.25f, Of("Hatch Line").ShapeSize.Value.Value);
            Assert.Equal(12f, Of("Hatch Dot").CellWidth.Value.Value);
            Assert.Equal(0.08f, Of("Hatch Square").ShapeAngle.Value.Value);
            Assert.Equal(12f, Of("Hatch Cross").CellWidth.Value.Value);
        }

        [Fact]
        public void For_WaveModel_GivesSixPresetsWithDistinctNames()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(WaveModel));

            Assert.Equal(6, presets.Count);
            Assert.Equal(6, presets.Select(p => p.Name).Distinct().Count());
            foreach (var preset in presets)
                Assert.Equal(preset.Name, Assert.IsType<WaveModel>(preset.Model).PresetName);
        }

        [Fact]
        public void All_DistortSin_HasOneOctaveAndACrossWave()
        {
            var model = (WaveModel)WavePresets.All().Single(p => p.Name == "Distort Sin").Model;

            Assert.Equal(1, model.Octaves.Value);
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
        public void For_LensModel_GivesThreePresetsWithDistinctNames()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(LensModel));

            Assert.Equal(3, presets.Count);
            Assert.Equal(3, presets.Select(p => p.Name).Distinct().Count());
            foreach (var preset in presets)
                Assert.Equal(preset.Name, Assert.IsType<LensModel>(preset.Model).PresetName);
        }

        [Fact]
        public void For_PolarToCartesianModel_GivesOnePreset()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(PolarToCartesianModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Polar To Cartesian", preset.Name);
            var model = Assert.IsType<PolarToCartesianModel>(preset.Model);
            Assert.Equal(preset.Name, model.PresetName);
            Assert.Equal(1f, model.Amount.Value.Value);
        }

        [Fact]
        public void For_CartesianToPolarModel_GivesOnePreset()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(CartesianToPolarModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Cartesian To Polar", preset.Name);
            var model = Assert.IsType<CartesianToPolarModel>(preset.Model);
            Assert.Equal(preset.Name, model.PresetName);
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
        public void For_GradientMapModel_Gives13PresetsWithDistinctNames()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(GradientMapModel));

            Assert.Equal(13, presets.Count);
            Assert.Equal(13, presets.Select(p => p.Name).Distinct().Count());
            foreach (var preset in presets)
                Assert.Equal(preset.Name, Assert.IsType<GradientMapModel>(preset.Model).PresetName);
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
        public void For_ColorGradingModel_GivesSevenPresetsWithDistinctNames()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(ColorGradingModel));

            Assert.Equal(7, presets.Count);
            Assert.Equal(7, presets.Select(p => p.Name).Distinct().Count());
            foreach (var preset in presets)
                Assert.Equal(preset.Name, Assert.IsType<ColorGradingModel>(preset.Model).PresetName);
        }

        [Fact]
        public void All_HscbLevelsAndVibrance_HoldTheValuesOfTheOldNodes()
        {
            var presets = ColorGradingPresets.All();
            var hscb = (ColorGradingModel)presets.Single(p => p.Name == "HSCB").Model;
            var levels = (ColorGradingModel)presets.Single(p => p.Name == "Levels").Model;
            var vibrance = (ColorGradingModel)presets.Single(p => p.Name == "Vibrance").Model;

            Assert.Equal(0f, hscb.Contrast.Value.Value);
            Assert.Equal(1f, hscb.Saturation.Value.Value);
            Assert.Equal(0f, levels.InLow.Value.Value);
            Assert.Equal(1f, levels.InHigh.Value.Value);
            Assert.Equal(0f, levels.Clip.Value.Value);
            Assert.Equal("#FFFFFFFF", vibrance.Vibrance.Value);
        }

        [Fact]
        public void For_DisplaceModel_GivesThirteenPresetsWithDistinctNames()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(DisplaceModel));

            Assert.Equal(13, presets.Count);
            Assert.Equal(13, presets.Select(p => p.Name).Distinct().Count());
            foreach (var preset in presets)
                Assert.Equal(preset.Name, Assert.IsType<DisplaceModel>(preset.Model).PresetName);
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
            Assert.True(hue.Blend.IsEnabled.Value);
            Assert.Equal(CMiX.Shaders.BlendMode.Hue, hue.Blend.BlendMode.Value);
        }

        [Fact]
        public void For_KaleidoscopeModel_GivesFivePresetsWithDistinctNames()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(KaleidoscopeModel));

            Assert.Equal(5, presets.Count);
            Assert.Equal(5, presets.Select(p => p.Name).Distinct().Count());
            foreach (var preset in presets)
                Assert.Equal(preset.Name, Assert.IsType<KaleidoscopeModel>(preset.Model).PresetName);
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
        public void For_EdgeModel_GivesFivePresetsWithDistinctNames()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(EdgeModel));

            Assert.Equal(5, presets.Count);
            Assert.Equal(5, presets.Select(p => p.Name).Distinct().Count());
            foreach (var preset in presets)
                Assert.Equal(preset.Name, Assert.IsType<EdgeModel>(preset.Model).PresetName);
        }

        [Fact]
        public void All_Charcoal_HasMethodCharcoalAndThresholdPointTwo()
        {
            var charcoal = (EdgeModel)EdgePresets.All().Single(p => p.Name == "Charcoal").Model;

            Assert.Equal(CMiX.Shaders.EdgeMethod.Charcoal, charcoal.Method.Value);
            Assert.Equal(0.2f, charcoal.Threshold.Value.Value);
        }

        [Fact]
        public void For_ThresholdModel_GivesEightPresetsWithDistinctNames()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(ThresholdModel));

            Assert.Equal(8, presets.Count);
            Assert.Equal(8, presets.Select(p => p.Name).Distinct().Count());
            foreach (var preset in presets)
                Assert.Equal(preset.Name, Assert.IsType<ThresholdModel>(preset.Model).PresetName);
        }

        [Fact]
        public void All_Shadows_MultipliesAnEnabledBlend()
        {
            var shadows = (ThresholdModel)ThresholdPresets.All().Single(p => p.Name == "Shadows").Model;

            Assert.True(shadows.Blend.IsEnabled.Value);
            Assert.Equal(CMiX.Shaders.BlendMode.Multiply, shadows.Blend.BlendMode.Value);
        }

        [Fact]
        public void For_BlurModel_GivesSevenPresetsWithDistinctNames()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(BlurModel));

            Assert.Equal(7, presets.Count);
            Assert.Equal(7, presets.Select(p => p.Name).Distinct().Count());
            foreach (var preset in presets)
                Assert.Equal(preset.Name, Assert.IsType<BlurModel>(preset.Model).PresetName);
        }

        [Fact]
        public void All_AddonBlur_UsesAmount()
        {
            var addon = (BlurModel)BlurPresets.All().Single(p => p.Name == "Addon Blur").Model;

            Assert.Equal(0.25f, addon.Amount.Value.Value);
            Assert.Equal(48, addon.Samples.Value);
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
            Assert.Equal(9, dilate.Samples.Value);
        }

        [Fact]
        public void All_Erode_TakesTheMinPixel()
        {
            var erode = (BlurModel)BlurPresets.All().Single(p => p.Name == "Erode").Model;

            Assert.Equal(-1f, erode.Reduce.Value.Value);
            Assert.Equal(CMiX.Shaders.ReduceBy.Pixel, erode.ReduceBy.Value);
        }

        [Fact]
        public void For_KuwaharaModel_GivesThreePresetsWithDistinctNames()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(KuwaharaModel));

            Assert.Equal(3, presets.Count);
            Assert.Equal(3, presets.Select(p => p.Name).Distinct().Count());
            foreach (var preset in presets)
                Assert.Equal(preset.Name, Assert.IsType<KuwaharaModel>(preset.Model).PresetName);
        }

        [Fact]
        public void All_PolynomialWeighting_UsesThePolynomialWeight()
        {
            var polynomial = (KuwaharaModel)KuwaharaPresets.All().Single(p => p.Name == "Polynomial Weighting").Model;

            Assert.Equal(CMiX.Shaders.KuwaharaWeight.Polynomial, polynomial.Weight.Value);
            Assert.Equal(32, polynomial.Samples.Value);
        }

        [Fact]
        public void For_SetAlphaModel_GivesThreePresetsWithDistinctNames()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(SetAlphaModel));

            Assert.Equal(3, presets.Count);
            Assert.Equal(3, presets.Select(p => p.Name).Distinct().Count());
            foreach (var preset in presets)
                Assert.Equal(preset.Name, Assert.IsType<SetAlphaModel>(preset.Model).PresetName);
        }

        [Fact]
        public void For_ShiftRGBModel_GivesOnePreset()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(ShiftRGBModel));

            var preset = Assert.Single(presets);
            Assert.Equal("ShiftRGB", preset.Name);
            var model = Assert.IsType<ShiftRGBModel>(preset.Model);
            Assert.Equal(preset.Name, model.PresetName);
            Assert.Equal(0.018f, model.Shift.Value.Value);
        }

        [Fact]
        public void For_LEDPanelModel_GivesOnePreset()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(LEDPanelModel));

            var preset = Assert.Single(presets);
            Assert.Equal("LEDPanel", preset.Name);
            var model = Assert.IsType<LEDPanelModel>(preset.Model);
            Assert.Equal(preset.Name, model.PresetName);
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
            Assert.Equal(preset.Name, model.PresetName);
            Assert.Equal(1.0f, model.Opacity.Value.Value);
            Assert.Equal(0.85f, model.Angle.Value.Value);
            Assert.Equal(32, model.Samples.Value);
        }

        [Fact]
        public void For_DitherModel_GivesFivePresetsWithDistinctNames()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(DitherModel));

            Assert.Equal(5, presets.Count);
            Assert.Equal(5, presets.Select(p => p.Name).Distinct().Count());
            Assert.Equal("Dither", presets[0].Name);
            foreach (var preset in presets)
                Assert.Equal(preset.Name, Assert.IsType<DitherModel>(preset.Model).PresetName);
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
        public void For_AsciiModel_GivesThreePresetsWithDistinctNames()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(AsciiModel));

            Assert.Equal(3, presets.Count);
            Assert.Equal(3, presets.Select(p => p.Name).Distinct().Count());
            Assert.Equal("ASCII", presets[0].Name);
            foreach (var preset in presets)
                Assert.Equal(preset.Name, Assert.IsType<AsciiModel>(preset.Model).PresetName);
        }

        [Fact]
        public void All_HalftoneTextured_HasOneGlyphAndSize54()
        {
            var halftone = (AsciiModel)AsciiPresets.All().Single(p => p.Name == "Halftone_Textured").Model;

            Assert.Equal(1, halftone.GlyphCount.Value);
            Assert.Equal(54f, halftone.Size.Value.Value);
            Assert.Equal(1f, halftone.Response.Value.Value);
        }

        [Fact]
        public void For_KeyingModel_GivesThreePresetsWithDistinctNames()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(KeyingModel));

            Assert.Equal(3, presets.Count);
            Assert.Equal(3, presets.Select(p => p.Name).Distinct().Count());
            Assert.Equal("Keying_Chroma", presets[0].Name);
            foreach (var preset in presets)
                Assert.Equal(preset.Name, Assert.IsType<KeyingModel>(preset.Model).PresetName);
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
        public void For_ConvertColorModel_GivesFourPresetsWithDistinctNames()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(ConvertColorModel));

            Assert.Equal(4, presets.Count);
            Assert.Equal(4, presets.Select(p => p.Name).Distinct().Count());
            Assert.Equal("HSVtoRGB", presets[0].Name);
            foreach (var preset in presets)
                Assert.Equal(preset.Name, Assert.IsType<ConvertColorModel>(preset.Model).PresetName);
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
            Assert.Equal(preset.Name, model.PresetName);
            Assert.Equal(CMiX.Shaders.ConvertColorSpaceMode.Decode, model.Mode.Value);
            Assert.Equal(CMiX.Shaders.TransferCurve.Gamma, model.Curve.Value);
            Assert.Equal(2.2f, model.Gamma.Value.Value);
        }

        [Fact]
        public void For_ToneMappingModel_GivesFourPresetsWithDistinctNames()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(ToneMappingModel));

            Assert.Equal(4, presets.Count);
            Assert.Equal(4, presets.Select(p => p.Name).Distinct().Count());
            Assert.Equal("Reinhard", presets[0].Name);
            foreach (var preset in presets)
                Assert.Equal(preset.Name, Assert.IsType<ToneMappingModel>(preset.Model).PresetName);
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
        public void For_ToneMappingChannelModel_GivesTwoPresetsWithDistinctNames()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(ToneMappingChannelModel));

            Assert.Equal(2, presets.Count);
            Assert.Equal(2, presets.Select(p => p.Name).Distinct().Count());
            Assert.Equal("Linear", presets[0].Name);
            foreach (var preset in presets)
                Assert.Equal(preset.Name, Assert.IsType<ToneMappingChannelModel>(preset.Model).PresetName);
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
            Assert.Equal(preset.Name, model.PresetName);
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
            Assert.Equal(preset.Name, model.PresetName);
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
            Assert.Equal(preset.Name, model.PresetName);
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
            Assert.Equal(preset.Name, model.PresetName);
            Assert.Equal(CMiX.Shaders.LomographKind.Shape1, model.Kind.Value);
            Assert.Equal(1f, model.Effect.Value.Value);
            Assert.Equal(0.6f, model.Color.Value.Value);
            Assert.Equal(0.5f, model.Contrast.Value.Value);
            Assert.Equal(0.5f, model.Level.Value.Value);
            Assert.Equal(0.1f, model.VignetteStart.Value.Value);
            Assert.Equal(0.25f, model.VignetteAmount.Value.Value);
            Assert.Equal(0.1f, model.VignetteDodge.Value.Value);
            Assert.Equal(4, model.Iterations.Value);
        }

        [Fact]
        public void For_ColorWaveShaperModel_GivesOnePresetWithTheValuesOfTheOldNode()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(ColorWaveShaperModel));

            var preset = Assert.Single(presets);
            Assert.Equal("ColorWaveShaper", preset.Name);
            var model = Assert.IsType<ColorWaveShaperModel>(preset.Model);
            Assert.Equal(preset.Name, model.PresetName);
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
            Assert.Equal(preset.Name, model.PresetName);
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
        public void For_ColorMatrixModel_GivesEighteenPresetsWithDistinctNames()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(ColorMatrixModel));

            Assert.Equal(18, presets.Count);
            Assert.Equal(18, presets.Select(p => p.Name).Distinct().Count());
            Assert.Equal("ColorMatrix", presets[0].Name);
            foreach (var preset in presets)
                Assert.Equal(preset.Name, Assert.IsType<ColorMatrixModel>(preset.Model).PresetName);
        }

        [Fact]
        public void For_MapColor2DModel_GivesOnePresetWithTheValuesOfTheOldNode()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(MapColor2DModel));

            var preset = Assert.Single(presets);
            Assert.Equal("MapColor 2D", preset.Name);
            var model = Assert.IsType<MapColor2DModel>(preset.Model);
            Assert.Equal(preset.Name, model.PresetName);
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
            Assert.Equal(preset.Name, model.PresetName);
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
            Assert.Equal(preset.Name, model.PresetName);
            Assert.Equal(CMiX.Shaders.ColorSpace.RGB, model.Space.Value);
            foreach (var transform in new[] { model.Transform0, model.Transform1, model.Transform2, model.Transform3 })
            {
                Assert.Equal(0f, transform.Translate.X.Value);
                Assert.Equal(0f, transform.Translate.Y.Value);
                Assert.Equal(1f, transform.Scale.X.Value);
                Assert.Equal(1f, transform.Scale.Y.Value);
                Assert.Equal(0f, transform.Rotate.Value);
                Assert.Equal(1f, transform.UniformScale.Value);
            }
        }

        [Fact]
        public void For_GrainModel_GivesOnePresetWithAFineGreyGrain()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(GrainModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Grain", preset.Name);
            var model = Assert.IsType<GrainModel>(preset.Model);
            Assert.Equal(preset.Name, model.PresetName);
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
            Assert.Equal(preset.Name, model.PresetName);
            Assert.Equal(32f, model.Size.Value.Value);
        }

        [Fact]
        public void For_BackgroundSubtractionModel_GivesOnePresetWithTheValuesOfTheOldNode()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(BackgroundSubtractionModel));

            var preset = Assert.Single(presets);
            Assert.Equal("BackgroundSubtraction", preset.Name);
            var model = Assert.IsType<BackgroundSubtractionModel>(preset.Model);
            Assert.Equal(preset.Name, model.PresetName);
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
            Assert.Equal(preset.Name, model.PresetName);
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
            Assert.Equal(preset.Name, model.PresetName);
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
            Assert.Equal(preset.Name, model.PresetName);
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
            Assert.Equal(preset.Name, model.PresetName);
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
            Assert.Equal(preset.Name, model.PresetName);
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
            Assert.Equal(preset.Name, model.PresetName);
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
            Assert.Equal(preset.Name, model.PresetName);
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
            Assert.Equal(preset.Name, model.PresetName);
            Assert.Equal(21.6f, model.Size.Value.Value);
            Assert.Equal(3f, model.PixelSharpness.Value.Value);
            Assert.Equal(8f, model.LineSharpness.Value.Value);
            Assert.Equal(0.5f, model.MaskDark.Value.Value);
            Assert.Equal(1.5f, model.MaskLight.Value.Value);
            Assert.Equal(0.1f, model.Warp.X.Value.Value);
            Assert.Equal(0.1f, model.Warp.Y.Value.Value);
        }

        [Fact]
        public void For_SpreadModel_GivesThreePresetsWithDistinctNames()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(SpreadModel));

            Assert.Equal(3, presets.Count);
            Assert.Equal(3, presets.Select(p => p.Name).Distinct().Count());
            Assert.Equal("CircleSpread", presets[0].Name);
            foreach (var preset in presets)
                Assert.Equal(preset.Name, Assert.IsType<SpreadModel>(preset.Model).PresetName);
        }

        [Fact]
        public void All_RandomSpread_PutsTheCopiesAtRandomPlaces()
        {
            var randomSpread = (SpreadModel)SpreadPresets.All().Single(p => p.Name == "RandomSpread").Model;

            Assert.Equal(1f, randomSpread.Jitter.Value.Value);
            Assert.Equal(0f, randomSpread.Curve.Value.Value);
            Assert.Equal(1, randomSpread.Count.Value);
            Assert.Equal(CMiX.Shaders.BlendMode.Normal, randomSpread.TapBlend.Value);
        }

        [Fact]
        public void For_BlurGlowModel_GivesOnePresetWithTheMipOfTheOldNodeOnA1080Composition()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(BlurGlowModel));

            var preset = Assert.Single(presets);
            Assert.Equal("BlurGlow", preset.Name);
            var model = Assert.IsType<BlurGlowModel>(preset.Model);
            Assert.Equal(preset.Name, model.PresetName);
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
            Assert.Equal(preset.Name, model.PresetName);
            Assert.Equal(1f, model.Amount.Value.Value);
            Assert.Equal(32, model.Samples.Value);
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
            Assert.Equal(preset.Name, model.PresetName);
            Assert.Equal(0.15f, model.Distort.Value.Value);
            Assert.Equal(12, model.Samples.Value);
        }

        [Fact]
        public void For_MotionModel_GivesFivePresetsWithTheTapsOfTheOldNodesOnA1080Composition()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(MotionModel));

            Assert.Equal(5, presets.Count);
            Assert.Equal(5, presets.Select(p => p.Name).Distinct().Count());
            foreach (var preset in presets)
                Assert.Equal(preset.Name, Assert.IsType<MotionModel>(preset.Model).PresetName);

            var directional = Assert.IsType<MotionModel>(presets[0].Model);
            Assert.Equal("BlurDirectional", presets[0].Name);
            Assert.Equal(new MotionModel().Length.Value.Value, directional.Length.Value.Value);
            Assert.Equal(0.21875f, directional.Spread.Value.Value);

            var radial = Assert.IsType<MotionModel>(presets[1].Model);
            Assert.Equal(0f, radial.Length.Value.Value);
            Assert.Equal(-0.69f, radial.Zoom.Value.Value);
            Assert.Equal(0.71875f, radial.Spread.Value.Value);

            var glow = Assert.IsType<MotionModel>(presets[4].Model);
            Assert.Equal(32, glow.Samples.Value);
            Assert.Equal(0.35f, glow.Zoom.Value.Value);
            Assert.True(glow.Blend.IsEnabled.Value);
            Assert.Equal(CMiX.Shaders.BlendMode.Add, glow.Blend.BlendMode.Value);
        }

        [Fact]
        public void For_KuwaharaSquareModel_GivesOnePresetWithTheKernelSizeOfTheOldNode()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(KuwaharaSquareModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Kuwahara", preset.Name);
            var model = Assert.IsType<KuwaharaSquareModel>(preset.Model);
            Assert.Equal(preset.Name, model.PresetName);
            Assert.Equal(8f, model.Radius.Value.Value);
            Assert.Equal(9, model.Samples.Value);
            Assert.Equal(0f, model.Mip.Value.Value);
        }

        [Fact]
        public void For_RemoveGrainModel_GivesOnePresetWithTheWidthOfTheOldNodeOnA1080Composition()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(RemoveGrainModel));

            var preset = Assert.Single(presets);
            Assert.Equal("RemoveGrain", preset.Name);
            var model = Assert.IsType<RemoveGrainModel>(preset.Model);
            Assert.Equal(preset.Name, model.PresetName);
            Assert.Equal(2.636f, model.Mip.Value.Value);
            Assert.Equal(1f, model.EdgeMip.Value.Value);
            Assert.Equal(1f, model.Falloff.Value.Value);
            Assert.Equal(0.25f, model.SharpEdges.Value.Value);
            Assert.Equal(0f, model.Balance.Value.Value);
        }

        [Fact]
        public void For_ConvolutionModel_GivesFourPresetsWithTheKernelsOfTheOldNodes()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(ConvolutionModel));

            Assert.Equal(4, presets.Count);
            Assert.Equal(4, presets.Select(p => p.Name).Distinct().Count());
            foreach (var preset in presets)
                Assert.Equal(preset.Name, Assert.IsType<ConvolutionModel>(preset.Model).PresetName);

            var convolution = Assert.IsType<ConvolutionModel>(presets[0].Model);
            Assert.Equal("Convolution", presets[0].Name);
            Assert.Equal(-3f, convolution.Row1.Y.Value.Value);
            Assert.Equal(1f, convolution.Normalize.Value.Value);

            var highPass = Assert.IsType<ConvolutionModel>(presets[1].Model);
            Assert.Equal("HighPass", presets[1].Name);
            Assert.Equal(4f, highPass.Row1.Y.Value.Value);
            Assert.Equal(-0.5f, highPass.Row0.X.Value.Value);
            Assert.Equal(0.5f, highPass.Bias.Value.Value);
            Assert.True(highPass.Blend.IsEnabled.Value);
            Assert.Equal(CMiX.Shaders.BlendMode.Overlay, highPass.Blend.BlendMode.Value);

            var emboss = Assert.IsType<ConvolutionModel>(presets[3].Model);
            Assert.Equal(-2f, emboss.Row0.X.Value.Value);
            Assert.Equal(2f, emboss.Row2.Z.Value.Value);
            Assert.Equal(0.5f, emboss.Bias.Value.Value);
        }

        [Fact]
        public void For_SharpenModel_GivesTwoPresetsWithTheAmountsOfTheOldNodes()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(SharpenModel));

            Assert.Equal(2, presets.Count);
            foreach (var preset in presets)
                Assert.Equal(preset.Name, Assert.IsType<SharpenModel>(preset.Model).PresetName);

            var unsharpMask = Assert.IsType<SharpenModel>(presets[0].Model);
            Assert.Equal("UnsharpMask", presets[0].Name);
            Assert.Equal(CMiX.Shaders.SharpenCombine.Add, unsharpMask.Combine.Value);
            Assert.Equal(7, unsharpMask.Levels.Value);
            Assert.Equal(0.5f, unsharpMask.Shape.Value.Value);
            Assert.Equal(0.5f, unsharpMask.Amount.Value.Value);

            var sharpen = Assert.IsType<SharpenModel>(presets[1].Model);
            Assert.Equal("Sharpen", presets[1].Name);
            Assert.Equal(CMiX.Shaders.SharpenCombine.Multiply, sharpen.Combine.Value);
            Assert.Equal(1, sharpen.Levels.Value);
            Assert.Equal(0f, sharpen.Shape.Value.Value);
            Assert.Equal(6f, sharpen.Amount.Value.Value);
        }

        [Fact]
        public void For_NormalMapModel_GivesTwoPresetsWithTheDepthOfTheOldNodes()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(NormalMapModel));

            Assert.Equal(2, presets.Count);
            foreach (var preset in presets)
                Assert.Equal(preset.Name, Assert.IsType<NormalMapModel>(preset.Model).PresetName);

            var normalMap = Assert.IsType<NormalMapModel>(presets[0].Model);
            Assert.Equal("NormalMap", presets[0].Name);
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
            Assert.Equal(7, normalGlow.Levels.Value);
            Assert.Equal(0f, normalGlow.FlipY.Value.Value);
        }

        [Fact]
        public void For_EmbossModel_GivesOnePresetWithTheLightOfTheOldNodeOnA1080Composition()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(EmbossModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Emboss", preset.Name);
            var model = Assert.IsType<EmbossModel>(preset.Model);
            Assert.Equal("Emboss", model.PresetName);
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
            Assert.Equal("Metallica", model.PresetName);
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
            Assert.Equal("Frost", model.PresetName);
            Assert.Equal(10f, model.Radius.X.Value.Value);
            Assert.Equal(10f, model.Radius.Y.Value.Value);
            Assert.Equal(0, model.Seed.Value);
            Assert.Equal(3f, model.Frequency.Value.Value);
        }

        [Fact]
        public void For_CartoonModel_GivesOnePresetWithTheEdgeAndTheShadeOfTheOldNode()
        {
            var presets = TestServiceProviderFactory.Create().GetRequiredService<FactoryPresets>().For(typeof(CartoonModel));

            var preset = Assert.Single(presets);
            Assert.Equal("Cartoon", preset.Name);
            var model = Assert.IsType<CartoonModel>(preset.Model);
            Assert.Equal("Cartoon", model.PresetName);
            Assert.Equal(1f, model.Amount.Value.Value);
            Assert.Equal(1f, model.Radius.Value.Value);
            Assert.Equal(16, model.Samples.Value);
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
            Assert.Equal(preset.Name, model.PresetName);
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
            Assert.Equal(1f, colorMatrix.Row0.X.Value.Value);
            Assert.Equal(0f, colorMatrix.Row0.Y.Value.Value);
            Assert.Equal(1f, colorMatrix.Row3.W.Value.Value);
            Assert.Equal(0f, colorMatrix.Offset.X.Value.Value);
            Assert.Equal(1f, colorMatrix.Clip.Value.Value);
        }

        [Fact]
        public void All_InvertBlack_InvertsTheFourthComponentInCMYK()
        {
            var invertBlack = (ColorMatrixModel)ColorMatrixPresets.All().Single(p => p.Name == "Invert Black").Model;

            Assert.Equal(CMiX.Shaders.ColorSpace.CMYK, invertBlack.Space.Value);
            Assert.Equal(-1f, invertBlack.Row3.W.Value.Value);
            Assert.Equal(1f, invertBlack.Offset.W.Value.Value);
            Assert.Equal(1f, invertBlack.Row0.X.Value.Value);
            Assert.Equal(0f, invertBlack.Clip.Value.Value);
        }

        [Fact]
        public void All_InvertHue_AddsHalfACycleInHSV()
        {
            var invertHue = (ColorMatrixModel)ColorMatrixPresets.All().Single(p => p.Name == "Invert Hue").Model;

            Assert.Equal(CMiX.Shaders.ColorSpace.HSV, invertHue.Space.Value);
            Assert.Equal(0.5f, invertHue.Offset.X.Value.Value);
            Assert.Equal(1f, invertHue.Row0.X.Value.Value);
        }

        [Fact]
        public void All_UnPremultiply_DividesTheColorByTheSquareRootOfTheAlpha()
        {
            var unPremultiply = (SetAlphaModel)SetAlphaPresets.All().Single(p => p.Name == "UnPremultiply").Model;

            Assert.Equal(CMiX.Shaders.Read.Alpha, unPremultiply.Read.Value);
            Assert.Equal(-0.5f, unPremultiply.Premultiply.Value.Value);
        }
    }
}
