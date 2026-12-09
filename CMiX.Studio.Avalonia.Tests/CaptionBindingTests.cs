// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using CMiX.Studio.Avalonia.Tests.Support;

namespace CMiX.Studio.Avalonia.Tests
{
    // The caption of a filter control shows the label of its value. A written caption fails this test,
    // unless the control is a ContentCaptioned or the caption is in the list below with its reason.
    public class CaptionBindingTests
    {
        private const string FilterFolder = "CMiX.Studio.Avalonia/Views/Texturing/Filters";

        private static readonly Regex Comment = new("<!--.*?-->", RegexOptions.Singleline | RegexOptions.Compiled);
        private static readonly Regex Tag = new(@"<([\w:.]+)((?:\s+[\w:.]+\s*=\s*""[^""]*"")*)\s*/?>", RegexOptions.Compiled);
        private static readonly Regex Caption = new(@"(?<![\w:.])Caption\s*=\s*""([^""]*)""", RegexOptions.Compiled);

        // A file, the caption, and why it stays written text.
        private static readonly (string File, string Caption, string Reason)[] Allowed =
        {
            ("Pixelate.axaml", "Factor", "The control shows the X and the Y of the filter, and no vector holds them."),
        };

        private static IEnumerable<(string File, string Element, string Caption)> WrittenCaptions()
        {
            var folder = Path.Combine(SourceTree.Root(), FilterFolder);
            foreach (var file in Directory.GetFiles(folder, "*.axaml"))
            {
                var text = Comment.Replace(File.ReadAllText(file), match => new string(' ', match.Length));
                foreach (Match tag in Tag.Matches(text))
                {
                    var caption = Caption.Match(tag.Groups[2].Value);
                    if (!caption.Success)
                        continue;

                    if (caption.Groups[1].Value.StartsWith("{Binding", StringComparison.Ordinal))
                        continue;

                    if (tag.Groups[1].Value.EndsWith("ContentCaptioned", StringComparison.Ordinal))
                        continue;

                    yield return (Path.GetFileName(file), tag.Groups[1].Value, caption.Groups[1].Value);
                }
            }
        }

        private static bool IsAllowed((string File, string Element, string Caption) written) =>
            Allowed.Any(a => a.File == written.File && a.Caption == written.Caption);

        [Fact]
        public void Scan_EveryFilterView_BindsEveryCaption()
        {
            var wrong = WrittenCaptions()
                .Where(w => !IsAllowed(w))
                .Select(w => $"{w.Element} Caption=\"{w.Caption}\" in {w.File}")
                .ToList();

            Assert.True(wrong.Count == 0,
                "Bind the caption to the label of the value, or add it to the list with its reason:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
        }

        [Fact]
        public void Allowed_EveryEntry_IsStillInTheFiles()
        {
            var all = WrittenCaptions().ToList();
            var stale = Allowed
                .Where(a => !all.Any(w => w.File == a.File && w.Caption == a.Caption))
                .Select(a => $"{a.Caption} in {a.File}")
                .ToList();

            Assert.True(stale.Count == 0, "Take these out of the list, they are gone from the files:" + Environment.NewLine + string.Join(Environment.NewLine, stale));
        }
    }
}
