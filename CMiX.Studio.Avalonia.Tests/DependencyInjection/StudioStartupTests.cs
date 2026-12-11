// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using CMiX.Core.Compositing;
using CMiX.Core.Networking;
using CMiX.Core.Networking.Store;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.DependencyInjection;
using CMiX.Studio.Avalonia.Persistence;
using CMiX.Studio.Avalonia.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Windows;
using CMiX.Studio.Avalonia.Windows;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.DependencyInjection
{
    // The start of the Studio, with an in-memory store, so no test connects to Redis.
    public class StudioStartupTests : IDisposable
    {
        private readonly IServiceProvider provider = TestServiceProviderFactory.Create(services =>
            services.AddSingleton<Func<SyncOptions, ISyncStore>>(_ => _ => new InMemorySyncStore()));

        public void Dispose()
        {
            provider.GetRequiredService<SyncPeer>().Stop();
            TestServiceProviderFactory.RemoveSettingsFolderOf(provider.GetRequiredService<StudioSettingsFile>());
        }

        private MainWindow Start() => provider.GetRequiredService<StudioStartup>().Start(new ResourceDictionary());

        [AvaloniaFact]
        public void Start_TheStudio_GivesTheMainWindowOfTheContainerItsViewModel()
        {
            var window = Start();

            Assert.Same(provider.GetRequiredService<MainWindow>(), window);
            Assert.Same(provider.GetRequiredService<Main>(), window.DataContext);
        }

        [AvaloniaFact]
        public void Start_TheStudio_StartsThePeerAsTheWriter()
        {
            Start();

            Assert.True(provider.GetRequiredService<SyncPeer>().IsWriter);
        }

        [AvaloniaFact]
        public void Start_TheStudio_ActivatesTheProject()
        {
            Start();

            var project = provider.GetRequiredService<Project>();
            Assert.True(project.Name.IsActive);
            Assert.True(project.Hidden.IsActive);
            Assert.True(project.Solo.IsActive);
        }

        [AvaloniaFact]
        public void Start_TheStudio_MakesTheNewSessionTheSavedState()
        {
            provider.GetRequiredService<Project>().CompositionManager.AddItem(typeof(Composition));

            Start();

            Assert.False(provider.GetRequiredService<UnsavedChanges>().HasChanges);
        }
    }
}
