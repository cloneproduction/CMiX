// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using CMiX.Studio.Avalonia.Tests.Support;

namespace CMiX.Studio.Avalonia.Tests
{
    // A list of the channel to read has many entries. The user finds an entry with the search field of the list.
    public class ReadListSearchTests
    {
        private static readonly Regex ComboBoxCaptioned = new(@"<ui:ComboBoxCaptioned\b[^>]*>", RegexOptions.Compiled);

        [Fact]
        public void Scan_EveryReadList_IsSearchable()
        {
            var readLists = SourceTree.AxamlFiles()
                .SelectMany(file => ComboBoxCaptioned.Matches(File.ReadAllText(file))
                    .Where(match => match.Value.Contains("{Views:EnumValues {x:Type Shaders:Read}}"))
                    .Select(match => (File: SourceTree.Relative(file), Tag: match.Value)))
                .ToList();
            var notSearchable = readLists
                .Where(list => !list.Tag.Contains("IsSearchable=\"True\""))
                .Select(list => list.File)
                .ToList();

            // Eleven filter views hold a Read list.
            Assert.True(readLists.Count >= 11, $"The scan found only {readLists.Count} Read lists. The scan is broken.");
            Assert.True(notSearchable.Count == 0,
                "Set IsSearchable=\"True\" on the Read list:" + Environment.NewLine + string.Join(Environment.NewLine, notSearchable));
        }
    }
}
