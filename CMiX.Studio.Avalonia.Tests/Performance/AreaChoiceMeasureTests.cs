// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Preview;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.Studio.Avalonia.Views.Shell.Logs;
using CMiX.Studio.Avalonia.Views.Shell.Networking;
using CMiX.Studio.Avalonia.Views.Tempo;
using CMiX.Studio.Avalonia.Views.Tree;
using CMiX.UI.Panels;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// Measures a click on a panel in the open list of the right area: the inspector with a layer goes away, each other panel shows, then the
// inspector shows again. The Preview is nearly empty, so each panel takes its place and the time is the time of that panel.
// The measured part holds the input, the close of the list, the new panel and its layout, and no drawing of a frame.
public class AreaChoiceMeasureTests
{
    private const int WarmUpTurns = 3;

    // A call can take more than a second on the large project, so there are few calls. The 95th percentile is then the slowest call.
    private const int Calls = 7;

    [MeasureFact]
    public Task Pick_EachPanelOfAnArea_WritesTheTimes() => UiThread.Run(() =>
    {
        RunOn(MeasuredProject.Small, actions => ActionMeasure.WarmUp(actions, WarmUpTurns));
        RunOn(MeasuredProject.Medium, Measure);
        RunOn(MeasuredProject.Large, Measure);
    });

    private static void Measure(IReadOnlyList<ActionMeasure> actions)
    {
        foreach (var action in actions)
            action.RunWithNoWarmUp(Calls);
    }

    private static void RunOn(MeasuredProject project, Action<IReadOnlyList<ActionMeasure>> run)
    {
        using var screen = MeasuredScreen.Show(project);
        run(new Measures(screen).All());
    }

    private sealed class Measures
    {
        private readonly MeasuredScreen screen;
        private readonly MeasuredInspector inspector;
        private readonly Layer layer;

        public Measures(MeasuredScreen screen)
        {
            this.screen = screen;
            inspector = new MeasuredInspector(screen);
            layer = MeasuredScreen.LayersOf(screen.Compositions[0])[0];
            for (var i = 0; i < Log.AllLimit; i++)
                screen.ViewModel.Log.Info($"Loads the image number {i}");
            screen.OpenEveryEntry();
            inspector.Show(layer);
        }

        private PanelSide Side => TestServiceProviderFactory.PanelSideAt(screen.Window, PanelSidePosition.Right);
        private ComboBox Picker => Side.FindControl<ComboBox>("picker")!;

        public IReadOnlyList<ActionMeasure> All() =>
        [
            // The bar of the Preview has the numbers of the outputs. Its message comes with the first frame.
            Show<PanelPreview>(PanelChoice.Preview, PanelChoice.Inspector, _ => CountOf<ListBoxItem>(Side.FindControl<Border>("bar")!)),
            ShowAfterThePreview<PanelProjectTree>(PanelChoice.Tree, view => view.Entries.RealizedEntries.Count(MeasuredInspector.IsShown)),
            ShowAfterThePreview<PanelMainTabs>(PanelChoice.Tabs, CountOf<ListBoxItem>),
            ShowAfterThePreview<AssetManager>(PanelChoice.Assets, CountOf<ExpanderIndented>),
            ShowAfterThePreview<TabSettings>(PanelChoice.Settings, CountOf<ExpanderIndented>),
            ShowAfterThePreview<PanelTempo>(PanelChoice.Tempo, CountOf<Button>),
            ShowAfterThePreview<PanelSyncManagement>(PanelChoice.Network, CountOf<ExpanderIndented>),
            ShowAfterThePreview<ListLog>(PanelChoice.Log, view =>
            {
                var rows = view.FindControl<ItemsControl>("rows")!;
                Assert.Equal(Log.AllLimit, rows.ItemCount);
                return rows.GetRealizedContainers().Count(MeasuredInspector.IsShown);
            }),
            ShowAfterThePreview<PanelInspector>(PanelChoice.Inspector, view =>
            {
                inspector.AssertShows(new MeasuredKind(nameof(Layer), layer));
                return CountOf<ExpanderIndented>(view);
            }),
        ];

        private ActionMeasure ShowAfterThePreview<TView>(PanelChoice choice, Func<TView, int> countEntries) where TView : Control =>
            Show(choice, PanelChoice.Preview, countEntries);

        private ActionMeasure Show<TView>(PanelChoice choice, PanelChoice before, Func<TView, int> countEntries) where TView : Control => new()
        {
            Project = screen.Project.Name,
            Name = $"Show the panel {choice.Key} in an area, after the {before.Key}",
            Prepare = _ =>
            {
                TestServiceProviderFactory.ShowChoice(screen.ViewModel, before, PanelSidePosition.Right);
                inspector.AimAt(Picker);
                inspector.Click();
                Assert.True(Picker.IsDropDownOpen);
                inspector.AimAt(Picker.ContainerFromItem(choice)!);
            },
            Act = _ => inspector.Click(),
            Check = _ =>
            {
                Assert.False(Picker.IsDropDownOpen);
                Assert.Same(choice, TestServiceProviderFactory.ChoiceAt(screen.ViewModel, PanelSidePosition.Right));
                var view = Side.FindControl<ContentControl>("content")!.GetVisualDescendants().OfType<TView>().Single();
                Assert.True(MeasuredInspector.IsShown(view));
                Assert.True(countEntries(view) > 0, $"The panel {choice.Key} shows no entry.");
            },
        };

        private static int CountOf<T>(Control view) where T : Control =>
            view.GetVisualDescendants().OfType<T>().Count(MeasuredInspector.IsShown);
    }
}
