// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.RegularExpressions;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // A binding to Shortcuts[Name] with a wrong name gives no error. The tip just shows no key.
    public class ShortcutBindingTests : IDisposable
    {
        private static readonly Regex Binding = new(@"Shortcuts\[([^\]]+)\]");

        private readonly TempFolder temp = TempFolder.PathOnly("shortcut-bindings");

        public void Dispose() => temp.Dispose();

        [Fact]
        public void Scan_EveryShortcutBinding_NamesACommand()
        {
            var names = new HashSet<string>(new ShortcutMap(temp.PathOf(ShortcutMap.FileName)).Names);
            var count = 0;
            var wrong = new List<string>();

            foreach (var file in SourceTree.AxamlFiles())
            {
                foreach (Match match in Binding.Matches(File.ReadAllText(file)))
                {
                    count++;
                    var name = match.Groups[1].Value.Trim();
                    if (!names.Contains(name))
                        wrong.Add(name + " in " + SourceTree.Relative(file));
                }
            }

            Assert.True(count > 0, "The scan found no Shortcuts[Name] binding.");
            Assert.True(wrong.Count == 0, "These bindings name no command of the shortcut map:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
        }
    }
}
