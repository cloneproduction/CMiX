// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation.Factories;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.Studio.Avalonia.Views.Texturing.Sources;
using CMiX.UI.Controls.Number;
using CMiX.UI.Panels;
using CMiX.UI.Positioning;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using ViewElectricity = CMiX.Studio.Avalonia.Views.Electricity;
using ViewNoise = CMiX.Studio.Avalonia.Views.Noise;
using ViewWhiteNoise = CMiX.Studio.Avalonia.Views.WhiteNoise;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing.Sources;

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

        Assert.Equal([source.Time, source.Seed], values.Select(value => value.DataContext));
        Assert.Equal(["Time", "Seed"], values.Select(value => value.Caption));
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

    // The field of a real source in the view of that source.
    private EditorSourceField FieldOf<TSource>(Control view)
    {
        view.DataContext = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(TSource));
        var window = windows.Add(new Window { Content = view, Width = 500, Height = 1200 });
        window.Show();
        window.Settle();
        return view.GetVisualDescendants().OfType<EditorSourceField>().Single();
    }

    private static DragValue Inner(Control editor) => editor.GetVisualDescendants().OfType<DragValue>().Single();

    [AvaloniaFact]
    public void Show_TheSeedOfANoise_GivesTheDragValueItsLabelAndTheRangeOfTheHash()
    {
        var seed = Inner(ValuesOf(FieldOf<Noise>(new ViewNoise()))[1]);

        Assert.Equal("Seed", seed.Caption);
        Assert.Equal(0, seed.Minimum);
        Assert.Equal(65535, seed.Maximum);
    }

    [AvaloniaFact]
    public void Show_TheSeedUnderTheTime_IsTheBottomOfTheStitchedGroup()
    {
        var values = ValuesOf(FieldOf<Noise>(new ViewNoise()));
        var (time, seed) = (values[0], values[1]);
        var stitched = (double)Application.Current!.FindResource("SpacingStitched")!;

        Assert.Equal(ControlPosition.Top, PositionedControl.GetPosition(Inner(time)));
        Assert.Equal(ControlPosition.Bottom, PositionedControl.GetPosition(Inner(seed)));
        Assert.True(time.Bounds.Height > 0);
        Assert.Equal(new Rect(0, time.Bounds.Bottom + stitched, time.Bounds.Width, time.Bounds.Height), seed.Bounds);
    }

    // The box of each row, from the top left of the field.
    private static List<Rect> BoxesOf(EditorSourceField field) =>
        ValuesOf(field).Select(value => new Rect(value.TranslatePoint(new Point(), field)!.Value, value.Bounds.Size)).ToList();

    private static double GapAfter(EditorSourceField field)
    {
        var rows = ((StackPanelSections)field.GetVisualParent()!).Children;
        return rows[rows.IndexOf(field) + 1].Bounds.Top - field.Bounds.Bottom;
    }

    [AvaloniaFact]
    public void Show_AnElectricityAndAWhiteNoise_HaveTheTimeAndTheSeedOfANoise()
    {
        var noise = FieldOf<Noise>(new ViewNoise());
        var gap = (double)Application.Current!.FindResource("SpacingSM")!;

        Assert.Equal(gap, GapAfter(noise), 3);
        foreach (var field in new[] { FieldOf<Electricity>(new ViewElectricity()), FieldOf<WhiteNoise>(new ViewWhiteNoise()) })
        {
            Assert.Equal(["Time", "Seed"], ValuesOf(field).Select(value => value.Caption));
            Assert.Equal(BoxesOf(noise), BoxesOf(field));
            Assert.Equal(noise.Bounds.Size, field.Bounds.Size);
            Assert.Equal(gap, GapAfter(field), 3);
        }
    }
}
