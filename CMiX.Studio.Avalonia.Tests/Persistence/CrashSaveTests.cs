// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core.Compositing;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Persistence;
using CMiX.Studio.Avalonia.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Persistence
{
    // An exception that ends the process leaves a line in the crash log and a copy of the project.
    public class CrashSaveTests : IDisposable
    {
        private readonly TempFolder temp = TempFolder.Create("crash-save");
        private StudioSettingsFile? settingsFile;

        public void Dispose()
        {
            if (settingsFile is not null)
                TestServiceProviderFactory.RemoveSettingsFolderOf(settingsFile);
            temp.Dispose();
        }

        private (IServiceProvider Provider, CrashSave CrashSave) Create(string folder)
        {
            var provider = TestServiceProviderFactory.Create(services => services.AddSingleton(provider =>
                new CrashSave(provider.GetRequiredService<Project>(), provider.GetRequiredService<StudioSettingsFile>(), folder)));
            settingsFile = provider.GetRequiredService<StudioSettingsFile>();
            return (provider, provider.GetRequiredService<CrashSave>());
        }

        [AvaloniaFact]
        public void Handle_AnException_WritesTheExceptionToTheLog()
        {
            var (_, crashSave) = Create(temp.Path);

            crashSave.Handle(new InvalidOperationException("the crash of the test"));

            Assert.Contains("the crash of the test", File.ReadAllText(temp.PathOf(CrashSave.LogFileName)));
        }

        [AvaloniaFact]
        public void Handle_AnException_SavesTheProject()
        {
            var (provider, crashSave) = Create(temp.Path);
            var project = provider.GetRequiredService<Project>();
            project.CompositionManager.AddItem(typeof(Composition));

            crashSave.Handle(new InvalidOperationException());

            var saved = ProjectSerializer.Load(temp.PathOf(CrashSave.ProjectFileName));
            Assert.Single(saved.CompositionManager.ManagerData.Items);
        }

        [AvaloniaFact]
        public void Handle_InAFolderThatIsNotThere_DoesNotThrow()
        {
            var (_, crashSave) = Create(temp.PathOf("missing"));

            crashSave.Handle(new InvalidOperationException());

            Assert.False(Directory.Exists(temp.PathOf("missing")));
        }
    }
}
