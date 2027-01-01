using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Controls.Collection;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation;

// The Card of the library knows no modulator. This behavior tells the modulator when the pointer is over it.
public class ModulatorHoverBehaviorTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private (Window window, Card item) Show(object? model)
    {
        var item = new Card { Title = "panel", DataContext = model, Width = 300, Height = 60 };
        global::Avalonia.Xaml.Interactivity.Interaction.GetBehaviors(item).Add(new ModulatorHoverBehavior());
        var window = windows.Add(new Window { Content = new StackPanel { Children = { item } }, Width = 400, Height = 200 });
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, item);
    }

    private static FFTModulator NewModulator()
    {
        var blur = (Blur)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Blur));
        blur.ModulatorManager.Edits.AddItem(typeof(FFTModulator));
        return blur.ModulatorManager.ManagerData.Items.OfType<FFTModulator>().Single();
    }

    private static Point Inside(Window window, Card item) =>
        item.TranslatePoint(new Point(item.Bounds.Width / 2, item.Bounds.Height / 2), window)!.Value;

    [AvaloniaFact]
    public void MouseMove_OverAndOffThePanel_HoversTheModulatorOnlyWhileOver()
    {
        var modulator = NewModulator();
        var (window, item) = Show(modulator);

        window.MouseMove(Inside(window, item));
        Dispatcher.UIThread.RunJobs();
        Assert.True(modulator.IsHovered);

        window.MouseMove(new Point(390, 190));
        Dispatcher.UIThread.RunJobs();
        Assert.False(modulator.IsHovered);
    }

    // The inspector of a filter with modulators. The pointer is over the first card.
    private (PanelInspectorScreen Screen, List<LFOModulator> Modulators, ContentControlNearView Place) HoverTheFirstCard()
    {
        var screen = PanelInspectorScreen.Show(windows);
        screen.Layer.TextureModifierManager.Edits.AddItem(typeof(Wave));
        var list = ((IModulatable)screen.Layer.TextureModifierManager.ManagerData.Items[0]).ModulatorManager;
        for (var i = 0; i < 20; i++)
            list.Edits.AddItem(typeof(LFOModulator));
        screen.Window.Height = 500;
        screen.Select(screen.Rows<FiltersGroup>()[0]);
        var place = CardPlaces.PlacesIn(screen.Editor)[0];
        var modulators = list.ManagerData.Items.Cast<LFOModulator>().ToList();
        HoverTheCardOf(screen, place);
        Assert.Equal([modulators[0]], modulators.Where(modulator => modulator.IsHovered));
        return (screen, modulators, place);
    }

    private static void HoverTheCardOf(PanelInspectorScreen screen, ContentControlNearView place)
    {
        screen.Scroller.Offset = new Vector(0, place.TranslatePoint(default, (Visual)screen.Scroller.Content!)!.Value.Y);
        screen.Window.Settle();
        screen.Window.Hover(place.TranslatePoint(new Point(place.Bounds.Width / 2, 60), screen.Window)!.Value);
    }

    [AvaloniaFact]
    public void Scroll_ToTheEndInOneJump_EndsTheHoverOfTheModulatorWhoseCardLeaves()
    {
        var (screen, modulators, place) = HoverTheFirstCard();
        var card = place.Card;

        for (var call = 0; call < 2; call++)
        {
            screen.Scroller.ScrollToEnd();
            screen.Window.Settle();
            Assert.False(card!.IsAttachedToVisualTree());
            Assert.False(modulators[0].IsHovered);
            screen.Window.Hover(new Point(2, 2));
            Assert.DoesNotContain(modulators, modulator => modulator.IsHovered);

            // The card comes back, and the pointer hovers it again.
            HoverTheCardOf(screen, place);
            Assert.Same(card, place.Card);
            Assert.Equal([modulators[0]], modulators.Where(modulator => modulator.IsHovered));
        }
    }

    [AvaloniaFact]
    public void RemoveItem_TheModulatorUnderThePointer_EndsItsHover()
    {
        var (screen, modulators, _) = HoverTheFirstCard();

        ((IModulatable)screen.Layer.TextureModifierManager.ManagerData.Items[0]).ModulatorManager.Edits.RemoveItem(modulators[0]);
        screen.Window.Settle();

        Assert.False(modulators[0].IsHovered);
    }

    [AvaloniaFact]
    public void DataContext_AnotherModulatorWhileThePointerIsOver_EndsTheHoverOfTheFirstOne()
    {
        var (first, second) = (NewModulator(), NewModulator());
        var (window, item) = Show(first);
        window.MouseMove(Inside(window, item));
        Dispatcher.UIThread.RunJobs();
        Assert.True(first.IsHovered);

        item.DataContext = second;
        window.Content = null;
        Dispatcher.UIThread.RunJobs();

        Assert.False(first.IsHovered);
        Assert.False(second.IsHovered);
    }

    [AvaloniaFact]
    public void MouseMove_OverAPanelWithAnotherModel_HoversOnlyThePanel()
    {
        var (window, item) = Show(new object());

        window.MouseMove(Inside(window, item));
        Dispatcher.UIThread.RunJobs();

        Assert.True(item.IsHovered);
    }
}
