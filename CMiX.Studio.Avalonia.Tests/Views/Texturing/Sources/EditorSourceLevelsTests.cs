// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.Studio.Avalonia.Views.Texturing.Sources;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing.Sources
{
    // EditorSourceLevels: Contrast and Bias of a source, each with its label and no range.
    public class EditorSourceLevelsTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        // A source with the two levels of the view.
        private sealed class SourceWithLevels : ObservableObject
        {
            public SourceWithLevels(PartFactory parts)
            {
                Contrast = parts.Modulatable<float>().Labeled(nameof(Contrast));
                Bias = parts.Modulatable<float>().Labeled(nameof(Bias));
            }

            public ModulatableValue<float> Contrast { get; }
            public ModulatableValue<float> Bias { get; }
        }

        [AvaloniaFact]
        public void Show_ASourceWithLevels_BindsContrastAndBiasWithTheirLabels()
        {
            var source = new SourceWithLevels(TestServiceProviderFactory.Create().GetRequiredService<PartFactory>());
            var view = new EditorSourceLevels { DataContext = source };
            var window = windows.Add(new Window { Content = view, Width = 500, Height = 300 });
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var values = view.GetVisualDescendants().OfType<DragValueModulatable>().ToList();

            Assert.Equal(new object[] { source.Contrast, source.Bias }, values.Select(value => value.DataContext));
            Assert.Equal(new[] { "Contrast", "Bias" }, values.Select(value => value.Caption));
        }
    }
}
