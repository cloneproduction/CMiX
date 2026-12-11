// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CMiX.Core.DependencyInjection;
using CMiX.Core.Factories;
using CMiX.Core;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // A part belongs to one control. PartFactory never makes a control that the whole project shares.
    public class PartFactoryRuleTests
    {
        private static HashSet<string> SharedControls() =>
            new ServiceCollection().AddCMiXCore()
                .Where(service => service.Lifetime == ServiceLifetime.Singleton && typeof(IControl).IsAssignableFrom(service.ServiceType))
                .Select(service => service.ServiceType.Name)
                .ToHashSet();

        [Fact]
        public void Scan_EveryCallOfMake_AsksForNoSharedControl()
        {
            var shared = SharedControls();
            Assert.Contains("MasterBeat", shared);

            var calls = SourceTree.CSharpFiles()
                .SelectMany(file => Regex.Matches(File.ReadAllText(file), @"\." + nameof(PartFactory.Make) + @"<(\w+)>")
                    .Select(match => (File: SourceTree.Relative(file), Control: match.Groups[1].Value)))
                .ToList();
            Assert.NotEmpty(calls);

            Assert.Empty(calls.Where(call => shared.Contains(call.Control)));
        }
    }
}
