using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Controls.Number;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Modulators;

// The Min and Max editor of a FloatRange, with and without a caption.
public class EditorFloatRangeTests : IDisposable
{
    private readonly IServiceProvider _provider = TestServiceProviderFactory.Create();

    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private RedisFloatModulator NewModulator()
    {
        var blur = (Blur)_provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
        blur.ModulatorManager.Edits.AddItem(typeof(RedisFloatModulator));
        return (RedisFloatModulator)blur.ModulatorManager.SelectedItem;
    }

    private EditorFloatRange Show(RedisFloatModulator modulator, string caption)
    {
        var editor = new EditorFloatRange { DataContext = modulator.Range, Caption = caption };
        windows.Add(new Window { Content = editor, Width = 400, Height = 200 }).Show();
        Dispatcher.UIThread.RunJobs();
        return editor;
    }

    private static RangeValue Range(Control editor) =>
        editor.GetVisualDescendants().OfType<RangeValue>().Single();

    [AvaloniaFact]
    public void LeftValue_Set_ChangesTheMinimum()
    {
        var modulator = NewModulator();
        var editor = Show(modulator, "Bass");

        Range(editor).LeftValue = -2.0;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(-2f, modulator.Range.Minimum.Value);
    }

    [AvaloniaFact]
    public void RightValue_Set_ChangesTheMaximum()
    {
        var modulator = NewModulator();
        var editor = Show(modulator, "Bass");

        Range(editor).RightValue = 3.0;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(3f, modulator.Range.Maximum.Value);
    }

    [AvaloniaFact]
    public void ResetAllCommand_OfTheMinAndTheMax_IsTheCommandOfTheRange()
    {
        var modulator = NewModulator();
        var editor = Show(modulator, "Bass");

        var values = editor.GetVisualDescendants().OfType<DragValue>().ToList();

        Assert.Equal(2, values.Count);
        Assert.All(values, value => Assert.Same(modulator.Range.ResetAllCommand, value.ResetAllCommand));
    }

    [AvaloniaFact]
    public void Caption_WhenSet_ShowsTheCaption()
    {
        var editor = Show(NewModulator(), "Bass");

        var range = Range(editor);
        var left = range.TranslatePoint(new Point(0, 0), editor)!.Value.X;
        Assert.True(left > 0);
        Assert.Contains(editor.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == "Bass");
    }

    [AvaloniaFact]
    public void Caption_WhenEmpty_ShowsNoCaptionColumn()
    {
        var editor = Show(NewModulator(), "");

        var left = Range(editor).TranslatePoint(new Point(0, 0), editor)!.Value.X;
        Assert.Equal(0.0, left);
    }

    [AvaloniaFact]
    public void Caption_OfTheBandsOfTheFft_NamesTheFrequenciesInTheTwoLanguages()
    {
        var modulator = _provider.GetRequiredService<ControlFactory>().Create(typeof(FFTModulator));
        var view = new CMiX.Studio.Avalonia.Views.FFTModulator { DataContext = modulator };
        windows.Add(new Window { Content = view, Width = 400, Height = 400 }).Show();
        string[] TitlesOf() => view.GetVisualDescendants().OfType<EditorFloatRange>().Select(editor => VisibleTexts.Of(editor).First()).ToArray();

        LanguageScope.ChangeTwoTimes(
            () => Assert.Equal(["低频", "中低频", "中高频", "高频"], TitlesOf()),
            () => Assert.Equal(["Bass", "Lower Mid", "Higher Mid", "High"], TitlesOf()));
    }
}
