// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Reflection;
using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Shaders;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Texturing;
using CMiX.Studio.Avalonia.Views.Windows;
using CMiX.UI.Controls.Choices;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views
{
    public class EnumValuesExtensionTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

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

        [AvaloniaFact]
        public void Voronoi_Lists_HoldEveryValueOfTheirEnum()
        {
            var provider = TestServiceProviderFactory.Create();
            var texture = (CMiX.Core.Texturing.DiffuseTexture)provider.GetRequiredService<ControlFactory>().Create(typeof(CMiX.Core.Texturing.DiffuseTexture));
            texture.TextureManager.AddItem(typeof(CMiX.Core.Texturing.Sources.Voronoi));
            var view = new SelectedTexture { DataContext = texture.TextureManager };
            var window = windows.Add(new Window { Content = view, Width = 500, Height = 1600 });
            WindowContext.SetContext(window, provider.GetRequiredService<WindowContext>());
            window.Show();
            Dispatcher.UIThread.RunJobs();
            var panel = view.GetVisualDescendants().OfType<Voronoi>().Single();
            var source = (CMiX.Core.Texturing.Sources.Voronoi)panel.DataContext!;
            var lists = panel.GetVisualDescendants().OfType<ListBoxCaptioned>().ToList();

            var metric = lists.Single(list => ReferenceEquals(list.ResetCommand, source.Metric.ResetCommand));
            var kind = lists.Single(list => ReferenceEquals(list.ResetCommand, source.Kind.ResetCommand));

            Assert.Equal(Enum.GetValues<VoronoiMetric>(), metric.ItemsSource.Cast<VoronoiMetric>());
            Assert.Equal(Enum.GetValues<VoronoiOutput>(), kind.ItemsSource.Cast<VoronoiOutput>());
        }

        [Fact]
        public void Scan_EveryEnumValuesType_IsAnEnum()
        {
            var uses = 0;
            var failures = new List<string>();
            foreach (var file in SourceTree.AxamlFiles())
            {
                var text = File.ReadAllText(file);
                foreach (Match use in UseOfEnumValues.Matches(text))
                {
                    uses++;
                    var prefix = use.Groups["prefix"].Value;
                    var name = use.Groups["name"].Value;
                    var type = FindType(text, prefix, name);
                    if (type == null || !type.IsEnum)
                        failures.Add(SourceTree.Relative(file) + ": " + prefix + ":" + name);
                }
            }

            // The views hold 68 uses of the extension.
            Assert.True(uses >= 68, "The scan finds only " + uses + " uses of EnumValues. The scan is broken.");
            Assert.True(failures.Count == 0, "These types are not enums:\n" + string.Join("\n", failures));
        }

        private static readonly Regex UseOfEnumValues = new(@"\{Views:EnumValues \{x:Type (?<prefix>\w+):(?<name>\w+)\}\}");

        private static Type? FindType(string axaml, string prefix, string name)
        {
            var xmlns = Regex.Match(axaml, "xmlns:" + prefix + "=\"clr-namespace:(?<namespace>[\\w.]+)(;assembly=(?<assembly>[\\w.]+))?\"");
            if (!xmlns.Success)
                return null;

            var assemblyName = "CMiX.Studio.Avalonia";
            if (xmlns.Groups["assembly"].Success)
                assemblyName = xmlns.Groups["assembly"].Value;

            var assembly = Assembly.Load(assemblyName);
            return assembly.GetType(xmlns.Groups["namespace"].Value + "." + name);
        }
    }
}
