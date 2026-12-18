// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Reflection;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Settings.Shortcuts;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Settings.Shortcuts
{
    // Each command name of the map outside the Curve scope is a constant of ShortcutCommands, and each constant is a name of the map.
    public class ShortcutCommandsTests : IDisposable
    {
        private readonly TempFolder temp = TempFolder.PathOnly("shortcuts");

        public void Dispose() => temp.Dispose();

        [Fact]
        public void Names_OfTheMap_AreConstantsOfShortcutCommands()
        {
            var map = new ShortcutMap(temp.PathOf(ShortcutMap.FileName));
            var constants = typeof(ShortcutCommands)
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(field => field.IsLiteral && field.FieldType == typeof(string))
                .Select(field => (string)field.GetRawConstantValue()!)
                .ToList();
            var names = map.Names.Where(name => ShortcutMap.ScopeOf(name) != "Curve").ToList();

            Assert.NotEmpty(constants);
            foreach (var name in names)
                Assert.Contains(name, constants);
            foreach (var constant in constants)
                Assert.Contains(constant, names);
        }
    }
}
