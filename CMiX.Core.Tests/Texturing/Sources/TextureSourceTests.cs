// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using System.Text.Json.Nodes;
using CMiX.Core.Assets;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Persistence;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Core.Undo;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests.Texturing.Sources
{
    // Every texture source has a modulator host and keeps its modulators. The values that each source modulates, and the players.
    public class TextureSourceTests
    {
        public static IEnumerable<object[]> SourceTypes => new[]
        {
            typeof(BubbleNoise), typeof(CheckerBoard), typeof(Gradient), typeof(GradientMesh),
            typeof(Image), typeof(Liquish), typeof(SequencePlayer), typeof(TouchBlob),
            typeof(TypeWriter), typeof(VideoIn), typeof(VideoPlayer), typeof(Noise),
            typeof(Fbm), typeof(Lava), typeof(Voronoi), typeof(Voronoise), typeof(WhiteNoise),
            typeof(Plasma),
            typeof(QuasiCrystal),
            typeof(Electricity),
            typeof(Mandelbrot),
            typeof(Neurons),
            typeof(Pillow),
            typeof(SolidColor),
            typeof(TexCoord),
            typeof(Rectangle),
            typeof(GridPattern),
        }.Select(type => new object[] { type });

        // Runs over every concrete texture source, so a new source cannot skip ITextureSource.
        public static IEnumerable<object[]> SourceTypeNames() =>
            typeof(ITextureSource).Assembly.GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract && typeof(ITextureSource).IsAssignableFrom(t))
                .Select(t => new object[] { t.Name });

        private static Type SourceType(string name) =>
            typeof(ITextureSource).Assembly.GetTypes().Single(t => t.Name == name && typeof(ITextureSource).IsAssignableFrom(t));

        private static ITextureSource Create(Type type) =>
            (ITextureSource)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(type);

        private static T Create<T>() where T : ITextureSource => (T)Create(typeof(T));

        private static IModulatable Modulatable(ITextureSource source) => (IModulatable)source;

        private static IControlModel ThroughJson(IControlModel model) =>
            JsonSerializer.Deserialize<IControlModel>(JsonSerializer.Serialize(model, ProjectSerializer.Options), ProjectSerializer.Options)!;

        [Theory]
        [MemberData(nameof(SourceTypes))]
        public void ModulatorManager_OfEverySource_IsTheManagerOfItsHost(Type type)
        {
            var source = Create(type);

            Assert.NotNull(Modulatable(source).ModulatorManager);
            Assert.Same(Modulatable(source).ModulatorManager, Modulatable(source).Modulators.Manager);
        }

        [Theory]
        [MemberData(nameof(SourceTypes))]
        public void FromModel_OfASourceWithAModulator_KeepsTheModulator(Type type)
        {
            var source = Create(type);
            Modulatable(source).ModulatorManager.AddItem(typeof(LFOModulator));

            var copy = Create(type);
            copy.FromModel(source.ToModel());

            Assert.Single(Modulatable(copy).ModulatorManager.ManagerData.Items.OfType<LFOModulator>());
        }

        [Theory]
        [MemberData(nameof(SourceTypes))]
        public void Deserialize_OfASerializedSource_KeepsEveryValue(Type type)
        {
            var source = Create(type);
            var before = ValueWalker.Collect(source);
            var n = 0;
            foreach (var value in before.Values)
                value.Change(n++);

            var loaded = Create(type);
            loaded.FromModel(ThroughJson(source.ToModel()));
            var after = ValueWalker.Collect(loaded);

            foreach (var (path, value) in before)
                Assert.True(Equals(value.Value, after[path].Value), $"{path} was {value.Value} before the save and {after[path].Value} after the load.");
        }

        [Theory]
        [MemberData(nameof(SourceTypeNames))]
        public void Type_OfATextureSource_IsAnITextureSource(string name) =>
            Assert.True(typeof(ITextureSource).IsAssignableFrom(SourceType(name)));

        private static TextureResolution TextureResolutionOf(ITextureSource source) =>
            (TextureResolution)source.GetType().GetProperty(nameof(TouchBlob.TextureResolution))!.GetValue(source)!;

        [Theory]
        [InlineData(typeof(BubbleNoise), 1024, 1024)]
        [InlineData(typeof(CheckerBoard), 1024, 1024)]
        [InlineData(typeof(Gradient), 1024, 1024)]
        [InlineData(typeof(GradientMesh), 1024, 1024)]
        [InlineData(typeof(Liquish), 1024, 1024)]
        [InlineData(typeof(Noise), 1024, 1024)]
        [InlineData(typeof(Fbm), 1024, 1024)]
        [InlineData(typeof(Lava), 1024, 1024)]
        [InlineData(typeof(Voronoi), 1024, 1024)]
        [InlineData(typeof(Voronoise), 1024, 1024)]
        [InlineData(typeof(WhiteNoise), 1024, 1024)]
        [InlineData(typeof(Plasma), 1024, 1024)]
        [InlineData(typeof(QuasiCrystal), 1024, 1024)]
        [InlineData(typeof(Electricity), 1024, 1024)]
        [InlineData(typeof(Mandelbrot), 1024, 1024)]
        [InlineData(typeof(Neurons), 1024, 1024)]
        [InlineData(typeof(Pillow), 1024, 1024)]
        [InlineData(typeof(SolidColor), 1024, 1024)]
        [InlineData(typeof(TexCoord), 1024, 1024)]
        [InlineData(typeof(Rectangle), 1024, 1024)]
        [InlineData(typeof(GridPattern), 1024, 1024)]
        [InlineData(typeof(TouchBlob), 1024, 1024)]
        [InlineData(typeof(TypeWriter), 1024, 1024)]
        public void TextureResolution_OfASourceThatDraws_ResetsToTheDefaultOfItsModel(Type type, int x, int y)
        {
            var resolution = TextureResolutionOf(Create(type));
            resolution.Resolution.X.Value = 7;
            resolution.Resolution.Y.Value = 9;

            resolution.Resolution.X.Reset();
            resolution.Resolution.Y.Reset();

            Assert.Equal(x, resolution.Resolution.X.Value);
            Assert.Equal(y, resolution.Resolution.Y.Value);
            Assert.False(resolution.UseCompositionResolution.Value);
        }

        [Theory]
        [InlineData(typeof(BubbleNoise))]
        [InlineData(typeof(CheckerBoard))]
        [InlineData(typeof(Gradient))]
        [InlineData(typeof(GradientMesh))]
        [InlineData(typeof(Liquish))]
        [InlineData(typeof(Noise))]
        [InlineData(typeof(Fbm))]
        [InlineData(typeof(Lava))]
        [InlineData(typeof(Voronoi))]
        [InlineData(typeof(Voronoise))]
        [InlineData(typeof(WhiteNoise))]
        [InlineData(typeof(Plasma))]
        [InlineData(typeof(QuasiCrystal))]
        [InlineData(typeof(Electricity))]
        [InlineData(typeof(Mandelbrot))]
        [InlineData(typeof(Neurons))]
        [InlineData(typeof(Pillow))]
        [InlineData(typeof(SolidColor))]
        [InlineData(typeof(TexCoord))]
        [InlineData(typeof(Rectangle))]
        [InlineData(typeof(GridPattern))]
        [InlineData(typeof(TouchBlob))]
        [InlineData(typeof(TypeWriter))]
        public void FromModel_OfASourceWithCompositionResolution_KeepsIt(Type type)
        {
            var source = Create(type);
            TextureResolutionOf(source).UseCompositionResolution.Value = true;
            TextureResolutionOf(source).Resolution.X.Value = 640;

            var loaded = Create(type);
            loaded.FromModel(ThroughJson(source.ToModel()));

            Assert.True(TextureResolutionOf(loaded).UseCompositionResolution.Value);
            Assert.Equal(640, TextureResolutionOf(loaded).Resolution.X.Value);
        }

        [Theory]
        [InlineData(typeof(Image))]
        [InlineData(typeof(VideoPlayer))]
        [InlineData(typeof(SequencePlayer))]
        public void Type_OfAMediaSource_HasNoResolution(Type type)
        {
            Assert.Null(type.GetProperty(nameof(TouchBlob.TextureResolution)));
            Assert.Null(type.GetProperty("Resolution"));
            Assert.Null(type.GetProperty("UseCompositionResolution"));
        }

        // A camera has no size of its own: the user sets the size that the engine asks it for.
        [Fact]
        public void Resolution_OfAVideoIn_IsSizeXAndSizeYAndStartsAt1920By1080()
        {
            var videoIn = Create<VideoIn>();

            Assert.Same(videoIn.SizeX, videoIn.Resolution.X);
            Assert.Same(videoIn.SizeY, videoIn.Resolution.Y);
            Assert.Equal(1920, videoIn.SizeX.Value);
            Assert.Equal(1080, videoIn.SizeY.Value);
        }

        [Theory]
        [InlineData(typeof(VideoPlayer), 3)]
        [InlineData(typeof(SequencePlayer), 4)]
        public void Bindables_OfAPlayer_HoldTheIntAndBoolValues(Type type, int count)
        {
            var player = Modulatable(Create(type));

            Assert.Equal(count, player.Modulators.Bindables.Count);
            Assert.Contains(player.Modulators.Bindables, b => b is ModulatableValue<int>);
            Assert.Contains(player.Modulators.Bindables, b => b is ModulatableValue<bool>);
        }

        [Fact]
        public void BooleansAndIntegers_OfASequencePlayer_AreItsValuesInOrder()
        {
            var player = Create<SequencePlayer>();

            Assert.Equal(new[] { player.Playing, player.Looping, player.DoSeek }, player.Modulators.Booleans);
            Assert.Same(player.SeekTarget, Assert.Single(player.Modulators.Integers));
        }

        [Fact]
        public void PinLists_OfAGradient_AreThePinsOfCMiXGradientInOrder()
        {
            var source = Create<Gradient>();

            Assert.Equal(new[]
            {
                source.Flip, source.Center.X, source.Center.Y, source.Radius, source.Angle,
                source.Gamma, source.Cycles, source.Phase,
            }, source.Bindables);
            Assert.Empty(source.BindableIntegers);
            Assert.Empty(source.Colors);
            Assert.Empty(source.Switches);
        }

        [Fact]
        public void PinLists_OfABubbleNoise_AreThePinsOfCMiXBubbleNoiseInOrder()
        {
            var source = Create<BubbleNoise>();

            Assert.Equal(new[]
            {
                source.Scale, source.Offset.X, source.Offset.Y, source.Time, source.Seed,
                source.Lacunarity, source.Gain, source.Contrast, source.Bias, source.Softness,
            }, source.Bindables);
            Assert.Equal(new[] { source.Octaves }, source.BindableIntegers);
            Assert.Equal(new[] { source.ColorA, source.ColorB }, source.Colors);
            Assert.Empty(source.Switches);
        }

        [Fact]
        public void PinLists_OfACheckerBoard_AreThePinsOfCMiXCheckerboardInOrder()
        {
            var source = Create<CheckerBoard>();

            Assert.Equal(new[] { source.Size, source.RowHeight, source.Softness }, source.Bindables);
            Assert.Empty(source.BindableIntegers);
            Assert.Equal(new[] { source.ColorA, source.ColorB }, source.Colors);
            Assert.Empty(source.Switches);
        }

        [Fact]
        public void PinLists_OfAGradientMesh_AreThePinsOfCMiXGradientMeshInOrder()
        {
            var source = Create<GradientMesh>();

            Assert.Equal(new[] { source.Time, source.TwistSpeed, source.Twist, source.Wave, source.Seed }, source.Bindables);
            Assert.Empty(source.BindableIntegers);
            Assert.Equal(new[] { source.ColorA, source.ColorB, source.ColorC, source.ColorD }, source.Colors);
            Assert.Empty(source.Switches);
        }

        [Theory]
        [InlineData(typeof(GradientMesh))]
        [InlineData(typeof(Liquish))]
        public void RemoveItem_OfTheModulatorOfTime_UnbindsTime(Type type)
        {
            var source = Modulatable(Create(type));
            source.ModulatorManager.AddItem(typeof(LFOModulator));
            var modulator = (LFOModulator)source.ModulatorManager.ManagerData.Items[0];
            var time = (ModulatableValue<float>)type.GetProperty("Time")!.GetValue(source)!;
            time.SetModulatorCommand.Execute(new ModulatorOutputSelection(modulator, modulator.Outputs[0]));
            Assert.Equal(modulator.ID, time.ModulatorID);

            source.ModulatorManager.RemoveItem(modulator);

            Assert.Null(time.ModulatorID);
        }

        [Fact]
        public void FromModel_OfALiquishWithABoundOffset_KeepsTheBinding()
        {
            var liquish = Create<Liquish>();
            liquish.ModulatorManager.AddItem(typeof(LFOModulator));
            var modulator = (LFOModulator)liquish.ModulatorManager.ManagerData.Items[0];
            liquish.Offset.X.SetModulatorCommand.Execute(new ModulatorOutputSelection(modulator, modulator.Outputs[0]));

            liquish.FromModel(liquish.ToModel());

            Assert.Equal(modulator.ID, liquish.Offset.X.ModulatorID);
        }

        [Fact]
        public void PinLists_OfALiquish_AreThePinsOfCMiXLiquishInOrder()
        {
            var source = Create<Liquish>();

            Assert.Equal(new[] { source.Scale, source.Offset.X, source.Offset.Y, source.Time, source.Seed, source.Shade }, source.Bindables);
            Assert.Empty(source.BindableIntegers);
            Assert.Equal(new[] { source.ColorA, source.ColorB, source.ColorC }, source.Colors);
            Assert.Empty(source.Switches);
        }

        [Fact]
        public void PinLists_OfANoise_AreThePinsOfCMiXNoiseInOrder()
        {
            var source = Create<Noise>();

            Assert.Equal(new[] { source.Scale, source.Offset.X, source.Offset.Y, source.Time, source.Seed, source.Contrast, source.Bias }, source.Bindables);
            Assert.Empty(source.BindableIntegers);
            Assert.Equal(new[] { source.ColorA, source.ColorB }, source.Colors);
            Assert.Empty(source.Switches);
        }

        [Fact]
        public void PinLists_OfAFbm_AreThePinsOfCMiXFbmInOrder()
        {
            var source = Create<Fbm>();

            Assert.Equal(new[]
            {
                source.Scale, source.Offset.X, source.Offset.Y, source.Time, source.Seed,
                source.Contrast, source.Bias, source.Lacunarity, source.Gain, source.Ridged,
            }, source.Bindables);
            Assert.Equal(new[] { source.Octaves }, source.BindableIntegers);
            Assert.Equal(new[] { source.ColorA, source.ColorB }, source.Colors);
            Assert.Empty(source.Switches);
        }

        [Fact]
        public void PinLists_OfALava_AreThePinsOfCMiXLavaInOrder()
        {
            var source = Create<Lava>();

            Assert.Equal(new[]
            {
                source.Scale, source.Offset.X, source.Offset.Y, source.Time, source.Seed, source.Phi, source.Contrast, source.Bias,
            }, source.Bindables);
            Assert.Equal(new[] { source.Octaves }, source.BindableIntegers);
            Assert.Equal(new[] { source.ColorA, source.ColorB }, source.Colors);
            Assert.Empty(source.Switches);
        }

        [Fact]
        public void PinLists_OfAVoronoi_AreThePinsOfCMiXVoronoiInOrder()
        {
            var source = Create<Voronoi>();

            Assert.Equal(new[]
            {
                source.Scale, source.Offset.X, source.Offset.Y, source.Time, source.Seed,
                source.Jitter, source.Inside, source.InsideFade, source.Contrast, source.Bias,
            }, source.Bindables);
            Assert.Empty(source.BindableIntegers);
            Assert.Equal(new[] { source.ColorA, source.ColorB }, source.Colors);
            Assert.Empty(source.Switches);
        }

        [Fact]
        public void PinLists_OfAVoronoise_AreThePinsOfCMiXVoronoiseInOrder()
        {
            var source = Create<Voronoise>();

            Assert.Equal(new[]
            {
                source.Scale, source.Offset.X, source.Offset.Y, source.Time, source.Seed, source.Jitter, source.Blur, source.Contrast, source.Bias,
            }, source.Bindables);
            Assert.Empty(source.BindableIntegers);
            Assert.Equal(new[] { source.ColorA, source.ColorB }, source.Colors);
            Assert.Empty(source.Switches);
        }

        [Fact]
        public void PinLists_OfAWhiteNoise_AreThePinsOfCMiXWhiteNoiseInOrder()
        {
            var source = Create<WhiteNoise>();

            Assert.Equal(new[] { source.Size, source.Time, source.Seed, source.Morph, source.Contrast, source.Bias }, source.Bindables);
            Assert.Empty(source.BindableIntegers);
            Assert.Equal(new[] { source.ColorA, source.ColorB }, source.Colors);
            Assert.Empty(source.Switches);
        }

        [Fact]
        public void PinLists_OfAPlasma_AreThePinsOfCMiXPlasmaInOrder()
        {
            var source = Create<Plasma>();

            Assert.Equal(new[]
            {
                source.Scale, source.Offset.X, source.Offset.Y, source.Time, source.Frequency.X, source.Frequency.Y,
                source.Contrast, source.Bias,
            }, source.Bindables);
            Assert.Empty(source.BindableIntegers);
            Assert.Equal(new[] { source.ColorA, source.ColorB }, source.Colors);
            Assert.Empty(source.Switches);
        }

        [Fact]
        public void PinLists_OfAQuasiCrystal_AreThePinsOfCMiXQuasiCrystalInOrder()
        {
            var source = Create<QuasiCrystal>();

            Assert.Equal(new[] { source.Scale, source.Offset.X, source.Offset.Y, source.Time, source.Contrast, source.Bias }, source.Bindables);
            Assert.Equal(new[] { source.Waves }, source.BindableIntegers);
            Assert.Equal(new[] { source.ColorA, source.ColorB }, source.Colors);
            Assert.Empty(source.Switches);
        }

        [Fact]
        public void PinLists_OfAnElectricity_AreThePinsOfCMiXElectricityInOrder()
        {
            var source = Create<Electricity>();

            Assert.Equal(new[]
            {
                source.Scale, source.Time, source.Seed, source.Height, source.VertexNoise, source.GlowStrength,
                source.GlowFalloff, source.AmbientGlow, source.AmbientGlowHeightScale,
            }, source.Bindables);
            Assert.Empty(source.BindableIntegers);
            Assert.Equal(new[] { source.ColorA, source.ColorB }, source.Colors);
            Assert.Empty(source.Switches);
        }

        [Fact]
        public void PinLists_OfAMandelbrot_AreThePinsOfCMiXMandelbrotInOrder()
        {
            var source = Create<Mandelbrot>();

            Assert.Equal(new[]
            {
                source.Center.X, source.Center.Y, source.Zoom, source.Control.X, source.Control.Y, source.Morph,
                source.Contrast, source.Bias,
            }, source.Bindables);
            Assert.Equal(new[] { source.Iterations }, source.BindableIntegers);
            Assert.Equal(new[] { source.ColorA, source.ColorB }, source.Colors);
            Assert.Empty(source.Switches);
        }

        [Fact]
        public void PinLists_OfANeurons_AreThePinsOfCMiXNeuronsInOrder()
        {
            var source = Create<Neurons>();

            Assert.Equal(new[] { source.Time, source.Scale.X, source.Scale.Y, source.Length, source.Contrast, source.Bias }, source.Bindables);
            Assert.Equal(new[] { source.Iterations }, source.BindableIntegers);
            Assert.Equal(new[] { source.ColorA, source.ColorB }, source.Colors);
            Assert.Empty(source.Switches);
        }

        [Fact]
        public void PinLists_OfAPillow_AreThePinsOfCMiXPillowInOrder()
        {
            var source = Create<Pillow>();

            Assert.Equal(new[] { source.Size.X, source.Size.Y, source.Falloff.X, source.Falloff.Y }, source.Bindables);
            Assert.Empty(source.BindableIntegers);
            Assert.Equal(new[] { source.ColorA, source.ColorB }, source.Colors);
            Assert.Empty(source.Switches);
        }

        [Fact]
        public void PinLists_OfASolidColor_AreThePinsOfCMiXSolidColorInOrder()
        {
            var source = Create<SolidColor>();

            Assert.Empty(source.Bindables);
            Assert.Empty(source.BindableIntegers);
            Assert.Equal(new[] { source.Color }, source.Colors);
            Assert.Empty(source.Switches);
        }

        [Fact]
        public void PinLists_OfATexCoord_AreEmptyAsCMiXTexCoordHasNoPin()
        {
            var source = Create<TexCoord>();

            Assert.Empty(source.Bindables);
            Assert.Empty(source.BindableIntegers);
            Assert.Empty(source.Colors);
            Assert.Empty(source.Switches);
        }

        [Fact]
        public void PinLists_OfARectangle_AreThePinsOfCMiXRectangleInOrder()
        {
            var source = Create<Rectangle>();

            Assert.Equal(new[]
            {
                source.Center.X, source.Center.Y, source.Size.X, source.Size.Y, source.Rotation, source.Sides,
                source.Roundness, source.Softness, source.Falloff, source.Invert,
            }, source.Bindables);
            Assert.Empty(source.BindableIntegers);
            Assert.Equal(new[] { source.ColorA, source.ColorB }, source.Colors);
            Assert.Empty(source.Switches);
        }

        [Fact]
        public void PinLists_OfAGridPattern_AreThePinsOfCMiXGridInOrder()
        {
            var source = Create<GridPattern>();

            Assert.Equal(new[]
            {
                source.Size, source.Stagger, source.RowHeight, source.GridRotation, source.Line, source.Softness,
                source.Dot, source.Seed,
            }, source.Bindables);
            Assert.Empty(source.BindableIntegers);
            Assert.Equal(new[] { source.ColorA, source.ColorB }, source.Colors);
            Assert.Empty(source.Switches);
        }

        [Theory]
        [InlineData(typeof(VideoPlayer))]
        [InlineData(typeof(SequencePlayer))]
        public void FromModel_OfAPlayerWithDoSeek_KeepsDoSeek(Type type)
        {
            var player = Create(type);
            var doSeek = (ModulatableValue<bool>)type.GetProperty("DoSeek")!.GetValue(player)!;
            doSeek.Value = true;

            var copy = Create(type);
            copy.FromModel(player.ToModel());

            Assert.True(((ModulatableValue<bool>)type.GetProperty("DoSeek")!.GetValue(copy)!).Value);
        }

        [Theory]
        [InlineData(typeof(VideoPlayer))]
        [InlineData(typeof(SequencePlayer))]
        public void Undo_AfterADoSeekPressAndRelease_LeavesDoSeekFalse(Type type)
        {
            var provider = TestServiceProviderFactory.Create();
            var undoManager = provider.GetRequiredService<UndoManager>();
            var player = provider.GetRequiredService<ControlFactory>().Create(type);
            provider.GetRequiredService<ControlRegistry>().ActivateAll();
            var doSeek = (ModulatableValue<bool>)type.GetProperty("DoSeek")!.GetValue(player)!;

            Assert.True(doSeek.IsMomentary);

            doSeek.Value = true;
            doSeek.Value = false;
            var error = Record.Exception(() => undoManager.Undo());

            Assert.Null(error);
            Assert.False(doSeek.Value);
        }

        [Fact]
        public void Create_OfASequencePlayer_GivesAMomentaryDoSeekAndAnAssetSource()
        {
            var player = Create<SequencePlayer>();

            Assert.True(player.DoSeek.IsMomentary);
            Assert.IsAssignableFrom<IAssetTextureSource>(player);
        }

        [Fact]
        public void FromModel_OfAFolderAsset_LoadsAnImageSequence()
        {
            using var temp = TempFolder.Create("texturesource");
            var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();

            var player = (SequencePlayer)factory.Create(typeof(SequencePlayer));
            player.AssetSelector.SetAssetFromPath(temp.Path);
            var model = player.ToModel();

            var loaded = (SequencePlayer)factory.Create(typeof(SequencePlayer));
            loaded.FromModel(model);

            var sequence = Assert.IsType<FolderAsset>(loaded.AssetSelector.Asset);
            Assert.Equal(temp.Path, sequence.FilePath);
        }

        [Fact]
        public void FromModel_OfAnOldFileWithAButtonDoSeek_LoadsAFalseValue()
        {
            var node = JsonSerializer.SerializeToNode(new SequencePlayerModel(), ProjectSerializer.Options)!;
            node["DoSeek"] = new JsonObject { ["ID"] = Guid.NewGuid().ToString() };

            var loaded = JsonSerializer.Deserialize<SequencePlayerModel>(node, ProjectSerializer.Options)!;

            Assert.False(loaded.DoSeek.Value.Value);
            Assert.Null(loaded.DoSeek.ModulatorID.Value);
        }

        [Fact]
        public void RemoveItem_OfAModulatorOfAHost_UnbindsTheValue()
        {
            var provider = TestServiceProviderFactory.Create();
            var blur = (Blur)provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
            using var host = new ModulatorHost(provider.GetRequiredService<PrefabManager>());
            host.Add(blur.Radius);
            host.Manager.AddItem(typeof(RandomModulator));
            var modulator = (RandomModulator)host.Manager.ManagerData.Items[0];
            blur.Radius.SetModulatorCommand.Execute(new ModulatorOutputSelection(modulator, modulator.Outputs[0]));
            Assert.Equal(modulator.ID, blur.Radius.ModulatorID);

            host.Manager.RemoveItem(modulator);

            Assert.Null(blur.Radius.ModulatorID);
        }

        [Fact]
        public void Move_OfAModulatorOfAHost_KeepsTheBinding()
        {
            var provider = TestServiceProviderFactory.Create();
            var blur = (Blur)provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
            using var host = new ModulatorHost(provider.GetRequiredService<PrefabManager>());
            host.Add(blur.Radius);
            host.Manager.AddItem(typeof(RandomModulator));
            var modulator = (RandomModulator)host.Manager.ManagerData.Items[0];
            host.Manager.AddItem(typeof(RandomModulator));
            blur.Radius.SetModulatorCommand.Execute(new ModulatorOutputSelection(modulator, modulator.Outputs[0]));

            host.Manager.ManagerData.Items.Move(0, 1);

            Assert.Equal(modulator.ID, blur.Radius.ModulatorID);
        }
    }
}
