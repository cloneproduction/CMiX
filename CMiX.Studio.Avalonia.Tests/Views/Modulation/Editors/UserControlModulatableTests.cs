// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Logging;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Values;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Editors;

// The caption of an editor is the label of its value.
public class UserControlModulatableTests : IDisposable
{
    private readonly TestWindows windows = new();
    private readonly ControlFactory factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();

    public void Dispose() => windows.Dispose();

    private T Create<T>() => (T)factory.Create(typeof(T));

    private TView Show<TView>(TView view) where TView : Control
    {
        var window = windows.Add(new Window { Content = view, Width = 400, Height = 100 });
        window.Show();
        window.Settle();
        return view;
    }

    private static TInner Inner<TInner>(Control view) where TInner : Control =>
        view.GetVisualDescendants().OfType<TInner>().Single();

    private static List<DragValueModulatable> Rows(Control vector) =>
        vector.GetVisualDescendants().OfType<DragValueModulatable>().ToList();

    [AvaloniaFact]
    public void Caption_NotSetOnADragValue_IsTheLabelOfTheValue()
    {
        var view = Show(new DragValueModulatable { DataContext = Create<Blur>().Amount });

        Assert.Equal("Amount", view.Caption);
        Assert.Equal("Amount", Inner<DragValue>(view).Caption);
    }

    [AvaloniaFact]
    public void Caption_NotSetOnASlider_IsTheLabelOfTheValue()
    {
        var view = Show(new SliderModulatable { DataContext = Create<Blur>().Amount });

        Assert.Equal("Amount", view.Caption);
        Assert.Equal("Amount", Inner<SliderCMiX>(view).Caption);
    }

    [AvaloniaFact]
    public void Caption_NotSetOnAWholeNumber_IsTheLabelOfTheValue()
    {
        var view = Show(new DragValueIntegerModulatable { DataContext = Create<Blur>().Samples });

        Assert.Equal("Samples", view.Caption);
        Assert.Equal("Samples", Inner<DragValueInteger>(view).Caption);
    }

    [AvaloniaFact]
    public void Caption_NotSetOnAToggle_IsTheTextOfTheButton()
    {
        var view = Show(new ToggleButtonModulatable { DataContext = Create<VideoPlayer>().Playing });

        Assert.Equal("Playing", view.Caption);
        Assert.Equal("Playing", Inner<ToggleButtonCMiX>(view).Content);
    }

    [AvaloniaFact]
    public void Caption_NotSetOnAMomentaryButton_IsTheTextOfTheButton()
    {
        var view = Show(new ButtonMomentaryModulatable { DataContext = Create<VideoPlayer>().DoSeek });

        Assert.Equal("Do Seek", view.Caption);
        Assert.Equal("Do Seek", Inner<ButtonMomentary>(view).Content);
    }

    [AvaloniaFact]
    public void Caption_Written_WinsAndKeepsTheLabelOfTheValue()
    {
        var amount = Create<Blur>().Amount;
        var view = Show(new DragValueModulatable { DataContext = amount });

        view.Caption = "Other";

        Assert.Equal("Other", Inner<DragValue>(view).Caption);
        Assert.Equal("Amount", amount.Label);
    }

    [AvaloniaFact]
    public void Caption_NotSetOnAVector_NamesEachRowWithTheLabelOfTheVector()
    {
        var rows = Rows(Show(new Vector3Modulatable { DataContext = Create<TransformSRTModifier>().Translate }));

        Assert.Equal(["Translate X", "Y", "Z"], rows.Select(row => row.Caption));
        Assert.Equal([null, "Translate Y", "Translate Z"], rows.Select(ControlTitle.GetText));
    }

    [AvaloniaFact]
    public void Caption_WrittenOnAVector_NamesEachRowWithTheWrittenText()
    {
        var rows = Rows(Show(new Vector3Modulatable { Caption = "Position", DataContext = Create<TransformSRTModifier>().Translate }));

        Assert.Equal(["Position X", "Y", "Z"], rows.Select(row => row.Caption));
        Assert.Equal([null, "Position Y", "Position Z"], rows.Select(ControlTitle.GetText));
    }

    [AvaloniaFact]
    public void Caption_WithNoLabelInTheDataContext_IsEmpty()
    {
        var view = Show(new DragValueModulatable { DataContext = new object() });

        Assert.Equal(string.Empty, view.Caption);
        Assert.True(string.IsNullOrEmpty(Inner<DragValue>(view).Caption));
    }

    [AvaloniaFact]
    public void Caption_WithNoDataContext_IsEmptyAndGivesNoAccessorError()
    {
        var originalSink = Logger.Sink;
        var sink = new RecordingLogSink(originalSink);
        Logger.Sink = sink;
        try
        {
            var view = Show(new DragValueModulatable());

            Assert.Equal(string.Empty, view.Caption);
            Assert.DoesNotContain(sink.Entries, entry =>
                entry.Area == LogArea.Binding && entry.FlattenedText.Contains("Could not find a matching property accessor"));
        }
        finally
        {
            Logger.Sink = originalSink;
        }
    }

    [AvaloniaFact]
    public void Caption_OfTheAssignButton_IsEmpty()
    {
        var blur = Create<Blur>();
        var view = new DragValueModulatable { Caption = "Other", DataContext = blur.Amount };
        UserControlModulatable.SetModulatorManager(view, blur.ModulatorManager);
        Show(view);

        Assert.Equal(string.Empty, ControlTitle.Of(Inner<ButtonModulatorAssign>(view)));
    }
}
