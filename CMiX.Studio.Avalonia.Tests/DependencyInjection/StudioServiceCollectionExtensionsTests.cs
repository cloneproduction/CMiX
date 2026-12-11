// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.DependencyInjection;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.DependencyInjection;
using CMiX.Studio.Avalonia.Settings;
using CMiX.Studio.Avalonia.Settings.Shortcuts;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.DependencyInjection
{
    public class StudioServiceCollectionExtensionsTests
    {
        [Fact]
        public void BuildServiceProvider_WithValidation_FindsEveryConstructorParameter()
        {
            using var temp = TempFolder.PathOnly("studioservices");
            var services = new ServiceCollection().AddCMiXCore()
                .AddCMiXStudio(temp.PathOf(StudioSettings.FileName), temp.PathOf(ShortcutMap.FileName));
            var options = new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true };

            Assert.Null(Record.Exception(() => services.BuildServiceProvider(options)));
        }
    }
}
