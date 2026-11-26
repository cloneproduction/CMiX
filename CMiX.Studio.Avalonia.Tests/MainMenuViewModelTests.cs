// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Texturing.Sources;
using CMiX.Core.Undo;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // The add commands of the main menu add one item to the repository list as one undo step.
    public class MainMenuViewModelTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        [AvaloniaFact]
        public void AddTextureCommand_ATextureType_AddsOneTextureAsOneUndoStep()
        {
            var (provider, _, viewModel) = windows.ShowMainWindow();
            var undo = provider.GetRequiredService<UndoManager>();

            viewModel.MainMenu.AddTextureCommand.Execute(typeof(CheckerBoard));
            TestServiceProviderFactory.Pump();

            var texture = Assert.Single(viewModel.TextureManager.ManagerData.Items);
            Assert.IsType<CheckerBoard>(texture);
            Assert.Contains(viewModel.ControlRepository.Textures, item => ReferenceEquals(item, texture));
            Assert.Equal(1, UndoCounts.StepsOf(undo));
        }

        [AvaloniaFact]
        public void AddCameraCommand_Execute_AddsOneCameraAsOneUndoStep()
        {
            var (provider, _, viewModel) = windows.ShowMainWindow();
            var undo = provider.GetRequiredService<UndoManager>();

            viewModel.MainMenu.AddCameraCommand.Execute(null);
            TestServiceProviderFactory.Pump();

            var camera = Assert.Single(viewModel.CameraManager.ManagerData.Items);
            Assert.IsType<Camera>(camera);
            Assert.Contains(viewModel.ControlRepository.Cameras, item => ReferenceEquals(item, camera));
            Assert.Equal(1, UndoCounts.StepsOf(undo));
        }

        [AvaloniaFact]
        public void AddLightCommand_Execute_AddsOneLightAsOneUndoStep()
        {
            var (provider, _, viewModel) = windows.ShowMainWindow();
            var undo = provider.GetRequiredService<UndoManager>();

            viewModel.MainMenu.AddLightCommand.Execute(null);
            TestServiceProviderFactory.Pump();

            var light = Assert.Single(viewModel.LightManager.ManagerData.Items);
            Assert.IsType<LightEntity>(light);
            Assert.Contains(viewModel.ControlRepository.Lights, item => ReferenceEquals(item, light));
            Assert.Equal(1, UndoCounts.StepsOf(undo));
        }

        [AvaloniaFact]
        public void TextureTypes_Read_HoldsTheTypesOfTheTexturesTab()
        {
            var (_, _, viewModel) = windows.ShowMainWindow();

            Assert.Equal(AddableTypes.ForInterface(typeof(ITextureSource)), viewModel.MainMenu.TextureTypes);
            Assert.Contains(typeof(CheckerBoard), viewModel.MainMenu.TextureTypes);
        }
    }
}
