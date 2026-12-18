// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Reflection;
using System.Text.RegularExpressions;
using CMiX.Shaders;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views
{
    public class EnumValuesExtensionTests
    {
        private static readonly Regex AnyUse = new(@"\{Views:EnumValues\b");

        private static readonly Regex Use = new(@"\{Views:EnumValues\s+\{x:Type\s+(TypeName=)?(?<prefix>\w+):(?<name>\w+)\s*\}\s*\}");

        [Fact]
        public void ProvideValue_AnEnumType_ReturnsEveryValueInItsOrder()
        {
            var values = new EnumValuesExtension(typeof(VoronoiMetric)).ProvideValue();

            Assert.Equal(Enum.GetValues<VoronoiMetric>(), values.Cast<VoronoiMetric>());
        }

        [Fact]
        public void ProvideValue_ATypeThatIsNotAnEnum_Throws()
        {
            var extension = new EnumValuesExtension(typeof(string));

            Assert.Throws<ArgumentException>(() => extension.ProvideValue());
        }

        [Fact]
        public void Scan_EveryEnumValuesType_IsAnEnum()
        {
            var uses = 0;
            var failures = new List<string>();
            foreach (var file in SourceTree.AxamlFiles())
            {
                var text = File.ReadAllText(file);
                var matches = Use.Matches(text);
                if (matches.Count != AnyUse.Matches(text).Count)
                    failures.Add(SourceTree.Relative(file) + ": a use of EnumValues that the scan cannot read");

                foreach (Match use in matches)
                {
                    uses++;
                    var prefix = use.Groups["prefix"].Value;
                    var name = use.Groups["name"].Value;
                    var type = FindType(text, prefix, name);
                    if (type == null || !type.IsEnum)
                        failures.Add(SourceTree.Relative(file) + ": " + prefix + ":" + name + " is not an enum");
                }
            }

            Assert.True(uses > 0, "The scan finds no use of EnumValues. The scan is broken.");
            Assert.True(failures.Count == 0, string.Join("\n", failures));
        }

        // The type that a prefix and a name give, through the xmlns of the file. Null when it is not found.
        private static Type? FindType(string axaml, string prefix, string name)
        {
            var xmlns = Regex.Match(axaml, "xmlns:" + prefix + "=\"(clr-namespace|using):(?<namespace>[\\w.]+)(;assembly=(?<assembly>[\\w.]+))?\"");
            if (!xmlns.Success)
                return null;

            var assemblyName = "CMiX.Studio.Avalonia";
            if (xmlns.Groups["assembly"].Success)
                assemblyName = xmlns.Groups["assembly"].Value;

            try
            {
                return Assembly.Load(assemblyName).GetType(xmlns.Groups["namespace"].Value + "." + name);
            }
            catch (FileNotFoundException)
            {
                return null;
            }
        }
    }
}
