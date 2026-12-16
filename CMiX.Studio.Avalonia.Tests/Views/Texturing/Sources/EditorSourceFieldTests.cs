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
    // EditorSourceField: Time and Seed of a source, each with its label. Only Seed has a range.
    public class EditorSourceFieldTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        // A source with the field of the view.
        private sealed class SourceWithField : ObservableObject
        {
            public SourceWithField(PartFactory parts)
            {
                Time = parts.Modulatable<float>().Labeled(nameof(Time));
                Seed = parts.Modulatable<float>().Labeled(nameof(Seed));
            }

            public ModulatableValue<float> Time { get; }
            public ModulatableValue<float> Seed { get; }
        }

        private (SourceWithField Source, EditorSourceField View) Show()
        {
            var source = new SourceWithField(TestServiceProviderFactory.Create().GetRequiredService<PartFactory>());
            var view = new EditorSourceField { DataContext = source };
            var window = windows.Add(new Window { Content = view, Width = 500, Height = 600 });
            window.Show();
            Dispatcher.UIThread.RunJobs();
            return (source, view);
        }

        private static List<DragValueModulatable> ValuesOf(EditorSourceField view) =>
            view.GetVisualDescendants().OfType<DragValueModulatable>().ToList();

        [AvaloniaFact]
        public void Show_ASourceWithAField_BindsTimeAndSeedWithTheirLabels()
        {
            var (source, view) = Show();

            var values = ValuesOf(view);

            Assert.Equal(new object[] { source.Time, source.Seed }, values.Select(value => value.DataContext));
            Assert.Equal(new[] { "Time", "Seed" }, values.Select(value => value.Caption));
        }

        [AvaloniaFact]
        public void Show_ASourceWithAField_LimitsOnlyTheSeedToTheRangeOfTheHash()
        {
            var (source, view) = Show();

            var seed = ValuesOf(view).Single(value => ReferenceEquals(value.DataContext, source.Seed));
            var time = ValuesOf(view).Single(value => ReferenceEquals(value.DataContext, source.Time));

            Assert.Equal(0, seed.Minimum);
            Assert.Equal(65535, seed.Maximum);
            Assert.Equal(DragValueModulatable.MinimumProperty.GetDefaultValue(typeof(DragValueModulatable)), time.Minimum);
            Assert.Equal(DragValueModulatable.MaximumProperty.GetDefaultValue(typeof(DragValueModulatable)), time.Maximum);
        }
    }
}
