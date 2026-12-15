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
    // EditorSourceField: Scale, Offset, Time and Seed of a source, each with its label. Only Seed has a range.
    public class EditorSourceFieldTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        // A source with the field of the view.
        private sealed class SourceWithField : ObservableObject
        {
            public SourceWithField(PartFactory parts)
            {
                Scale = parts.Modulatable<float>().Labeled(nameof(Scale));
                Offset = parts.Make<ModulatableVector2>().Labeled(nameof(Offset));
                Time = parts.Modulatable<float>().Labeled(nameof(Time));
                Seed = parts.Modulatable<float>().Labeled(nameof(Seed));
            }

            public ModulatableValue<float> Scale { get; }
            public ModulatableVector2 Offset { get; }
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

        // The DragValueModulatable children of the view, not the ones inside the editor of Offset.
        private static List<DragValueModulatable> ValuesOf(EditorSourceField view) =>
            view.GetVisualDescendants().OfType<DragValueModulatable>()
                .Where(value => value.FindAncestorOfType<Vector2Modulatable>() == null).ToList();

        [AvaloniaFact]
        public void Show_ASourceWithAField_BindsScaleOffsetTimeAndSeedWithTheirLabels()
        {
            var (source, view) = Show();

            var values = ValuesOf(view);
            var offset = Assert.Single(view.GetVisualDescendants().OfType<Vector2Modulatable>());

            Assert.Equal(new object[] { source.Scale, source.Time, source.Seed }, values.Select(value => value.DataContext));
            Assert.Equal(new[] { "Scale", "Time", "Seed" }, values.Select(value => value.Caption));
            Assert.Same(source.Offset, offset.DataContext);
            Assert.Equal("Offset", offset.Caption);
        }

        [AvaloniaFact]
        public void Show_ASourceWithAField_LimitsOnlyTheSeedToTheRangeOfTheHash()
        {
            var (source, view) = Show();

            var seed = ValuesOf(view).Single(value => ReferenceEquals(value.DataContext, source.Seed));
            var scale = ValuesOf(view).Single(value => ReferenceEquals(value.DataContext, source.Scale));

            Assert.Equal(0, seed.Minimum);
            Assert.Equal(65535, seed.Maximum);
            Assert.Equal(DragValueModulatable.MinimumProperty.GetDefaultValue(typeof(DragValueModulatable)), scale.Minimum);
            Assert.Equal(DragValueModulatable.MaximumProperty.GetDefaultValue(typeof(DragValueModulatable)), scale.Maximum);
        }
    }
}
