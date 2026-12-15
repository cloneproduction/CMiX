// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Texturing.Sources;
using CMiX.UI.Controls.ColorPicker;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing.Sources
{
    // EditorSourceColors: ColorA and ColorB of a source, each with its label.
    public class EditorSourceColorsTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        // A source with the two colors of the view.
        private sealed class SourceWithColors : ObservableObject
        {
            public SourceWithColors(PartFactory parts)
            {
                ColorA = parts.Value<string>().Labeled(nameof(ColorA));
                ColorB = parts.Value<string>().Labeled(nameof(ColorB));
            }

            public GenericValue<string> ColorA { get; }
            public GenericValue<string> ColorB { get; }
        }

        [AvaloniaFact]
        public void Show_ASourceWithTwoColors_BindsColorAAndColorBWithTheirLabels()
        {
            var source = new SourceWithColors(TestServiceProviderFactory.Create().GetRequiredService<PartFactory>());
            var view = new EditorSourceColors { DataContext = source };
            var window = windows.Add(new Window { Content = view, Width = 500, Height = 300 });
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var colors = view.GetVisualDescendants().OfType<SelectorColor>().ToList();

            Assert.Equal(new object[] { source.ColorA, source.ColorB }, colors.Select(color => color.DataContext));
            Assert.Equal(new[] { source.ColorA.Label, source.ColorB.Label }, colors.Select(color => color.Caption));
            Assert.All(colors, color => Assert.False(string.IsNullOrEmpty(color.Caption)));
        }
    }
}
