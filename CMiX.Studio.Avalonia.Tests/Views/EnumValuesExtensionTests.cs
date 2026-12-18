// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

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
    }
}
